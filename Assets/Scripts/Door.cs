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
    public Switch linkedSwitch;

    private Vector3 closedLocalPos;
    private Vector3 finalTarget;

    private bool targetOpen = false; // desired state
    private bool isOpen = false;     // actual state when finished moving
    private float threshold = 0.01f; // distance to consider finished

    void Start()
    {
        closedLocalPos = transform.localPosition;

        // Compute the final target position based on the booleans
        finalTarget = closedLocalPos;
        if (up) finalTarget += Vector3.up * upDistance;
        else if (down) finalTarget += Vector3.down * upDistance;

        if (right) finalTarget += Vector3.forward * rightDistance;  // Z axis
        else if (left) finalTarget += Vector3.back * rightDistance; // Z axis
    }

    void Update()
    {
        // Check switch
        if (linkedSwitch != null)
        {
            // Door now opens only if the switch has triggered
            targetOpen = linkedSwitch.hasTriggered;
        }

        // Move towards the target position
        Vector3 targetPos = targetOpen ? finalTarget : closedLocalPos;
        transform.localPosition = Vector3.MoveTowards(transform.localPosition, targetPos, openSpeed * Time.deltaTime);

        // Update isOpen only when fully reached final position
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

    public void Open() => targetOpen = true;
    public void Close() => targetOpen = false;
}
