using UnityEngine;

public class BossHurtBox : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        SpiderBossController spiderBoss = GetComponentInParent<SpiderBossController>();
        if (other.CompareTag("PureLight"))
        {
            Debug.Log("Boss hit by pure light!");
            if (spiderBoss != null)
            {
                spiderBoss.isVulnerable = true;
            }
        }

        if (other.CompareTag("Seed"))
        {
            Debug.Log("Boss hit by seed!");
            if (spiderBoss != null && spiderBoss.isVulnerable)
            {
                spiderBoss.TakeDamage(1);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("PureLight"))
        {
            SpiderBossController spiderBoss = GetComponentInParent<SpiderBossController>();
            if (spiderBoss != null)
            {
                spiderBoss.isVulnerable = false;
            }
        }
    }
}
