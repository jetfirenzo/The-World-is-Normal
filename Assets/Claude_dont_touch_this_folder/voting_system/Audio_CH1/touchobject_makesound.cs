using UnityEngine;

public class HandTouchAudio : MonoBehaviour
{
    public AudioSource audioSource;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Hand"))
        {
            audioSource.Play();
        }
    }
}