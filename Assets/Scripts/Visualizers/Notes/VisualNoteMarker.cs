using System.Collections;
using UnityEngine;

/// <summary>
/// A timeline marker's look (NoteVisualizer.Wave). Placed notes show nothing — the note wave is
/// the note — and an open slot of a carried track shows as an ink dot: the Note collectable's body
/// inverted (dark ink centre, role-tinted rim; InkDot + CollectableLookConfig.noteContrast).
/// The marker GameObject itself stays: its transform is the anchor tethers, vehicle trails,
/// ascension and record departure use.
/// </summary>
public class VisualNoteMarker : MonoBehaviour
{
    private SpriteRenderer _spriteRenderer;
    private Transform _spriteTf;
    private Vector3 _spriteBaseScale;
    private float _dotScale = -1f;
    private Sprite _inkDotSprite;
    private Sprite _solidDotSprite;
    private Coroutine _scaleIn;
    private Vector3 _rootScale = Vector3.one; // authored scale; a restarted scale-in grows back to it

    private NoteVisualizerLookConfig.MarkerLook Look => NoteVisualizerLookConfig.OrDefault(null, this).marker;

    private void Awake()
    {
        _rootScale = transform.localScale;
        ResolveSprite();
        // Legacy particle children (pre-wave prefab): never shown.
        foreach (var ps in GetComponentsInChildren<ParticleSystem>(true))
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (r != null) r.enabled = false;
        }
    }

    private void ResolveSprite()
    {
        if (_spriteRenderer != null) return;
        _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (_spriteRenderer != null && _spriteRenderer.transform != transform)
        {
            _spriteTf = _spriteRenderer.transform;
            _spriteBaseScale = _spriteTf.localScale;
        }
    }

    /// <summary>
    /// Every frame for an open slot: the ink dot at <paramref name="dotScale"/> of the marker
    /// sprite's size, tinted <paramref name="color"/>.
    /// </summary>
    public void SetWaveDot(Color color, float dotScale)
    {
        ResolveSprite();
        if (_spriteRenderer == null) return;
        if (!_spriteRenderer.enabled) _spriteRenderer.enabled = true;

        if (_spriteTf != null && !Mathf.Approximately(_dotScale, dotScale))
        {
            _dotScale = dotScale;
            _spriteTf.localScale = _spriteBaseScale * dotScale;
        }

        if (_inkDotSprite == null) _inkDotSprite = MakeDot(inverted: true);
        if (_spriteRenderer.sprite != _inkDotSprite) _spriteRenderer.sprite = _inkDotSprite;
        _spriteRenderer.color = color;
    }

    /// <summary>
    /// The wave dot flips its inversion: role-tinted centre, dark ink rim (the Note collectable's
    /// own body). Used when a note's firework fires so the sparks leave a solid dot. Colour, scale
    /// and visibility stay as they are.
    /// </summary>
    public void SetSolidDot()
    {
        ResolveSprite();
        if (_spriteRenderer == null) return;
        if (_inkDotSprite == null) _inkDotSprite = MakeDot(inverted: true); // fixes the footprint first
        if (_solidDotSprite == null) _solidDotSprite = MakeDot(inverted: false);
        _spriteRenderer.sprite = _solidDotSprite;
    }

    // Same footprint as the marker's own (prefab) sprite; ink values from the Note collectable.
    private Sprite MakeDot(bool inverted)
    {
        var current = _spriteRenderer.sprite;
        float diameter = current != null ? Mathf.Max(current.bounds.size.x, 0.01f) : 1f;
        var nc = CollectableLookConfig.OrDefault(null, this).noteContrast ?? new NoteContrastParams();
        return InkDot.Sprite(Mathf.Max(16, Look.inkDotTextureSize), nc.bodyRimWidth01, nc.inkValue,
            diameter, nc.bodyFillAlpha, inverted);
    }

    /// <summary>Placed notes and slots of tracks nobody is carrying show nothing.</summary>
    public void SetWaveHidden(bool hidden)
    {
        ResolveSprite();
        if (_spriteRenderer != null && _spriteRenderer.enabled == hidden) _spriteRenderer.enabled = !hidden;
    }

    /// <summary>A new open slot grows in from nothing instead of popping in at full size.</summary>
    public void BeginScaleIn()
    {
        float seconds = Look.scaleInSeconds;
        if (seconds <= 0f || !isActiveAndEnabled) return;
        if (_scaleIn != null) StopCoroutine(_scaleIn);
        _scaleIn = StartCoroutine(ScaleIn(seconds));
    }

    private IEnumerator ScaleIn(float seconds)
    {
        Vector3 full = _rootScale;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            transform.localScale = full * Mathf.SmoothStep(0f, 1f, t / seconds);
            yield return null;
        }
        transform.localScale = full;
        _scaleIn = null;
    }
}
