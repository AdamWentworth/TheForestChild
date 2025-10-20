using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEditor.FilePathAttribute;

public class LockOnManager : MonoBehaviour
{
    [Header("Lock-On Settings")]
    public Transform player;                 // Reference to player
    public float lockOnRadius = 12f;         // Area to search for targets
    public LayerMask targetLayer;            // Layer for targetable objects
    public string[] targetTags;

    public List<Transform> targets = new List<Transform>();
    private int currentTargetIndex = 0;

    public Transform CurrentTarget => targets.Count > 0 ? targets[currentTargetIndex] : null;

    public bool isLockedOn;

    private InputActions inputActions;
    private InputAction lockOnAction;
    private InputAction cycleLeftAction;
    private InputAction cycleRightAction;

    private void Awake()
    {
        inputActions = new InputActions();
    }

    private void OnEnable()
    {
        lockOnAction = inputActions.Player.LockOn;
        lockOnAction.performed += ctx => LockOnClosestTarget(); 
        lockOnAction.Enable();

        cycleLeftAction = inputActions.Player.CycleLeft;
        cycleLeftAction.performed += ctx => PreviousTarget();
        cycleLeftAction.Enable();

        cycleRightAction = inputActions.Player.CycleRight;
        cycleRightAction.performed += ctx => NextTarget();
        cycleRightAction.Enable();
    }

    private void OnDisable()
    {
        lockOnAction.Disable();
        cycleLeftAction.Disable();
        cycleRightAction.Disable();
    }

    private void Update()
    {
        CleanDestroyedTargets();

        bool shouldLockOn = lockOnAction.ReadValue<float>() > 0.5f;

        if (shouldLockOn)
        {
            if (!isLockedOn)
                isLockedOn = true;

            Collider[] hits = Physics.OverlapSphere(player.position, lockOnRadius, targetLayer);

            foreach (string tag in targetTags)
            {
                foreach (Collider hit in hits)
                {
                    if (hit.CompareTag(tag) && !targets.Contains(hit.transform))
                    {
                        targets.Add(hit.transform);
                    }
                }
            }
            if (CurrentTarget != null)
            {
                DirtBlock db = CurrentTarget.GetComponent<DirtBlock>();
                if (db != null && db.canvas != null)
                    db.canvas.SetActive(true);
            }
        }
        else
        {
            isLockedOn = false;
            if (CurrentTarget != null)
            {
                DirtBlock db = CurrentTarget.GetComponent<DirtBlock>();
                if (db != null && db.canvas != null)
                    db.canvas.SetActive(false);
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
            DirtBlock db = CurrentTarget.GetComponent<DirtBlock>();
            if (db != null && db.canvas != null)
                db.canvas.SetActive(true);
        }
    }

    // Cycle to next target
    public void NextTarget()
    {
        if (targets.Count == 0) return;
        if (CurrentTarget != null)
        {
            DirtBlock db = CurrentTarget.GetComponent<DirtBlock>();
            if (db != null && db.canvas != null)
                db.canvas.SetActive(false);
        }
        currentTargetIndex = (currentTargetIndex + 1) % targets.Count;
        if (CurrentTarget != null)
        {
            DirtBlock db = CurrentTarget.GetComponent<DirtBlock>();
            if (db != null && db.canvas != null)
                db.canvas.SetActive(true);
        }
    }

    // Cycle to previous target
    public void PreviousTarget()
    {
        if (targets.Count == 0) return;
        if (CurrentTarget != null)
        {
            DirtBlock db = CurrentTarget.GetComponent<DirtBlock>();
            if (db != null && db.canvas != null)
                db.canvas.SetActive(false);
        }
        currentTargetIndex--;
        if (currentTargetIndex < 0) currentTargetIndex = targets.Count - 1;
        if (CurrentTarget != null)
        {
            DirtBlock db = CurrentTarget.GetComponent<DirtBlock>();
            if (db != null && db.canvas != null)
                db.canvas.SetActive(true);
        }
    }

    // Call when trigger is pressed
    public void LockOnClosestTarget()
    {
        if (CurrentTarget != null)
        {
            DirtBlock db = CurrentTarget.GetComponent<DirtBlock>();
            if (db != null && db.canvas != null)
                db.canvas.SetActive(false);
        }
        UpdateTargets();
        if (CurrentTarget != null)
        {
            DirtBlock db = CurrentTarget.GetComponent<DirtBlock>();
            if (db != null && db.canvas != null)
                db.canvas.SetActive(true);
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

}
