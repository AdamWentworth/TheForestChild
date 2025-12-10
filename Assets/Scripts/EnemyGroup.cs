using System.Collections.Generic;
using UnityEngine;

public class EnemyGroup : MonoBehaviour
{
    [Header("Enemies Automatically Register")]
    public List<EnemyController> enemies = new List<EnemyController>();

    public bool isAlerted = false;

    private void Start()
    {
        // Register this group with the central game manager
        EnemyGameManager.Instance.RegisterGroup(this);
    }

    private void Update()
    {
        EnemyGameManager.Instance.UpdateGroupState(this);
    }

    public void RegisterEnemy(EnemyController enemy)
    {
        if (!enemies.Contains(enemy))
            enemies.Add(enemy);
    }

    public void AlertGroup(Transform player)
    {
        foreach (EnemyController enemy in enemies)
        {
            if (enemy != null && !enemy.isPurified)
            {
                enemy.OnGroupAlert(player);
            }
        }
    }
}
