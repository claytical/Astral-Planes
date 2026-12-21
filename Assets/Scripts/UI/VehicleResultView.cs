using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One vehicle on the match results screen: ship icon, placement ("WINNER", "2nd", "TIE") and the final
/// score, stacked top to bottom. The winner cycles through a rainbow; the others sit slightly dimmed.
/// The stack is laid out in code (Awake), so the prefab's rects only need to exist; without a
/// <see cref="placementText"/> the score label is copied for it.
/// </summary>
public class VehicleResultView : MonoBehaviour
{
    public const float CardWidth = 240f;
    public const float CardHeight = 340f;
    private const float IconSize = 180f;
    private const float PlacementHeight = 50f;
    private const float ScoreHeight = 80f;

    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text scoreText;
    [Tooltip("Optional. Left empty, a copy of the score label is made for it.")]
    [SerializeField] private TMP_Text placementText;
    [SerializeField] private float hueCyclesPerSecond = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float saturation = 0.8f;
    [Range(0f, 1f)] [SerializeField] private float value = 1f;
    [Tooltip("Icon alpha and scale for everyone but the winner.")]
    [Range(0f, 1f)] [SerializeField] private float loserDim = 0.85f;

    private bool _winner;
    private Color _tint = Color.white;
    private bool _laidOut;

    // Cards are built while the results panel is still inactive (Awake hasn't run yet), so Bind
    // lays out on first use too.
    private void Awake() => ApplyLayout();

    private void ApplyLayout()
    {
        if (_laidOut) return;
        _laidOut = true;

        // The prefab's VerticalLayoutGroup would stack the children over the positions set below.
        if (TryGetComponent(out LayoutGroup group)) group.enabled = false;

        if (transform is RectTransform card)
        {
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(CardWidth, CardHeight);
        }

        if (placementText == null && scoreText != null)
        {
            placementText = Instantiate(scoreText, scoreText.transform.parent);
            placementText.name = "Placement";
        }

        float y = 0f;
        if (icon != null)
        {
            PlaceFromTop(icon.rectTransform, y, IconSize, IconSize);
            icon.preserveAspect = true;
        }
        y += IconSize + 16f;

        if (placementText != null)
        {
            PlaceFromTop(placementText.rectTransform, y, CardWidth, PlacementHeight);
            StyleLabel(placementText, 34f);
        }
        y += PlacementHeight;

        if (scoreText != null)
        {
            PlaceFromTop(scoreText.rectTransform, y, CardWidth, ScoreHeight);
            StyleLabel(scoreText, 64f);
        }
    }

    // Top-centered rect, `top` pixels down from the card's top edge.
    private static void PlaceFromTop(RectTransform rt, float top, float width, float height)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -top);
        rt.sizeDelta = new Vector2(width, height);
        rt.localScale = Vector3.one;
    }

    private static void StyleLabel(TMP_Text t, float size)
    {
        t.enableAutoSizing = false;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
    }

    public void Bind(Sprite sprite, Color tint, int score, string placement = null)
    {
        ApplyLayout();
        _tint = tint;
        if (icon != null)
        {
            if (sprite != null) icon.sprite = sprite;
            icon.color = tint;
        }
        if (scoreText != null)
        {
            scoreText.text = score.ToString();
            scoreText.color = tint;
        }
        if (placementText != null)
        {
            placementText.gameObject.SetActive(!string.IsNullOrEmpty(placement));
            placementText.text = placement ?? string.Empty;
            placementText.color = tint;
        }
        ApplyEmphasis();
    }

    public void SetWinner(bool winner)
    {
        _winner = winner;
        ApplyEmphasis();
    }

    private void ApplyEmphasis()
    {
        if (icon == null) return;
        float k = _winner ? 1f : loserDim;
        icon.rectTransform.localScale = Vector3.one * k;
        if (!_winner) icon.color = new Color(_tint.r, _tint.g, _tint.b, _tint.a * k);
    }

    // Unscaled time: gameplay is frozen while results show.
    private void Update()
    {
        if (!_winner) return;
        var c = Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * hueCyclesPerSecond, 1f), saturation, value);
        if (icon != null) icon.color = c;
        if (placementText != null) placementText.color = c;
    }
}
