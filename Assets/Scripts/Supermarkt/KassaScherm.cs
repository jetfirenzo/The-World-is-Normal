using System.Collections;
using UnityEngine;

/// <summary>
/// Klantenscherm van de kassa: vraagt "Are you Sam?" en kiest daarna zelf YES.
/// Werkt pas als de speler eerst achterin de winkel is geweest, zodat het niet al bij binnenkomst afgaat.
/// Kijkt naar de positie van de Main Camera, dus werkt met SimpleWalker en straks ook met een XR-rig.
/// </summary>
public class KassaScherm : MonoBehaviour
{
    public Renderer scherm;

    [Header("Beelden")]
    public Texture welkom;
    public Texture vraag;
    public Texture ja;
    public Texture totaal;

    [Header("Wanneer")]
    [Tooltip("Afstand in meters waarop het scherm reageert")]
    public float afstand = 2.6f;
    [Tooltip("De speler moet eerst voorbij deze wereld-Z zijn geweest")]
    public float winkelVanafZ = 0f;
    [Tooltip("Aan: de speler moet eerst ten zuiden van winkelVanafZ zijn geweest (achterin de winkel)")]
    public bool eerstAchterin;

    [Header("Timing (seconden)")]
    public float bedenktijd = 2f;
    public float jaDuur = 1.2f;

    public bool IsAfgerond { get; private set; }

    static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
    static readonly int EmissionMap = Shader.PropertyToID("_EmissionMap");

    MaterialPropertyBlock _blok;
    bool _inWinkelGeweest, _bezig;

    void Start() => Toon(welkom);

    void Update()
    {
        var cam = Camera.main;
        if (cam == null || _bezig) return;

        Vector3 p = cam.transform.position;
        if (eerstAchterin ? p.z < winkelVanafZ : p.z > winkelVanafZ) _inWinkelGeweest = true;
        if (!_inWinkelGeweest) return;

        Vector3 d = p - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < afstand * afstand) StartCoroutine(Afrekenen());
    }

    IEnumerator Afrekenen()
    {
        _bezig = true;
        Toon(vraag);
        yield return new WaitForSeconds(bedenktijd);
        Toon(ja);
        yield return new WaitForSeconds(jaDuur);
        Toon(totaal);
        IsAfgerond = true;
    }

    void Toon(Texture t)
    {
        if (scherm == null || t == null) return;
        _blok ??= new MaterialPropertyBlock();
        scherm.GetPropertyBlock(_blok);
        _blok.SetTexture(BaseMap, t);
        _blok.SetTexture(EmissionMap, t);
        scherm.SetPropertyBlock(_blok);
    }
}
