
using Bhaptics.SDK2;
using UnityEngine;
using System.IO.Ports;

public class AlarmClock : MonoBehaviour
{
    [Header("Audio")]
    public AudioSource radioAudio;

    [SerializeField]
    DelayedLoopingSound delayedLoopingSound;

    [Header("Automatic Audio Detection")]

    [Tooltip("Versterkt het audiosignaal voor de detectie (hoort de speler niet)")]
    public float inputGain = 15f;
    //Ardiono Script
    [Range(0.01f, 0.5f)]
    public float sensitivity = 0.25f;

    [Range(0.1f, 0.8f)]
    public float releaseRatio = 0.45f;

    public float minimumTriggerLevel = 0.05f;
    public float minimumPulseSpacing = 0.18f;

    [Header("Audio Smoothing")]
    public float attackSpeed = 0.015f;
    public float releaseSpeed = 0.04f;

    [Header("Haptic Settings")]
    [Range(0, 100)]
    public int minimumIntensity = 60;

    [Range(0, 100)]
    public int maximumIntensity = 100;

    public int hapticDuration = 120;
    public int[] activeMotorIndices = { 0, 1, 2, 3 };

    [Header("LED")]
    public float ledDuration = 0.12f;

    [Header("Arduino")]
    public string portName = "COM9";
    public int baudRate = 9600;

    private SerialPort serial;

    private float[] audioSamples = new float[1024];

    private float audioLevel;
    private float previousAudioLevel;

    private float noiseFloor = 0.03f;
    private float referencePeak = 0.25f;
    private float currentPulsePeak;

    private float lastPulseTime = -10f;
    private float ledOffTime;

    private bool isArmed = true;
    private bool ledIsOn;
    private bool isRinging = true;

    private int currentHapticRequest = -1;

    private const int vestPosition = 0;
    private bool wasPlaying = false;



    void Start()
    {
        Debug.Log(radioAudio);

        if (radioAudio == null)
        {
            Debug.LogError("ERROR: AudioSource is NULL!");
            return;
        }

        Debug.Log("AudioSource enabled: " + radioAudio.enabled);
        Debug.Log("GameObject active: " + radioAudio.gameObject.activeInHierarchy);
        Debug.Log("AudioClip: " + radioAudio.clip);
        Debug.Log("Volume: " + radioAudio.volume);

        serial = new SerialPort(portName, baudRate);

        try
        {
            serial.Open();
            Debug.Log("Arduino connected!");
        }
        catch (System.Exception e)
        {
            Debug.LogError("Arduino connection failed: " + e.Message);
        }
    }



    void Update()
    {
        bool playing = radioAudio != null && radioAudio.isPlaying;

        // Audio is (opnieuw) gestart door DelayedLoopingSound
        if (playing && !wasPlaying)
        {
            ResetDetection();
            isRinging = true;
            Debug.Log("Alarm-audio gestart, detectie aan!");
        }
        wasPlaying = playing;

        if (isRinging && playing)
        {
            AnalyseAudio();
        }
        else
        {
            if (Time.frameCount % 60 == 0)
                Debug.Log($"Geen analyse: isRinging={isRinging}, isPlaying={(radioAudio != null && radioAudio.isPlaying)}");

            SetLed(false);
            StopCurrentHaptic();
        }
    }
    
    public void TurnOffAlarm()
    {
        if (!isRinging)
            return;

        isRinging = false;

        if (radioAudio != null)
        {
            radioAudio.Stop();
        }

        SetLed(false);
        StopCurrentHaptic();

        Debug.Log("VR Alarm stopped!");
    }

    void ResetDetection()
    {
        audioLevel = 0f;
        previousAudioLevel = 0f;

        noiseFloor = 0.03f;
        referencePeak = 0.25f;
        currentPulsePeak = 0f;

        lastPulseTime = -10f;
        isArmed = true;
    }
    
    void AnalyseAudio()
    {
        radioAudio.GetOutputData(audioSamples, 0);

        float sum = 0f;

        for (int i = 0; i < audioSamples.Length; i++)
        {
            sum += audioSamples[i] * audioSamples[i];
        }

        float rms = Mathf.Sqrt(sum / audioSamples.Length) * inputGain;

        float smoothingSpeed = rms > audioLevel
            ? attackSpeed
            : releaseSpeed;

        float smoothing = 1f - Mathf.Exp(
            -Time.deltaTime / Mathf.Max(0.001f, smoothingSpeed)
        );

        audioLevel = Mathf.Lerp(audioLevel, rms, smoothing);

        float dynamicThreshold = Mathf.Max(
            minimumTriggerLevel,
            noiseFloor + (referencePeak - noiseFloor) * sensitivity
        );

        float releaseThreshold = noiseFloor +
            (referencePeak - noiseFloor) * releaseRatio;
        
        if (Time.frameCount % 30 == 0)
            Debug.Log($"RMS: {rms:F3}  level: {audioLevel:F3}  drempel: {dynamicThreshold:F3}  release: {releaseThreshold:F3}  armed: {isArmed}");

        if (isArmed &&
            audioLevel > previousAudioLevel &&
            audioLevel >= dynamicThreshold &&
            Time.time - lastPulseTime >= minimumPulseSpacing)
        {
            currentPulsePeak = audioLevel;

            isArmed = false;
            lastPulseTime = Time.time;

            TriggerHaptics(currentPulsePeak);

            SetLed(true);
            ledOffTime = Time.time + ledDuration;

            Debug.Log(
                "Audio pulse detected: " + audioLevel.ToString("F3")
            );
        }

        if (!isArmed)
        {
            currentPulsePeak = Mathf.Max(
                currentPulsePeak,
                audioLevel
            );

            if (audioLevel <= releaseThreshold)
            {
                isArmed = true;

                referencePeak = Mathf.Lerp(
                    referencePeak,
                    currentPulsePeak,
                    0.2f
                );

                currentPulsePeak = 0f;
            }
        }
        else
        {
            if (audioLevel < releaseThreshold)
            {
                noiseFloor = Mathf.Lerp(
                    noiseFloor,
                    audioLevel,
                    Time.deltaTime * 1.5f
                );
            }
        }

        if (ledIsOn && Time.time >= ledOffTime)
        {
            SetLed(false);
        }

        previousAudioLevel = audioLevel;
    }

    void TriggerHaptics(float detectedPeak)
    {
        float normalizedLevel = Mathf.InverseLerp(
            noiseFloor,
            referencePeak * 1.5f,
            detectedPeak
        );

        int intensity = Mathf.RoundToInt(
            Mathf.Lerp(
                minimumIntensity,
                maximumIntensity,
                normalizedLevel
            )
        );

        int[] motors = new int[32];

        foreach (int index in activeMotorIndices)
        {
            if (index >= 0 && index < motors.Length)
            {
                motors[index] = intensity;
            }
        }

        StopCurrentHaptic();

        currentHapticRequest = BhapticsLibrary.PlayMotors(
            (int)PositionType.Vest,
            motors,
            hapticDuration
        );

        Debug.Log("Haptic request ID: " + currentHapticRequest);
        Debug.Log($"TRIL door '{gameObject.name}' op audio '{radioAudio.name}', intensiteit {intensity}", gameObject);
    }

    void StopCurrentHaptic()
    {
        if (currentHapticRequest >= 0)
        {
            BhapticsLibrary.StopInt(currentHapticRequest);
            currentHapticRequest = -1;
        }
    }

    void SetLed(bool state)
    {
        if (ledIsOn == state)
            return;

        ledIsOn = state;

        if (serial != null && serial.IsOpen)
        {
            serial.Write(state ? "1" : "0");
        }
    }

    void OnDisable()
    {
        SetLed(false);
        StopCurrentHaptic();
    }

    void OnDestroy()
    {
        SetLed(false);
        StopCurrentHaptic();

        if (serial != null && serial.IsOpen)
        {
            serial.Close();
        }
    }
    private void OnTriggerEnter(Collider other)
    {
        if (other.tag == "Hand") {
            Debug.Log("hand and clock collision");
            delayedLoopingSound.StopSound();
        }

    }
}
