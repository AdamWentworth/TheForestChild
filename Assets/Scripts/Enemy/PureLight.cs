using UnityEngine;

public class PureLight : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Boss"))
        {
            Debug.Log("Boss hit by pure light!");
            SpiderBossController spiderBoss = other.GetComponentInParent<SpiderBossController>();
            if (spiderBoss != null)
            {
                spiderBoss.TakeDamage(5);
                spiderBoss.Healthbar.UpdateHealthBar(spiderBoss.CurrentHealth, spiderBoss.MaxHealth);
            }
        }

        if (other.CompareTag("Enemy"))
        {
            Debug.Log("Enemy hit by pure light!");
            EnemyController enemy = other.GetComponentInParent<EnemyController>();
            if (enemy != null)
            {
                enemy.TakeDamage(5);
                enemy.Healthbar.UpdateHealthBar(enemy.CurrentHealth, enemy.MaxHealth);
            }
        }
    }
}
