using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Competitive match-end overlay: headline, per-player vehicles ranked by total (winner in rainbow), and a
/// prompt. While shown, any button press (after a short grace delay) opens the end-of-match menu:
/// Retry (same motif), New Motif (carousel, same players and ships) or Main Menu (GameFlowManager.Rematch.cs).
/// <see cref="root"/> may be this object (disabled in the scene) or a child that holds the visuals.
/// Positions are applied in code on Show (headline top, cards centered, prompt bottom), so the scene's
/// rects only need to exist; if headline and prompt share one label, the prompt gets its own copy.
/// </summary>
public class MatchResultsPanel : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text headlineText;
    [Tooltip("Container (e.g. HorizontalLayoutGroup) the per-player vehicle results are spawned under.")]
    [SerializeField] private Transform vehicleRow;
    [SerializeField] private VehicleResultView vehicleResultPrefab;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private string prompt = "Press any button to continue";
    [Tooltip("Seconds before a press is accepted, so the input that ended the match doesn't dismiss it.")]
    [SerializeField] private float inputGraceSeconds = 1f;

    [Header("Layout")]
    [Tooltip("Alpha of the root's backdrop Image, dark enough that the play field doesn't read through.")]
    [Range(0f, 1f)] [SerializeField] private float backdropAlpha = 0.85f;
    [SerializeField] private float headlineFontSize = 96f;
    [SerializeField] private float promptFontSize = 32f;
    [Range(0f, 1f)] [SerializeField] private float promptAlpha = 0.7f;
    [SerializeField] private float cardSpacing = 120f;

    private bool _shown;
    private bool _leaving;
    private float _acceptInputAt;

    private void Awake()
    {
        // root may be this object itself (found while disabled, activated by Show). Awake then runs
        // on that first activation, so never deactivate it here.
        if (root == null) root = gameObject;
        if (root != gameObject) root.SetActive(false);
    }

    public void Show(MatchEndReason reason, IReadOnlyList<(LocalPlayer player, int total)> scores)
    {
        _shown = true;
        _leaving = false;
        _acceptInputAt = Time.unscaledTime + inputGraceSeconds;

        ApplyLayout();
        if (headlineText != null) headlineText.text = HeadlineFor(reason);
        BuildVehicleRow(scores);
        if (promptText != null) promptText.text = prompt;
        if (root != null) root.SetActive(true);
    }

    // Headline across the top, cards centered in the middle, prompt along the bottom.
    private void ApplyLayout()
    {
        var rootGo = root != null ? root : gameObject;
        if (rootGo.TryGetComponent(out Image backdrop))
        {
            var c = backdrop.color;
            c.a = backdropAlpha;
            backdrop.color = c;
        }

        // The scene wired one label as both headline and prompt: the prompt overwrote the headline.
        if (headlineText != null && (promptText == null || promptText == headlineText))
        {
            promptText = Instantiate(headlineText, headlineText.transform.parent);
            promptText.name = "Prompt";
        }

        if (headlineText != null)
        {
            PlaceBand(headlineText.rectTransform, top: true, offset: -120f, height: 140f);
            headlineText.enableAutoSizing = false;
            headlineText.fontSize = headlineFontSize;
            headlineText.alignment = TextAlignmentOptions.Center;
        }

        if (promptText != null)
        {
            PlaceBand(promptText.rectTransform, top: false, offset: 80f, height: 60f);
            promptText.enableAutoSizing = false;
            promptText.fontSize = promptFontSize;
            promptText.alignment = TextAlignmentOptions.Center;
            var c = promptText.color;
            c.a = promptAlpha;
            promptText.color = c;
        }

        if (vehicleRow is RectTransform row)
        {
            row.anchorMin = new Vector2(0f, 0.5f);
            row.anchorMax = new Vector2(1f, 0.5f);
            row.pivot = new Vector2(0.5f, 0.5f);
            row.anchoredPosition = Vector2.zero;
            row.sizeDelta = new Vector2(-80f, VehicleResultView.CardHeight);
        }
        if (vehicleRow != null && vehicleRow.TryGetComponent(out HorizontalLayoutGroup group))
        {
            group.childAlignment = TextAnchor.MiddleCenter;
            group.spacing = cardSpacing;
            group.childControlWidth = false;
            group.childControlHeight = false;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = false;
        }
    }

    // Full-width horizontal band anchored to the top or bottom edge.
    private static void PlaceBand(RectTransform rt, bool top, float offset, float height)
    {
        float y = top ? 1f : 0f;
        rt.anchorMin = new Vector2(0f, y);
        rt.anchorMax = new Vector2(1f, y);
        rt.pivot = new Vector2(0.5f, y);
        rt.anchoredPosition = new Vector2(0f, offset);
        rt.sizeDelta = new Vector2(-80f, height);
    }

    private static string HeadlineFor(MatchEndReason reason) => reason switch
    {
        MatchEndReason.MotifComplete => "MOTIF COMPLETE",
        MatchEndReason.LastShipStanding => "LAST SHIP STANDING",
        _ => "EVERYONE ELIMINATED",
    };

    private static string Ordinal(int n) => (n % 100) switch
    {
        11 or 12 or 13 => n + "th",
        _ => (n % 10) switch { 1 => n + "st", 2 => n + "nd", 3 => n + "rd", _ => n + "th" },
    };

    // Cards in score order, best first. Equal totals share a placement (1st, 1st, 3rd); a sole
    // top score is the winner (rainbow + "WINNER"), a shared one is a tie (no winner).
    private void BuildVehicleRow(IReadOnlyList<(LocalPlayer player, int total)> scores)
    {
        if (vehicleRow == null || vehicleResultPrefab == null) return;

        for (int i = vehicleRow.childCount - 1; i >= 0; i--)
            Destroy(vehicleRow.GetChild(i).gameObject);

        var ranked = new List<(LocalPlayer player, int total)>();
        foreach (var s in scores)
            if (s.player != null) ranked.Add(s);
        // Stable: equal totals keep join order.
        var order = new List<int>();
        for (int i = 0; i < ranked.Count; i++) order.Add(i);
        order.Sort((a, b) => ranked[b].total != ranked[a].total ? ranked[b].total.CompareTo(ranked[a].total) : a.CompareTo(b));

        bool tie = ranked.Count > 1 && order.Count > 1 && ranked[order[0]].total == ranked[order[1]].total;

        int place = 1;
        for (int k = 0; k < order.Count; k++)
        {
            var (player, total) = ranked[order[k]];
            if (k > 0 && total != ranked[order[k - 1]].total) place = k + 1;

            bool winner = k == 0 && !tie && ranked.Count > 1;
            string label = winner ? "WINNER" : (tie && place == 1 ? "TIE" : Ordinal(place));

            var view = Instantiate(vehicleResultPrefab, vehicleRow);
            view.Bind(player.DisplaySprite, player.DisplayColor, total, label);
            view.SetWinner(winner);
        }
    }

    private void Update()
    {
        if (!_shown || _leaving || Time.unscaledTime < _acceptInputAt) return;
        // The menu is open (or closed on this very press): it owns input.
        if (ModalMenu.ShouldSuppressInput) return;
        if (!AnyButtonPressedThisFrame()) return;

        if (!ShowEndOfMatchMenu())
        {
            // No modal prefab: the old behaviour.
            _leaving = true;
            GameFlowManager.Instance?.QuitToSelection();
        }
    }

    private bool ShowEndOfMatchMenu()
    {
        var options = new List<ModalMenuOption>
        {
            new ModalMenuOption("Retry", () => Leave(g => g.RetryVersusMotif()),
                "Play this motif again with the same ships"),
        };
        // The carousel only offers saved rings; with none there's nothing to pick from.
        if (StartIntent.TutorialComplete)
            options.Add(new ModalMenuOption("New Motif", () => Leave(g => g.VersusNewMotif()),
                "Pick another motif, same players and ships"));
        options.Add(new ModalMenuOption("Main Menu", () => Leave(g => g.QuitToSelection()),
            "Back to the title screen"));

        return ModalMenu.Show(new ModalMenuSpec
        {
            title = "Match Over",
            options = options,
            defaultIndex = 0,
            cancelable = false, // a press on the results reopens it anyway; Main Menu is explicit
        });
    }

    private void Leave(System.Action<GameFlowManager> go)
    {
        if (_leaving) return;
        _leaving = true;
        var gfm = GameFlowManager.Instance;
        if (gfm != null) go(gfm);
    }

    private static bool AnyButtonPressedThisFrame()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.anyKey.wasPressedThisFrame) return true;

        var mouse = Mouse.current;
        if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) return true;

        foreach (var pad in Gamepad.all)
        {
            if (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame ||
                pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame ||
                pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame ||
                pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame)
                return true;
        }
        return false;
    }
}
