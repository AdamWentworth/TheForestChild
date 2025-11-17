using UnityEngine;

public class AltarCompletionManager : MonoBehaviour
{
    [Header("Altar Snappers")]
    public BlockSnap[] altars;   // drag your 4 altar objects here

    [Header("Object To Remove")]
    public GameObject objectToRemove;  // the door, barrier, etc.

    private bool removed = false;

    // Update is called once per frame
    private void Update()
    {
        if (removed) return;

        // Check if all altars have snapped blocks
        bool allFilled = true;

        foreach (BlockSnap altar in altars)
        {
            if (altar == null) continue;
            if (altar.snapped == false)   // NO block snapped
            {
                allFilled = false;
                break;
            }
        }

        if (allFilled)
        {
            removed = true;
            RemoveObject();
        }
    }

    private void RemoveObject()
    {
        if (objectToRemove != null)
        {
            Destroy(objectToRemove);
        }
    }
}
