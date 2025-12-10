using UnityEngine;

/// <summary>
/// Marks a GameObject as targetable for lock-on or similar mechanics.
/// Can also hold a UI canvas reference for target indicators.
/// </summary>
public class Targetable : MonoBehaviour
{
    [Header("Targeting Settings")]
    [Tooltip("Whether this object can currently be targeted.")]
    public bool isTargetable = true;

    [Tooltip("Optional UI canvas (e.g., lock-on indicator).")]
    public GameObject canvas;

    /// <summary>
    /// Enable or disable targetability at runtime.
    /// </summary>
    /// <param name="value">True to make targetable, false to ignore.</param>
    public void SetTargetable(bool value)
    {
        isTargetable = value;

        // Optionally toggle canvas visibility when toggling targetable
        if (canvas != null)
        {
            canvas.SetActive(value);
        }
    }
}
