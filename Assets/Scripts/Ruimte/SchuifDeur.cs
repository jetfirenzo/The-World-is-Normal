using UnityEngine;

/// <summary>Deur die opzij de muur in schuift. Zwaait niet, want in VR zou hij dan door de speler heen gaan.</summary>
public class SchuifDeur : MonoBehaviour
{
    public Transform blad;
    [Tooltip("Verplaatsing van het blad als de deur open is (lokaal)")]
    public Vector3 open = new(0.95f, 0f, 0f);
    [Tooltip("Afstand in meters waarop de deur opengaat")]
    public float afstand = 1.15f;
    public float duur = 0.6f;
    public bool opSlot;

    public bool IsDicht => _t <= 0f;
    public bool IsOpen => _t >= 1f;

    Vector3 _dicht;
    float _t;

    void Awake() => _dicht = blad.localPosition;

    void Update()
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 d = cam.transform.position - transform.position;
        d.y = 0f;
        bool moetOpen = !opSlot && d.sqrMagnitude < afstand * afstand;
        _t = Mathf.MoveTowards(_t, moetOpen ? 1f : 0f, Time.deltaTime / duur);
        blad.localPosition = _dicht + open * Mathf.SmoothStep(0f, 1f, _t);
    }
}
