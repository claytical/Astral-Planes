using System.IO;
using UnityEngine;

/// <summary>Shared save-file plumbing: atomic writes and the well-known save folders.</summary>
public static class SaveIO
{
    /// <summary>persistentDataPath/GreaterMazeTelemetry/ (trailing slash). Run files, uploads, publisher identity.</summary>
    public static string TelemetryDir => Application.persistentDataPath + "/GreaterMazeTelemetry/";

    /// <summary>
    /// Writes to a sibling .tmp, then swaps it in, so a crash or a cloud sync never sees a
    /// half-written file. Throws on IO failure; callers decide how to report it.
    /// </summary>
    public static void WriteAtomic(string path, string contents)
    {
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, contents);
        if (File.Exists(path)) File.Replace(tmp, path, null);
        else File.Move(tmp, path);
    }
}
