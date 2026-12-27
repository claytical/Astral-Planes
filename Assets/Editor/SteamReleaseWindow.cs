using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Builds the Steam release and starts its upload. Logic: <see cref="SteamReleaseBuilder"/>.</summary>
public class SteamReleaseWindow : EditorWindow
{
    // Machine-specific, so kept out of the repo.
    private const string ContentBuilderPref = "AstralPlanes.SteamRelease.ContentBuilder";
    private const string SteamUserPref = "AstralPlanes.SteamRelease.SteamUser";
    // SessionState survives the script reload that can follow a platform switch.
    private const string StatusKey = "AstralPlanes.SteamRelease.Status";
    private const string StatusOkKey = "AstralPlanes.SteamRelease.StatusOk";

    [SerializeField] private int _targetIndex;
    [SerializeField] private string _version;
    [SerializeField] private string _versionDate;
    [SerializeField] private bool[] _selected;
    [SerializeField] private Vector2 _scroll;

    private string _contentBuilder;
    private string _steamUser;
    private List<string> _problems = new();
    private List<SteamReleaseBuilder.PlatformRecord> _records = new();

    private SteamReleaseBuilder.Target Target => SteamReleaseBuilder.Targets[_targetIndex];

    [MenuItem("Tools/Astral Planes/Steam Release")]
    public static void Open()
    {
        var window = GetWindow<SteamReleaseWindow>("Steam Release");
        window.minSize = new Vector2(460, 480);
    }

    private void OnEnable()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        _contentBuilder = EditorPrefs.GetString(ContentBuilderPref, Path.Combine(home, "Documents/sdk/tools/ContentBuilder"));
        _steamUser = EditorPrefs.GetString(SteamUserPref, "");
        if (_selected == null || _selected.Length != SteamReleaseBuilder.Platforms.Length)
            _selected = SteamReleaseBuilder.Platforms.Select(_ => true).ToArray();
        _targetIndex = Mathf.Clamp(_targetIndex, 0, SteamReleaseBuilder.Targets.Length - 1);
        Refresh();
    }

    private void OnFocus()
    {
        if (_selected != null && _contentBuilder != null) Refresh();
    }

    private void Refresh()
    {
        // Suggest today's date, but keep an edit made today.
        var today = DateTime.Now.ToString("yyyy.MM.dd");
        if (_versionDate != today)
        {
            _versionDate = today;
            _version = "1." + today;
        }

        _problems = SteamReleaseBuilder.ValidateBuild(Target, _contentBuilder, _version, SelectedPlatforms());
        _records = SteamReleaseBuilder.ReadRecords(Target, _contentBuilder);
        Repaint();
    }

    private List<SteamReleaseBuilder.Platform> SelectedPlatforms() =>
        SteamReleaseBuilder.Platforms.Where((_, i) => _selected[i]).ToList();

    private void OnGUI()
    {
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        EditorGUI.BeginChangeCheck();

        _targetIndex = EditorGUILayout.Popup("Steam app", _targetIndex,
            SteamReleaseBuilder.Targets.Select(t => $"{t.Name} ({t.AppId})").ToArray());
        using (new EditorGUILayout.HorizontalScope())
        {
            _contentBuilder = EditorGUILayout.TextField("ContentBuilder", _contentBuilder);
            if (GUILayout.Button("…", GUILayout.Width(28)))
            {
                var picked = EditorUtility.OpenFolderPanel("ContentBuilder folder", _contentBuilder, "");
                if (!string.IsNullOrEmpty(picked))
                {
                    _contentBuilder = picked;
                    GUI.changed = true;
                }
            }
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("1. Build", EditorStyles.boldLabel);
        _version = EditorGUILayout.TextField("Version", _version);
        EditorGUILayout.LabelField(" ", $"Player Settings: {PlayerSettings.bundleVersion}", EditorStyles.miniLabel);
        for (var i = 0; i < SteamReleaseBuilder.Platforms.Length; i++)
            _selected[i] = EditorGUILayout.Toggle(SteamReleaseBuilder.Platforms[i].Name, _selected[i]);

        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetString(ContentBuilderPref, _contentBuilder);
            Refresh();
        }

        if (_problems.Count > 0)
            EditorGUILayout.HelpBox(string.Join("\n", _problems), MessageType.Error);

        using (new EditorGUI.DisabledScope(_problems.Count > 0))
            if (GUILayout.Button($"Build {Target.Name}", GUILayout.Height(28)))
                EditorApplication.delayCall += Build; // BuildPlayer must not run inside OnGUI

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("In the content folder", EditorStyles.boldLabel);
        foreach (var p in SteamReleaseBuilder.Platforms)
            EditorGUILayout.LabelField(p.Name, Describe(p));

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("2. Upload", EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        _steamUser = EditorGUILayout.TextField("Steam username", _steamUser);
        if (EditorGUI.EndChangeCheck()) EditorPrefs.SetString(SteamUserPref, _steamUser);

        var mismatch = VersionsDiffer();
        if (mismatch)
            EditorGUILayout.HelpBox("The platforms were not all built from the same version and commit.", MessageType.Warning);

        var allPresent = SteamReleaseBuilder.Platforms.All(p => SteamReleaseBuilder.HasContent(Target, _contentBuilder, p));
        using (new EditorGUI.DisabledScope(!allPresent || string.IsNullOrEmpty(_steamUser)))
            if (GUILayout.Button("Upload to Steam", GUILayout.Height(28)))
                EditorApplication.delayCall += Upload;

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Open Content Folder"))
                EditorUtility.RevealInFinder(SteamReleaseBuilder.ContentRoot(Target, _contentBuilder));
            if (GUILayout.Button("Open Steam Builds Page"))
                Application.OpenURL(SteamReleaseBuilder.BuildsPageUrl(Target));
        }

        var status = SessionState.GetString(StatusKey, "");
        if (status.Length > 0)
        {
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(status, SessionState.GetBool(StatusOkKey, true) ? MessageType.Info : MessageType.Error);
        }

        EditorGUILayout.EndScrollView();
    }

    private SteamReleaseBuilder.PlatformRecord RecordFor(SteamReleaseBuilder.Platform p) =>
        _records.FirstOrDefault(r => r.platform == p.Name);

    private string Describe(SteamReleaseBuilder.Platform p)
    {
        if (!SteamReleaseBuilder.HasContent(Target, _contentBuilder, p)) return "missing";
        var r = RecordFor(p);
        if (r == null) return "built by hand (version unknown)";
        return $"{r.version}, {r.commit}{(r.uncommittedChanges ? " + uncommitted changes" : "")}, {r.builtUtc} UTC";
    }

    private bool VersionsDiffer() =>
        SteamReleaseBuilder.Platforms
            .Select(RecordFor)
            .Select(r => r == null ? "" : $"{r.version}|{r.commit}")
            .Distinct().Count() > 1;

    private void Build()
    {
        var message = SteamReleaseBuilder.Build(Target, _contentBuilder, _version, SelectedPlatforms(), out var ok);
        SetStatus(message, ok);
    }

    private void Upload()
    {
        Refresh();
        var lines = SteamReleaseBuilder.Platforms.Select(p => $"{p.Name}: {Describe(p)}");
        var warning = VersionsDiffer() ? "\n\nWARNING: the platforms don't match." : "";
        if (!EditorUtility.DisplayDialog($"Upload {Target.Name} to Steam?",
                $"App {Target.AppId}\n\n{string.Join("\n", lines)}{warning}", "Upload", "Cancel"))
            return;

        try
        {
            var message = SteamReleaseBuilder.Upload(Target, _contentBuilder, _steamUser);
            SetStatus(message, !message.StartsWith("Not uploaded"));
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            SetStatus($"Upload didn't start: {e.Message}", false);
        }
    }

    private void SetStatus(string message, bool ok)
    {
        SessionState.SetString(StatusKey, message);
        SessionState.SetBool(StatusOkKey, ok);
        Debug.Log($"[SteamRelease] {message}");
        Refresh();
    }
}
