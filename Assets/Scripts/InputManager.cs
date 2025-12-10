using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Singleton that manages player input using the new Input System.
/// Ensures that input actions are initialized and persist across scenes.
/// </summary>
[DefaultExecutionOrder(-100)] // Ensures this runs before other scripts that may access input
public class InputManager : MonoBehaviour
{
    #region Singleton
    public static InputManager Instance { get; private set; }
    #endregion

    #region Input
    public InputActions InputActions { get; private set; } // Reference to the generated InputActions asset
    #endregion

    #region Unity Callbacks
    private void Awake()
    {
        // Ensure singleton pattern
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Initialize input actions
        InputActions = new InputActions();
        InputActions.Enable();
    }
    #endregion
}
