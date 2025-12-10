using UnityEngine;

[CreateAssetMenu(menuName = "Skills/Ability Skill")]
public class AbilitySkill : ScriptableObject
{
    [Header("Skill Info")]
    public string skillName;        // Display name for the ability
    public string description;      // Description shown in UI or menus
    public Sprite icon;             // Icon used in UI

    [Header("Runtime State")]
    public bool isUnlocked;         // Tracks if the player has access to this skill
}
