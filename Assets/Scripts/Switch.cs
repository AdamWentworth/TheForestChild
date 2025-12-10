using UnityEngine;

public class Switch : MonoBehaviour
{
    [Header("References")]
    [SerializeField] public TriggerDetector triggerDetector; // Detects whether something is pressing the switch
    [SerializeField] private Soil targetSoil;                 // Soil object to activate (Seed)

    [Header("Switch Settings")]
    [SerializeField] private bool oneTimeUse = true;          // If true: switch activates only once
    [SerializeField] public bool seedDirtOnContact = false;   // If true: seeds DirtBlocks that land on the switch

    public bool hasTriggered = false;                         // Tracks if switch has already been activated

    void Update()
    {
        if (triggerDetector == null) return; // Safety check

        // --- Activate when something is pressing the switch ---
        if (triggerDetector.pressed && !hasTriggered)
        {
            if (targetSoil != null)
            {
                targetSoil.Seed();
                Debug.Log("SoilSwitch activated: Seeding soil!");
            }

            hasTriggered = true;
        }
        // --- Reset if released (only if NOT one-time use) ---
        else if (!triggerDetector.pressed && !oneTimeUse && hasTriggered)
        {
            hasTriggered = false;
            Debug.Log("Switch reset — trigger released.");
        }
    }

    // --- Optional behavior: seed DirtBlock that touches the switch ---
    private void OnTriggerEnter(Collider other)
    {
        if (!seedDirtOnContact) return;

        DirtBlock dirt = other.GetComponent<DirtBlock>();
        if (dirt != null && !dirt.seeded)
        {
            dirt.Seed();
            Debug.Log($"Switch: seeded {dirt.name} on contact!");
        }
    }
}
