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
    [Tooltip("The sound that starts shortly after the main one and loops alongside it.")]
    [SerializeField] private AudioClip afterPressClip;

    [Header("Timing")]
    [Tooltip("Seconds to wait after the game starts before the main loop begins.")]
    [SerializeField] private float startDelay = 17f;
    [Tooltip("Seconds after the main loop starts before the layered sound joins in.")]
    [SerializeField] private float layerDelay = 1f;
    [Tooltip("Seconds to wait after the loops are turned off before the next sound plays.")]
    [SerializeField] private float nextSoundDelay = 2f;

    [SerializeField]
    private AudioSource radioSource;
    [SerializeField]
    private AudioSource theVoiceSource;
    private Coroutine delayRoutine;
    private Coroutine layerRoutine;

    [SerializeField] private AlarmClock clockScript;

    private bool secondRun;
    private Coroutine nextRoutine;

    private void Start()
    {
        delayRoutine = StartCoroutine(PlayAfterDelay());
    }

    private IEnumerator PlayAfterDelay()
    {
        Debug.Log("PlayNextAfterDelay gestart");
        yield return new WaitForSeconds(startDelay);
        StartLoops();
        delayRoutine = null;
    }

    // Starts the main loop now and the layered loop after layerDelay.
    private void StartLoops()
    {
        radioSource.Play();


        if (afterPressClip != null)
        {
            if (layerRoutine != null) StopCoroutine(layerRoutine);
            layerRoutine = StartCoroutine(PlayLayerAfterDelay());
        }
    }

    private IEnumerator PlayLayerAfterDelay()
    {
        yield return new WaitForSeconds(layerDelay);
        theVoiceSource.clip = afterPressClip;
        theVoiceSource.Play();
        layerRoutine = null;
    }


    // Call this from a UI button or another script to turn the loops off.
    public void StopSound()
    {
        bool wasLooping = radioSource.isPlaying;

        // If the 20 seconds haven't passed yet, cancel the pending start too.
        if (delayRoutine != null)
        {
            StopCoroutine(delayRoutine);
            delayRoutine = null;
        }
        radioSource.Stop();

        // Cancel the layered sound if it hasn't joined in yet, and stop it if it has.
        if (layerRoutine != null)
        {
            StopCoroutine(layerRoutine);
            layerRoutine = null;
        }
        theVoiceSource.Stop();

        clockScript.TurnOffAlarm();

        // Only play the follow-up sound if the loop was actually playing.
        if (wasLooping && !secondRun)
        {
            Debug.Log("coroutineactivated");
            nextRoutine = StartCoroutine(PlayNextAfterDelay());
        }
    }


    private IEnumerator PlayNextAfterDelay()
    {
        yield return new WaitForSeconds(nextSoundDelay);
        radioSource.Play();
        secondRun = true;
        nextRoutine = null;
    }
}