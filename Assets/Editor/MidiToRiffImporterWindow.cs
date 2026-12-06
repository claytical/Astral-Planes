using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// ================================================================================================
// MIDI → Riff importer: one folder of .mid clips → RiffAssets (+ optional NoteSetConfigs wired
// into a MotifProfile).
//
// Everything that can be read off the files is autodetected on Scan:
//  - Source Key = the key the DAW session was written in, defaulting to the most common first-note
//    pitch class across the folder. Every riff's authoredRootMidi is that key's tonic, placed at
//    the nearest octave to the clip's first note. NoteSetFactory moves authoredRootMidi onto the
//    chord tone by pitch class (the riff keeps its authored octave), so it must be the tonic, not
//    the first note: a clip starting on the 5th would otherwise land a 5th off from its siblings.
//  - Grid: one step = one 16th note, always (StepsPerBar = 16). The runtime never rescales riff
//    steps — NoteSetFactory uses event.step as a drum step, and DrumTrack's step is a 16th.
//  - Loop length = the target motif's stepsPerLoop (one DrumTrack bin) when a motif is set. Without
//    one, Clip Length (bars) is guessed from the folder's latest note onset (ringing tails ignored),
//    rounded up to a power of two — DAW exports trim trailing silence, so check it.
//  - octaveShift: kept from an existing RiffAsset on re-import, else 0. It is a by-ear register
//    nudge (e.g. after an instrument preset change), not something the MIDI can tell us.
//  - Role: kept from an existing config on re-import, else the unique MusicalRoleProfile whose role
//    name appears in the clip's subfolder name (Bass/, Harmony/, ...).
//
// Re-import overwrites RiffAssets in place (GUID kept) and reuses existing configs, so it is safe
// to re-run on a folder. Voice order for ByVoice roles = filename order within each role.
// ================================================================================================
public class MidiToRiffImporterWindow : EditorWindow
{
    private const int StepsPerBar = 16; // runtime grid: one step = one 16th (DrumTrack timing)

    private DefaultAsset _folder;
    private MotifProfile _targetMotif;
    private int _clipBars = 2;
    private int _sourceKeyPc; // 0..11, the folder's tonic pitch class
    // The motif's bin is authoritative; the Clip Length field only applies when no motif is set.
    private int LoopSteps => _targetMotif != null && _targetMotif.stepsPerLoop > 0
        ? _targetMotif.stepsPerLoop
        : Mathf.Max(1, _clipBars) * StepsPerBar;

    private bool _scanned;
    private Vector2 _scroll;
    private readonly List<ClipEntry> _clips = new List<ClipEntry>();

    // Per-subfolder pickers: persistent so a pick survives redraws; a change applies to every row
    // in that subfolder, rows can still be overridden individually.
    private readonly Dictionary<string, MusicalRoleProfile> _folderRole = new Dictionary<string, MusicalRoleProfile>();
    private readonly Dictionary<string, int> _folderOctave = new Dictionary<string, int>();

    private static readonly string[] NoteNames =
        { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };

    private class ClipEntry
    {
        public string midiAssetPath;
        public string riffId;
        public string subfolder; // immediate parent folder name
        public bool parseOk;
        public int rootMidi = -1; // first note (lowest at earliest tick); -1 = no notes
        public int lastOnsetStep; // on the 16th grid
        public int octaveShift;
        public MusicalRoleProfile roleProfile;
        public bool Importable => parseOk && rootMidi >= 0;
    }

    [MenuItem("Tools/Astral Planes/MIDI → Riff Importer")]
    public static void Open()
    {
        GetWindow<MidiToRiffImporterWindow>("MIDI → Riff");
    }

    // ============================================================================================
    // GUI
    // ============================================================================================

    private void OnGUI()
    {
        EditorGUILayout.LabelField("MIDI → Riff Importer (folder)", EditorStyles.boldLabel);

        _folder = (DefaultAsset)EditorGUILayout.ObjectField("Source Folder", _folder, typeof(DefaultAsset), false);
        _targetMotif = (MotifProfile)EditorGUILayout.ObjectField("Wire into Motif (optional)", _targetMotif, typeof(MotifProfile), false);

        GUI.enabled = _folder != null;
        if (GUILayout.Button("Scan Folder"))
        {
            try { Scan(); }
            catch (Exception ex) { Debug.LogError($"[MIDI→RIFF] Scan failed: {ex}"); }
        }
        GUI.enabled = true;

        if (!_scanned || _clips.Count == 0)
            return;

        GUILayout.Space(6);
        _sourceKeyPc = EditorGUILayout.Popup(new GUIContent("Source Key",
            "The key the clips were written in. Each riff's authoredRootMidi = this tonic, nearest its first note."),
            _sourceKeyPc, NoteNames);
        if (_targetMotif != null && _targetMotif.stepsPerLoop > 0)
            EditorGUILayout.LabelField("Loop", $"{LoopSteps} steps ({LoopSteps / (float)StepsPerBar:0.##} bars) from {_targetMotif.name}");
        else
        {
            _clipBars = Mathf.Max(1, EditorGUILayout.IntField("Clip Length (bars)", _clipBars));
            EditorGUILayout.LabelField($"→ {LoopSteps} steps. Set a target motif to use its loop length instead.", EditorStyles.miniLabel);
        }
        int overrun = _clips.Count(c => c.Importable && c.lastOnsetStep >= LoopSteps);
        if (overrun > 0)
            EditorGUILayout.HelpBox($"{overrun} clip(s) have notes starting past the {LoopSteps}-step loop (⚠ below) — those notes will be dropped.", MessageType.Warning);

        GUILayout.Space(6);
        DrawFolderPickers();
        DrawClipRows();

        GUILayout.Space(6);
        int importable = _clips.Count(c => c.Importable);
        int withRole = _targetMotif != null ? _clips.Count(c => c.Importable && c.roleProfile != null) : 0;
        string label = _targetMotif != null
            ? $"Import → {importable} RiffAsset(s), wire {withRole} into {_targetMotif.name}"
            : $"Import → {importable} RiffAsset(s)";
        GUI.enabled = importable > 0;
        if (GUILayout.Button(label))
        {
            try { Import(); }
            catch (Exception ex) { Debug.LogError($"[MIDI→RIFF] Import failed: {ex}"); }
        }
        GUI.enabled = true;
    }

    private void DrawFolderPickers()
    {
        EditorGUILayout.LabelField($"Found {_clips.Count} clip(s). Per subfolder:", EditorStyles.boldLabel);
        foreach (var folder in _folderRole.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList())
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"{folder} ({_clips.Count(e => e.subfolder == folder)})", GUILayout.Width(160));

                if (_targetMotif != null)
                {
                    var picked = (MusicalRoleProfile)EditorGUILayout.ObjectField(_folderRole[folder], typeof(MusicalRoleProfile), false, GUILayout.Width(160));
                    if (picked != _folderRole[folder])
                    {
                        _folderRole[folder] = picked;
                        foreach (var e in _clips.Where(e => e.subfolder == folder))
                            e.roleProfile = picked;
                    }
                    if (RoleMismatchesFolder(folder, picked))
                        EditorGUILayout.LabelField($"⚠ role={picked.role} ≠ '{folder}'", GUILayout.Width(150));
                }

                EditorGUILayout.LabelField("octave shift", GUILayout.Width(75));
                int shift = EditorGUILayout.IntField(_folderOctave[folder], GUILayout.Width(40));
                if (shift != _folderOctave[folder])
                {
                    _folderOctave[folder] = shift;
                    foreach (var e in _clips.Where(e => e.subfolder == folder))
                        e.octaveShift = shift;
                }
            }
        }
    }

    private void DrawClipRows()
    {
        _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.MaxHeight(260));
        foreach (var e in _clips)
        {
            using (new EditorGUILayout.HorizontalScope("box"))
            {
                EditorGUILayout.LabelField($"{e.subfolder}/{Path.GetFileName(e.midiAssetPath)}", GUILayout.Width(180));
                e.riffId = EditorGUILayout.TextField(e.riffId, GUILayout.Width(120));

                if (!e.parseOk)
                    EditorGUILayout.LabelField("parse failed — see console", GUILayout.Width(190));
                else if (e.rootMidi < 0)
                    EditorGUILayout.LabelField("no notes found", GUILayout.Width(190));
                else
                {
                    int authored = TonicNear(e.rootMidi, _sourceKeyPc);
                    string offKey = e.rootMidi != authored ? $" ← starts {NoteNames[e.rootMidi % 12]}" : "";
                    EditorGUILayout.LabelField($"root={authored} ({NoteNames[_sourceKeyPc]}){offKey}", GUILayout.Width(150));
                    string len = $"{(e.lastOnsetStep + 1) / (float)StepsPerBar:0.##} bars" + (e.lastOnsetStep >= LoopSteps ? " ⚠" : "");
                    EditorGUILayout.LabelField(len, GUILayout.Width(70));
                    EditorGUILayout.LabelField("oct", GUILayout.Width(24));
                    e.octaveShift = EditorGUILayout.IntField(e.octaveShift, GUILayout.Width(30));
                }

                if (_targetMotif != null)
                {
                    e.roleProfile = (MusicalRoleProfile)EditorGUILayout.ObjectField(e.roleProfile, typeof(MusicalRoleProfile), false, GUILayout.Width(130));
                    if (RoleMismatchesFolder(e.subfolder, e.roleProfile))
                        EditorGUILayout.LabelField($"⚠ role={e.roleProfile.role}", GUILayout.Width(110));
                }
            }
        }
        EditorGUILayout.EndScrollView();
    }

    // ============================================================================================
    // Scan
    // ============================================================================================

    private void Scan()
    {
        _clips.Clear();
        _folderRole.Clear();
        _folderOctave.Clear();
        _scanned = false;

        string folderPath = AssetDatabase.GetAssetPath(_folder);
        if (string.IsNullOrEmpty(folderPath) || !AssetDatabase.IsValidFolder(folderPath))
        {
            Debug.LogError("[MIDI→RIFF] Select a valid project folder first.");
            return;
        }

        // Recursive: clips are commonly staged in per-role subfolders. Full-path sort keeps each
        // subfolder contiguous, and filename order within it is the ByVoice voice order.
        var midiFiles = Directory.GetFiles(Path.GetFullPath(folderPath), "*.mid", SearchOption.AllDirectories)
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (midiFiles.Count == 0)
        {
            Debug.LogWarning($"[MIDI→RIFF] No .mid files found in {folderPath} or its subfolders.");
            return;
        }

        var allRoleProfiles = AssetDatabase.FindAssets("t:MusicalRoleProfile")
            .Select(g => AssetDatabase.LoadAssetAtPath<MusicalRoleProfile>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(p => p != null)
            .ToList();

        string dataPath = Application.dataPath.Replace("\\", "/");
        int maxBars = 1;

        foreach (var fullPath in midiFiles)
        {
            string assetPath = "Assets" + fullPath.Replace("\\", "/").Substring(dataPath.Length);
            var entry = new ClipEntry
            {
                midiAssetPath = assetPath,
                riffId = Path.GetFileNameWithoutExtension(assetPath),
                subfolder = Path.GetFileName(Path.GetDirectoryName(assetPath)) ?? "",
            };

            if (TryLoadMidiNotes(assetPath, out var notes, out int ppq))
            {
                entry.parseOk = true;
                if (notes.Count > 0)
                {
                    // Earliest onset; ties → lowest pitch (the likely root of a chord voicing).
                    entry.rootMidi = notes.OrderBy(n => n.onTick).ThenBy(n => n.note).First().note;
                    long lastOnTick = notes.Max(n => n.onTick);
                    entry.lastOnsetStep = Mathf.RoundToInt(lastOnTick / (ppq * 4f / StepsPerBar));
                    maxBars = Mathf.Max(maxBars, entry.lastOnsetStep / StepsPerBar + 1);
                }
            }

            var existingRiff = AssetDatabase.LoadAssetAtPath<RiffAsset>(RiffAssetPathFor(assetPath, entry.riffId));
            if (existingRiff != null)
            {
                entry.octaveShift = existingRiff.riff.octaveShift;
                entry.roleProfile = FindConfigReferencing(existingRiff)?.roleProfile;
            }
            if (entry.roleProfile == null)
                entry.roleProfile = UniqueRoleProfileForFolder(entry.subfolder, allRoleProfiles);

            _clips.Add(entry);
        }

        _clipBars = Mathf.NextPowerOfTwo(maxBars);

        // Most common first-note pitch class; ties → the lowest-sounding clip's (usually the bass).
        var rooted = _clips.Where(c => c.Importable).ToList();
        if (rooted.Count > 0)
            _sourceKeyPc = rooted
                .GroupBy(c => c.rootMidi % 12)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Min(c => c.rootMidi))
                .First().Key;

        // Folder pickers show the shared value when every clip in the folder agrees, else blank/0.
        foreach (var group in _clips.GroupBy(e => e.subfolder))
        {
            var roles = group.Select(e => e.roleProfile).Distinct().ToList();
            var shifts = group.Select(e => e.octaveShift).Distinct().ToList();
            _folderRole[group.Key] = roles.Count == 1 ? roles[0] : null;
            _folderOctave[group.Key] = shifts.Count == 1 ? shifts[0] : 0;
        }

        _scanned = true;
    }

    /// <summary>The MIDI note of pitch class <paramref name="pc"/> nearest <paramref name="midi"/> (ties go down).</summary>
    private static int TonicNear(int midi, int pc)
    {
        int up = ((pc - midi) % 12 + 12) % 12; // 0..11 semitones up to the next pc
        return Mathf.Clamp(midi + (up > 5 ? up - 12 : up), 0, 127);
    }

    private static MusicalRoleProfile UniqueRoleProfileForFolder(string folder, List<MusicalRoleProfile> profiles)
    {
        if (string.IsNullOrEmpty(folder)) return null;
        var matches = profiles.Where(p => p.role != MusicalRole.None && !RoleMismatchesFolder(folder, p)).ToList();
        return matches.Count == 1 ? matches[0] : null;
    }

    /// <summary>
    /// Cheap sanity check: flags when a profile's role name doesn't appear in the folder name
    /// (e.g. folder "Bass" given a Groove profile, or a new profile left at the enum default).
    /// </summary>
    private static bool RoleMismatchesFolder(string folder, MusicalRoleProfile profile)
    {
        if (profile == null || string.IsNullOrEmpty(folder)) return false;
        return folder.IndexOf(profile.role.ToString(), StringComparison.OrdinalIgnoreCase) < 0;
    }

    // ============================================================================================
    // Import
    // ============================================================================================

    private void Import()
    {
        int created = 0, wired = 0, reused = 0;
        var createdAssets = new List<UnityEngine.Object>();
        // Grouped by role, in scan (filename) order — that order is the ByVoice voice index.
        var newConfigsByRole = new Dictionary<MusicalRoleProfile, List<RoleMotifNoteSetConfig>>();

        foreach (var e in _clips)
        {
            if (!e.Importable) continue;

            // Re-parse rather than cache: the .mid may have been re-exported since Scan.
            if (!TryLoadMidiNotes(e.midiAssetPath, out var notes, out int ppq))
                throw new InvalidOperationException($"Could not load MIDI from '{e.midiAssetPath}'. See console.");

            var riff = BuildRiff(notes, ppq, e.riffId, TonicNear(e.rootMidi, _sourceKeyPc), e.octaveShift, LoopSteps);
            var riffAsset = CreateRiffAsset(e.midiAssetPath, e.riffId, riff);
            createdAssets.Add(riffAsset);
            created++;

            Debug.Log($"[MIDI→RIFF] Wrote {AssetDatabase.GetAssetPath(riffAsset)} authoredRootMidi={riff.authoredRootMidi} octaveShift={riff.octaveShift} events={riff.events.Count} loopSteps={riff.loopSteps} stepsPerBar={riff.stepsPerBar}");

            if (_targetMotif == null || e.roleProfile == null) continue;

            // A config already pointing at this (in-place-updated) riff stays as-is — appending
            // another would duplicate the voice in the motif.
            if (FindConfigReferencing(riffAsset) != null) { reused++; continue; }

            var cfg = CreateRoleMotifNoteSetConfig(riffAsset, e.riffId, e.roleProfile);
            createdAssets.Add(cfg);
            wired++;
            if (!newConfigsByRole.TryGetValue(e.roleProfile, out var list))
                newConfigsByRole[e.roleProfile] = list = new List<RoleMotifNoteSetConfig>();
            list.Add(cfg);
        }

        if (_targetMotif != null && newConfigsByRole.Count > 0)
        {
            Undo.RecordObject(_targetMotif, "Wire imported riffs");
            foreach (var kv in newConfigsByRole)
            {
                _targetMotif.roleNoteConfigs.AddRange(kv.Value);
                Debug.Log($"[MIDI→RIFF] Appended {kv.Value.Count} config(s) for role '{kv.Key.role}' ({kv.Key.name}) to {_targetMotif.name}.");
            }
            EditorUtility.SetDirty(_targetMotif);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        if (createdAssets.Count > 0)
            Selection.objects = createdAssets.ToArray();

        string wiredMsg = _targetMotif != null ? $", wired {wired} new config(s) into {_targetMotif.name}, kept {reused} existing" : "";
        Debug.Log($"[MIDI→RIFF] Done. Wrote {created}/{_clips.Count} RiffAsset(s){wiredMsg}.");
    }

    private static string RiffAssetPathFor(string sourceMidiAssetPath, string riffId)
    {
        string dir = Path.GetDirectoryName(sourceMidiAssetPath)?.Replace("\\", "/") ?? "Assets";
        return $"{dir}/{riffId}.asset";
    }

    /// <summary>Any RoleMotifNoteSetConfig in the target motif, or in the riff's own folder, whose riff is this asset.</summary>
    private RoleMotifNoteSetConfig FindConfigReferencing(RiffAsset riffAsset)
    {
        if (_targetMotif != null && _targetMotif.roleNoteConfigs != null)
            foreach (var c in _targetMotif.roleNoteConfigs)
                if (c != null && c.riff == riffAsset) return c;

        string dir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(riffAsset))?.Replace("\\", "/");
        if (string.IsNullOrEmpty(dir)) return null;
        foreach (var guid in AssetDatabase.FindAssets("t:RoleMotifNoteSetConfig", new[] { dir }))
        {
            var c = AssetDatabase.LoadAssetAtPath<RoleMotifNoteSetConfig>(AssetDatabase.GUIDToAssetPath(guid));
            if (c != null && c.riff == riffAsset) return c;
        }
        return null;
    }

    private static RoleMotifNoteSetConfig CreateRoleMotifNoteSetConfig(RiffAsset riffAsset, string riffId, MusicalRoleProfile roleProfile)
    {
        var cfg = ScriptableObject.CreateInstance<RoleMotifNoteSetConfig>();
        cfg.id = riffId;
        cfg.riff = riffAsset;
        cfg.roleProfile = roleProfile;

        string dir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(riffAsset))?.Replace("\\", "/") ?? "Assets";
        AssetDatabase.CreateAsset(cfg, AssetDatabase.GenerateUniqueAssetPath($"{dir}/{riffId}-NoteSetConfig.asset"));
        return cfg;
    }

    private static RiffAsset CreateRiffAsset(string sourceMidiAssetPath, string riffId, Riff riff)
    {
        string outPath = RiffAssetPathFor(sourceMidiAssetPath, riffId);

        // Re-import overwrites in place, keeping the GUID so NoteSetConfigs referencing it stay wired.
        var existing = AssetDatabase.LoadAssetAtPath<RiffAsset>(outPath);
        if (existing != null)
        {
            Undo.RecordObject(existing, "Re-import Riff");
            existing.riff = riff;
            EditorUtility.SetDirty(existing);
            return existing;
        }

        var asset = ScriptableObject.CreateInstance<RiffAsset>();
        asset.riff = riff;
        AssetDatabase.CreateAsset(asset, outPath);
        return asset;
    }

    // ============================================================================================
    // Notes → Riff (quantize onto the one-bin grid)
    // ============================================================================================

    private static Riff BuildRiff(List<MidiNote> notes, int ticksPerQuarter, string riffId, int authoredRootMidi, int octaveShift, int loopSteps)
    {
        // 4/4 throughout this pipeline (NoteSetFactory assumes the same): ticksPerBar = PPQ * 4.
        float ticksPerStep = ticksPerQuarter * 4f / StepsPerBar;

        var events = new List<RiffNoteEvent>(notes.Count);
        int dropped = 0;
        foreach (var n in notes)
        {
            int step = Mathf.Max(0, Mathf.RoundToInt(n.onTick / ticksPerStep));
            if (step >= loopSteps) { dropped++; continue; }
            int dur = Mathf.Max(1, Mathf.RoundToInt((n.offTick - n.onTick) / ticksPerStep));
            events.Add(new RiffNoteEvent
            {
                step = step,
                midiNote = n.note,
                durSteps = Mathf.Min(dur, loopSteps - step),
                velocity01 = Mathf.Clamp01(n.velocity / 127f),
            });
        }
        if (dropped > 0)
            Debug.LogWarning($"[MIDI→RIFF] '{riffId}': dropped {dropped} note(s) starting at/after step {loopSteps} — clip is longer than the loop.");

        // Same step + same pitch (stacked duplicate): keep the loudest, at the longest duration.
        events = events
            .GroupBy(e => (e.step, e.midiNote))
            .Select(g =>
            {
                var best = g.OrderByDescending(x => x.velocity01).First();
                best.durSteps = g.Max(x => x.durSteps);
                return best;
            })
            .OrderBy(e => e.step)
            .ThenBy(e => e.midiNote)
            .ToList();

        // A note can't sustain past the next onset of the same pitch.
        for (int i = 0; i < events.Count; i++)
        {
            int next = events.FindIndex(i + 1, x => x.midiNote == events[i].midiNote);
            if (next < 0) continue;
            var e = events[i];
            e.durSteps = Mathf.Clamp(e.durSteps, 1, events[next].step - e.step);
            events[i] = e;
        }

        return new Riff
        {
            id = riffId,
            authoredRootMidi = authoredRootMidi,
            loopSteps = loopSteps,
            stepsPerBar = StepsPerBar,
            events = events,
            octaveShift = octaveShift,
        };
    }

    // ============================================================================================
    // Standard MIDI File parser — no external dependency. Returns paired notes directly.
    // ============================================================================================

    private struct MidiNote
    {
        public long onTick;
        public long offTick;
        public int note;     // 0..127
        public int velocity; // 0..127 (NoteOn velocity)
    }

    private static bool TryLoadMidiNotes(string midiAssetPath, out List<MidiNote> notes, out int ticksPerQuarter)
    {
        notes = new List<MidiNote>();
        ticksPerQuarter = 480;

        try
        {
            string fullPath = Path.GetFullPath(midiAssetPath);
            if (!File.Exists(fullPath))
            {
                Debug.LogError($"[MIDI→RIFF] File not found: {fullPath}");
                return false;
            }

            byte[] data = File.ReadAllBytes(fullPath);
            if (data.Length < 14)
            {
                Debug.LogError($"[MIDI→RIFF] '{midiAssetPath}' is too small to be a MIDI file.");
                return false;
            }

            var reader = new SmfReader(data);

            if (!reader.TryReadChunkId(out string hdrId) || hdrId != "MThd")
            {
                Debug.LogError($"[MIDI→RIFF] '{midiAssetPath}': missing MThd header.");
                return false;
            }

            uint hdrLen = reader.ReadU32BE();
            if (hdrLen < 6)
            {
                Debug.LogError($"[MIDI→RIFF] '{midiAssetPath}': invalid header length {hdrLen}.");
                return false;
            }

            reader.ReadU16BE(); // format — tracks are merged either way
            ushort nTracks = reader.ReadU16BE();
            ushort division = reader.ReadU16BE();
            if (hdrLen > 6) reader.Skip((int)hdrLen - 6);

            if ((division & 0x8000) != 0)
            {
                Debug.LogError($"[MIDI→RIFF] '{midiAssetPath}': SMPTE time division is not supported.");
                return false;
            }
            if (division > 0) ticksPerQuarter = division;

            for (int t = 0; t < nTracks; t++)
            {
                if (!reader.TryReadChunkId(out string trkId) || trkId != "MTrk")
                {
                    Debug.LogError($"[MIDI→RIFF] '{midiAssetPath}': missing MTrk chunk at track {t}.");
                    return false;
                }

                uint trkLen = reader.ReadU32BE();
                int trackEnd = reader.Pos + (int)trkLen;

                long absTick = 0;
                int runningStatus = -1;
                // (channel, note) → stack of open NoteOns (supports overlapping same note).
                var active = new Dictionary<(int ch, int note), Stack<(long tick, int vel)>>();

                while (reader.Pos < trackEnd)
                {
                    absTick += reader.ReadVarLen();

                    int status = reader.PeekU8();
                    if (status < 0x80)
                    {
                        if (runningStatus < 0) { reader.ReadU8(); continue; } // malformed; skip byte
                        status = runningStatus;
                    }
                    else
                    {
                        status = reader.ReadU8();
                        runningStatus = status;
                    }

                    if (status == 0xFF) // meta
                    {
                        reader.ReadU8();
                        reader.Skip((int)reader.ReadVarLen());
                        continue;
                    }
                    if (status == 0xF0 || status == 0xF7) // sysex
                    {
                        reader.Skip((int)reader.ReadVarLen());
                        continue;
                    }

                    int cmd = status & 0xF0;
                    int ch = status & 0x0F;
                    switch (cmd)
                    {
                        case 0x80:
                        case 0x90:
                        {
                            int note = reader.ReadU8();
                            int vel = reader.ReadU8();
                            var key = (ch, note);
                            if (cmd == 0x90 && vel > 0)
                            {
                                if (!active.TryGetValue(key, out var st))
                                    active[key] = st = new Stack<(long tick, int vel)>();
                                st.Push((absTick, vel));
                            }
                            else if (active.TryGetValue(key, out var open) && open.Count > 0)
                            {
                                var (onTick, onVel) = open.Pop();
                                notes.Add(new MidiNote { onTick = onTick, offTick = Math.Max(onTick + 1, absTick), note = note, velocity = onVel });
                            }
                            break;
                        }
                        case 0xA0: case 0xB0: case 0xE0: reader.Skip(2); break;
                        case 0xC0: case 0xD0: reader.Skip(1); break;
                        default: reader.Skip(1); break;
                    }
                }

                // NoteOns never released: close them at the track's end rather than dropping them.
                foreach (var kv in active)
                    foreach (var (onTick, onVel) in kv.Value)
                        notes.Add(new MidiNote { onTick = onTick, offTick = Math.Max(onTick + 1, absTick), note = kv.Key.note, velocity = onVel });

                reader.Pos = trackEnd;
            }

            notes.Sort((a, b) => a.onTick != b.onTick ? a.onTick.CompareTo(b.onTick) : a.note.CompareTo(b.note));
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[MIDI→RIFF] SMF parse error in '{midiAssetPath}': {ex}");
            return false;
        }
    }


    private sealed class SmfReader
    {
        private readonly byte[] _data;
        public int Pos { get; set; }

        public SmfReader(byte[] data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            Pos = 0;
        }

        public bool TryReadChunkId(out string id)
        {
            id = null;
            if (Pos + 4 > _data.Length) return false;
            id = System.Text.Encoding.ASCII.GetString(_data, Pos, 4);
            Pos += 4;
            return true;
        }

        public void Skip(int count)
        {
            Pos = Mathf.Clamp(Pos + count, 0, _data.Length);
        }

        public int PeekU8()
        {
            if (Pos >= _data.Length) return -1;
            return _data[Pos];
        }

        public int ReadU8()
        {
            if (Pos >= _data.Length) throw new EndOfStreamException();
            return _data[Pos++];
        }

        public ushort ReadU16BE()
        {
            int b0 = ReadU8();
            int b1 = ReadU8();
            return (ushort)((b0 << 8) | b1);
        }

        public uint ReadU32BE()
        {
            int b0 = ReadU8();
            int b1 = ReadU8();
            int b2 = ReadU8();
            int b3 = ReadU8();
            return (uint)((b0 << 24) | (b1 << 16) | (b2 << 8) | b3);
        }

        public long ReadVarLen()
        {
            long value = 0;
            for (int i = 0; i < 4; i++)
            {
                int b = ReadU8();
                value = (value << 7) | (b & 0x7F);
                if ((b & 0x80) == 0) break;
            }
            return value;
        }
    }
}
