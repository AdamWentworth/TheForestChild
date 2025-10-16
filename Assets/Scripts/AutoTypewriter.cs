using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class AutoTypewriter : MonoBehaviour
{
    [TextArea] public string[] lines;
    public TMP_Text textBox;

    [Header("Speaker UI")]
    public TMP_Text speakerLabel;          // name tag (top-right of the frame)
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
    public bool reparentUnderFrame = false;       // OFF = leave hierarchy alone
    public bool configureRectTransform = false;   // OFF = leave RectTransform alone
    public Vector4 padding = new Vector4(240,160,40,40); // L,T,R,B (only used if configureRectTransform = true)

    [Header("Timing")]
    public float charDelay = 0.03f;
    public float holdAfterLine = 1.0f;
    public bool clearBetweenLines = false;

    [Header("Stability")]
    public bool preserveHorizontalCenter = false;

    void Awake()
    {
        if (textBox == null) { Debug.LogError("Assign textBox (TMP_Text)."); enabled = false; return; }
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

    // Also push to TMP Settings *static* fallback list so missing glyphs don't jump to Liberation
    // Older TMP exposes fallbackFontAssets as a static List<TMP_FontAsset> on TMP_Settings
    var globalFallbacks = TMP_Settings.fallbackFontAssets;  // <-- static access fixes CS0176
    if (globalFallbacks != null && fallbackFonts != null)
    {
        foreach (var f in fallbackFonts)
        {
            if (f == null) continue;
            if (!globalFallbacks.Contains(f))
                globalFallbacks.Insert(0, f); // prefer ours first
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
                if (frame == null) { Debug.LogError("Enable reparentUnderFrame requires 'frame' assigned."); enabled = false; return; }
            }
            tr.SetParent(frame, worldPositionStays: true);
        }

        if (configureRectTransform)
        {
            tr.anchorMin = new Vector2(0f, 0f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.pivot     = new Vector2(0f, 1f);
            tr.offsetMin = new Vector2(padding.x, padding.w);     // (L, B)
            tr.offsetMax = new Vector2(-padding.z, -padding.y);   // (-R, -T)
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

        StartCoroutine(PlayLines());
    }

    IEnumerator PlayLines()
    {
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];

            ApplySpeakerForLine(i);

            if (string.IsNullOrWhiteSpace(line) || line.Trim() == "—")
            {
                if (clearBetweenLines) { textBox.text = ""; textBox.maxVisibleCharacters = 0; }
                yield return new WaitForSeconds(holdAfterLine * 1.5f);
                continue;
            }

            yield return StartCoroutine(TypeLineStable(line));
            yield return new WaitForSeconds(holdAfterLine);

            if (clearBetweenLines)
            {
                textBox.text = "";
                textBox.maxVisibleCharacters = 0;
            }
        }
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

        for (int i = 1; i <= total; i++)
        {
            textBox.maxVisibleCharacters = i;
            yield return new WaitForSeconds(charDelay);
        }

        textBox.maxVisibleCharacters = total;
    }
}
