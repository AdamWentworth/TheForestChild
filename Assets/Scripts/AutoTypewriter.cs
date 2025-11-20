using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.Events;
using UnityEngine.SceneManagement; // <-- added

public class AutoTypewriter : MonoBehaviour
{
    [TextArea] public string[] lines;
    public TMP_Text textBox;

    [Header("Speaker UI")]
    public TMP_Text speakerLabel; // name tag (top-right of the frame)
    [Tooltip("How many leading lines belong to Speaker A. Remaining lines belong to Speaker B.")]
    public int firstSpeakerLines = 5;

    [Header("Speaker A")]
    public string speakerAName = "Alice";
    public Color32 speakerAColor = new Color32(255, 235, 120, 255); // warm yellow-ish

    [Header("Speaker B")]
    public string speakerBName = "Bob";
    public Color32 speakerBColor = new Color32(130, 200, 255, 255); // cool blue-ish

    [Header("Fonts")]
    [Tooltip("TMP Font Asset for the main narration/dialog text (NOT the raw .ttf).")]
    public TMP_FontAsset narrationFont;
    [Tooltip("Optional: TMP Font Asset specifically for the speaker label. If null, uses narrationFont.")]
    public TMP_FontAsset speakerLabelFont;
    [Tooltip("Optional: Fallbacks used by both narration and label before TMP falls back to project defaults.")]
    public List<TMP_FontAsset> fallbackFonts = new List<TMP_FontAsset>();
    [Tooltip("If something else keeps overriding the font, enable this to re-apply each LateUpdate().")]
    public bool forceFontEveryFrame = false;

    [Header("Frame hookup (optional)")]
    public RectTransform frame; // only needed if you enable either toggle below

    [Header("Layout control")]
    public bool reparentUnderFrame = false; // OFF = leave hierarchy alone
    public bool configureRectTransform = false; // OFF = leave RectTransform alone
    public Vector4 padding = new Vector4(240,160,40,40); // L,T,R,B (only used if configureRectTransform = true)

    [Header("Timing")]
    public float charDelay = 0.03f;
    public float holdAfterLine = 1.0f;
    public bool clearBetweenLines = false;

    [Header("Stability")]
    public bool preserveHorizontalCenter = false;

    [Header("Integration (optional)")]
    [Tooltip("If true, invokes onLineStart when a new line begins.")]
    public bool emitSlideEvents = true;
    [Tooltip("Invoked with the line index whenever a new line begins.")]
    public UnityEvent<int> onLineStart;

    [Header("After Narration")]
    [Tooltip("Automatically load another scene when narration completes.")]
    public bool autoLoadNextScene = true;
    [Tooltip("Scene name to load after narration (must be in Build Settings).")]
    public string nextSceneName = "Treehub";
    [Tooltip("Delay before loading the next scene, to allow last crossfade/music tail.")]
    public float loadNextSceneDelay = 0.75f;
    [Tooltip("Invoked when narration fully completes (before scene load).")]
    public UnityEvent onNarrationComplete;

    // === NEW: Skip / advance input ===
    [Header("Input (Skip / Advance)")]
    [Tooltip("If false, input is ignored and narration plays automatically.")]
    public bool allowSkip = true;
    [Tooltip("Input Manager button name that should act like 'A' on gamepad / confirm.")]
    public string submitButtonName = "Submit";

    bool _lineFullyShown;        // true once current line text is fully visible
    bool _skipTypingRequested;   // first press: reveal instantly
    bool _advanceRequested;      // second press: advance to next line / slide
    bool _narrationFinished;     // ignore input after all lines are done

    void Awake()
    {
        if (textBox == null)
        {
            Debug.LogError("Assign textBox (TMP_Text).");
            enabled = false;
            return;
        }
        ApplyFonts(); // early
    }

    void OnEnable()
    {
        ApplyFonts(); // ensure after enable
    }

    void LateUpdate()
    {
        if (forceFontEveryFrame)
        {
            if (narrationFont && textBox.font != narrationFont) ApplyFonts();
            if (speakerLabel && speakerLabelFont && speakerLabel.font != speakerLabelFont) ApplyFonts();
        }
    }

    // === NEW: Input polling ===
    void Update()
    {
        if (!allowSkip || _narrationFinished) return;

        if (IsAdvancePressed())
        {
            HandleAdvanceInput();
        }
    }

    bool IsAdvancePressed()
    {
        // Keyboard
        if (Input.GetKeyDown(KeyCode.Space)) return true;

        // Gamepad / "A" via Input Manager mapping
        if (!string.IsNullOrEmpty(submitButtonName) && Input.GetButtonDown(submitButtonName))
            return true;

        return false;
    }

    void HandleAdvanceInput()
    {
        // First press while text is still being typed -> reveal whole line.
        // Second press (when line already fully shown) -> advance to next line.
        if (!_lineFullyShown)
        {
            _skipTypingRequested = true;
        }
        else
        {
            _advanceRequested = true;
        }
    }

    void ApplyFonts()
    {
        // Helper to add unique fallbacks to a font asset's fallback table
        void AddFallbacksTo(TMP_FontAsset target)
        {
            if (target == null || fallbackFonts == null) return;
            var table = target.fallbackFontAssetTable;
            if (table == null) return;
            foreach (var f in fallbackFonts)
            {
                if (f == null) continue;
                if (!table.Contains(f)) table.Add(f);
            }
        }

        var globalFallbacks = TMP_Settings.fallbackFontAssets;
        if (globalFallbacks != null && fallbackFonts != null)
        {
            foreach (var f in fallbackFonts)
            {
                if (f == null) continue;
                if (!globalFallbacks.Contains(f)) globalFallbacks.Insert(0, f); // <-- fixed here
            }
        }

        if (narrationFont)
        {
            textBox.font = narrationFont;
            textBox.fontSharedMaterial = narrationFont.material;
            textBox.fontMaterial = narrationFont.material;
            AddFallbacksTo(narrationFont);
        }

        if (speakerLabel)
        {
            var labelAsset = speakerLabelFont ? speakerLabelFont : narrationFont;
            if (labelAsset)
            {
                speakerLabel.font = labelAsset;
                speakerLabel.fontSharedMaterial = labelAsset.material;
                speakerLabel.fontMaterial = labelAsset.material;
                AddFallbacksTo(labelAsset);
            }
        }
    }

    void Start()
    {
        var tr = textBox.rectTransform;

        if (reparentUnderFrame)
        {
            if (frame == null)
            {
                var canvas = textBox.GetComponentInParent<Canvas>();
                if (canvas != null)
                {
                    var t = canvas.transform.Find("TextFrame");
                    if (t != null) frame = t as RectTransform;
                }
                if (frame == null)
                {
                    Debug.LogError("Enable reparentUnderFrame requires 'frame' assigned.");
                    enabled = false;
                    return;
                }
            }
            tr.SetParent(frame, worldPositionStays: true);
        }

        if (configureRectTransform)
        {
            tr.anchorMin = new Vector2(0f, 0f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.pivot = new Vector2(0f, 1f);
            tr.offsetMin = new Vector2(padding.x, padding.w); // (L, B)
            tr.offsetMax = new Vector2(-padding.z, -padding.y); // (-R, -T)
            tr.anchoredPosition = Vector2.zero;
            tr.localScale = Vector3.one;
        }

        textBox.alignment = preserveHorizontalCenter ? TextAlignmentOptions.Top : TextAlignmentOptions.TopLeft;
        textBox.enableAutoSizing = false;
        #if UNITY_2023_1_OR_NEWER
        textBox.textWrappingMode = TextWrappingModes.Normal;
        #else
        textBox.enableWordWrapping = true;
        #endif
        textBox.maxVisibleCharacters = 0;
        textBox.text = "";

        _lineFullyShown      = false;
        _skipTypingRequested = false;
        _advanceRequested    = false;
        _narrationFinished   = false;

        StartCoroutine(PlayLines());
    }

    IEnumerator PlayLines()
    {
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];

            ApplySpeakerForLine(i);

            if (emitSlideEvents) onLineStart?.Invoke(i);

            // Blank / separator line handling
            if (string.IsNullOrWhiteSpace(line) || line.Trim() == "—")
            {
                if (clearBetweenLines)
                {
                    textBox.text = "";
                    textBox.maxVisibleCharacters = 0;
                }

                // Allow impatient players to skip this pause too
                if (allowSkip)
                {
                    _lineFullyShown = true; // treat as already "shown"
                    yield return StartCoroutine(WaitForAdvanceOrTimeout(holdAfterLine * 1.5f));
                }
                else
                {
                    yield return new WaitForSeconds(holdAfterLine * 1.5f);
                }

                continue;
            }

            // Type out line (can be short-circuited by _skipTypingRequested)
            yield return StartCoroutine(TypeLineStable(line));

            // After the line is fully visible: wait either for timeout or a second press.
            if (allowSkip)
            {
                yield return StartCoroutine(WaitForAdvanceOrTimeout(holdAfterLine));
            }
            else
            {
                yield return new WaitForSeconds(holdAfterLine);
            }

            if (clearBetweenLines)
            {
                textBox.text = "";
                textBox.maxVisibleCharacters = 0;
            }
        }

        // ======= END OF NARRATION =======
        _narrationFinished = true;

        onNarrationComplete?.Invoke();

        if (autoLoadNextScene && !string.IsNullOrEmpty(nextSceneName))
        {
            if (loadNextSceneDelay > 0f)
                yield return new WaitForSeconds(loadNextSceneDelay);

            // Avoid double-load if someone also hooked the event to load
            if (!IsCurrentScene(nextSceneName))
            {
                SceneManager.LoadScene(nextSceneName);
            }
        }
    }

    static bool IsCurrentScene(string sceneName)
    {
        var active = SceneManager.GetActiveScene();
        return active.IsValid() && active.name == sceneName;
    }

    void ApplySpeakerForLine(int lineIndex)
    {
        bool isA = lineIndex < Mathf.Clamp(firstSpeakerLines, 0, lines.Length);
        if (isA)
        {
            textBox.color = speakerAColor;
            if (speakerLabel) speakerLabel.text = speakerAName;
            if (speakerLabel) speakerLabel.color = speakerAColor;
        }
        else
        {
            textBox.color = speakerBColor;
            if (speakerLabel) speakerLabel.text = speakerBName;
            if (speakerLabel) speakerLabel.color = speakerBColor;
        }
    }

    IEnumerator TypeLineStable(string full)
    {
        textBox.text = full;
        textBox.ForceMeshUpdate();
        int total = textBox.textInfo.characterCount;
        textBox.maxVisibleCharacters = 0;

        _lineFullyShown      = false;
        _skipTypingRequested = false;

        for (int i = 1; i <= total; i++)
        {
            if (_skipTypingRequested)
            {
                // Immediately reveal the rest of the line
                break;
            }

            textBox.maxVisibleCharacters = i;
            yield return new WaitForSeconds(charDelay);
        }

        textBox.maxVisibleCharacters = total;
        _lineFullyShown = true; // from this point, presses advance to the next line
    }

    // Waits for either timeout or an advance press after the line is fully visible.
    IEnumerator WaitForAdvanceOrTimeout(float timeoutSeconds)
    {
        _lineFullyShown = true;    // make sure subsequent presses mean "advance"
        _advanceRequested = false; // consume any stale request

        float t = 0f;
        while (t < timeoutSeconds && !_advanceRequested)
        {
            t += Time.deltaTime;
            yield return null;
        }

        // consume the advance request so next line starts clean
        _advanceRequested = false;
        _lineFullyShown = false;
    }
}
