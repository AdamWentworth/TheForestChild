using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Singleton manager for player abilities and consumables.
/// Handles unlocking, saving, and loading skills via PlayerPrefs.
/// </summary>
public class SkillManager : MonoBehaviour
{
    public static SkillManager SkillInstance { get; private set; }

    [Header("Settings")]
    public bool resetOnStart = false;

    [Header("Abilities")]
    public List<AbilitySkill> abilitySkills;

    [Header("Consumables")]
    public List<ConsumableSkill> consumableSkills;

    private void Awake()
    {
        // Ensure singleton pattern
        if (SkillInstance == null)
        {
            SkillInstance = this;
            DontDestroyOnLoad(gameObject);
            LoadSkills();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    #region Ability & Consumable Management

    public void UnlockAbility(AbilitySkill skill)
    {
        if (skill == null) return;
        skill.isUnlocked = true;
        SaveSkills();
    }

    public void UnlockConsumable(ConsumableSkill skill)
    {
        if (skill == null) return;
        skill.isUnlocked = true;
        SaveSkills();
    }

    public void IncreaseMax(ConsumableSkill skill, int newMax)
    {
        if (skill == null) return;
        skill.maxCount = newMax;
        SaveSkills();
    }

    #endregion

    #region Save / Load

    public void SaveSkills()
    {
        // Save abilities
        foreach (var ability in abilitySkills)
        {
            PlayerPrefs.SetInt($"Skill_{ability.skillName}", ability.isUnlocked ? 1 : 0);
        }

        // Save consumables
        foreach (var item in consumableSkills)
        {
            PlayerPrefs.SetInt($"Skill_{item.itemName}_Unlocked", item.isUnlocked ? 1 : 0);
            PlayerPrefs.SetInt($"Skill_{item.itemName}_Count", item.currentCount);
            PlayerPrefs.SetInt($"Skill_{item.itemName}_Max", item.maxCount);
        }

        PlayerPrefs.Save();
    }

    public void LoadSkills()
    {
        if (resetOnStart)
        {
            ResetSkills();
        }
        else
        {
            LoadFromPlayerPrefs();
        }
    }

    private void ResetSkills()
    {
        foreach (var ability in abilitySkills)
        {
            ability.isUnlocked = false;
        }

        foreach (var item in consumableSkills)
        {
            item.isUnlocked = false;
            item.currentCount = 0;
            item.maxCount = 5;
        }
    }

    private void LoadFromPlayerPrefs()
    {
        // Load abilities
        foreach (var ability in abilitySkills)
        {
            ability.isUnlocked = PlayerPrefs.GetInt($"Skill_{ability.skillName}", ability.isUnlocked ? 1 : 0) == 1;
        }

        // Load consumables
        foreach (var item in consumableSkills)
        {
            item.isUnlocked = PlayerPrefs.GetInt($"Skill_{item.itemName}_Unlocked", item.isUnlocked ? 1 : 0) == 1;
            item.currentCount = PlayerPrefs.GetInt($"Skill_{item.itemName}_Count", item.currentCount);
            item.maxCount = PlayerPrefs.GetInt($"Skill_{item.itemName}_Max", item.maxCount);
        }
    }

    #endregion
}
