using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

// Speelt hetzelfde geluid als een AudioSource (bv. de wekker) ook af op een
// TWEEDE Windows-geluidsapparaat, zoals een box voor het publiek.
// Unity zelf kan maar naar één apparaat (de VR-headset) sturen, daarom gaat
// dit rechtstreeks via Windows (winmm). Werkt alleen op Windows (PC VR / Editor).
//
// Gebruik:
// 1. Zet dit script op een GameObject en sleep de wekker-AudioSource in "Source".
// 2. Vul bij "Device Name Contains" een stukje van de naam van de box in
//    (zoals Windows hem noemt, bv. "Speakers" of "JBL"). Druk op Play: de
//    Console toont alle beschikbare apparaten.
// 3. Zet de AudioClip van de wekker op Load Type "Decompress On Load".
public class AudienceSpeakerMirror : MonoBehaviour
{
    [Tooltip("De AudioSource die gespiegeld moet worden (de wekker).")]
    [SerializeField] private AudioSource source;

    [Tooltip("Stukje van de naam van het geluidsapparaat voor het publiek.")]
    [SerializeField] private string deviceNameContains = "Speakers";

    [Range(0f, 1f)]
    [SerializeField] private float volume = 1f;

    private IntPtr waveOut = IntPtr.Zero;
    private IntPtr headerPtr = IntPtr.Zero;
    private IntPtr dataPtr = IntPtr.Zero;
    private int deviceId = -1;
    private AudioClip playingClip;

    private void Start()
    {
        deviceId = FindDevice(deviceNameContains);
        if (deviceId < 0)
            Debug.LogWarning($"[AudienceSpeaker] Geen apparaat gevonden met '{deviceNameContains}'.");
    }

    private void Update()
    {
        if (source == null || deviceId < 0) return;

        bool shouldPlay = source.isPlaying && source.clip != null;

        if (shouldPlay && (waveOut == IntPtr.Zero || playingClip != source.clip))
        {
            StopExternal();
            PlayExternal(source.clip, source.loop);
        }
        else if (!shouldPlay && waveOut != IntPtr.Zero)
        {
            StopExternal();
        }
    }

    private void OnDisable() => StopExternal();
    private void OnApplicationQuit() => StopExternal();

    // ---------- afspelen ----------

    private void PlayExternal(AudioClip clip, bool loop)
    {
        int channels = clip.channels;
        float[] samples = new float[clip.samples * channels];
        if (!clip.GetData(samples, 0))
        {
            Debug.LogError("[AudienceSpeaker] Kan clip niet lezen. Zet Load Type op 'Decompress On Load'.");
            return;
        }

        byte[] pcm = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            short s = (short)(Mathf.Clamp(samples[i] * volume, -1f, 1f) * short.MaxValue);
            pcm[i * 2] = (byte)(s & 0xff);
            pcm[i * 2 + 1] = (byte)((s >> 8) & 0xff);
        }

        var fmt = new WAVEFORMATEX
        {
            wFormatTag = 1, // PCM
            nChannels = (ushort)channels,
            nSamplesPerSec = (uint)clip.frequency,
            wBitsPerSample = 16,
            nBlockAlign = (ushort)(channels * 2),
            nAvgBytesPerSec = (uint)(clip.frequency * channels * 2),
            cbSize = 0
        };

        if (waveOutOpen(out waveOut, (uint)deviceId, ref fmt, IntPtr.Zero, IntPtr.Zero, 0) != 0)
        {
            Debug.LogError("[AudienceSpeaker] Kon apparaat niet openen.");
            waveOut = IntPtr.Zero;
            return;
        }

        dataPtr = Marshal.AllocHGlobal(pcm.Length);
        Marshal.Copy(pcm, 0, dataPtr, pcm.Length);

        var hdr = new WAVEHDR
        {
            lpData = dataPtr,
            dwBufferLength = (uint)pcm.Length,
            dwFlags = loop ? (WHDR_BEGINLOOP | WHDR_ENDLOOP) : 0u,
            dwLoops = loop ? uint.MaxValue : 0u
        };
        int hdrSize = Marshal.SizeOf(typeof(WAVEHDR));
        headerPtr = Marshal.AllocHGlobal(hdrSize);
        Marshal.StructureToPtr(hdr, headerPtr, false);

        waveOutPrepareHeader(waveOut, headerPtr, (uint)hdrSize);
        waveOutWrite(waveOut, headerPtr, (uint)hdrSize);
        playingClip = clip;
    }

    private void StopExternal()
    {
        if (waveOut != IntPtr.Zero)
        {
            waveOutReset(waveOut);
            if (headerPtr != IntPtr.Zero)
                waveOutUnprepareHeader(waveOut, headerPtr, (uint)Marshal.SizeOf(typeof(WAVEHDR)));
            waveOutClose(waveOut);
            waveOut = IntPtr.Zero;
        }
        if (headerPtr != IntPtr.Zero) { Marshal.FreeHGlobal(headerPtr); headerPtr = IntPtr.Zero; }
        if (dataPtr != IntPtr.Zero) { Marshal.FreeHGlobal(dataPtr); dataPtr = IntPtr.Zero; }
        playingClip = null;
    }

    private static int FindDevice(string nameContains)
    {
        uint count = waveOutGetNumDevs();
        var names = new List<string>();
        int found = -1;
        for (uint i = 0; i < count; i++)
        {
            if (waveOutGetDevCaps((UIntPtr)i, out WAVEOUTCAPS caps, (uint)Marshal.SizeOf(typeof(WAVEOUTCAPS))) != 0)
                continue;
            names.Add($"{i}: {caps.szPname}");
            if (found < 0 && !string.IsNullOrEmpty(nameContains) &&
                caps.szPname.IndexOf(nameContains, StringComparison.OrdinalIgnoreCase) >= 0)
                found = (int)i;
        }
        Debug.Log("[AudienceSpeaker] Beschikbare apparaten:\n" + string.Join("\n", names) +
                  (found >= 0 ? $"\nGekozen: {found}" : ""));
        return found;
    }

    // ---------- winmm ----------

    private const uint WHDR_BEGINLOOP = 0x04;
    private const uint WHDR_ENDLOOP = 0x08;

    [StructLayout(LayoutKind.Sequential)]
    private struct WAVEFORMATEX
    {
        public ushort wFormatTag, nChannels;
        public uint nSamplesPerSec, nAvgBytesPerSec;
        public ushort nBlockAlign, wBitsPerSample, cbSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WAVEHDR
    {
        public IntPtr lpData;
        public uint dwBufferLength, dwBytesRecorded;
        public IntPtr dwUser;
        public uint dwFlags, dwLoops;
        public IntPtr lpNext, reserved;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WAVEOUTCAPS
    {
        public ushort wMid, wPid;
        public uint vDriverVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szPname;
        public uint dwFormats;
        public ushort wChannels, wReserved1;
        public uint dwSupport;
    }

    [DllImport("winmm.dll")] private static extern uint waveOutGetNumDevs();
    [DllImport("winmm.dll", CharSet = CharSet.Unicode, EntryPoint = "waveOutGetDevCapsW")]
    private static extern int waveOutGetDevCaps(UIntPtr id, out WAVEOUTCAPS caps, uint size);
    [DllImport("winmm.dll")]
    private static extern int waveOutOpen(out IntPtr h, uint id, ref WAVEFORMATEX fmt, IntPtr cb, IntPtr inst, uint flags);
    [DllImport("winmm.dll")] private static extern int waveOutPrepareHeader(IntPtr h, IntPtr hdr, uint size);
    [DllImport("winmm.dll")] private static extern int waveOutUnprepareHeader(IntPtr h, IntPtr hdr, uint size);
    [DllImport("winmm.dll")] private static extern int waveOutWrite(IntPtr h, IntPtr hdr, uint size);
    [DllImport("winmm.dll")] private static extern int waveOutReset(IntPtr h);
    [DllImport("winmm.dll")] private static extern int waveOutClose(IntPtr h);
}
