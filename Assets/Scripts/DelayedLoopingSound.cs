using System.Collections;
using UnityEngine;

// Plays a sound 20 seconds after the game starts and loops it until it is turned off.
// 1 second after the loop starts, a second sound starts looping on top of it.
// When the loops are turned off, a final sound plays once after a short delay.
// Attach this to any GameObject and assign the clips in the Inspector.
[RequireComponent(typeof(AudioSource))]
public class DelayedLoopingSound : MonoBehaviour
{
    [Header("Sounds")]
    [Tooltip("The main sound that loops.")]
    [SerializeField] private AudioClip clip;
    [Tooltip("The sound that starts shortly after the main one and loops alongside it.")]
    [SerializeField] private AudioClip layerClip;
    [Tooltip("The sound that plays once after the loops are turned off.")]
    [SerializeField] private AudioClip nextClip;

    [Header("Timing")]
    [Tooltip("Seconds to wait after the game starts before the main loop begins.")]
    [SerializeField] private float startDelay = 18f;
    [Tooltip("Seconds after the main loop starts before the layered sound joins in.")]
    [SerializeField] private float layerDelay = 1f;
    [Tooltip("Seconds to wait after the loops are turned off before the next sound plays.")]
    [SerializeField] private float nextSoundDelay = 2f;


    private AudioSource audioSource;   // main loop + final sound
    private AudioSource layerSource;   // layered loop
    private Coroutine delayRoutine;
    private Coroutine layerRoutine;
    private Coroutine nextRoutine;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.clip = clip;
        audioSource.loop = true;          // keep repeating once started
        audioSource.playOnAwake = false;  // don't start immediately

        // A second AudioSource is needed so two sounds can play at the same time.
        // It copies the main source's volume and mixer settings.
        layerSource = gameObject.AddComponent<AudioSource>();
        layerSource.clip = layerClip;
        layerSource.loop = false;
        layerSource.playOnAwake = false;
        layerSource.outputAudioMixerGroup = audioSource.outputAudioMixerGroup;
    }

    private void Start()
    {
        delayRoutine = StartCoroutine(PlayAfterDelay());
    }

    private IEnumerator PlayAfterDelay()
    {
        yield return new WaitForSeconds(startDelay);
        StartLoops();
        delayRoutine = null;
    }

    // Starts the main loop now and the layered loop after layerDelay.
    private void StartLoops()
    {
        audioSource.Play();

        if (layerClip != null)
        {
            if (layerRoutine != null) StopCoroutine(layerRoutine);
            layerRoutine = StartCoroutine(PlayLayerAfterDelay());
        }
    }

    private IEnumerator PlayLayerAfterDelay()
    {
        yield return new WaitForSeconds(layerDelay);
        layerSource.Play();
        layerRoutine = null;
    }

    // Call this from a UI button or another script to turn the loops off.
    public void StopSound()
    {
        bool wasLooping = audioSource.isPlaying;

        // If the 20 seconds haven't passed yet, cancel the pending start too.
        if (delayRoutine != null)
        {
            StopCoroutine(delayRoutine);
            delayRoutine = null;
        }

        // Cancel the layered sound if it hasn't joined in yet, and stop it if it has.
        if (layerRoutine != null)
        {
            StopCoroutine(layerRoutine);
            layerRoutine = null;
        }
        layerSource.Stop();

        audioSource.Stop();

        // Only play the follow-up sound if the loop was actually playing.
        if (wasLooping && nextClip != null)
        {
            nextRoutine = StartCoroutine(PlayNextAfterDelay());
        }
    }

    
    private IEnumerator PlayNextAfterDelay()
    {
        yield return new WaitForSeconds(nextSoundDelay);
        audioSource.PlayOneShot(nextClip);
        nextRoutine = null;
    }
}