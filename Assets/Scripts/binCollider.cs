using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class BinSound : MonoBehaviour
{
    void OnCollisionEnter(Collision collision)
    {
        GetComponent<AudioSource>().Play();
    }
}