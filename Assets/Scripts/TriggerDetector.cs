using UnityEngine;

public class TriggerDetector : MonoBehaviour
{
    // Public flag to indicate whether the trigger is currently being pressed.
    // Other scripts can read this to know if something is inside the trigger.
    public bool pressed = false;

    // Called automatically by Unity when another collider first enters
    // this object's trigger collider.
    private void OnTriggerEnter(Collider other)
    {
        // Set the flag to true when something enters the trigger.
        pressed = true;
    }

    // Called when a collider exits this object's trigger collider.
    void OnTriggerExit(Collider other)
    {
        // Reset the flag when the object leaves the trigger.
        pressed = false;
    }
}
