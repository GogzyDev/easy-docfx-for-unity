using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;

namespace EasyDocFX
{
    /// <summary>
    /// Serves the generated site on localhost. DocFX's pages load their table of contents and search index with
    /// fetch(), which browsers block on file:// pages, so a site opened straight from disk looks broken. The server
    /// starts the first time a site is opened, listens on this computer only, serves only the site folder, and
    /// stops after <see cref="k_IdleMinutes"/> without requests or when the editor quits. After a code reload it
    /// comes back on the same port, so open browser tabs keep working.
    /// </summary>
    internal static partial class PreviewServer
    {
        private const string k_PortKey = "EasyDocFX.PreviewPort";
        private const string k_RootKey = "EasyDocFX.PreviewRoot";
        private const string k_RunningKey = "EasyDocFX.PreviewRunning";
        private const int k_IdleMinutes = 30;

        private static readonly Dictionary<string, string> s_ContentTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { ".html", "text/html; charset=utf-8" },
            { ".css", "text/css; charset=utf-8" },
            { ".js", "text/javascript; charset=utf-8" },
            { ".mjs", "text/javascript; charset=utf-8" },
            { ".json", "application/json; charset=utf-8" },
            { ".xml", "application/xml; charset=utf-8" },
            { ".yml", "text/yaml; charset=utf-8" },
            { ".txt", "text/plain; charset=utf-8" },
            { ".svg", "image/svg+xml" },
            { ".png", "image/png" },
            { ".jpg", "image/jpeg" },
            { ".jpeg", "image/jpeg" },
            { ".gif", "image/gif" },
            { ".webp", "image/webp" },
            { ".ico", "image/x-icon" },
            { ".woff", "font/woff" },
            { ".woff2", "font/woff2" },
            { ".ttf", "font/ttf" },
        };

        private static HttpListener s_Listener;
        private static string s_FailedRoot;

        // Ticks of the last request, written by the serving threads.
        private static long s_LastRequest;

        [OnCodeLoaded]
        private static void OnCodeLoaded()
        {
            EditorApplication.quitting += Close;
            EditorApplication.update += StopWhenIdle;
            if (SessionState.GetBool(k_RunningKey, false) && EasyDocFXPreferences.UsePreviewServer)
            {
                Start(SessionState.GetString(k_RootKey, ""));
            }
        }

        /// <summary>Closes the listener; the reloaded code starts it again if it was running.</summary>
        [OnCodeUnloading]
        private static void OnCodeUnloading()
        {
            EditorApplication.quitting -= Close;
            EditorApplication.update -= StopWhenIdle;
            Close();
        }

        public static bool IsRunning => s_Listener != null;

        /// <summary>The site's address while the server runs, otherwise null.</summary>
        public static string Url => IsRunning ? $"http://localhost:{SessionState.GetInt(k_PortKey, 0)}/" : null;

        /// <summary>
        /// The address of a page of the site in <paramref name="siteFolder"/>, starting the server if it's needed;
        /// a file:// address when the server is off in Preferences or can't start.
        /// </summary>
        /// <param name="page">A path inside the site, such as api/MyGame.Player.html; empty for the home page.</param>
        public static string PageUrl(string siteFolder, string page = "")
        {
            string root = Path.GetFullPath(siteFolder);
            if (EasyDocFXPreferences.UsePreviewServer && Start(root))
            {
                return Url + page;
            }

            return new Uri(Path.Combine(root, string.IsNullOrEmpty(page) ? "index.html" : page)).AbsoluteUri;
        }

        /// <summary>Stops the server; it stays stopped across code reloads.</summary>
        public static void Stop()
        {
            Close();
            SessionState.SetBool(k_RunningKey, false);
        }

        /// <summary>Starts serving <paramref name="root"/>, or switches to it; returns whether the server runs.</summary>
        private static bool Start(string root)
        {
            if (string.IsNullOrEmpty(root))
            {
                return false;
            }

            if (IsRunning && SessionState.GetString(k_RootKey, "") == root)
            {
                return true;
            }

            Close();
            SessionState.SetString(k_RootKey, root);

            // The last port first, so bookmarks and open tabs keep working.
            int port = SessionState.GetInt(k_PortKey, 0);
            if (port == 0 || !TryStart(port, root))
            {
                TryStart(FindFreePort(), root);
            }

            SessionState.SetBool(k_RunningKey, IsRunning);
            if (!IsRunning && s_FailedRoot != root)
            {
                // Once per folder: help links ask for addresses on every Inspector repaint.
                s_FailedRoot = root;
                Debug.LogWarning("Easy DocFX: the preview server couldn't start, so the site opens from disk, where its table of contents and search don't work.");
            }

            return IsRunning;
        }

        private static bool TryStart(int port, string root)
        {
            var listener = new HttpListener();
            listener.Prefixes.Add($"http://localhost:{port}/");
            try
            {
                listener.Start();
            }
            catch (Exception exception) when (exception is HttpListenerException || exception is SocketException)
            {
                listener.Close();
                return false;
            }

            s_Listener = listener;
            Interlocked.Exchange(ref s_LastRequest, DateTime.UtcNow.Ticks);
            SessionState.SetInt(k_PortKey, port);
            Task.Run(() => ServeAsync(listener, root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar));
            return true;
        }

        /// <summary>Closes the listener without changing whether it comes back after a code reload.</summary>
        private static void Close()
        {
            if (s_Listener != null)
            {
                s_Listener.Close();
                s_Listener = null;
            }
        }

        private static void StopWhenIdle()
        {
            if (IsRunning && DateTime.UtcNow - new DateTime(Interlocked.Read(ref s_LastRequest), DateTimeKind.Utc) > TimeSpan.FromMinutes(k_IdleMinutes))
            {
                Stop();
            }
        }

        private static int FindFreePort()
        {
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            int port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            return port;
        }

        private static async Task ServeAsync(HttpListener listener, string root)
        {
            while (listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = await listener.GetContextAsync();
                }
                catch (Exception)
                {
                    // The listener was closed: a code reload, the editor quitting, or another site opened.
                    return;
                }

                Interlocked.Exchange(ref s_LastRequest, DateTime.UtcNow.Ticks);
                try
                {
                    Respond(context, root);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"Easy DocFX preview server: {context.Request.Url} failed: {exception.Message}");
                }
                finally
                {
                    context.Response.Close();
                }
            }
        }

        private static void Respond(HttpListenerContext context, string root)
        {
            HttpListenerResponse response = context.Response;
            string requested = Uri.UnescapeDataString(context.Request.Url.AbsolutePath);
            string path = Path.GetFullPath(Path.Combine(root, requested.TrimStart('/')));

            // Never serve anything outside the site folder.
            if (!path.StartsWith(root, StringComparison.Ordinal) && path + Path.DirectorySeparatorChar != root)
            {
                response.StatusCode = (int)HttpStatusCode.Forbidden;
                return;
            }

            if (Directory.Exists(path))
            {
                // Relative links on a folder's index page only resolve with the trailing slash.
                if (!requested.EndsWith("/", StringComparison.Ordinal))
                {
                    response.Redirect(context.Request.Url.AbsolutePath + "/");
                    return;
                }

                path = Path.Combine(path, "index.html");
            }

            if (!File.Exists(path))
            {
                response.StatusCode = (int)HttpStatusCode.NotFound;
                return;
            }

            byte[] content = File.ReadAllBytes(path);
            response.ContentType = s_ContentTypes.TryGetValue(Path.GetExtension(path), out string contentType) ? contentType : "application/octet-stream";
            response.AddHeader("Cache-Control", "no-cache");
            response.ContentLength64 = content.Length;
            response.OutputStream.Write(content, 0, content.Length);
        }
    }
}
