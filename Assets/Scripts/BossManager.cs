using UnityEngine;

public class BossManager : MonoBehaviour
{
    public GameObject Web1;
    public GameObject Web2;
    public GameObject Web3;

    public GameObject Light1;
    public GameObject Light2;
    public GameObject Light3;

    public GameObject SuperLight;

    private int lightCount = 0;

    private bool light1Activated = false;
    private bool light2Activated = false;
    private bool light3Activated = false;

    void Update()
    {
        if (!light1Activated && Web1 == null)
        {
            Light1.SetActive(true);
            light1Activated = true;
            lightCount++;
            checkLights();

        }

        if (!light2Activated && Web2 == null)
        {
            Light2.SetActive(true);
            light2Activated = true;
            lightCount++;
            checkLights();

        }

        if (!light3Activated && Web3 == null)
        {
            Light3.SetActive(true);
            light3Activated = true;
            lightCount++;
            checkLights();
        }
    }

    void checkLights()
    {
        if (lightCount >= 3)
        {
            SuperLight.SetActive(true);
        }
    }
}

