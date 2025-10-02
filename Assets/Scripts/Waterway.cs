using UnityEngine;

public class Waterway : MonoBehaviour
{
    private string originalTag;
    private BlockDetector detector;

    [Header("Water Properties")]
    public bool flooded = false;  // Is this block currently flooded?
    public bool source = false;   // Is this block a water source?


    private void Awake()
    {
        originalTag = gameObject.tag; // should be "Waterway"
        detector = GetComponent<BlockDetector>();
        detector.SetTargetTag(originalTag); // Detect other Waterways
    }

    private void Update()
    {
        detector.ForEachNearbyBlock(block =>
        {
            // Example logic: print or modify nearby Waterways
            Debug.Log($"{name} sees another waterway: {block.name}");
            // block.GetComponent<Waterway>()?.SomeMethod();
        });
    }

    public void BlockWithDirt()
    {
        if (gameObject.tag != "Dirt")
        {
            gameObject.tag = "Dirt";
            Debug.Log($"{name} is blocked (tag changed to Dirt).");
        }
    }

    public void ResetToWater()
    {
        if (gameObject.tag != originalTag)
        {
            gameObject.tag = originalTag;
            Debug.Log($"{name} is unblocked (tag reset to {originalTag}).");
        }
    }
}
