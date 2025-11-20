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

    [Header("Input (Skip / Advance)")]
    [Tooltip("If false, input is ignored and dialogue plays automatically.")]
    public bool allowSkip = true;
    [Tooltip("Input Manager button name that should act like 'A' on gamepad / confirm.")]
    public string submitButtonName = "Submit";

    [Header("Events")]
    public UnityEvent onDialogueComplete;

    [Tooltip("Invoked with the line index whenever a new line begins.")]
    public UnityEvent<int> onLineStart;

    private Coroutine _dialogueRoutine;

    // skip/advance state
    private bool _lineFullyShown;      // true once current line text is fully visible
    private bool _skipTypingRequested; // first press while typing -> reveal instantly
    private bool _advanceRequested;    // press after line fully shown -> advance
    private bool _dialogueFinished;    // true after all lines complete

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

        _dialogueFinished = false;
        _lineFullyShown = false;
        _skipTypingRequested = false;
        _advanceRequested = false;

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

        _dialogueFinished = true;
        _lineFullyShown = false;
        _skipTypingRequested = false;
        _advanceRequested = false;
    }

    void Update()
    {
        if (!allowSkip || !IsPlaying || _dialogueFinished)
            return;

        if (IsAdvancePressed())
        {
            HandleAdvanceInput();
        }
    }

    bool IsAdvancePressed()
    {
        // Keyboard
        if (Input.GetKeyDown(KeyCode.Space))
            return true;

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

            // Blank / separator lines
            if (string.IsNullOrWhiteSpace(line))
            {
                if (clearBetweenLines)
                {
                    textBox.text = string.Empty;
                    textBox.maxVisibleCharacters = 0;
                }

                if (allowSkip)
                {
                    // treat as already "shown" so input advances
                    _lineFullyShown = true;
                    yield return StartCoroutine(WaitForAdvanceOrTimeout(holdAfterLine * 1.5f));
                }
                else
                {
                    yield return new WaitForSeconds(holdAfterLine * 1.5f);
                }

                continue;
            }

            // Type out line (can be short-circuited by _skipTypingRequested)
            yield return StartCoroutine(TypeLine(fullLine: line));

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
                textBox.text = string.Empty;
                textBox.maxVisibleCharacters = 0;
            }
        }

        _dialogueFinished = true;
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

        _lineFullyShown = false;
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
    private IEnumerator WaitForAdvanceOrTimeout(float timeoutSeconds)
    {
        _lineFullyShown = true;     // ensure subsequent presses mean "advance"
        _advanceRequested = false;  // clear any stale request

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
