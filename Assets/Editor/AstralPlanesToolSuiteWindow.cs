using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public partial class AstralPlanesToolSuiteWindow : EditorWindow
{
    private const string MenuRootPrefix = "Astral Planes/";
    private const string FallbackFolder = "Assets/Resources/Config";

    // Same order as the systems in docs/systems. Groups are the first segment after "Astral Planes/"
    // in each type's CreateAssetMenu path; single-asset configs live on disk at
    // Resources/Config/<Group>/<Gameplay|Visual|Audio|Meta>/ (SO_GAMEPLAY_PRESENTATION_AUDIT §8).
    private static readonly string[] GroupOrder =
    {
        "Ship", "Collectables", "Phase & Star", "Discovery Nodes", "Dust & Maze",
        "Path Exit", "Rings & Records", "Music", "Tutorial", "Platform",
    };

    private const string Cfg = "Assets/Resources/Config/";

    private static readonly Dictionary<string, string> DefaultFolderByTypeName = new()
    {
        // Single-asset configs: Config/<system>/<kind>
        { "VehicleConfig",                       Cfg + "Ship/Gameplay" },
        { "VehicleLookConfig",                   Cfg + "Ship/Visual" },
        { "CollectableTuning",                   Cfg + "Collectables/Gameplay" },
        { "CollectableLookConfig",               Cfg + "Collectables/Visual" },
        { "PhaseStarConfig",                     Cfg + "Phase & Star/Gameplay" },
        { "PhaseStarLookConfig",                 Cfg + "Phase & Star/Visual" },
        { "DiscoveryTrackNodeConfig",            Cfg + "Discovery Nodes/Gameplay" },
        { "DiscoveryTrackNodeLocomotionProfile", Cfg + "Discovery Nodes/Gameplay" },
        { "SuperNodeTrackNodeConfig",            Cfg + "Discovery Nodes/Gameplay" },
        { "DiscoveryNodeLookConfig",             Cfg + "Discovery Nodes/Visual" },
        { "CosmicDustGeneratorConfig",           Cfg + "Dust & Maze/Gameplay" },
        { "WispConfig",                          Cfg + "Dust & Maze/Gameplay" },
        { "TrapDifficultyTable",                 Cfg + "Dust & Maze/Gameplay" },
        { "CosmicDustLookConfig",                Cfg + "Dust & Maze/Visual" },
        { "InterstitialScoreConfig",             Cfg + "Dust & Maze/Gameplay" },
        { "InterstitialScoreLookConfig",         Cfg + "Dust & Maze/Visual" },
        { "PathExitConfig",                      Cfg + "Path Exit/Gameplay" },
        { "PathExitLookConfig",                  Cfg + "Path Exit/Visual" },
        { "RecordKnockConfig",                   Cfg + "Rings & Records/Gameplay" },
        { "InGameRingGlyphConfig",               Cfg + "Rings & Records/Visual" },
        { "PlaybackRingGlyphConfig",             Cfg + "Rings & Records/Visual" },
        { "PlayfieldConfig",                     Cfg + "Music/Gameplay" },
        { "InstrumentTrackConfig",               Cfg + "Music/Gameplay" },
        { "AudioMixConfig",                      Cfg + "Music/Audio" },
        { "DrumTrackConfig",                     Cfg + "Music/Audio" },
        { "NoteVisualizerLookConfig",            Cfg + "Music/Visual" },
        { "ControlSandboxConfig",                Cfg + "Tutorial/Gameplay" },
        { "TelemetryConfig",                     Cfg + "Platform/Meta" },

        // Content (one asset per ship / motif / instrument / maze); siblings sit next to their owner.
        { "ShipMusicalProfile",          "Assets/Resources/Profiles/Vehicles" },
        { "MusicalRoleProfile",          "Assets/Resources/Profiles/Musical Roles" },
        { "MusicalRolePresentation",     "Assets/Resources/Profiles/Musical Roles" },
        { "MusicalRoleMovementProfile",  "Assets/Resources/Profiles/Movement Archetypes" },
        { "ChordProgressionProfile",     "Assets/Resources/Profiles/Chord Progressions" },
        { "MotifProfile",                "Assets/Resources/Profiles/Motifs" },
        { "MotifAudioProfile",           "Assets/Resources/Profiles/Motifs" },
        { "RiffAsset",                   "Assets/Resources/Riffs" },
        { "MazePatternConfig",           "Assets/Resources/Mazes" },
        { "PhaseStarBehaviorProfile",    "Assets/Resources/Profiles/Star Behavior" },
        { "SteamStatsExclusionList",     "Assets/Audio" },
    };

    private class TypeEntry
    {
        public Type Type;
        public string MenuName;
        public string FileName;
        public string Group;
        public bool Foldout;
    }

    private readonly Dictionary<string, bool> _groupFoldouts = new();
    private List<TypeEntry> _entries = new();
    private Vector2 _scroll;

    [MenuItem("Tools/Astral Planes/Tool Suite")]
    public static void Open()
    {
        var window = GetWindow<AstralPlanesToolSuiteWindow>("Astral Planes Tool Suite");
        window.minSize = new Vector2(420, 500);
        window.RefreshTypes();
    }

    private void OnEnable()
    {
        RefreshTypes();
        RefreshUnusedAssets();
    }

    private void OnFocus()
    {
        RefreshTypes();
        RefreshUnusedAssets();
    }

    private void RefreshTypes()
    {
        _entries = TypeCache.GetTypesWithAttribute<CreateAssetMenuAttribute>()
            .Select(t => (Type: t, Attr: t.GetCustomAttribute<CreateAssetMenuAttribute>()))
            .Where(x => x.Attr != null
                && !string.IsNullOrEmpty(x.Attr.menuName)
                && x.Attr.menuName.StartsWith(MenuRootPrefix, StringComparison.Ordinal))
            .Select(x =>
            {
                var rest = x.Attr.menuName.Substring(MenuRootPrefix.Length);
                var slash = rest.IndexOf('/');
                var group = slash >= 0 ? rest.Substring(0, slash) : "Other";
                return new TypeEntry
                {
                    Type = x.Type,
                    MenuName = x.Attr.menuName,
                    FileName = string.IsNullOrEmpty(x.Attr.fileName) ? x.Type.Name : x.Attr.fileName,
                    Group = group,
                };
            })
            .OrderBy(e => GroupSortIndex(e.Group))
            .ThenBy(e => e.MenuName, StringComparer.Ordinal)
            .ToList();
    }

    private static int GroupSortIndex(string group)
    {
        var index = Array.IndexOf(GroupOrder, group);
        return index >= 0 ? index : GroupOrder.Length;
    }

    private void OnGUI()
    {
        EditorGUILayout.Space();
        DrawExistingTools();
        EditorGUILayout.Space();

        DrawUnusedAssetsSection();
        EditorGUILayout.Space();

        if (GUILayout.Button("Refresh", GUILayout.Width(80)))
            RefreshTypes();

        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        foreach (var group in _entries.GroupBy(e => e.Group))
        {
            _groupFoldouts.TryGetValue(group.Key, out var expanded);
            expanded = EditorGUILayout.Foldout(expanded, $"{group.Key} ({group.Count()})", true);
            _groupFoldouts[group.Key] = expanded;
            if (!expanded) continue;

            EditorGUI.indentLevel++;
            foreach (var entry in group)
                DrawTypeEntry(entry);
            EditorGUI.indentLevel--;
        }

        EditorGUILayout.EndScrollView();
    }

    private void DrawExistingTools()
    {
        EditorGUILayout.LabelField("Existing Tools", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("MIDI → Riff Importer"))
                GetWindow<MidiToRiffImporterWindow>("MIDI → Riff Importer");

            if (GUILayout.Button("Ring Session Manager"))
                RingSessionManagerWindow.Open();

            if (GUILayout.Button("Trap Difficulty Report"))
                MotifTrapDifficultyReport.Run();
        }
    }

    private void DrawTypeEntry(TypeEntry entry)
    {
        var guids = AssetDatabase.FindAssets($"t:{entry.Type.Name}");
        entry.Foldout = EditorGUILayout.Foldout(
            entry.Foldout,
            $"{ObjectNames.NicifyVariableName(entry.Type.Name)} ({guids.Length})",
            true);
        if (!entry.Foldout) return;

        EditorGUI.indentLevel++;

        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (GUILayout.Button(Path.GetFileNameWithoutExtension(path), EditorStyles.linkLabel))
            {
                var obj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
                Selection.activeObject = obj;
                EditorGUIUtility.PingObject(obj);
            }
        }

        if (GUILayout.Button("Create New…", GUILayout.Width(120)))
            CreateNewAsset(entry);

        EditorGUI.indentLevel--;
    }

    private void CreateNewAsset(TypeEntry entry)
    {
        var defaultFolder = DefaultFolderByTypeName.TryGetValue(entry.Type.Name, out var folder)
            ? folder
            : FallbackFolder;

        EnsureFolder(defaultFolder);

        var path = EditorUtility.SaveFilePanelInProject(
            $"Create {entry.Type.Name}",
            entry.FileName,
            "asset",
            $"Choose a location for the new {entry.Type.Name}",
            defaultFolder);

        if (string.IsNullOrEmpty(path))
            return;

        var instance = ScriptableObject.CreateInstance(entry.Type);
        AssetDatabase.CreateAsset(instance, path);
        AssetDatabase.SaveAssets();
        Selection.activeObject = instance;
        EditorGUIUtility.PingObject(instance);
        RefreshTypes();
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        var parts = path.Split('/');
        var current = parts[0];
        for (var i = 1; i < parts.Length; i++)
        {
            var next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
