using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class SlideshowController : MonoBehaviour
{
    public enum MissingSlidePolicy { RepeatLast, Transparent, ClampToFirst }

    [Header("Slides")]
    [Tooltip("Slide i is shown when line i starts.")]
    public Sprite[] slides;

    [Tooltip("What to do if a line index exceeds slides length.")]
    public MissingSlidePolicy whenMissing = MissingSlidePolicy.RepeatLast;

    [Header("Targets (UI only)")]
    [Tooltip("Two stacked UI Images used for true crossfades. If not assigned, will try to auto-setup using a single Image on this GameObject.")]
    public Image imageA;
    public Image imageB;

    [Header("Transition")]
    [Min(0f)] public float crossfadeSeconds = 0.25f; // 0 = instant

    // These two remain for backward compatibility but are ignored by ApplySpriteSettings,
    // because Ken Burns "cover" sizing is managed by RectTransform animation.
    public bool preserveAspect = true;
    public bool matchNativeSize = false;

    [Header("Pan / Zoom (Ken Burns)")]
    [Tooltip("Seconds the pan/zoom should take for each slide (typically the line duration).")]
    public float panDuration = 6f;

    [Tooltip("Extra scale to guarantee coverage while panning (e.g., 1.12 = 12% overfill).")]
    [Min(1f)] public float overfill = 1.12f;

    [Tooltip("Random zoom in/out range. Values are multipliers applied to the base cover scale.")]
    public Vector2 zoomRange = new Vector2(1.00f, 1.01f); // ↓ reduced zoom (was 1.05–1.20)

    [Tooltip("Pick random directions: horizontal, vertical, or diagonal.")]
    public bool randomizeDirection = true;

    [Tooltip("Fixed direction when randomizeDirection = false.")]
    public Vector2 fixedDirection = new Vector2(1f, 0f); // left->right by default

    // internal
    Image _front;   // currently visible
    Image _back;    // currently fading in
    Coroutine _xfade;
    int _lastIndex = -1;

    // pan/zoom internals
    Coroutine _animA, _animB;
    System.Random _rng = new System.Random();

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
        var s = ResolveSprite(lineIndex);
        if (lineIndex == _lastIndex && s == _front.sprite) return;
        _lastIndex = lineIndex;

        if (_xfade != null) StopCoroutine(_xfade);

        // Stop any existing pan/zoom on both images
        if (_animA != null) { StopCoroutine(_animA); _animA = null; }
        if (_animB != null) { StopCoroutine(_animB); _animB = null; }

        if (crossfadeSeconds <= 0f)
        {
            // instant swap
            _front.sprite = s;
            ApplySpriteSettings(_front);
            SetImageVisible(_front, s ? 1f : 0f);
            SetImageVisible(_back, 0f);

            // Start Ken Burns on the visible image
            if (s) _animA = StartCoroutine(KenBurns(_front, panDuration));
            return;
        }

        // prepare back
        _back.sprite = s;
        ApplySpriteSettings(_back);
        SetImageVisible(_back, s ? 0f : 0f);

        // Start Ken Burns on the image that’s fading in so motion is already happening
        if (s)
        {
            if (_back == imageA) _animA = StartCoroutine(KenBurns(_back, panDuration));
            else                 _animB = StartCoroutine(KenBurns(_back, panDuration));
        }

        _xfade = StartCoroutine(Crossfade(_front, _back, crossfadeSeconds));

        // swap refs so _front remains "the currently visible" after fade
        var tmp = _front; _front = _back; _back = tmp;

        // Ensure the now-visible front keeps animating; restart if needed
        if (_front && _front.sprite)
        {
            bool haveAnim = (_front == imageA && _animA != null) || (_front == imageB && _animB != null);
            if (!haveAnim)
            {
                var c = StartCoroutine(KenBurns(_front, panDuration));
                if (_front == imageA) _animA = c; else _animB = c;
            }
        }
    }

    Sprite ResolveSprite(int index)
    {
        if (slides == null || slides.Length == 0) return null;

        if (index >= 0 && index < slides.Length) return slides[index];

        switch (whenMissing)
        {
            case MissingSlidePolicy.RepeatLast:
                return slides[slides.Length - 1];
            case MissingSlidePolicy.Transparent:
                return null;
            case MissingSlidePolicy.ClampToFirst:
                return slides[0];
            default:
                return null;
        }
    }

    IEnumerator Crossfade(Image from, Image to, float seconds)
    {
        float t = 0f;

        // ensure starting alphas
        float startFrom = from && from.sprite ? 1f : 0f;
        float startTo   = to   && to.sprite   ? 0f : 0f;

        SetImageVisible(from, startFrom);
        SetImageVisible(to,   startTo);

        // if target sprite is null, just fade out the 'from'
        bool fadeInTo = to && to.sprite != null;

        while (t < seconds)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / seconds);

            if (from) SetImageVisible(from, Mathf.Lerp(startFrom, 0f, u));
            if (fadeInTo && to) SetImageVisible(to, Mathf.Lerp(startTo, 1f, u));

            yield return null;
        }

        if (from) SetImageVisible(from, 0f);
        if (to)   SetImageVisible(to, fadeInTo ? 1f : 0f);
        _xfade = null;
    }

    void SetImageVisible(Image img, float a)
    {
        if (!img) return;
        var c = img.color; c.a = a; img.color = c;
    }

    void ApplySpriteSettings(Image img)
    {
        if (!img) return;
        if (img.sprite == null)
        {
            // Transparent
            return;
        }

        // IMPORTANT: Force settings for Ken Burns "cover" sizing.
        // We manage size/position via RectTransform; do not rely on preserveAspect/native size.
        img.preserveAspect = false;
        img.type = Image.Type.Simple;
        // Do NOT call SetNativeSize.
    }

    void EnsureTargets()
    {
        if (imageA && imageB) return;

        // Try to auto-setup from a single Image on this GameObject
        var selfImg = GetComponent<Image>();
        if (selfImg != null && (imageA == null && imageB == null))
        {
            // Use self as A; create a child for B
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
        if (rt)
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

        if (copyLayoutFrom)
        {
            img.raycastTarget = copyLayoutFrom.raycastTarget;
            img.type = copyLayoutFrom.type;
            img.preserveAspect = copyLayoutFrom.preserveAspect;
            img.material = copyLayoutFrom.material;
        }

        // Ensure correct draw order: the later sibling renders on top
        go.transform.SetAsLastSibling();
        return img;
    }

    IEnumerator KenBurns(Image img, float duration)
    {
        if (!img || img.sprite == null) yield break;

        var rt = img.rectTransform;
        var view = (RectTransform)transform; // slideshow controller rect
        if (!view) yield break;

        // Compute base "cover" scale in pixels
        Vector2 viewSize = view.rect.size;                    // target (screen) size in px
        Vector2 spritePx = img.sprite.rect.size;              // sprite size in px
        if (spritePx.x <= 0f || spritePx.y <= 0f) yield break;

        float cover = Mathf.Max(viewSize.x / spritePx.x, viewSize.y / spritePx.y);
        cover *= overfill; // ensure we can pan without exposing edges

        // Pick zoom in/out (reduced range)
        float startZoom = Mathf.Lerp(zoomRange.x, zoomRange.y, (float)_rng.NextDouble());
        float endZoom   = Mathf.Lerp(zoomRange.x, zoomRange.y, (float)_rng.NextDouble());

        float s0 = cover * startZoom;
        float s1 = cover * endZoom;

        // Choose direction
        Vector2 dir = randomizeDirection ? RandomDirection() : fixedDirection.normalized;
        if (dir.sqrMagnitude < 1e-4f) dir = new Vector2(1f, 0f); // fallback

        // Compute max offsets so the image always covers at each endpoint
        // At scale s, the image size = spritePx * s. The max center offset in each axis is (imgSize - viewSize)/2.
        Vector2 maxOff0 = 0.5f * (spritePx * s0 - viewSize);
        Vector2 maxOff1 = 0.5f * (spritePx * s1 - viewSize);
        maxOff0 = new Vector2(Mathf.Max(0, maxOff0.x), Mathf.Max(0, maxOff0.y));
        maxOff1 = new Vector2(Mathf.Max(0, maxOff1.x), Mathf.Max(0, maxOff1.y));

        // Use the smaller allowable offset across endpoints to be safe for the whole path
        Vector2 maxOff = new Vector2(Mathf.Min(maxOff0.x, maxOff1.x), Mathf.Min(maxOff0.y, maxOff1.y));

        // Start at -max along dir, end at +max along dir
        Vector2 startPos = new Vector2(-maxOff.x * dir.x, -maxOff.y * dir.y);
        Vector2 endPos   = new Vector2( +maxOff.x * dir.x,  +maxOff.y * dir.y);

        // Apply start state
        rt.sizeDelta = spritePx * s0;           // explicit pixel size
        rt.anchoredPosition = startPos;         // center offset inside the full-screen parent
        rt.anchorMin = new Vector2(0.5f, 0.5f); // center anchors for clean positioning
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);

        float t = 0f;
        while (t < duration)
        {
            if (!img || !img.sprite) yield break;

            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / Mathf.Max(0.0001f, duration));

            // Smoothstep easing
            float e = u * u * (3f - 2f * u);

            // Lerp scale and position
            float s = Mathf.Lerp(s0, s1, e);
            Vector2 pos = Vector2.Lerp(startPos, endPos, e);

            rt.sizeDelta = spritePx * s;
            rt.anchoredPosition = pos;

            yield return null;
        }

        // Hold at the end state until the next slide event
        rt.sizeDelta = spritePx * s1;
        rt.anchoredPosition = endPos;
    }

    Vector2 RandomDirection()
    {
        // 8-way: H, V, and diagonals
        Vector2[] dirs = new Vector2[]
        {
            new Vector2(1,0),  new Vector2(-1,0),
            new Vector2(0,1),  new Vector2(0,-1),
            new Vector2(1,1),  new Vector2(-1,1),
            new Vector2(1,-1), new Vector2(-1,-1),
        };
        var d = dirs[_rng.Next(dirs.Length)];
        return d.normalized;
    }
}
