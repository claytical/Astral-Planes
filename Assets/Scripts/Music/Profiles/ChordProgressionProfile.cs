using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Astral Planes/Music/Motif/Chord Progression Profile", fileName = "ChordProgressionProfile")]
public class ChordProgressionProfile : ScriptableObject
{
    public List<Chord> chordSequence = new();
}

// Inspector: Assets/Editor/ChordPropertyDrawer.cs edits these as root letter + octave and a named quality
// (Major, m7, maj7, …); the stored data is still rootNote + intervals.
[System.Serializable]
public struct Chord
{
    public string label; // e.g., "I", "IV", "V" (for debug/display)
    public int rootNote; // MIDI base note, e.g., C = 60
    public List<int> intervals; // e.g., major triad = [0, 4, 7]
}