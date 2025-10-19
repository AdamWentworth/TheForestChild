using UnityEngine;

public class Switch : MonoBehaviour
{
    [Header("References")]
    [SerializeField] public TriggerDetector triggerDetector; // assign in Inspector
    [SerializeField] private Soil targetSoil;                 // soil to seed

    [Header("Switch Settings")]
    [SerializeField] private bool oneTimeUse = true;          // optional: only trigger once
    [SerializeField] public bool seedDirtOnContact = false;   // NEW: seed dirt block that lands on it

    public bool hasTriggered = false;

    void Update()
    {
        if (triggerDetector == null) return;

        // --- Activate when pressed ---
        if (triggerDetector.pressed && !hasTriggered)
        {
            if (targetSoil != null)
            {
                targetSoil.Seed();
                Debug.Log("SoilSwitch activated: Seeding soil!");
            }

            hasTriggered = true;
        }
        // --- Reset when released (if not one-time use) ---
        else if (!triggerDetector.pressed && !oneTimeUse && hasTriggered)
        {
            hasTriggered = false;
            Debug.Log("Switch reset — trigger released.");
        }
    }

    // --- New behavior: seed dirt blocks that land on it ---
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
