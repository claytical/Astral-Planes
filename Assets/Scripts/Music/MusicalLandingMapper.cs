using UnityEngine;

/// <summary>
/// The music → space mapping for a composition note's landing cell (docs/audits/TRAPPED_NOTES_AUDIT.md §1):
/// column = absStep / finalStep across the grid width, row = the note's place in the riff's
/// pitch range across the grid height. With the landing inset, columns map into 1…W−2 and rows
/// into 0…H−2, so step 0 and the top pitch stay out of the porous border wall.
/// Pure, so the runtime spawner and the editor trap difficulty report share one formula.
/// </summary>
public static class MusicalLandingMapper
{
    /// <summary>True when the inset applies at this grid size.</summary>
    public static bool UsesInset(bool avoidBorder, int w, int h) => avoidBorder && w >= 4 && h >= 3;

    /// <param name="hasRange">False when the riff has a single pitch (row = middle).</param>
    public static Vector2Int Map(int absStep, int finalStep, int note, bool hasRange, int minNote, int maxNote,
                                 int w, int h, bool avoidBorder)
    {
        bool inset = UsesInset(avoidBorder, w, h);
        int xMin = inset ? 1 : 0, xMax = inset ? w - 2 : w - 1;
        int yMin = 0,             yMax = inset ? h - 2 : h - 1;

        float xNorm = finalStep > 0 ? Mathf.Clamp01((float)absStep / finalStep) : 0f;
        int cx = Mathf.Clamp(xMin + Mathf.RoundToInt(xNorm * (xMax - xMin)), 0, w - 1);

        float yNorm = (hasRange && maxNote > minNote) ? Mathf.InverseLerp(minNote, maxNote, note) : 0.5f;
        int cy = Mathf.Clamp(yMin + Mathf.RoundToInt(yNorm * (yMax - yMin)), 0, h - 1);
        return new Vector2Int(cx, cy);
    }

    public static Vector2Int Map(int absStep, int finalStep, int note, NoteSet noteSet, int w, int h, bool avoidBorder)
    {
        int minNote = 0, maxNote = 0;
        bool hasRange = noteSet != null && noteSet.TryGetNoteRange(out minNote, out maxNote) && maxNote > minNote;
        return Map(absStep, finalStep, note, hasRange, minNote, maxNote, w, h, avoidBorder);
    }
}
