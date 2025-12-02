using UnityEngine;
using System.Collections.Generic;

public class SkillManager : MonoBehaviour
{
    public static SkillManager SkillInstance { get; private set; }
    public bool resetOnStart = false;

    [Header("Abilities")]
    public List<AbilitySkill> abilitySkills;

    [Header("Consumables")]
    public List<ConsumableSkill> consumableSkills;

    private void Awake()
    {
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

    public void UnlockAbility(AbilitySkill skill)
    {
        skill.isUnlocked = true;
        SaveSkills();
    }

    public void UnlockConsumable(ConsumableSkill skill)
    {
        skill.isUnlocked = true;
        SaveSkills();
    }

    public void IncreaseMax(ConsumableSkill skill, int newMax)
    {
        skill.maxCount = newMax;
        SaveSkills();
    }

    public void SaveSkills()
    {
        foreach (var skill in abilitySkills)
        {
            PlayerPrefs.SetInt($"Skill_{skill.skillName}", skill.isUnlocked ? 1 : 0);
        }

        foreach (var skill in consumableSkills)
        {
            PlayerPrefs.SetInt($"Skill_{skill.itemName}_Unlocked", skill.isUnlocked ? 1 : 0);
            PlayerPrefs.SetInt($"Skill_{skill.itemName}_Count", skill.currentCount);
            PlayerPrefs.SetInt($"Skill_{skill.itemName}_Max", skill.maxCount);
        }

        PlayerPrefs.Save();
    }

    public void LoadSkills()
    {
        if (resetOnStart)
        {
            foreach (var skill in abilitySkills)
            {
                skill.isUnlocked = false;
            }
            foreach (var skill in consumableSkills)
            {
                skill.isUnlocked = false;
                skill.currentCount = 0;
                skill.maxCount = 5;
            }
        }
        else
        {
            foreach (var skill in abilitySkills)
            {
                skill.isUnlocked = PlayerPrefs.GetInt($"Skill_{skill.skillName}", skill.isUnlocked ? 1 : 0) == 1;
            }

            foreach (var skill in consumableSkills)
            {
                skill.isUnlocked = PlayerPrefs.GetInt($"Skill_{skill.itemName}_Unlocked", skill.isUnlocked ? 1 : 0) == 1;
                skill.currentCount = PlayerPrefs.GetInt($"Skill_{skill.itemName}_Count", skill.currentCount);
                skill.maxCount = PlayerPrefs.GetInt($"Skill_{skill.itemName}_Max", skill.maxCount);
            }
        }
    }
}

