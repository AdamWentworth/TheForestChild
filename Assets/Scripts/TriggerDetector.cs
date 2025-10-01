using UnityEngine;

public class TriggerDetector : MonoBehaviour
{
    public bool pressed = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnTriggerEnter(Collider other)
    {
        pressed = true;
    }

    void OnTriggerExit(Collider other)
    {
        pressed = false;
    }
}
