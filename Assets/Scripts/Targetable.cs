// Targetable.cs

using UnityEngine;

public class Targetable : MonoBehaviour
{
    public bool isTargetable = true;
    public GameObject canvas;

    public void SetTargetable(bool value)
    {
        isTargetable = value;
    }
}
