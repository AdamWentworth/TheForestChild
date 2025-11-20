using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.Events;

public class GameplayDialogue : MonoBehaviour
{
    [TextArea]
    public string[] lines;

    [Header("UI")]
    public TMP_Text textBox;
    public TMP_Text speakerLabel;

    [Header("Speaker Setup")]
    [Tooltip("How many leading lines belong to Speaker A. Remaining lines belong to Speaker B.")]
    public int firstSpeakerLines = 1;

    public string speakerAName = "Player";
    public Color32 speakerAColor = Color.white;

    public string speakerBName = "NPC";
    public Color32 speakerBColor = Color.white;

    [Header("Timing")]
    public float charDelay = 0.03f;
    public float holdAfterLine = 1.0f;
    public bool clearBetweenLines = false;

    [Header("Behaviour")]
    [Tooltip("If true, dialogue starts automatically when this component is enabled.")]
    public bool playOnEnable = false;

    [Header("Events")]
    public UnityEvent onDialogueComplete;

    private Coroutine _dialogueRoutine;

    public bool IsPlaying => _dialogueRoutine != null;

    void OnEnable()
    {
        if (playOnEnable &&
            lines != null && lines.Length > 0 &&
            textBox != null)
        {
            PlayDialogue();
        }
    }

    /// <summary>
    /// Start the dialogue from the first line.
    /// </summary>
    public void PlayDialogue()
    {
        if (textBox == null)
        {
            Debug.LogError("GameplayDialogue: textBox is not assigned.");
            return;
        }

        if (lines == null || lines.Length == 0)
        {
            Debug.LogWarning("GameplayDialogue: no lines configured.");
            onDialogueComplete?.Invoke();
            return;
        }

        if (_dialogueRoutine != null)
            StopCoroutine(_dialogueRoutine);

        _dialogueRoutine = StartCoroutine(PlayLines());
    }

    /// <summary>
    /// Stop the dialogue immediately.
    /// </summary>
    public void StopDialogue()
    {
        if (_dialogueRoutine != null)
        {
            StopCoroutine(_dialogueRoutine);
            _dialogueRoutine = null;
        }
    }

    private IEnumerator PlayLines()
    {
        textBox.maxVisibleCharacters = 0;
        textBox.text = string.Empty;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];

            ApplySpeakerForLine(i);

            if (string.IsNullOrWhiteSpace(line))
            {
                if (clearBetweenLines)
                {
                    textBox.text = string.Empty;
                    textBox.maxVisibleCharacters = 0;
                }

                yield return new WaitForSeconds(holdAfterLine);
                continue;
            }

            yield return StartCoroutine(TypeLine(line));
            yield return new WaitForSeconds(holdAfterLine);

            if (clearBetweenLines)
            {
                textBox.text = string.Empty;
                textBox.maxVisibleCharacters = 0;
            }
        }

        _dialogueRoutine = null;
        onDialogueComplete?.Invoke();
    }

    private void ApplySpeakerForLine(int index)
    {
        if (textBox == null)
            return;

        bool isA = index < Mathf.Clamp(firstSpeakerLines, 0, lines.Length);

        if (isA)
        {
            textBox.color = speakerAColor;
            if (speakerLabel != null)
            {
                speakerLabel.text = speakerAName;
                speakerLabel.color = speakerAColor;
            }
        }
        else
        {
            textBox.color = speakerBColor;
            if (speakerLabel != null)
            {
                speakerLabel.text = speakerBName;
                speakerLabel.color = speakerBColor;
            }
        }
    }

    private IEnumerator TypeLine(string fullLine)
    {
        textBox.text = fullLine;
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
