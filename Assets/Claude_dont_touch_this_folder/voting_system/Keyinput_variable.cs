using UnityEngine;
using UnityEngine.InputSystem;

public class Keyinput_variable : MonoBehaviour
{
    public AudioSource audioSource;
    public InputAction speelAf;

    void OnEnable()
    {
        speelAf.performed += ctx => audioSource.Play();
        Debug.Log("input detected");
        speelAf.Enable();
    }

    void OnDisable()    
    {
        speelAf.Disable();
    }
}