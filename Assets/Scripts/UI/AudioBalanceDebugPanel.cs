using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Dev-only mix balancing panel (toggle with D by default). Two modes:
///   - Preview: on the PhaseLibraryCarousel prefab, while the carousel preview is playing.
///   - Live: an auto-created DontDestroyOnLoad instance (Editor / dev builds) that lists the
///     InstrumentTracks currently in play and their active profiles. It stands down while a
///     scene-placed (carousel) panel is active, so D never opens two panels.
/// Preview mode details:
/// While open, the carousel preview plays the selected motif's drum loop under its MIDI, routed
/// through the same AudioMixConfig buses and per-role gain trim as the live game, so you can:
///   - step through the motif's drum loops (entryDrumLoops + intensityClipTags),
///   - set the drum level (AudioMixConfig.drumVolume, used live by DrumTrack too),
///   - set each role's MusicalRolePresentation.volumeMultiplier by ear.
/// In the Editor, edits are written back to the assets when the panel closes (or "Save now").
/// The component compiles in every build but does nothing outside the Editor / development builds.
/// Mouse-driven IMGUI, so it never competes with the carousel's arrow / Enter / D-pad polling.
/// </summary>
public class AudioBalanceDebugPanel : MonoBehaviour
{
    [SerializeField] private RingPreviewPlayer previewPlayer;
#pragma warning disable CS0414 // used only in editor/dev builds; kept serialized in all builds
    [SerializeField] private Key toggleKey = Key.D;
    [Tooltip("Panel width in reference pixels (scaled to a 1080p-tall screen).")]
    [SerializeField] private float panelWidth = 420f;
#pragma warning restore CS0414

    /// <summary>Upper bound of the role volumeMultiplier slider (4× ≈ +12 dB).</summary>
    private const float RoleGainMax = 4f;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private static readonly List<AudioBalanceDebugPanel> s_instances = new();
    private bool _isGlobal; // the auto-created live-gameplay instance

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateGlobalInstance()
    {
        var go = new GameObject("AudioBalanceDebugPanel (live)");
        DontDestroyOnLoad(go);
        go.SetActive(false);
        var panel = go.AddComponent<AudioBalanceDebugPanel>();
        panel._isGlobal = true;
        go.SetActive(true);
    }

    private void OnEnable() => s_instances.Add(this);

    /// <summary>The global instance defers to any active scene-placed panel (the carousel's).</summary>
    private bool DeferToScenePanel()
    {
        if (!_isGlobal) return false;
        foreach (var p in s_instances)
            if (p != null && p != this && !p._isGlobal && p.isActiveAndEnabled) return true;
        return false;
    }

    private bool _open;

    /// <summary>True while any enabled panel is open (the carousel pauses its idle auto-advance).</summary>
    public static bool IsOpen
    {
        get
        {
            foreach (var p in s_instances)
                if (p != null && p._open) return true;
            return false;
        }
    }
    private Vector2 _scroll;
    private readonly HashSet<Object> _dirty = new();

    private void Awake()
    {
        if (_isGlobal) return; // live mode only; never grabs a carousel preview player
        if (previewPlayer == null) previewPlayer = GetComponent<RingPreviewPlayer>();
        if (previewPlayer == null) previewPlayer = FindAnyObjectByType<RingPreviewPlayer>();
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (DeferToScenePanel())
        {
            if (_open) SetOpen(false);
            return;
        }
        if (kb != null && kb[toggleKey].wasPressedThisFrame) SetOpen(!_open);
    }

    // Opening forces drums on for balancing; closing leaves them on only if the player's beat toggle
    // (PreviewBeatToggle → RingPreviewPlayer.SetBeat) is on, rather than always switching them off.
    private void SetOpen(bool open)
    {
        _open = open;
        if (previewPlayer != null) previewPlayer.DrumsEnabled = open || previewPlayer.PreferHighIntensity;
        if (!open) Flush();
    }

    private void OnDisable()
    {
        s_instances.Remove(this);
        Flush();
    }
    private void OnApplicationQuit() => Flush();

    private void MarkDirty(Object o)
    {
        if (o == null) return;
        _dirty.Add(o);
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(o);
#endif
    }

    private void Flush()
    {
        foreach (var o in _dirty) AudioMixConfig.SaveAsset(o);
        _dirty.Clear();
    }

    private void OnGUI()
    {
        if (!_open) return;

        float scale = Screen.height / 1080f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float h = Screen.height / scale - 20f;

        GUILayout.BeginArea(new Rect(10f, 10f, panelWidth, h), GUI.skin.box);
        _scroll = GUILayout.BeginScrollView(_scroll);

        GUILayout.Label($"<b>Audio Balance</b>  ({toggleKey} to close)", Rich());

        if (previewPlayer == null)
        {
            DrawLiveTracks();
            GUILayout.Space(8f);
            DrawFooter();
            End();
            return;
        }

        var motif = previewPlayer.CurrentMotif;
        GUILayout.Label(motif != null ? $"Motif: {motif.name}" : "Motif: (none)");
        if (!previewPlayer.IsPlaying)
            GUILayout.Label("Preview stopped — select a played (unlocked) motif.");

        GUILayout.Space(8f);
        DrawDrums();
        GUILayout.Space(8f);
        DrawRoles();
        GUILayout.Space(8f);
        DrawFooter();

        End();
    }

    private void DrawFooter()
    {
        GUILayout.Label(_dirty.Count > 0 ? $"{_dirty.Count} unsaved asset(s) — saved on close." : "All edits saved.");
        if (GUILayout.Button("Save now")) Flush();
    }

    // Live gameplay: one slider per distinct active profile (voices of a role usually share one).
    // InstrumentTrack reads volumeMultiplier every note, so edits are heard on the next note.
    private readonly List<MusicalRoleProfile> _liveProfiles = new();
    private readonly List<string> _liveLabels = new();

    private void DrawLiveTracks()
    {
        GUILayout.Label("<b>Live tracks (volumeMultiplier)</b>", Rich());

        var itc = FindAnyObjectByType<InstrumentTrackController>();
        if (itc == null || itc.tracks == null || itc.tracks.Length == 0)
        {
            GUILayout.Label("No InstrumentTracks in play.");
            return;
        }

        _liveProfiles.Clear();
        _liveLabels.Clear();
        foreach (var t in itc.tracks)
        {
            if (t == null) continue;
            var prof = t.ActiveProfile ?? MusicalRoleProfileLibrary.GetProfile(t.assignedRole);
            if (prof == null) continue;
            int i = _liveProfiles.IndexOf(prof);
            if (i < 0) { _liveProfiles.Add(prof); _liveLabels.Add($"{t.assignedRole} — {prof.name}"); }
        }

        for (int i = 0; i < _liveProfiles.Count; i++)
        {
            var prof = _liveProfiles[i];
            float v = Slider(_liveLabels[i], prof.Presentation.volumeMultiplier, 0f, RoleGainMax, showDb: true);
            if (!Mathf.Approximately(v, prof.Presentation.volumeMultiplier))
            {
                prof.Presentation.volumeMultiplier = v;
                MarkDirty(prof.presentation);
            }
        }

        GUILayout.Label("Bigger moves: the role's ProceduralMixer bus fader.");
    }

    private void End()
    {
        GUILayout.EndScrollView();
        GUILayout.EndArea();
        GUI.matrix = Matrix4x4.identity;
    }

    private void DrawDrums()
    {
        GUILayout.Label("<b>Drums</b>", Rich());

        var loops = previewPlayer.DrumLoops;
        if (loops.Count == 0)
        {
            GUILayout.Label("This motif has no drum loops.");
        }
        else
        {
            int idx = previewPlayer.DrumLoopIndex;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<", GUILayout.Width(32f))) previewPlayer.SetDrumLoop(idx - 1);
            var clip = loops[Mathf.Clamp(idx, 0, loops.Count - 1)];
            GUILayout.Label($"{idx + 1}/{loops.Count}  {(clip != null ? clip.name : "-")}");
            if (GUILayout.Button(">", GUILayout.Width(32f))) previewPlayer.SetDrumLoop(idx + 1);
            GUILayout.EndHorizontal();
        }

        var mix = AudioMixConfig.Instance;
        if (mix == null)
        {
            GUILayout.Label("AudioMixConfig missing (Resources/Config/Music/Audio/AudioMixConfig).");
            return;
        }

        var motif = previewPlayer.CurrentMotif;
        if (motif != null)
        {
            float m = Slider($"Motif drum level — {motif.name} (×)", motif.Audio.drumVolumeMultiplier, 0f, 2f);
            if (!Mathf.Approximately(m, motif.Audio.drumVolumeMultiplier))
            {
                motif.Audio.drumVolumeMultiplier = m;
                previewPlayer.RefreshDrumVolume();
                MarkDirty(motif.audio);
            }
        }

        float v = Slider("Global drum volume (all motifs)", mix.drumVolume, 0f, 1f);
        if (!Mathf.Approximately(v, mix.drumVolume))
        {
            mix.drumVolume = v;
            previewPlayer.RefreshDrumVolume();
            MarkDirty(mix);
        }

        float eff = mix.DrumVolumeFor(motif);
        GUILayout.Label(eff >= 0.999f && mix.drumVolume * (motif != null ? motif.Audio.drumVolumeMultiplier : 1f) > 1f
            ? $"Effective: {eff:F3} (capped at 1 — raise the Drums bus instead)"
            : $"Effective: {eff:F3}");
    }

    private void DrawRoles()
    {
        GUILayout.Label("<b>Roles (volumeMultiplier)</b>", Rich());

        var roles = previewPlayer.ActiveRoles;
        if (roles.Count == 0) GUILayout.Label("No roles in this recording.");

        foreach (var role in roles)
        {
            var prof = previewPlayer.GetRoleProfile(role);
            if (prof == null)
            {
                GUILayout.Label($"{role}: no profile (using snapshot value)");
                continue;
            }

            float v = Slider($"{role} — {prof.name}", prof.Presentation.volumeMultiplier, 0f, RoleGainMax, showDb: true);
            if (!Mathf.Approximately(v, prof.Presentation.volumeMultiplier))
            {
                prof.Presentation.volumeMultiplier = v;
                MarkDirty(prof.presentation);
            }
        }
    }

    private static float Slider(string label, float value, float min, float max, bool showDb = false)
    {
        GUILayout.Label(label);
        GUILayout.BeginHorizontal();
        float v = GUILayout.HorizontalSlider(value, min, max, GUILayout.ExpandWidth(true));
        GUILayout.Label(value.ToString("F3"), GUILayout.Width(52f));
        if (showDb) GUILayout.Label(ToDb(value), GUILayout.Width(72f));
        GUILayout.EndHorizontal();
        // Untouched: return the exact stored value (so drawing never rewrites e.g. 0.883).
        // Dragged: round to 0.01 so the asset doesn't get a long float.
        if (Mathf.Approximately(v, value)) return value;
        return Mathf.Round(v * 100f) / 100f;
    }

    // Linear amplitude gain → dB, e.g. 1.0 → +0.0 dB, 2.0 → +6.0 dB, 0.8 → -1.9 dB.
    private static string ToDb(float gain) =>
        gain <= 0.0001f ? "-inf dB" : $"{20f * Mathf.Log10(gain):+0.0;-0.0} dB";

    private static GUIStyle _rich;
    private static GUIStyle Rich()
    {
        if (_rich == null) _rich = new GUIStyle(GUI.skin.label) { richText = true };
        return _rich;
    }
#else
    /// <summary>Release builds: the debug panel is compiled out, so it is never open.</summary>
    public static bool IsOpen => false;
#endif
}
