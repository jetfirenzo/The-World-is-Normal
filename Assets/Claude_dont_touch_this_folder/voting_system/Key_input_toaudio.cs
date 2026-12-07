using UnityEngine;
using UnityEngine.InputSystem;

public class Key_input_toaudio : MonoBehaviour
{
    public AudioSource audioSource;

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            audioSource.Play();
        }
    }
}
