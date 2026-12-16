using UnityEngine;

/// <summary>
/// Dubbele klapdeur achterin de winkel. Zwaait van de speler af als die dichtbij komt, en valt daarna weer dicht.
/// De scharnieren zijn lege objecten aan de zijkanten; de deurbladen (met collider) hangen eronder.
/// </summary>
public class Klapdeur : MonoBehaviour
{
    public Transform scharnierLinks;
    public Transform scharnierRechts;
    [Tooltip("Afstand in meters waarop de deur opengaat")]
    public float afstand = 2.2f;
    public float openHoek = 95f;
    [Tooltip("Graden per seconde")]
    public float snelheid = 140f;

    public float Hoek { get; private set; }

    float _richting = 1f;

    void Update()
    {
        var cam = Camera.main;
        if (cam == null) return;

        Vector3 d = transform.InverseTransformPoint(cam.transform.position);
        d.y = 0f;
        bool dichtbij = d.sqrMagnitude < afstand * afstand;

        // Alleen van kant wisselen als de deur dicht is, anders zwaait hij door de speler heen.
        if (dichtbij && Hoek < 0.5f) _richting = d.z < 0f ? 1f : -1f;

        Hoek = Mathf.MoveTowards(Hoek, dichtbij ? openHoek : 0f, snelheid * Time.deltaTime);
        if (scharnierLinks != null) scharnierLinks.localRotation = Quaternion.Euler(0f, -Hoek * _richting, 0f);
        if (scharnierRechts != null) scharnierRechts.localRotation = Quaternion.Euler(0f, Hoek * _richting, 0f);
    }
}
