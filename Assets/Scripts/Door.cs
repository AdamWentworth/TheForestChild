using UnityEngine;

public class Door : MonoBehaviour
{
    [Header("Door Directions")]
    public bool up;
    public bool down;
    public bool left;
    public bool right;

    [Header("Door Settings")]
    public float openSpeed = 2f;
    public float upDistance = 3f;
    public float rightDistance = 3f;
    public Switch linkedSwitch;         // Door opens when this switch is triggered

    private Vector3 closedLocalPos;     // Original position
    private Vector3 finalTarget;        // Fully opened position

    private bool targetOpen = false; // Desired state (open/closed)
    private bool isOpen = false;     // Tracks when motion finishes
    private float threshold = 0.01f; // Distance within which door is "settled"

    void Start()
    {
        closedLocalPos = transform.localPosition;

        // === Determine the opened target position ===
        finalTarget = closedLocalPos;

        // Vertical movement
        if (up) finalTarget += Vector3.up * upDistance;
        else if (down) finalTarget += Vector3.down * upDistance;

        // Horizontal movement (Z-axis)
        if (right) finalTarget += Vector3.forward * rightDistance;  // Z axis
        else if (left) finalTarget += Vector3.back * rightDistance; // Z axis
    }

    void Update()
    {
        // === Update target state based on linked switch ===
        if (linkedSwitch != null)
        {
            targetOpen = linkedSwitch.hasTriggered;
        }

        // === Choose open/close target ===
        Vector3 targetPos = targetOpen ? finalTarget : closedLocalPos;

        // Move the door smoothly
        transform.localPosition = Vector3.MoveTowards(
            transform.localPosition,
            targetPos,
            openSpeed * Time.deltaTime
        );

        // === Detect fully open / fully closed ===
        if (!isOpen && targetOpen && Vector3.Distance(transform.localPosition, finalTarget) < threshold)
        {
            isOpen = true;
            Debug.Log("Door fully opened!");
        }
        else if (isOpen && !targetOpen && Vector3.Distance(transform.localPosition, closedLocalPos) < threshold)
        {
            isOpen = false;
            Debug.Log("Door fully closed!");
        }
    }

    // Optional manual controls:
    public void Open() => targetOpen = true;
    public void Close() => targetOpen = false;
}
