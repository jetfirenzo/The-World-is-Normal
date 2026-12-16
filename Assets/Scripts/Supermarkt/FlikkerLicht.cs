using UnityEngine;

/// <summary>
/// Laat een lichtgevend bord en/of lamp onregelmatig haperen, zoals een kapotte tl-buis.
/// Blijft onder 3 wisselingen per seconde: sneller knipperen is in VR onprettig en riskant bij fotogevoeligheid.
/// </summary>
public class FlikkerLicht : MonoBehaviour
{
    public Renderer bord;
    public Light lamp;
    [ColorUsage(false, true)] public Color aanKleur = Color.white;
    [Range(0f, 1f)] public float uitSterkte = 0.12f;

    [Tooltip("Hoe lang het licht aan blijft (min, max, in seconden)")]
    public Vector2 aanTijd = new(0.6f, 3.5f);
    [Tooltip("Hoe lang het licht uitvalt (min, max, in seconden)")]
    public Vector2 uitTijd = new(0.2f, 0.45f);

    static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    MaterialPropertyBlock _blok;
    float _lampSterkte, _volgende;
    bool _aan = true;

    void Start()
    {
        _blok = new MaterialPropertyBlock();
        if (lamp != null) _lampSterkte = lamp.intensity;
        _volgende = Time.time + Random.Range(aanTijd.x, aanTijd.y);
    }

    void Update()
    {
        if (Time.time < _volgende) return;
        _aan = !_aan;
        var t = _aan ? aanTijd : uitTijd;
        _volgende = Time.time + Random.Range(t.x, t.y);

        float k = _aan ? 1f : uitSterkte;
        if (lamp != null) lamp.intensity = _lampSterkte * k;
        if (bord != null)
        {
            bord.GetPropertyBlock(_blok);
            _blok.SetColor(EmissionColor, aanKleur * k);
            bord.SetPropertyBlock(_blok);
        }
    }
}
