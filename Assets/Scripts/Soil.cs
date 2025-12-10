using UnityEngine;
using System.Collections;

public class Soil : MonoBehaviour
{
    [Header("Growth Prefabs")]
    public GameObject beanStalkPrefab;      // Prefab for the growing stalk
    public GameObject launchFlowerPrefab;   // Prefab for the launch flower
    public GameObject leafPlatformPrefab;   // Prefab for the small platform

    [Header("Growth Settings")]
    public float growthDuration = 3f;   // Duration of the stalk growth animation
    public float maxHeight = 5f;        // Final height of the stalk
    public float growthSpeed = 2f;      // Speed multiplier for growth
    public float flowerHeight = 3f;     // Height threshold to decide flower vs platform
    public float launchForce = 15f;     // Force applied by the launch flower

    [SerializeField] private bool seeded = false; // Has this soil already been used?

    // Called when something attempts to seed this soil
    public void Seed()
    {
        if (seeded) return;  // Prevent double growth
        seeded = true;
        StartCoroutine(GrowStalk());
    }

    // Seeds can trigger the soil automatically
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Seed"))
        {
            Seed();
        }
    }

    // Handles the growth animation and spawning of the top object
    private IEnumerator GrowStalk()
    {
        // Create stalk at soil position
        GameObject stalk = Instantiate(beanStalkPrefab, transform.position, Quaternion.identity);

        // Starting and final scale values
        Vector3 startScale = new Vector3(0.2f, 0f, 0.2f);
        Vector3 targetScale = new Vector3(0.2f, maxHeight, 0.2f);

        stalk.transform.localScale = startScale;

        // ------------------------------
        // Grow the stalk gradually
        // ------------------------------
        float elapsed = 0f;
        while (elapsed < growthDuration)
        {
            float t = elapsed / growthDuration;
            stalk.transform.localScale = Vector3.Lerp(startScale, targetScale, t);
            elapsed += Time.deltaTime * growthSpeed;
            yield return null;
        }

        // Ensure final scale is exact
        stalk.transform.localScale = targetScale;

        // ------------------------------
        // Spawn object at top of stalk
        // ------------------------------
        Vector3 topPosition = stalk.transform.position + Vector3.up * targetScale.y*2;

        if (maxHeight > flowerHeight)
        {
            // Spawn launch flower
            GameObject flowerObj = Instantiate(launchFlowerPrefab, topPosition, Quaternion.identity);
            LaunchFlower flower = flowerObj.GetComponent<LaunchFlower>();

            // Apply launch force
            if (launchForce != 0f)
            {
                flower.launchForce = launchForce;
            }
        }
        else
        {
            // Spawn leaf platform
            Instantiate(leafPlatformPrefab, topPosition, Quaternion.identity);
        }
    }
}
