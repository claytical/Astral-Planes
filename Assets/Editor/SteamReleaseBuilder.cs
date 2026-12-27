using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Builds the Steam release into the ContentBuilder content folder and starts the steamcmd upload.
/// UI: <see cref="SteamReleaseWindow"/>.
///
/// Executables are named without a space ("AstralPlanes.exe"); Unity names the data folder after
/// the executable, so nothing is renamed afterwards. Never remove the space from productName
/// instead: it is part of persistentDataPath, so players would lose their saves.
/// </summary>
public static class SteamReleaseBuilder
{
    /// <summary>One Steam app. To add store/playtest, add a row and make ASTRAL_DEMO per target
    /// (it is always on in Player Settings today, and Validate refuses a mismatch).</summary>
    public sealed class Target
    {
        public string Name;
        public uint AppId;
        public string ContentFolder; // under ContentBuilder/content
        public string AppBuildVdf;   // under ContentBuilder/scripts
        public bool IsDemo;
    }

    public sealed class Platform
    {
        public string Name;
        public string Folder;     // depot folder; must match ContentRoot in the depot vdf
        public string PlayerPath; // under Folder; must match the launch options on the partner site
        public BuildTarget BuildTarget;
    }

    [Serializable]
    public sealed class PlatformRecord
    {
        public string platform;
        public string version;
        public string commit;
        public bool uncommittedChanges;
        public string builtUtc;
    }

    [Serializable]
    private sealed class ReleaseRecord
    {
        public List<PlatformRecord> platforms = new();
    }

    public static readonly Target[] Targets =
    {
        new()
        {
            Name = "Demo", AppId = SteamAppIds.Demo, ContentFolder = "demo",
            AppBuildVdf = "astralplanes/app_build_demo.vdf", IsDemo = true,
        },
    };

    public static readonly Platform[] Platforms =
    {
        new() { Name = "Windows", Folder = "windows", PlayerPath = "AstralPlanes/AstralPlanes.exe", BuildTarget = BuildTarget.StandaloneWindows64 },
        new() { Name = "Mac",     Folder = "mac",     PlayerPath = "AstralPlanes.app",              BuildTarget = BuildTarget.StandaloneOSX },
        new() { Name = "Linux",   Folder = "linux",   PlayerPath = "AstralPlanes.x86_64",           BuildTarget = BuildTarget.StandaloneLinux64 },
    };

    private const string DemoDefine = "ASTRAL_DEMO";

    private static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);
    private static string WorkRoot(Target t) => Path.Combine(ProjectRoot, "Builds", "Steam", t.ContentFolder);
    private static string VdfPath(Target t, string contentBuilder) => Path.Combine(contentBuilder, "scripts", t.AppBuildVdf);
    private static string RecordPath(Target t, string contentBuilder) => Path.Combine(ContentRoot(t, contentBuilder), "release.json");

    public static string ContentRoot(Target t, string contentBuilder) => Path.Combine(contentBuilder, "content", t.ContentFolder);

    public static bool HasContent(Target t, string contentBuilder, Platform p) =>
        Exists(Path.Combine(ContentRoot(t, contentBuilder), p.Folder, p.PlayerPath));

    // ---- Checks -------------------------------------------------------------------------------

    /// <summary>Problems that block both building and uploading.</summary>
    public static List<string> ValidateTarget(Target t, string contentBuilder)
    {
        var problems = new List<string>();
        if (!Directory.Exists(contentBuilder))
        {
            problems.Add($"ContentBuilder folder not found: {contentBuilder}");
            return problems;
        }

        if (!Directory.Exists(ContentRoot(t, contentBuilder)))
            problems.Add($"Content folder not found: {ContentRoot(t, contentBuilder)}");

        var vdf = VdfPath(t, contentBuilder);
        if (!File.Exists(vdf))
        {
            problems.Add($"Build script not found: {vdf}");
        }
        else
        {
            var match = Regex.Match(File.ReadAllText(vdf), "\"AppID\"\\s+\"(\\d+)\"", RegexOptions.IgnoreCase);
            if (!match.Success || match.Groups[1].Value != t.AppId.ToString())
                problems.Add($"{Path.GetFileName(vdf)} doesn't have AppID {t.AppId} ({t.Name}).");
        }

        return problems;
    }

    /// <summary>Problems that block building the given platforms.</summary>
    public static List<string> ValidateBuild(Target t, string contentBuilder, string version, IReadOnlyList<Platform> platforms)
    {
        var problems = ValidateTarget(t, contentBuilder);

        if (EditorApplication.isPlayingOrWillChangePlaymode) problems.Add("Exit Play mode first.");
        if (EditorApplication.isCompiling) problems.Add("Scripts are still compiling.");
        if (EditorUtility.scriptCompilationFailed) problems.Add("Scripts have compile errors.");
        if (platforms.Count == 0) problems.Add("Select at least one platform.");
        if (!Regex.IsMatch(version ?? "", @"^\d+(\.\d+)+$")) problems.Add("Version must be numbers separated by dots.");

        foreach (var p in platforms)
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, p.BuildTarget))
                problems.Add($"The {p.Name} build module isn't installed (Unity Hub → Installs → Add modules).");

        var scenes = EnabledScenes();
        if (scenes.Length == 0) problems.Add("No scenes are enabled in Build Settings.");
        foreach (var scene in scenes)
            if (!File.Exists(Path.Combine(ProjectRoot, scene)))
                problems.Add($"Scene in Build Settings is missing: {scene}");

        var demoOn = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone).Split(';').Contains(DemoDefine);
        if (demoOn != t.IsDemo)
            problems.Add($"The {DemoDefine} scripting define must be {(t.IsDemo ? "on" : "off")} for {t.Name}.");
        var currentAppId = SteamAppIds.Current;
        if (!currentAppId.Equals(t.AppId))
            problems.Add($"SteamAppIds.Current is {currentAppId}, but {t.Name} is {t.AppId}.");

        return problems;
    }

    private static string[] EnabledScenes() =>
        EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

    // ---- Build --------------------------------------------------------------------------------

    /// <summary>Builds every platform to Builds/Steam, and only if all succeed replaces their
    /// content folders. Returns a summary; <paramref name="ok"/> is false if nothing was replaced.</summary>
    public static string Build(Target t, string contentBuilder, string version, IReadOnlyList<Platform> platforms, out bool ok)
    {
        ok = false;
        var problems = ValidateBuild(t, contentBuilder, version, platforms);
        if (problems.Count > 0) return "Not built:\n" + string.Join("\n", problems);
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return "Build cancelled.";

        // Read git before the version bump, which itself modifies ProjectSettings.
        var commit = Git("rev-parse --short HEAD");
        var dirty = Git("status --porcelain").Length > 0;

        var previousVersion = PlayerSettings.bundleVersion;
        var previousBuildTarget = EditorUserBuildSettings.activeBuildTarget;
        var previousProfile = BuildProfile.GetActiveBuildProfile();
        var previousMacArchitecture = UnityEditor.OSXStandalone.UserBuildSettings.architecture;
        var staging = Path.Combine(WorkRoot(t), "staging");

        try
        {
            PlayerSettings.bundleVersion = version;
            AssetDatabase.SaveAssets();
            UnityEditor.OSXStandalone.UserBuildSettings.architecture = OSArchitecture.x64ARM64;

            DeleteDirectory(staging);
            foreach (var p in platforms)
                BuildPlatform(p, staging);

            var records = platforms.Select(p => new PlatformRecord
            {
                platform = p.Name,
                version = version,
                commit = commit,
                uncommittedChanges = dirty,
                builtUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm"),
            }).ToList();

            ReplaceContent(t, contentBuilder, platforms, staging);
            ok = true;
            WriteRecords(t, contentBuilder, records);
            return $"Built {t.Name} {version}: {string.Join(", ", platforms.Select(p => p.Name))}.";
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            return ok
                ? $"The new builds are in the content folder, but release.json wasn't updated: {e.Message}"
                : $"Build failed; the content folder was not changed.\n{e.Message}";
        }
        finally
        {
            if (!ok)
            {
                PlayerSettings.bundleVersion = previousVersion;
                AssetDatabase.SaveAssets();
            }

            UnityEditor.OSXStandalone.UserBuildSettings.architecture = previousMacArchitecture;
            if (EditorUserBuildSettings.activeBuildTarget != previousBuildTarget)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, previousBuildTarget);
            if (previousProfile != null && BuildProfile.GetActiveBuildProfile() != previousProfile)
                BuildProfile.SetActiveBuildProfile(previousProfile);
        }
    }

    private static void BuildPlatform(Platform p, string staging)
    {
        var folder = Path.Combine(staging, p.Folder);
        var playerPath = Path.Combine(folder, p.PlayerPath);
        Directory.CreateDirectory(Path.GetDirectoryName(playerPath));

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EnabledScenes(),
            locationPathName = playerPath,
            targetGroup = BuildTargetGroup.Standalone,
            target = p.BuildTarget,
            subtarget = (int)StandaloneBuildSubtarget.Player,
            options = BuildOptions.None, // never a Development Build
        });

        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception($"{p.Name}: {report.summary.result} ({report.summary.totalErrors} errors). See the Console.");
        if (!Exists(playerPath))
            throw new Exception($"{p.Name}: Unity reported success but {p.PlayerPath} is missing.");

        // Unity puts debug-only folders next to the player.
        foreach (var dir in Directory.GetDirectories(folder, "*DoNotShip*", SearchOption.AllDirectories))
            DeleteDirectory(dir);

        // It would override the real app id on players' machines.
        if (Directory.GetFiles(folder, "steam_appid.txt", SearchOption.AllDirectories).Length > 0)
            throw new Exception($"{p.Name}: the build contains steam_appid.txt, which must not ship.");
    }

    /// <summary>Swaps the staged platform folders in, putting the old ones back if any move fails.</summary>
    private static void ReplaceContent(Target t, string contentBuilder, IReadOnlyList<Platform> platforms, string staging)
    {
        var previous = Path.Combine(WorkRoot(t), "previous");
        // A leftover here means an earlier swap was interrupted: it may be the only copy.
        if (Directory.Exists(previous) && Directory.EnumerateFileSystemEntries(previous).Any())
            throw new Exception($"An earlier release was interrupted. Its old builds are in {previous}. Move or delete that folder, then build again.");
        Directory.CreateDirectory(previous);

        var undo = new Stack<Action>();
        try
        {
            foreach (var p in platforms)
            {
                var live = Path.Combine(ContentRoot(t, contentBuilder), p.Folder);
                var old = Path.Combine(previous, p.Folder);
                var staged = Path.Combine(staging, p.Folder);

                if (Directory.Exists(live))
                {
                    Directory.Move(live, old);
                    undo.Push(() => Directory.Move(old, live));
                }

                Directory.Move(staged, live);
                undo.Push(() => Directory.Move(live, staged));
            }
        }
        catch
        {
            while (undo.Count > 0) undo.Pop()();
            DeleteIfEmpty(previous);
            throw;
        }

        // The new builds are in place; failing to tidy up must not look like a failed release.
        try
        {
            DeleteDirectory(previous);
            DeleteDirectory(staging);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SteamRelease] Couldn't delete old builds in {WorkRoot(t)}: {e.Message}");
        }
    }

    // ---- Release record -----------------------------------------------------------------------

    /// <summary>What the tool last put in the content folder. Sits beside the depot folders, so it
    /// isn't uploaded.</summary>
    public static List<PlatformRecord> ReadRecords(Target t, string contentBuilder)
    {
        var path = RecordPath(t, contentBuilder);
        if (!File.Exists(path)) return new List<PlatformRecord>();
        try
        {
            return JsonUtility.FromJson<ReleaseRecord>(File.ReadAllText(path))?.platforms ?? new List<PlatformRecord>();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SteamRelease] Couldn't read {path}: {e.Message}");
            return new List<PlatformRecord>();
        }
    }

    private static void WriteRecords(Target t, string contentBuilder, List<PlatformRecord> built)
    {
        var kept = ReadRecords(t, contentBuilder).Where(r => built.All(b => b.platform != r.platform));
        var record = new ReleaseRecord { platforms = kept.Concat(built).ToList() };
        File.WriteAllText(RecordPath(t, contentBuilder), JsonUtility.ToJson(record, true));
    }

    // ---- Upload -------------------------------------------------------------------------------

    /// <summary>Opens Terminal running steamcmd, so a password or Steam Guard prompt can be answered
    /// there. Returns a status message.</summary>
    public static string Upload(Target t, string contentBuilder, string steamUser)
    {
        var problems = ValidateTarget(t, contentBuilder);
        if (!Regex.IsMatch(steamUser ?? "", @"^[A-Za-z0-9_]+$")) problems.Add("Enter your Steam username.");
        foreach (var p in Platforms)
            if (!HasContent(t, contentBuilder, p))
                problems.Add($"No {p.Name} build in the content folder.");

        var steamcmdDir = Path.Combine(contentBuilder, "builder_osx");
        if (!File.Exists(Path.Combine(steamcmdDir, "steamcmd.sh"))) problems.Add($"steamcmd.sh not found in {steamcmdDir}");
        if (problems.Count > 0) return "Not uploaded:\n" + string.Join("\n", problems);

        foreach (var p in Platforms)
            foreach (var file in Directory.GetFiles(Path.Combine(ContentRoot(t, contentBuilder), p.Folder), ".DS_Store", SearchOption.AllDirectories))
                File.Delete(file);

        var log = Path.Combine(contentBuilder, "scripts", "output", $"app_build_{t.AppId}.log");
        var script = Path.Combine(WorkRoot(t), "upload.command");
        Directory.CreateDirectory(WorkRoot(t));
        File.WriteAllText(script, string.Join("\n",
            "#!/bin/bash",
            $"cd {ShellQuote(steamcmdDir)} || exit 1",
            $"./steamcmd.sh +login {steamUser} +run_app_build {ShellQuote(VdfPath(t, contentBuilder))} +quit",
            "echo",
            $"LOG={ShellQuote(log)}",
            // Only trust a log written after this script, not one from an earlier upload.
            "if [ \"$LOG\" -nt \"$0\" ] && grep -q 'Successfully finished' \"$LOG\"; then",
            "  grep 'Successfully finished' \"$LOG\"",
            $"  echo 'UPLOADED. Set it live at {BuildsPageUrl(t)}'",
            "else",
            "  echo 'UPLOAD FAILED. See the messages above.'",
            "fi",
            ""));

        Run("/bin/chmod", "+x", script);
        Run("/usr/bin/open", "-a", "Terminal", script);
        return "Upload started in Terminal. It prints UPLOADED or UPLOAD FAILED when it finishes.";
    }

    public static string BuildsPageUrl(Target t) => $"https://partner.steamgames.com/apps/builds/{t.AppId}";

    // ---- Helpers ------------------------------------------------------------------------------

    private static bool Exists(string path) => File.Exists(path) || Directory.Exists(path);

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path)) Directory.Delete(path, true);
    }

    private static void DeleteIfEmpty(string path)
    {
        if (Directory.Exists(path) && !Directory.EnumerateFileSystemEntries(path).Any()) Directory.Delete(path);
    }

    private static string ShellQuote(string s) => "'" + s.Replace("'", "'\\''") + "'";

    private static string Git(string arguments) => Run("/usr/bin/git", arguments.Split(' '));

    private static string Run(string file, params string[] arguments)
    {
        var info = new ProcessStartInfo(file)
        {
            WorkingDirectory = ProjectRoot,
            UseShellExecute = false,
            RedirectStandardOutput = true,
        };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);

        using var process = Process.Start(info);
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0) throw new Exception($"{file} {string.Join(" ", arguments)} failed (exit {process.ExitCode}).");
        return output.Trim();
    }
}
