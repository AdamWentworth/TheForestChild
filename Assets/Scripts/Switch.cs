using UnityEngine;

public class Switch : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TriggerDetector triggerDetector; // assign in Inspector
    [SerializeField] private Soil targetSoil;                 // soil to seed

    [Header("Switch Settings")]
    [SerializeField] private bool oneTimeUse = true;          // optional: only trigger once

    private bool hasTriggered = false;

    void Update()
    {
        // If trigger is pressed and not yet activated
        if (triggerDetector != null && triggerDetector.pressed && !hasTriggered)
        {
            if (targetSoil != null)
            {
                targetSoil.Seed();
                Debug.Log("SoilSwitch activated: Seeding soil!");
            }

            if (oneTimeUse)
                hasTriggered = true;
        }
    }
}
