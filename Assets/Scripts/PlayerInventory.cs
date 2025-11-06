using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    [Header("Inventory Data")]
    public FireSeedData fireSeedData;

    private void Start()
    {
        if (fireSeedData == null)
            Debug.LogWarning("⚠️ FireSeedData not assigned in PlayerInventory!");
    }

    public bool CollectFireSeed()
    {
        return fireSeedData.AddSeed();
    }

    public bool TryUseFireSeed()
    {
        return fireSeedData.UseSeed();
    }
}
