using System.Collections;
using UnityEngine;

/// <summary>
/// A timeline marker's look (NoteVisualizer.Wave). Placed notes show nothing — the note wave is
/// the note — and an open slot of a carried track shows as a solid dot (the Note collectable's
/// body: role-tinted centre, ink rim), except the carried note's original step, which is inverted
/// (dark ink centre, role-tinted rim; InkDot + CollectableLookConfig.noteContrast).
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
    private Sprite _opaqueDotSprite;
    private Sprite _glowOrbSprite;   // own (collect close-up orb); destroyed with the marker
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
    /// sprite's size, tinted <paramref name="color"/>. <paramref name="solid"/> = role-tinted centre, ink rim
    /// (the note's own body); false = inverted (open slots at the carried note's original step).
    /// </summary>
    public void SetWaveDot(Color color, float dotScale, bool solid = false)
    {
        ResolveSprite();
        if (_spriteRenderer == null) return;
        if (!_spriteRenderer.enabled) _spriteRenderer.enabled = true;

        if (_spriteTf != null && !Mathf.Approximately(_dotScale, dotScale))
        {
            _dotScale = dotScale;
            _spriteTf.localScale = _spriteBaseScale * dotScale;
        }

        EnsureDotSprites();
        var want = solid ? _solidDotSprite : _inkDotSprite;
        if (_spriteRenderer.sprite != want) _spriteRenderer.sprite = want;
        _spriteRenderer.color = color;
    }

    /// <summary>
    /// Collect close-up lane dot: a fully opaque solid dot (role centre at full alpha, ink rim)
    /// at <paramref name="dotScale"/> of the marker sprite's size, so the lane it smears into reads
    /// as coming out of a dense body (MotifRingGlyphApplicator.RecordLanes.cs). Shows the renderer.
    /// </summary>
    public void ShowFountainDot(Color color, float dotScale)
    {
        ResolveSprite();
        if (_spriteRenderer == null) return;
        _spriteRenderer.enabled = true;
        if (_spriteTf != null)
        {
            _dotScale = dotScale;
            _spriteTf.localScale = _spriteBaseScale * dotScale;
        }
        EnsureDotSprites();
        if (_opaqueDotSprite == null) _opaqueDotSprite = MakeDot(inverted: false, fillAlpha: 1f);
        _spriteRenderer.sprite = _opaqueDotSprite;
        color.a = 1f;
        _spriteRenderer.color = color;
    }

    /// <summary>
    /// Collect close-up lane dot: a soft glowing orb with no rim (<paramref name="orb"/>, from
    /// PathExitParticleBuilder.BuildOrbTexture: the lane's glow as a circle), at
    /// <paramref name="dotScale"/> of the marker sprite's size, untinted. Shows the renderer. The
    /// sprite belongs to this marker (destroyed with it); the texture belongs to the caller.
    /// </summary>
    public void ShowGlowOrb(Texture2D orb, float dotScale)
    {
        ResolveSprite();
        if (_spriteRenderer == null || orb == null) return;
        _spriteRenderer.enabled = true;
        if (_spriteTf != null)
        {
            _dotScale = dotScale;
            _spriteTf.localScale = _spriteBaseScale * dotScale;
        }
        EnsureDotSprites(); // keep the prefab footprint cached before the sprite is swapped
        if (_glowOrbSprite == null || _glowOrbSprite.texture != orb)
        {
            if (_glowOrbSprite != null) Destroy(_glowOrbSprite);
            // Same footprint as the prefab sprite (MakeDot): diameter world units across.
            float diameter = _inkDotSprite != null ? Mathf.Max(_inkDotSprite.bounds.size.x, 0.01f) : 1f;
            _glowOrbSprite = Sprite.Create(orb, new Rect(0f, 0f, orb.width, orb.height), new Vector2(0.5f, 0.5f),
                                           orb.width / diameter);
            _glowOrbSprite.hideFlags = HideFlags.HideAndDontSave;
        }
        _spriteRenderer.sprite = _glowOrbSprite;
        _spriteRenderer.color  = Color.white;
    }

    private void OnDestroy()
    {
        if (_glowOrbSprite != null) Destroy(_glowOrbSprite);
    }

    // Ink first: MakeDot reads the current sprite's footprint, so it must come from the prefab sprite.
    private void EnsureDotSprites()
    {
        if (_inkDotSprite == null) _inkDotSprite = MakeDot(inverted: true);
        if (_solidDotSprite == null) _solidDotSprite = MakeDot(inverted: false);
    }

    // Same footprint as the marker's own (prefab) sprite; ink values from the Note collectable.
    private Sprite MakeDot(bool inverted, float fillAlpha = -1f)
    {
        var current = _spriteRenderer.sprite;
        float diameter = current != null ? Mathf.Max(current.bounds.size.x, 0.01f) : 1f;
        var nc = CollectableLookConfig.OrDefault(null, this).noteContrast ?? new NoteContrastParams();
        return InkDot.Sprite(Mathf.Max(16, Look.inkDotTextureSize), nc.bodyRimWidth01, nc.inkValue,
            diameter, fillAlpha >= 0f ? fillAlpha : nc.bodyFillAlpha, inverted);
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
