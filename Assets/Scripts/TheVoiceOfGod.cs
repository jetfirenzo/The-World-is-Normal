using UnityEngine;

public class TheVoiceOfGod : MonoBehaviour
{

    [SerializeField] AudioSource VoiceOfGod;

    private void OnTriggerEnter(Collider other)
    {
        if (other.tag == "RoomAudioTriggers")
        {

        }
    }
}
