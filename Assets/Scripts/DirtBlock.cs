using UnityEngine;

public class DirtBlock : MonoBehaviour
{
    private BlockDetector detector;

    private void Awake()
    {
        detector = GetComponent<BlockDetector>();
        detector.SetTargetTag("Dirt");
    }

    private void OnTriggerEnter(Collider other)
    {
        Waterway water = other.GetComponent<Waterway>();
        if (water != null)
        {
            // Check if this dirt block is above the waterway
            if (transform.position.y > other.transform.position.y)
            {
                water.BlockWithDirt();
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        Waterway water = other.GetComponent<Waterway>();
        if (water != null)
        {
            water.ResetToWater();
        }
    }

    private void Update()
    {
        detector.ForEachNearbyBlock(block =>
        {
            // Example logic: highlight nearby DirtBlocks
            Debug.Log($"{name} sees another dirt block: {block.name}");
            // You could also call a method on the nearby block:
            // block.GetComponent<DirtBlock>()?.SomeMethod();
        });
    }
}
