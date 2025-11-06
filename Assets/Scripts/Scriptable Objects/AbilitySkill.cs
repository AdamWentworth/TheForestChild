using UnityEngine;

[CreateAssetMenu(menuName = "Skills/Ability Skill")]
public class AbilitySkill : ScriptableObject
{
    public string skillName;
    public string description;
    public bool isUnlocked;   // runtime state
    public Sprite icon;
}
