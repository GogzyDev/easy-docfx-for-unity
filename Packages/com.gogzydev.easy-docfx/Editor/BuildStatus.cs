using System;
using System.IO;
using UnityEngine;

namespace EasyDocFX
{
    /// <summary>
    /// The run's state from status.json, written by the tool (EasyDocFX.Tool.BuildStatus). It is the only
    /// way results reach the editor, so they survive a domain reload. The editor writes it itself only when
    /// it cancels a run or the tool dies without a word.
    /// </summary>
    [Serializable]
    internal sealed class BuildStatus
    {
        public const string RUNNING = "running";
        public const string SUCCEEDED = "succeeded";
        public const string FAILED = "failed";
        public const string CANCELLED = "cancelled";

        public int SchemaVersion = 1;
        public string RunId = "";
        public string State = "";
        public string Stage = "";
        public float Progress;
        public string Message = "";
        public int Warnings;
        public int Errors;
        public string OutputFolder = "";
        public int ExitCode;

        public bool IsFinished => State == SUCCEEDED || State == FAILED || State == CANCELLED;

        /// <summary>The last run's status, or null when there is none or it can't be read yet.</summary>
        public static BuildStatus Read()
        {
            try
            {
                return File.Exists(WorkFolder.StatusFile) ? JsonUtility.FromJson<BuildStatus>(File.ReadAllText(WorkFolder.StatusFile)) : null;
            }
            catch (Exception exception) when (exception is IOException || exception is ArgumentException)
            {
                // The tool replaces the file in one step, but a reader on Windows can still meet it locked.
                return null;
            }
        }

        public void Write()
        {
            Directory.CreateDirectory(WorkFolder.Root);
            File.WriteAllText(WorkFolder.StatusFile, JsonUtility.ToJson(this, true));
        }
    }
}
