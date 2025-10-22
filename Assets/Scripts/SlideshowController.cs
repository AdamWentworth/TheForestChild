using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class SlideshowController : MonoBehaviour
{
    public enum MissingSlidePolicy { RepeatLast, Transparent, ClampToFirst }

    [Header("Slides")]
    [Tooltip("Slide i is shown when line i starts.")]
    public Sprite[] slides;

    [Tooltip("Per-slide pan/zoom. Index aligns with Slides.")]
    [SerializeField] public PanSetting[] panSettings; // single definition

    [Tooltip("What to do if a line index exceeds slides length.")]
    public MissingSlidePolicy whenMissing = MissingSlidePolicy.RepeatLast;

    [Header("Targets (UI only)")]
    [Tooltip("Two stacked UI Images used for true crossfades. If not assigned, will try to auto-setup using a single Image on this GameObject.")]
    public Image imageA;
    public Image imageB;

    [Header("Transition")]
    [Min(0f)] public float crossfadeSeconds = 0.25f; // 0 = instant

    // These remain for backward compatibility but are ignored by ApplySpriteSettings.
    public bool preserveAspect = true;
    public bool matchNativeSize = false;

    [Header("Pan / Zoom (Ken Burns)")]
    [Tooltip("Seconds the pan/zoom should take for each slide (typically the line duration).")]
    public float panDuration = 6f;

    [Tooltip("Extra scale to guarantee coverage while panning (e.g., 1.12 = 12% overfill).")]
    [Min(1f)] public float overfill = 1.12f;

    [System.Serializable]
    public struct PanSetting
    {
        public bool enabled;
        public float startZoom;
        public float endZoom;

        public bool useCustomXY;
        public Vector2 startXY;
        public Vector2 endXY;

        public Vector2 direction; // legacy fallback
    }

    // internal
    Image _front;   // currently visible
    Image _back;    // currently fading in
    Coroutine _xfade;
    int _lastIndex = -1;

    // pan/zoom internals
    Coroutine _animA, _animB;

    void Awake()
    {
        EnsureTargets();
        SetImageVisible(imageA, 0f);
        SetImageVisible(imageB, 0f);
        _front = imageA;
        _back  = imageB;
    }

    // Hook this to AutoTypewriter.onLineStart (UnityEvent<int>)
    public void OnLineStart(int lineIndex)
    {
        int effectiveIndex;
        var s = ResolveSprite(lineIndex, out effectiveIndex);

        if (lineIndex == _lastIndex && _front != null && _front.sprite == s) return;
        _lastIndex = lineIndex;

        if (_xfade != null) StopCoroutine(_xfade);

        // Stop any existing pan/zoom on both images
        if (_animA != null) { StopCoroutine(_animA); _animA = null; }
        if (_animB != null) { StopCoroutine(_animB); _animB = null; }

        // Resolve per-slide pan setting (may be disabled or missing)
        PanSetting? spec = ResolvePanSetting(effectiveIndex);

        if (crossfadeSeconds <= 0f)
        {
            // instant swap
            if (_front != null)
            {
                _front.sprite = s;
                ApplySpriteSettings(_front);
                SetImageVisible(_front, s != null ? 1f : 0f);
            }
            if (_back != null) SetImageVisible(_back, 0f);

            // Start Ken Burns on the visible image if enabled
            if (s != null && spec.HasValue && spec.Value.enabled && _front != null)
                _animA = StartCoroutine(KenBurns(_front, panDuration, spec.Value));
            return;
        }

        // prepare back
        if (_back != null)
        {
            _back.sprite = s;
            ApplySpriteSettings(_back);
            SetImageVisible(_back, 0f);
        }

        // Start Ken Burns on the image that’s fading in so motion is already happening
        if (s != null && spec.HasValue && spec.Value.enabled && _back != null)
        {
            if (_back == imageA) _animA = StartCoroutine(KenBurns(_back, panDuration, spec.Value));
            else                 _animB = StartCoroutine(KenBurns(_back, panDuration, spec.Value));
        }

        _xfade = StartCoroutine(Crossfade(_front, _back, crossfadeSeconds));

        // swap refs so _front remains "the currently visible" after fade
        var tmp = _front; _front = _back; _back = tmp;

        // Ensure the now-visible front keeps animating; restart if needed
        if (_front != null && _front.sprite != null)
        {
            bool haveAnim = (_front == imageA && _animA != null) || (_front == imageB && _animB != null);
            if (!haveAnim && spec.HasValue && spec.Value.enabled)
            {
                var c = StartCoroutine(KenBurns(_front, panDuration, spec.Value));
                if (_front == imageA) _animA = c; else _animB = c;
            }
        }
    }

    Sprite ResolveSprite(int index, out int effectiveIndex)
    {
        effectiveIndex = -1;
        if (slides == null || slides.Length == 0) return null;

        if (index >= 0 && index < slides.Length) { effectiveIndex = index; return slides[index]; }

        switch (whenMissing)
        {
            case MissingSlidePolicy.RepeatLast:
                effectiveIndex = slides.Length - 1;
                return slides[slides.Length - 1];
            case MissingSlidePolicy.Transparent:
                effectiveIndex = -1; // no pan mapping
                return null;
            case MissingSlidePolicy.ClampToFirst:
                effectiveIndex = 0;
                return slides[0];
            default:
                effectiveIndex = -1;
                return null;
        }
    }

    PanSetting? ResolvePanSetting(int effectiveIndex)
    {
        if (effectiveIndex < 0) return null;
        if (panSettings == null || effectiveIndex >= panSettings.Length) return null;

        var ps = panSettings[effectiveIndex];
        if (!ps.enabled) return null;

        // Normalize direction; if nearly zero, treat as no pan (but still allow pure zoom if start!=end).
        var d = ps.direction;
        ps.direction = (d.sqrMagnitude > 1e-6f) ? d.normalized : Vector2.zero;

        return ps;
    }

    IEnumerator Crossfade(Image from, Image to, float seconds)
    {
        float t = 0f;

        // ensure starting alphas
        float startFrom = (from != null && from.sprite != null) ? 1f : 0f;
        float startTo   = 0f;

        SetImageVisible(from, startFrom);
        SetImageVisible(to,   startTo);

        // if target sprite is null, just fade out the 'from'
        bool fadeInTo = (to != null && to.sprite != null);

        while (t < seconds)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / seconds);

            if (from != null) SetImageVisible(from, Mathf.Lerp(startFrom, 0f, u));
            if (fadeInTo && to != null) SetImageVisible(to, Mathf.Lerp(startTo, 1f, u));

            yield return null;
        }

        if (from != null) SetImageVisible(from, 0f);
        if (to   != null) SetImageVisible(to, fadeInTo ? 1f : 0f);
        _xfade = null;
    }

    void SetImageVisible(Image img, float a)
    {
        if (img == null) return;
        var c = img.color; c.a = a; img.color = c;
    }

    void ApplySpriteSettings(Image img)
    {
        if (img == null || img.sprite == null) return;

        // Force settings for Ken Burns "cover" sizing.
        img.preserveAspect = false;
        img.type = Image.Type.Simple;
    }

    void EnsureTargets()
    {
        if (imageA != null && imageB != null) return;

        // Try to auto-setup from a single Image on this GameObject
        var selfImg = GetComponent<Image>();
        if (selfImg != null && imageA == null && imageB == null)
        {
            imageA = selfImg;
            imageB = CreateOverlayImage("Slideshow_ImageB", imageA);
            return;
        }

        // Otherwise, try to find two child Images
        var imgs = GetComponentsInChildren<Image>(includeInactive: true);
        if (imgs.Length >= 2)
        {
            imageA = imgs[0];
            imageB = imgs[1];
            return;
        }

        // As a last resort, if we at least have a RectTransform, create both
        var rt = GetComponent<RectTransform>();
        if (rt != null)
        {
            imageA = CreateOverlayImage("Slideshow_ImageA", null);
            imageB = CreateOverlayImage("Slideshow_ImageB", imageA);
            return;
        }

        Debug.LogError("SlideshowController: Could not establish two UI Images for crossfade.");
    }

    Image CreateOverlayImage(string name, Image copyLayoutFrom)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var img = go.GetComponent<Image>();
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(this.transform, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;

        if (copyLayoutFrom != null)
        {
            img.raycastTarget = copyLayoutFrom.raycastTarget;
            img.type = copyLayoutFrom.type;
            img.preserveAspect = copyLayoutFrom.preserveAspect;
            img.material = copyLayoutFrom.material;
        }

        go.transform.SetAsLastSibling();
        return img;
    }

    IEnumerator KenBurns(Image img, float duration, PanSetting spec)
    {
        if (img == null || img.sprite == null) yield break;

        // If spec disabled or has no motion (no pan and no zoom change), do nothing.
        bool noZoomChange = Mathf.Approximately(spec.startZoom, spec.endZoom);
        bool noPan;

        if (spec.useCustomXY)
        {
            // Pan occurs only if startXY != endXY
            noPan = (spec.startXY - spec.endXY).sqrMagnitude < 1e-6f;
        }
        else
        {
            // Legacy direction-based pan
            noPan = spec.direction.sqrMagnitude < 1e-6f;
        }

        if (noZoomChange && noPan) yield break;

        var rt = img.rectTransform;
        var view = GetComponent<RectTransform>(); // slideshow controller rect
        if (view == null) yield break;

        // Compute base "cover" scale in pixels
        Vector2 viewSize = view.rect.size;                    // target (screen) size in px
        Vector2 spritePx = img.sprite.rect.size;              // sprite size in px
        if (spritePx.x <= 0f || spritePx.y <= 0f) yield break;

        float cover = Mathf.Max(viewSize.x / spritePx.x, viewSize.y / spritePx.y);
        cover *= overfill; // ensure we can pan without exposing edges

        float s0 = cover * Mathf.Max(0.0001f, spec.startZoom <= 0f ? 1f : spec.startZoom);
        float s1 = cover * Mathf.Max(0.0001f, spec.endZoom   <= 0f ? 1f : spec.endZoom);

        Vector2 dir = (spec.direction.sqrMagnitude > 1e-6f) ? spec.direction.normalized : Vector2.zero;

        // Compute allowable max offsets at each endpoint (to preserve coverage)
        Vector2 maxOff0 = 0.5f * (spritePx * s0 - viewSize);
        Vector2 maxOff1 = 0.5f * (spritePx * s1 - viewSize);
        maxOff0 = new Vector2(Mathf.Max(0, maxOff0.x), Mathf.Max(0, maxOff0.y));
        maxOff1 = new Vector2(Mathf.Max(0, maxOff1.x), Mathf.Max(0, maxOff1.y));

        // Use the smaller allowable offset across the whole path
        Vector2 safeMax = new Vector2(Mathf.Min(maxOff0.x, maxOff1.x), Mathf.Min(maxOff0.y, maxOff1.y));

        Vector2 startPos, endPos;

        if (spec.useCustomXY)
        {
            // Map normalized [-1..1] to pixel offsets within safe bounds
            Vector2 a = new Vector2(Mathf.Clamp(spec.startXY.x, -1f, 1f),
                                    Mathf.Clamp(spec.startXY.y, -1f, 1f));
            Vector2 b = new Vector2(Mathf.Clamp(spec.endXY.x, -1f, 1f),
                                    Mathf.Clamp(spec.endXY.y, -1f, 1f));

            // Note: +x = right, +y = up in RectTransform anchoredPosition.
            startPos = new Vector2(a.x * safeMax.x, a.y * safeMax.y);
            endPos   = new Vector2(b.x * safeMax.x, b.y * safeMax.y);
        }
        else
        {
            // Legacy behavior: travel along a single direction from -safeMax to +safeMax
            startPos = dir == Vector2.zero ? Vector2.zero : new Vector2(-safeMax.x * dir.x, -safeMax.y * dir.y);
            endPos   = dir == Vector2.zero ? Vector2.zero : new Vector2(+safeMax.x * dir.x, +safeMax.y * dir.y);
        }

        // Apply start state
        rt.sizeDelta        = spritePx * s0;     // explicit pixel size
        rt.anchoredPosition = startPos;          // center offset inside the full-screen parent
        rt.anchorMin        = new Vector2(0.5f, 0.5f); // center anchors for clean positioning
        rt.anchorMax        = new Vector2(0.5f, 0.5f);
        rt.pivot            = new Vector2(0.5f, 0.5f);

        float t = 0f;
        float dur = Mathf.Max(0.0001f, duration);
        while (t < dur)
        {
            if (img == null || img.sprite == null) yield break;

            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / dur);

            // Smoothstep easing
            float e = u * u * (3f - 2f * u);

            // Lerp scale and position
            float s = Mathf.Lerp(s0, s1, e);
            Vector2 pos = Vector2.Lerp(startPos, endPos, e);

            rt.sizeDelta        = spritePx * s;
            rt.anchoredPosition = pos;

            yield return null;
        }

        // Hold at the end state until the next slide event
        rt.sizeDelta        = spritePx * s1;
        rt.anchoredPosition = endPos;
    }
}
