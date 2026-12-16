using UnityEngine;

public class TheVoiceOfGod : MonoBehaviour
{

    [SerializeField] AudioSource VoiceOfGod;
    private bool getal = true;

    private void OnTriggerEnter(Collider other)
    {
        if (other.tag == "RoomAudioTriggers")
        {
            Audio_source_script Audioscript = other.GetComponent<Audio_source_script>();

            if (!Audioscript.HasPlayed && !VoiceOfGod.isPlaying)
            {
                VoiceOfGod.clip = Audioscript.AudioClip;

                            VoiceOfGod.Play();

                Audioscript.HasPlayed = true;

            }

            
        }
        
       
    }
}