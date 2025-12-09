using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public class LockOnManager : MonoBehaviour
{
    [Header("Lock-On Settings")]
    public Transform player;                 // Reference to player
    public float lockOnRadius = 12f;         // Area to search for targets
    public LayerMask targetLayer;            // Layer for targetable objects
    public string[] targetTags;
    public NemuPlayerController nemuPlayerController;

    public List<Transform> targets = new List<Transform>();
    private int currentTargetIndex = 0;

    public Transform CurrentTarget => targets.Count > 0 ? targets[currentTargetIndex] : null;

    public bool isLockedOn;

    private InputAction lockOnAction;
    private InputAction cycleLeftAction;
    private InputAction cycleRightAction;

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
        if (lockOnAction != null)
            lockOnAction.performed -= OnLockOn;
        lockOnAction?.Disable();

        if (cycleLeftAction != null)
            cycleLeftAction.performed -= OnCycleLeft;
        cycleLeftAction?.Disable();

        if (cycleRightAction != null)
            cycleRightAction.performed -= OnCycleRight;
        cycleRightAction?.Disable();
    }

    // Named callbacks
    private void OnLockOn(InputAction.CallbackContext ctx)
    {
        LockOnClosestTarget();
    }

    private void OnCycleLeft(InputAction.CallbackContext ctx)
    {
        PreviousTarget();
    }

    private void OnCycleRight(InputAction.CallbackContext ctx)
    {
        NextTarget();
    }

    private void Update()
    {
        CleanDestroyedTargets();

        // Button value still used for "hold to stay locked" behaviour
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

    // -------- target building --------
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
                if (!hit.CompareTag(tag))
                    continue;

                Targetable t = hit.GetComponent<Targetable>();
                if (t == null || !t.isTargetable)
                    continue;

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

    // Call this to update the list of targets in the area
    public void UpdateTargets()
    {
        RebuildTargets();
    }

    // Picks the target closest to camera center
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

    // -------- cycling / locking --------

    // Cycle to next target
    public void NextTarget()
    {
        if (targets.Count == 0) return;

        if (CurrentTarget != null)
            TurnOffTarget();

        currentTargetIndex = (currentTargetIndex + 1) % targets.Count;

        if (CurrentTarget != null)
        {
            TurnOnTarget();
            PlayLockOnSfx();
        }
    }

    // Cycle to previous target
    public void PreviousTarget()
    {
        if (targets.Count == 0) return;

        if (CurrentTarget != null)
            TurnOffTarget();

        currentTargetIndex--;
        if (currentTargetIndex < 0) currentTargetIndex = targets.Count - 1;

        if (CurrentTarget != null)
        {
            TurnOnTarget();
            PlayLockOnSfx();
        }
    }

    // Call when trigger is pressed
    public void LockOnClosestTarget()
    {
        if (CurrentTarget != null)
            TurnOffTarget();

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

    public bool IsLockedOn() => isLockedOn;

    // -------- maintenance --------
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

    private void TurnOnTarget()
    {
        Targetable target = CurrentTarget != null ? CurrentTarget.GetComponent<Targetable>() : null;
        if (target != null && target.canvas != null)
            target.canvas.SetActive(true);
    }

    private void TurnOffTarget()
    {
        Targetable target = CurrentTarget != null ? CurrentTarget.GetComponent<Targetable>() : null;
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
            if (currentTargetIndex >= targets.Count) currentTargetIndex = Mathf.Max(0, targets.Count - 1);
        }
    }

    public void AddTarget(Transform t)
    {
        if (t == null) return;
        if (!targets.Contains(t))
        {
            Targetable target = t.GetComponent<Targetable>();
            if (target != null && target.isTargetable)
            {
                targets.Add(t);
            }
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
        {
            Debug.LogError("LockOnManager: nemuPlayerController is NOT assigned in the inspector.");
            return;
        }

        nemuPlayerController.PlayLockOnSfx();
    }
}
