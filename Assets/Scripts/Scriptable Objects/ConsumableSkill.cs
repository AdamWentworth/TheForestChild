using UnityEngine;

[CreateAssetMenu(fileName = "NewConsumableSkill", menuName = "Scriptable Objects/ConsumableSkill")]
public class ConsumableSkill : ScriptableObject
{
    [Header("Consumable Info")]
    public string itemName = "Consumable";
    public Sprite icon;
    public bool isUnlocked = false;

    [Header("Inventory Settings")]
    public int currentCount = 0;
    public int maxCount = 5;

    /// <summary>
    /// Adds a specified number of consumables to the inventory,
    /// unlocking the item if this is the first time it is acquired.
    /// Returns true if the inventory changed.
    /// </summary>
    public bool Add(int amount = 1)
    {
        if (!isUnlocked)
        {
            isUnlocked = true;
            AbilityUIManager.AbilityInstance.UpdateUI();
        }

        if (currentCount < maxCount)
        {
            currentCount = Mathf.Clamp(currentCount + amount, 0, maxCount);
            Debug.Log($"➕ {itemName}: {currentCount}/{maxCount}");
            AbilityUIManager.AbilityInstance.UpdateCount();
            return true;
        }

        Debug.Log($"⚠️ {itemName} inventory full ({currentCount}/{maxCount})");
        return false;
    }

    /// <summary>
    /// Adds a specified number of consumables to the inventory,
    /// unlocking the item if this is the first time it is acquired.
    /// Returns true if the inventory changed.
    /// </summary>
    public bool Use()
    {
        if (!isUnlocked)
        {
            Debug.LogWarning($"🔒 {itemName} not unlocked yet!");
            return false;
        }

        if (currentCount > 0)
        {
            currentCount--;
            AbilityUIManager.AbilityInstance.UpdateCount();
            Debug.Log($"💨 Used {itemName}. Remaining: {currentCount}/{maxCount}");
            return true;
        }
        
        Debug.Log($"❌ No {itemName}s left!");
        return false;
    }

    /// <summary>
    /// Sets the consumable count back to zero.
    /// Does not affect unlock state.
    /// </summary>
    public void ResetCount()
    {
        currentCount = 0;
        Debug.Log($"🔁 {itemName} count reset.");
    }

    /// <summary>
    /// Increases the maximum stack size for this consumable.
    /// Only applies if the new max is greater than the current one.
    /// </summary>
    public void IncreaseMax(int newMax)
    {
        if (newMax > maxCount)
        {
            maxCount = newMax;
            Debug.Log($"⬆️ {itemName} max increased to {maxCount}.");
        }
        else
        {
            Debug.Log($"⚠️ Tried to reduce {itemName} max from {maxCount} → {newMax}, ignored.");
        }
    }
}

