using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.Events;

public class GameplayDialogue : MonoBehaviour
{
    // --------- RUNTIME CONTENT (per interaction, not edited in Inspector) ---------

    private string[] lines;

    // Per-interaction runtime data (set by Configure)
    private string currentNpcName = "NPC";
    private int currentFirstSpeakerLines = 1;

    // --------- SHARED UI / DEFAULTS (same for all interactables) ---------

    [Header("UI (same for all NPCs)")]
    public TMP_Text textBox;
    public TMP_Text speakerLabel;

    [Header("Speaker Defaults (same for all NPCs)")]
    [Tooltip("Default player name shown when it's Speaker A's turn.")]
    public string speakerAName = "Player";
    public Color32 speakerAColor = Color.white;

    [Tooltip("Default color used for ALL NPC lines, unless you extend this later.")]
    public Color32 speakerBColor = Color.white;

    [Header("Timing (same for all NPCs)")]
    public float charDelay = 0.03f;
    public float holdAfterLine = 1.0f;
    public bool clearBetweenLines = false;

    [Header("Events")]
    public UnityEvent onDialogueComplete;

    [Tooltip("Invoked with the line index whenever a new line begins.")]
    public UnityEvent<int> onLineStart;

    private Coroutine _dialogueRoutine;

    public bool IsPlaying => _dialogueRoutine != null;

    /// <summary>
    /// Called by InteractableObject before PlayDialogue().
    /// Only per-NPC, per-interaction data goes here.
    /// </summary>
    public void Configure(string[] newLines, string npcName, int firstSpeakerCount)
    {
        lines = newLines;
        currentNpcName = string.IsNullOrEmpty(npcName) ? "NPC" : npcName;
        currentFirstSpeakerLines = Mathf.Max(0, firstSpeakerCount);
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

            // Notify listeners that a new line is starting
            onLineStart?.Invoke(i);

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

        bool isPlayerLine = index < Mathf.Clamp(currentFirstSpeakerLines, 0, lines.Length);

        if (isPlayerLine)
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
                speakerLabel.text = currentNpcName;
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
