using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Manages target lock-on for the player.
/// Handles cycling targets, locking on, unlocking, and UI indicators.
/// </summary>
public class LockOnManager : MonoBehaviour
{
    #region Settings & References
    [Header("Lock-On Settings")]
    public Transform player;                 // Reference to player
    public float lockOnRadius = 12f;         // Search radius for targets
    public LayerMask targetLayer;            // LayerMask for targetable objects
    public string[] targetTags;              // Tags that define valid targets
    public NemuPlayerController nemuPlayerController; // Player controller for SFX & held block check
    #endregion

    #region Targeting State
    public List<Transform> targets = new List<Transform>(); // Current valid targets
    private int currentTargetIndex = 0;

    public Transform CurrentTarget => targets.Count > 0 ? targets[currentTargetIndex] : null;
    public bool isLockedOn;
    #endregion

    #region Input Actions
    private InputAction lockOnAction;
    private InputAction cycleLeftAction;
    private InputAction cycleRightAction;
    #endregion

    #region Unity Callbacks
    private void OnEnable()
    {
        var inputActions = InputManager.Instance.InputActions;

        lockOnAction = inputActions.Player.LockOn;
        lockOnAction.performed += OnLockOn;
        lockOnAction.Enable();

        cycleLeftAction = inputActions.Player.CycleLeft;
        cycleLeftAction.performed += OnCycleLeft;
        cycleLeftAction.Enable();

        cycleRightAction = inputActions.Player.CycleRight;
        cycleRightAction.performed += OnCycleRight;
        cycleRightAction.Enable();
    }

    private void OnDisable()
    {
        if (lockOnAction != null) lockOnAction.performed -= OnLockOn;
        lockOnAction?.Disable();

        if (cycleLeftAction != null) cycleLeftAction.performed -= OnCycleLeft;
        cycleLeftAction?.Disable();

        if (cycleRightAction != null) cycleRightAction.performed -= OnCycleRight;
        cycleRightAction?.Disable();
    }

    private void Update()
    {
        CleanDestroyedTargets();

        // Lock-on behavior
        bool shouldLockOn = lockOnAction.ReadValue<float>() > 0.5f;
        AbilityUIManager.AbilityInstance.UpdateVineLatch(CurrentTarget);

        if (shouldLockOn)
        {
            if (!isLockedOn && CurrentTarget != null)
            {
                isLockedOn = true;
                TurnOnTarget();
            }
        }
        else
        {
            if (isLockedOn)
            {
                isLockedOn = false;
                if (CurrentTarget != null)
                    TurnOffTarget();
                targets.Clear();
            }
        }
    }
    #endregion

    #region Input Callbacks
    private void OnLockOn(InputAction.CallbackContext ctx) => LockOnClosestTarget();
    private void OnCycleLeft(InputAction.CallbackContext ctx) => PreviousTarget();
    private void OnCycleRight(InputAction.CallbackContext ctx) => NextTarget();
    #endregion

    #region Target Management
    /// <summary>
    /// Rebuilds the list of valid targets within radius and layer/tags.
    /// </summary>
    private void RebuildTargets()
    {
        targets.Clear();

        if (player == null)
        {
            Debug.LogError("LockOnManager: player is not assigned.");
            return;
        }

        Collider[] hits = Physics.OverlapSphere(player.position, lockOnRadius, targetLayer);

        foreach (Collider hit in hits)
        {
            foreach (string tag in targetTags)
            {
                if (!hit.CompareTag(tag)) continue;

                Targetable t = hit.GetComponent<Targetable>();
                if (t == null || !t.isTargetable) continue;

                if (nemuPlayerController != null &&
                    nemuPlayerController.heldBlock != null &&
                    hit.transform == nemuPlayerController.heldBlock.transform)
                    continue;

                if (!targets.Contains(hit.transform))
                    targets.Add(hit.transform);
            }
        }

        SortTargetsByCameraCenter();
    }

    public void UpdateTargets() => RebuildTargets();

    private void SortTargetsByCameraCenter()
    {
        if (targets.Count == 0) return;

        Camera cam = Camera.main;
        targets.Sort((a, b) =>
        {
            Vector3 screenA = cam.WorldToViewportPoint(a.position);
            Vector3 screenB = cam.WorldToViewportPoint(b.position);
            float distA = Vector2.Distance(new Vector2(0.5f, 0.5f), new Vector2(screenA.x, screenA.y));
            float distB = Vector2.Distance(new Vector2(0.5f, 0.5f), new Vector2(screenB.x, screenB.y));
            return distA.CompareTo(distB);
        });

        currentTargetIndex = 0;
    }

    private void CleanDestroyedTargets()
    {
        targets.RemoveAll(t => t == null);

        if (targets.Count == 0)
        {
            currentTargetIndex = 0;
            isLockedOn = false;
        }
        else
        {
            currentTargetIndex = Mathf.Clamp(currentTargetIndex, 0, targets.Count - 1);
        }
    }
    #endregion

    #region Lock-On / Cycling
    public void LockOnClosestTarget()
    {
        if (CurrentTarget != null) TurnOffTarget();

        RebuildTargets();

        if (CurrentTarget != null)
        {
            isLockedOn = true;
            TurnOnTarget();
            PlayLockOnSfx();
        }
        else
        {
            isLockedOn = false;
        }
    }

    public void NextTarget()
    {
        if (targets.Count == 0) return;

        if (CurrentTarget != null) TurnOffTarget();

        currentTargetIndex = (currentTargetIndex + 1) % targets.Count;

        if (CurrentTarget != null)
        {
            TurnOnTarget();
            PlayLockOnSfx();
        }
    }

    public void PreviousTarget()
    {
        if (targets.Count == 0) return;

        if (CurrentTarget != null) TurnOffTarget();

        currentTargetIndex--;
        if (currentTargetIndex < 0) currentTargetIndex = targets.Count - 1;

        if (CurrentTarget != null)
        {
            TurnOnTarget();
            PlayLockOnSfx();
        }
    }

    public bool IsLockedOn() => isLockedOn;
    #endregion

    #region Target Utilities
    private void TurnOnTarget()
    {
        Targetable target = CurrentTarget?.GetComponent<Targetable>();
        if (target != null && target.canvas != null)
            target.canvas.SetActive(true);
    }

    private void TurnOffTarget()
    {
        Targetable target = CurrentTarget?.GetComponent<Targetable>();
        if (target != null && target.canvas != null)
            target.canvas.SetActive(false);
    }

    public void RemoveTarget(Transform t)
    {
        if (t == null) return;

        int idx = targets.IndexOf(t);
        if (idx >= 0)
        {
            Targetable target = t.GetComponent<Targetable>();
            if (target != null && target.canvas != null)
                target.canvas.SetActive(false);

            targets.RemoveAt(idx);
            EnsureCurrentIndexValid();
        }
    }

    public void AddTarget(Transform t)
    {
        if (t == null || targets.Contains(t)) return;

        Targetable target = t.GetComponent<Targetable>();
        if (target != null && target.isTargetable)
        {
            targets.Add(t);
            SortTargetsByCameraCenter();
        }
    }

    private void EnsureCurrentIndexValid()
    {
        if (targets.Count == 0) currentTargetIndex = 0;
        else currentTargetIndex = Mathf.Clamp(currentTargetIndex, 0, targets.Count - 1);
    }

    private void PlayLockOnSfx()
    {
        if (nemuPlayerController == null)
            Debug.LogError("LockOnManager: nemuPlayerController is NOT assigned.");
        else
            nemuPlayerController.PlayLockOnSfx();
    }
    #endregion
}
