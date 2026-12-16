using System.Collections;
using UnityEngine;

/// <summary>
/// Klein kamertje in een hoek van de ring (halletje of winkelsluis). Het staat in twee scenes precies hetzelfde.
/// Vertrek (scenePad ingevuld): ben je binnen, dan gaat de deur achter je dicht, flikkert de lamp en laadt de volgende scene.
/// Aankomst (scenePad leeg): de deur achter je zit op slot; na het flikkeren gaat de deur voor je open.
/// Zo wissel je van wereld zonder wit scherm en zonder je om te draaien: je loopt gewoon de bocht om.
/// </summary>
public class Portaal : MonoBehaviour
{
    [Tooltip("Volgende scene. Leeg = hier kom je aan.")]
    public string scenePad;
    public SchuifDeur inDeur;
    public SchuifDeur uitDeur;
    public Light lamp;
    [Tooltip("Halve maat (m) van het stuk in het midden waar je hoofd moet zijn")]
    public float half = 0.45f;

    /// <summary>Staat aan tussen het laden en het begin van de volgende scene.</summary>
    public static bool Aangekomen;

    bool _bezig;
    float _sterkte = 1f;

    void Awake()
    {
        if (lamp != null) _sterkte = lamp.intensity;
    }

    IEnumerator Start()
    {
        if (!string.IsNullOrEmpty(scenePad))
        {
            uitDeur.opSlot = true; // eerst wisselen, dan pas verder
            yield break;
        }
        inDeur.opSlot = true;
        if (!Aangekomen) yield break;
        Aangekomen = false;
        uitDeur.opSlot = true;
        yield return Flikker((0.9f, 0.25f), (0f, 0.06f), (0.6f, 0.1f), (0f, 0.35f));
        uitDeur.opSlot = false;
    }

    void Update()
    {
        if (_bezig || string.IsNullOrEmpty(scenePad)) return;
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 p = transform.InverseTransformPoint(cam.transform.position);
        if (Mathf.Abs(p.x) > half || Mathf.Abs(p.z) > half) return;
        _bezig = true;
        StartCoroutine(Wissel());
    }

    IEnumerator Wissel()
    {
        inDeur.opSlot = true;
        yield return new WaitUntil(() => inDeur.IsDicht);
        yield return new WaitForSeconds(0.35f);
        yield return Flikker((0.85f, 0.1f), (0f, 0.07f), (0.92f, 0.12f));
        Aangekomen = true;
        SceneOvergang.LaadVolgende(scenePad);
    }

    /// <summary>Lamp aan en uit: het beeld wordt even donker. Verbergt het laden en het kleine verschil in licht.</summary>
    IEnumerator Flikker(params (float donker, float duur)[] stappen)
    {
        foreach (var (donker, duur) in stappen)
        {
            if (SceneOvergang.Actief != null) SceneOvergang.Actief.Toon(donker, Color.black);
            if (lamp != null) lamp.intensity = donker > 0.5f ? 0f : _sterkte;
            yield return new WaitForSecondsRealtime(duur);
        }
    }
}
