using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Sent/unsent bookkeeping for the telemetry retry queue. "Sent" is tracked purely by filesystem
// location — a run file lives under GreaterMazeTelemetry/ until it's uploaded, then gets moved
// into GreaterMazeTelemetry/Sent/. A same-volume File.Move is effectively atomic, so there's no
// window where a separate manifest/sidecar could disagree with the data files it describes.
public static class TelemetryUploadQueue
{
    private static string RootDirectory => SaveIO.TelemetryDir;
    private static string SentDirectory => RootDirectory + "Sent/";
    private static string RejectedDirectory => RootDirectory + "Rejected/";

    public static IEnumerable<string> PendingFiles()
    {
        if (!Directory.Exists(RootDirectory)) yield break;

        // Only run_*.json (written by MazeTelemetryStore) — the directory also holds
        // publisher_identity.json and other non-run files that must never be treated as a run.
        foreach (var path in Directory.GetFiles(RootDirectory, "run_*.json", SearchOption.TopDirectoryOnly))
            yield return path;
    }

    public static void MarkSent(string sourceFilePath) => MoveTo(sourceFilePath, SentDirectory, "sent");

    /// <summary>The run can never be published (unreadable, refused by the payload builder, or a
    /// permanent 4xx from the server). Moved aside so it stops using up the per-launch retry slots
    /// ahead of runs that could still go through.</summary>
    public static void MarkRejected(string sourceFilePath) => MoveTo(sourceFilePath, RejectedDirectory, "rejected");

    private static void MoveTo(string sourceFilePath, string directory, string what)
    {
        if (string.IsNullOrEmpty(sourceFilePath) || !File.Exists(sourceFilePath)) return;

        try
        {
            if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
            string dest = Path.Combine(directory, Path.GetFileName(sourceFilePath));
            if (File.Exists(dest)) File.Delete(dest);
            File.Move(sourceFilePath, dest);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[TelemetryUploadQueue] Failed to mark {sourceFilePath} {what}: {e.Message}");
        }
    }
}
