using UnityEngine;

[CreateAssetMenu(fileName = "FireSeedData", menuName = "Scriptable Objects/FireSeedData")]
public class FireSeedData : ScriptableObject
{
    [Header("Fire Seed Inventory")]
    public int fireSeedCount = 0;
    public int max = 5;

    public bool AddSeed(int amount = 1)
    {
        if (fireSeedCount < max)
        {
            fireSeedCount += amount;
            Debug.Log($"🔥 Fire Seeds: {fireSeedCount}");
            return true;
        }
        else
        {
            return false;
        }
    }

    public bool UseSeed()
    {
        if (fireSeedCount > 0)
        {
            fireSeedCount--;
            Debug.Log($"💨 Used Fire Seed. Remaining: {fireSeedCount}");
            return true;
        }
        return false;
    }

    public void ResetSeeds()
    {
        fireSeedCount = 0;
    }
}
