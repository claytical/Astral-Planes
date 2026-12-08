using System;

/// <summary>
/// One note of a track's persistent loop (InstrumentTrack.persistentLoopNotes) or of a NoteSet's
/// persistent template: the step it plays on, its MIDI note, duration (ticks), velocity, and the
/// root it was authored against (so a retune can re-anchor it). Replaces the five-field tuple
/// that was spelled out by hand in about eight places with two different sets of names
/// (docs/audits/COMPLEXITY_AUDIT.md T3-10). Behaves like that tuple: mutable fields, value equality,
/// deconstruction <c>var (step, note, dur, vel, root) = n</c>, and an implicit conversion from
/// the tuple so <c>list.Add((step, note, dur, vel, root))</c> still works.
/// </summary>
public struct LoopNote : IEquatable<LoopNote>
{
    public int   stepIndex;
    public int   note;
    public int   duration;
    public float velocity;
    public int   authoredRootMidi;

    public LoopNote(int stepIndex, int note, int duration, float velocity, int authoredRootMidi)
    {
        this.stepIndex        = stepIndex;
        this.note             = note;
        this.duration         = duration;
        this.velocity         = velocity;
        this.authoredRootMidi = authoredRootMidi;
    }

    public void Deconstruct(out int stepIndex, out int note, out int duration, out float velocity, out int authoredRootMidi)
    {
        stepIndex        = this.stepIndex;
        note             = this.note;
        duration         = this.duration;
        velocity         = this.velocity;
        authoredRootMidi = this.authoredRootMidi;
    }

    public static implicit operator LoopNote((int stepIndex, int note, int duration, float velocity, int authoredRootMidi) t) =>
        new LoopNote(t.stepIndex, t.note, t.duration, t.velocity, t.authoredRootMidi);

    public bool Equals(LoopNote o) =>
        stepIndex == o.stepIndex && note == o.note && duration == o.duration &&
        velocity.Equals(o.velocity) && authoredRootMidi == o.authoredRootMidi;
    public override bool Equals(object obj) => obj is LoopNote o && Equals(o);
    public override int GetHashCode() => HashCode.Combine(stepIndex, note, duration, velocity, authoredRootMidi);
    public static bool operator ==(LoopNote a, LoopNote b) => a.Equals(b);
    public static bool operator !=(LoopNote a, LoopNote b) => !a.Equals(b);

    public override string ToString() => $"({stepIndex}, {note}, {duration}, {velocity}, {authoredRootMidi})";
}
