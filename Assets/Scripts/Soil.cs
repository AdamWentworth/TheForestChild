using UnityEngine;
using System.Collections;

public class Soil : MonoBehaviour
{
    [Header("Growth Prefabs")]
    public GameObject beanStalkPrefab;
    public GameObject launchFlowerPrefab;
    public GameObject leafPlatformPrefab;

    [Header("Growth Settings")]
    public float growthDuration = 3f;   // How long it takes to grow
    public float maxHeight = 5f;        // Height that determines flower vs platform
    public float growthSpeed = 2f;      // Speed of scale increase
    public float flowerHeight = 3f;
    public float launchForce = 15f;

    [SerializeField] private bool seeded = false;

    public void Seed()
    {
        if (seeded) return;
        seeded = true;
        StartCoroutine(GrowStalk());
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Seed"))
        {
            Seed();
        }
    }

    private IEnumerator GrowStalk()
    {
        // Create stalk at soil position
        GameObject stalk = Instantiate(beanStalkPrefab, transform.position, Quaternion.identity);

        Vector3 startScale = new Vector3(0.2f, 0f, 0.2f);
        Vector3 targetScale = new Vector3(0.2f, maxHeight, 0.2f);

        stalk.transform.localScale = startScale;

        // Grow the stalk gradually
        float elapsed = 0f;
        while (elapsed < growthDuration)
        {
            float t = elapsed / growthDuration;
            stalk.transform.localScale = Vector3.Lerp(startScale, targetScale, t);
            elapsed += Time.deltaTime * growthSpeed;
            yield return null;
        }

        stalk.transform.localScale = targetScale;

        // Grow something on top
        Vector3 topPosition = stalk.transform.position + Vector3.up * targetScale.y*2;

        if (maxHeight > flowerHeight)
        {
            // Grow a flower
            GameObject flowerObj = Instantiate(launchFlowerPrefab, topPosition, Quaternion.identity);
            LaunchFlower flower = flowerObj.GetComponent<LaunchFlower>();
            if (launchForce != null)
            {
                flower.launchForce = launchForce;
            }
        }
        else
        {
            // Grow a small leaf platform
            Instantiate(leafPlatformPrefab, topPosition, Quaternion.identity);
        }
    }
}
