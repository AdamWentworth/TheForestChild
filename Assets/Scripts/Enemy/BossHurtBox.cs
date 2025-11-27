using UnityEngine;

public class BossHurtBox : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("PureLight"))
        {
            Debug.Log("Boss hit by pure light!");
            SpiderBossController spiderBoss = GetComponentInParent<SpiderBossController>();
            if (spiderBoss != null)
            {
                spiderBoss.TakeDamage(1);
            }
        }
    }
}
