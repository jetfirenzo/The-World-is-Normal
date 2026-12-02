using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class PlaySound : MonoBehaviour
{
    public Collider player;
    public AudioSource audioSource;
    public AudioClip audioClip;
    private void OnTriggerEnter(Collider player)
    {
        audioSource.clip = audioClip;
        audioSource.Play();
    }
}
