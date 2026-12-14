using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

// Inspector for Chord (ChordProgressionProfile.chordSequence): pick the root by letter + octave and the
// chord quality by name instead of typing a MIDI number and an interval list. Editor-only — it still writes
// the same serialized rootNote / intervals fields, so runtime code and existing assets are untouched.
// Interval lists that match no preset show as "Custom" with the raw list editable; picking a preset is the
// only thing that overwrites them.
[CustomPropertyDrawer(typeof(Chord))]
public class ChordPropertyDrawer : PropertyDrawer
{
    const float Gap = 2f;
    const float LabelButtonWidth = 80f;
    const float OctaveWidth = 90f;

    // Popup text: Unity treats '/' as a submenu separator, so enharmonics use '|'.
    static readonly string[] RootPopup =
        { "C", "C# | Db", "D", "D# | Eb", "E", "F", "F# | Gb", "G", "G# | Ab", "A", "A# | Bb", "B" };
    static readonly string[] NoteNames =
        { "C", "C#", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B" };
    static readonly string[] RomanBase =
        { "I", "bII", "II", "bIII", "III", "IV", "bV", "V", "bVI", "VI", "bVII", "VII" };

    struct Quality
    {
        public string menu;     // popup text
        public string symbol;   // chord-symbol suffix after the root letter (Cm7)
        public string roman;    // suffix after the roman numeral (ii7)
        public bool lower;      // roman numeral in lowercase (minor / diminished family)
        public int[] intervals;
        public Quality(string menu, string symbol, string roman, bool lower, params int[] intervals)
        { this.menu = menu; this.symbol = symbol; this.roman = roman; this.lower = lower; this.intervals = intervals; }
    }

    static readonly Quality[] Qualities =
    {
        new("Major",            "",        "",      false, 0, 4, 7),
        new("Minor",            "m",       "",      true,  0, 3, 7),
        new("Diminished",       "dim",     "°",     true,  0, 3, 6),
        new("Augmented",        "aug",     "+",     false, 0, 4, 8),
        new("Sus2",             "sus2",    "sus2",  false, 0, 2, 7),
        new("Sus4",             "sus4",    "sus4",  false, 0, 5, 7),
        new("7 (dominant)",     "7",       "7",     false, 0, 4, 7, 10),
        new("maj7",             "maj7",    "maj7",  false, 0, 4, 7, 11),
        new("m7",               "m7",      "7",     true,  0, 3, 7, 10),
        new("m(maj7)",          "m(maj7)", "(maj7)",true,  0, 3, 7, 11),
        new("m7b5 (half-dim)",  "m7b5",    "ø7",    true,  0, 3, 6, 10),
        new("dim7",             "dim7",    "°7",    true,  0, 3, 6, 9),
        new("6",                "6",       "6",     false, 0, 4, 7, 9),
        new("m6",               "m6",      "6",     true,  0, 3, 7, 9),
        new("add9",             "add9",    "add9",  false, 0, 4, 7, 14),
        new("9",                "9",       "9",     false, 0, 4, 7, 10, 14),
        new("Power (5)",        "5",       "5",     false, 0, 7),
    };

    static string[] _qualityPopup;
    static string[] QualityPopup
    {
        get
        {
            if (_qualityPopup != null) return _qualityPopup;
            _qualityPopup = new string[Qualities.Length + 1];
            for (int i = 0; i < Qualities.Length; i++) _qualityPopup[i] = Qualities[i].menu;
            _qualityPopup[Qualities.Length] = "Custom";
            return _qualityPopup;
        }
    }

    static float Line => EditorGUIUtility.singleLineHeight;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        // header, label, root, quality, readout
        float h = 5 * Line + 4 * Gap;
        if (DetectQuality(property.FindPropertyRelative("intervals")) < 0)
            h += Gap + EditorGUI.GetPropertyHeight(property.FindPropertyRelative("intervals"), true);
        return h;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        var labelProp     = property.FindPropertyRelative("label");
        var rootProp      = property.FindPropertyRelative("rootNote");
        var intervalsProp = property.FindPropertyRelative("intervals");

        EditorGUI.BeginProperty(position, label, property);
        var row = new Rect(position.x, position.y, position.width, Line);

        // Header: element name ("Element 0") in bold.
        EditorGUI.LabelField(row, label, EditorStyles.boldLabel);
        row.y += Line + Gap;

        int qualityIndex = DetectQuality(intervalsProp);
        string roman = RomanFor(property, rootProp.intValue, qualityIndex);

        using (new EditorGUI.IndentLevelScope())
        {
            // Label + "Label ← roman" helper.
            var labelRect  = new Rect(row.x, row.y, row.width - LabelButtonWidth - Gap, Line);
            var buttonRect = new Rect(row.xMax - LabelButtonWidth, row.y, LabelButtonWidth, Line);
            EditorGUI.PropertyField(labelRect, labelProp, new GUIContent("Label"));
            using (new EditorGUI.DisabledScope(roman == null || labelProp.stringValue == roman))
            {
                var tip = roman != null ? $"Set the label to {roman} (relative to the first chord)" : "";
                if (GUI.Button(buttonRect, new GUIContent(roman != null ? $"Label ← {roman}" : "Label ←", tip), EditorStyles.miniButton))
                    labelProp.stringValue = roman;
            }
            row.y += Line + Gap;

            // Root letter + octave. C4 = MIDI 60.
            int midi   = rootProp.intValue;
            int pc     = MathUtil.PosMod(midi, 12);
            int octave = Mathf.FloorToInt(midi / 12f) - 1;
            var rootRect   = new Rect(row.x, row.y, row.width - OctaveWidth - Gap, Line);
            var octaveRect = new Rect(row.xMax - OctaveWidth, row.y, OctaveWidth, Line);
            EditorGUI.BeginChangeCheck();
            int newPc = EditorGUI.Popup(rootRect, "Root", pc, RootPopup);
            float oldLabelWidth = EditorGUIUtility.labelWidth;
            int oldIndent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;
            EditorGUIUtility.labelWidth = 46f;
            int newOctave = EditorGUI.IntField(octaveRect, new GUIContent("Octave", "C4 = MIDI 60 (middle C)"), octave);
            EditorGUIUtility.labelWidth = oldLabelWidth;
            EditorGUI.indentLevel = oldIndent;
            if (EditorGUI.EndChangeCheck())
                rootProp.intValue = Mathf.Clamp((newOctave + 1) * 12 + newPc, 0, 127);
            row.y += Line + Gap;

            // Quality preset.
            int popupIndex = qualityIndex < 0 ? Qualities.Length : qualityIndex;
            EditorGUI.BeginChangeCheck();
            int newPopup = EditorGUI.Popup(row, "Quality", popupIndex, QualityPopup);
            if (EditorGUI.EndChangeCheck() && newPopup < Qualities.Length)
            {
                var iv = Qualities[newPopup].intervals;
                intervalsProp.arraySize = iv.Length;
                for (int i = 0; i < iv.Length; i++) intervalsProp.GetArrayElementAtIndex(i).intValue = iv[i];
                qualityIndex = newPopup;
            }
            row.y += Line + Gap;

            // Custom: raw interval list.
            if (qualityIndex < 0)
            {
                float h = EditorGUI.GetPropertyHeight(intervalsProp, true);
                EditorGUI.PropertyField(new Rect(row.x, row.y, row.width, h), intervalsProp,
                    new GUIContent("Intervals", "Semitones above the root, e.g. 0 4 7"), true);
                row.y += h + Gap;
            }

            // Readout.
            var style = new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = Color.gray } };
            EditorGUI.LabelField(row, " ", Readout(rootProp.intValue, intervalsProp, qualityIndex, RomanFor(property, rootProp.intValue, qualityIndex)), style);
        }

        EditorGUI.EndProperty();
    }

    // Index into Qualities whose intervals match exactly, or -1 (Custom).
    static int DetectQuality(SerializedProperty intervalsProp)
    {
        if (intervalsProp == null || !intervalsProp.isArray) return -1;
        for (int q = 0; q < Qualities.Length; q++)
        {
            var iv = Qualities[q].intervals;
            if (intervalsProp.arraySize != iv.Length) continue;
            bool match = true;
            for (int i = 0; i < iv.Length && match; i++)
                match = intervalsProp.GetArrayElementAtIndex(i).intValue == iv[i];
            if (match) return q;
        }
        return -1;
    }

    // Roman numeral relative to the first chord of the containing list (null if not inside one).
    static string RomanFor(SerializedProperty property, int rootMidi, int qualityIndex)
    {
        string path = property.propertyPath;
        int arr = path.LastIndexOf(".Array.data[");
        if (arr < 0) return null;
        var list = property.serializedObject.FindProperty(path.Substring(0, arr));
        if (list == null || !list.isArray || list.arraySize == 0) return null;
        int firstRoot = list.GetArrayElementAtIndex(0).FindPropertyRelative("rootNote").intValue;

        string numeral = RomanBase[MathUtil.PosMod(rootMidi - firstRoot, 12)];
        if (qualityIndex < 0) return numeral;
        var q = Qualities[qualityIndex];
        return (q.lower ? numeral.ToLowerInvariant() : numeral) + q.roman;
    }

    static string Readout(int rootMidi, SerializedProperty intervalsProp, int qualityIndex, string roman)
    {
        var sb = new StringBuilder();
        string rootName = NoteNames[MathUtil.PosMod(rootMidi, 12)];
        sb.Append(rootName).Append(qualityIndex >= 0 ? Qualities[qualityIndex].symbol : " (custom)");
        if (!string.IsNullOrEmpty(roman)) sb.Append("  ·  ").Append(roman);
        sb.Append("  —  ");

        var notes = new List<string>();
        int count = intervalsProp != null && intervalsProp.isArray ? intervalsProp.arraySize : 0;
        if (count == 0) notes.Add(NoteLabel(rootMidi));
        for (int i = 0; i < count; i++)
            notes.Add(NoteLabel(rootMidi + intervalsProp.GetArrayElementAtIndex(i).intValue));
        sb.Append(string.Join(" ", notes)).Append($"  (root {rootMidi})");
        return sb.ToString();
    }

    static string NoteLabel(int midi) => NoteNames[MathUtil.PosMod(midi, 12)] + (Mathf.FloorToInt(midi / 12f) - 1);
}
