using UnityEngine;

// Trap shell (TRAPPED_NOTES_AUDIT.md §8.7, change 4). While a trap note is sealed inside this
// cell, the dust reads as a hardened crust around it rather than leftover filler:
//   texture — the core grain held toward "packed" (the hardness-grain emphasis the ship's
//             scouting pulse uses, CosmicDust.CoreHaze.cs), so the cell looks dense;
//   colour  — tinted toward the trapped note's role colour, always darkened (brightness means
//             "ripe star food", CosmicDust.Legibility.cs), so it can't read as drainable.
// Set by Collectable on seal, cleared on release; PrepareForReuse wipes it with the cell.
public partial class CosmicDust
{
    public bool IsTrapShell { get; private set; }
    private Color _trapShellRole;
    private float _trapShellTint01;
    private float _trapShellEmphasis01;

    public void SetTrapShell(bool on, Color roleColor, float emphasis01, float crustTint01)
    {
        if (!on && !IsTrapShell) return;
        IsTrapShell = on;
        _trapShellRole = roleColor;
        _trapShellTint01 = on ? Mathf.Clamp01(crustTint01) : 0f;
        _trapShellEmphasis01 = on ? Mathf.Clamp01(emphasis01) : 0f;
        StopPreviewPulse();
        ApplyHardnessGrain(Hardness01, _trapShellEmphasis01);
        RefreshLegibleRestTint();
    }

    // Resting grain emphasis: the scouting preview pulses on top of it and settles back to it.
    private float TrapShellEmphasis => IsTrapShell ? _trapShellEmphasis01 : 0f;

    private Color TrapShellRgb(Color legible)
    {
        Color crust = Color.Lerp(legible, DarkenLatent(_trapShellRole), _trapShellTint01);
        crust.a = legible.a;
        return crust;
    }

    // Pool reuse / teardown.
    private void ResetTrapShellImmediate()
    {
        IsTrapShell = false;
        _trapShellTint01 = 0f;
        _trapShellEmphasis01 = 0f;
    }
}
