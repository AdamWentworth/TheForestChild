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
    private void OnLockOn(UnityEngine.InputSystem.InputAction.CallbackContext ctx)
    {
        LockOnClosestTarget();
    }

    private void OnCycleLeft(UnityEngine.InputSystem.InputAction.CallbackContext ctx)
    {
        PreviousTarget();
    }

    private void OnCycleRight(UnityEngine.InputSystem.InputAction.CallbackContext ctx)
    {
        NextTarget();
    }

    private void Update()
    {
        CleanDestroyedTargets();

        bool shouldLockOn = lockOnAction.ReadValue<float>() > 0.5f;

        AbilityUIManager.AbilityInstance.UpdateVineLatch(CurrentTarget);

        if (shouldLockOn)
        {
            if (!isLockedOn)
                isLockedOn = true;

            Collider[] hits = Physics.OverlapSphere(player.position, lockOnRadius, targetLayer);

            for (int i = targets.Count - 1; i >= 0; i--)
            {
                Transform t = targets[i];
                if (t == null 
                    || Vector3.Distance(player.position, t.position) > lockOnRadius
                    || (nemuPlayerController != null && nemuPlayerController.heldBlock != null && t == nemuPlayerController.heldBlock.transform))
                {
                    if (currentTargetIndex == i)
                    {
                        TurnOffTarget();
                    }
                    targets.RemoveAt(i);
                    if (currentTargetIndex == i)
                    { 
                        currentTargetIndex = 0;
                    }

                }
            }

            foreach (string tag in targetTags)
            {
                foreach (Collider hit in hits)
                {
                    if (hit.CompareTag(tag) 
                        && !targets.Contains(hit.transform) 
                        && hit.GetComponent<Targetable>() 
                        && hit.GetComponent<Targetable>().isTargetable 
                        && nemuPlayerController != null 
                        && nemuPlayerController.heldBlock == null)
                    {
                        targets.Add(hit.transform);
                    }
                }
            }
            if (CurrentTarget != null)
            {
                TurnOnTarget();
            }

            
        }
        else
        {
            isLockedOn = false;
            if (CurrentTarget != null)
            {
                TurnOffTarget();
            }
            targets.Clear();
        }
    }

    // Call this to update the list of targets in the area
    public void UpdateTargets()
    {
        targets.Clear();
        SortTargetsByCameraCenter();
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
        if (CurrentTarget != null)
        {
            TurnOnTarget();
        }
    }

    // Cycle to next target
    public void NextTarget()
    {
        if (targets.Count == 0) return;
        if (CurrentTarget != null)
        {
            TurnOffTarget();
        }
        currentTargetIndex = (currentTargetIndex + 1) % targets.Count;
        if (CurrentTarget != null)
        {
            TurnOnTarget();
        }
    }

    // Cycle to previous target
    public void PreviousTarget()
    {
        if (targets.Count == 0) return;
        if (CurrentTarget != null)
        {
            TurnOffTarget();
        }
        currentTargetIndex--;
        if (currentTargetIndex < 0) currentTargetIndex = targets.Count - 1;
        if (CurrentTarget != null)
        {
            TurnOnTarget();
        }
    }

    // Call when trigger is pressed
    public void LockOnClosestTarget()
    {
        if (CurrentTarget != null)
        {
            TurnOffTarget();
        }
        UpdateTargets();
        if (CurrentTarget != null)
        {
            TurnOnTarget();
        }
    }

    public bool IsLockedOn() => isLockedOn;

    private void CleanDestroyedTargets()
    {
        // Remove any targets that have been destroyed
        targets.RemoveAll(t => t == null);

        // Clamp currentTargetIndex so it doesn't go out of bounds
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
        Targetable target = CurrentTarget.GetComponent<Targetable>();
        if (target != null && target.canvas != null)
            target.canvas.SetActive(true);
    }

    private void TurnOffTarget()
    {
        Targetable target = CurrentTarget.GetComponent<Targetable>();
        if (target != null && target.canvas != null)
            target.canvas.SetActive(false);
    }

    public void RemoveTarget(Transform t)
    {
        if (t == null) return;
        int idx = targets.IndexOf(t);
        if (idx >= 0)
        {
            if (t.GetComponent<Targetable>() != null && t.GetComponent<Targetable>().canvas != null)
                t.GetComponent<Targetable>().canvas.SetActive(false);
            targets.RemoveAt(idx);
            // adjust currentTargetIndex
            if (currentTargetIndex >= targets.Count) currentTargetIndex = Mathf.Max(0, targets.Count - 1);
        }
    }

    public void AddTarget(Transform t)
    {
        if (t == null) return;
        if (!targets.Contains(t))
        {
            if (t.CompareTag(tag) && !targets.Contains(t) && t.GetComponent<Targetable>() && t.GetComponent<Targetable>().isTargetable)
            {
                targets.Add(t);
            }
            // keep order? optionally resort by camera center:
            SortTargetsByCameraCenter();
        }
    }

    // Ensure currentTargetIndex valid after list changes
    private void EnsureCurrentIndexValid()
    {
        if (targets.Count == 0) currentTargetIndex = 0;
        else currentTargetIndex = Mathf.Clamp(currentTargetIndex, 0, targets.Count - 1);
    }

}
