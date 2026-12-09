using UnityEngine;

public class ActivateDisplays : MonoBehaviour
{
    void Start()
    {
        for (int i = 1; i < Display.displays.Length; i++) // check for available displays, display[0] is default
            Display.displays[i].Activate(); //activate display so cam with target display i+1 can render on it
    }
}