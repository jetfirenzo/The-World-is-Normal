using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class BinSound : MonoBehaviour
{
    void OnCollisionEnter(Collision collision)
    {
        Debug.Log("Botsing met: " + collision.gameObject.name);
        GetComponent<AudioSource>().Play();
    }
}