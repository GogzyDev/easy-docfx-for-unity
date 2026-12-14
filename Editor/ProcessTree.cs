using System;
using System.Diagnostics;
using Debug = UnityEngine.Debug;

namespace EasyDocFX
{
    /// <summary>
    /// Stops a process and every process it started: the tool runs DocFX, which starts MSBuild build hosts.
    /// Unity's Mono runtime has no Process.Kill(entireProcessTree), so the platform's own tools do it.
    /// </summary>
    internal static class ProcessTree
    {
        private const int k_WaitMilliseconds = 5000;

        public static void Kill(int processId)
        {
            ProcessStartInfo startInfo = Environment.OSVersion.Platform == PlatformID.Win32NT
                ? new ProcessStartInfo("taskkill", $"/PID {processId} /T /F")
                : new ProcessStartInfo("/bin/sh", $"-c \"kill_tree() {{ for child in $(pgrep -P $1); do kill_tree $child; done; kill $1; }}; kill_tree {processId}\"");
            startInfo.UseShellExecute = false;
            startInfo.CreateNoWindow = true;

            try
            {
                using (Process killer = Process.Start(startInfo))
                {
                    killer?.WaitForExit(k_WaitMilliseconds);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Easy DocFX couldn't stop its build (process {processId}): {exception.Message}. End the process yourself if it keeps running.");
            }
        }
    }
}
