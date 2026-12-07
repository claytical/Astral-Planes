using UnityEngine;

public partial class ControlTutorialHighlight
{
    [Header("Copy (Instruction -> Label)")]
    [SerializeField] private string driftText  = "Fly";
    [SerializeField] private string boostText  = "Push";
    [SerializeField] private string releaseText = "Press";

    // ============================================================
    // Instruction -> Label + Stick/Boost/Both mapping.
    // ============================================================
    public void HighlightInstruction(Instruction instruction, bool immediate = false, bool additive = false)
    {
        // leaving press-any
        _pressAnyActive = false;
        _pressAnyIndex = -1;

        if (instructionText)
        {
            instructionText.text = InstructionToString(instruction);
            FadeLabelTo(1f, labelFadeInSeconds);
        }

        if (!additive)
            Clear(immediate: immediate, hideText: false);

        switch (instruction)
        {
            case Instruction.Drift:
                HighlightButton(ButtonId.Stick, immediate);
                break;
            case Instruction.Boost:
                HighlightButton(ButtonId.Stick, immediate);
                HighlightButton(ButtonId.Boost, immediate);
                break;
            case Instruction.Release:
                HighlightButton(ButtonId.South, immediate);
                break;
        }

        FadeRootIn();
    }

    private string InstructionToString(Instruction i)
    {
        return i switch
        {
            Instruction.Drift  => driftText,
            Instruction.Boost  => boostText,
            Instruction.Release => releaseText,
            _ => ""
        };
    }
}
