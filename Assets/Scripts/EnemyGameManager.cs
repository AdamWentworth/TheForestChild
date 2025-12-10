using System.Collections.Generic;
using UnityEngine;

public class EnemyGameManager : MonoBehaviour
{
    public static EnemyGameManager Instance;

    [Header("All Enemy Groups in Scene")]
    public List<EnemyGroup> groups = new List<EnemyGroup>();

    private void Awake()
    {
        Instance = this;
    }

    public void RegisterGroup(EnemyGroup group)
    {
        if (!groups.Contains(group))
            groups.Add(group);
    }

    // Alert ONE group only
    public void AlertGroup(EnemyGroup group, Transform player)
    {
        if (group != null)
        {
            group.isAlerted = true;
            group.AlertGroup(player);
        }
    }

    // Optional: Alert ALL groups at once
    public void AlertAll(Transform player)
    {
        foreach (EnemyGroup group in groups)
            group.AlertGroup(player);
    }

    public void UpdateGroupState(EnemyGroup group)
    {
        bool anySeesPlayer = false;

        foreach (var enemy in group.enemies)
        {
            if (enemy.playerInSightRange)
            {
                anySeesPlayer = true;
                break;
            }
        }

        if (!anySeesPlayer && group.isAlerted)
        {
            // Group loses sight of the player
            group.isAlerted = false;

            foreach (var enemy in group.enemies)
            {
                enemy.foundPlayer = false;
                if (enemy.questionObject != null && !enemy.isPurified)
                    enemy.StartCoroutine(enemy.QuestionPlayer());
            }
        }
    }

}
