using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Laat een muur verschijnen als hoofd of handen te dicht bij een echte muur komen. Tekent over alles heen,
/// zodat hij ook zichtbaar is als er een schap of heg voor staat. Toets G: muren altijd tonen (controle).
/// </summary>
public class GrensMuren : MonoBehaviour
{
    [Tooltip("Volgorde: oost, noord, west, zuid")]
    public Renderer[] muren = new Renderer[4];
    [Tooltip("Optioneel: controllers of handen")]
    public Transform[] handen;

    [Header("Afstand tot de echte muur (m)")]
    public float hoofdBegin = 0.5f;
    public float hoofdVol = 0.25f;
    public float handBegin = 0.3f;
    public float handVol = 0.1f;

    public float Sterkste { get; private set; }

    static readonly int Sterkte = Shader.PropertyToID("_Sterkte");
    static readonly int Punt = Shader.PropertyToID("_Punt");

    MaterialPropertyBlock _blok;
    EchteRuimte _ruimte;
    bool _altijd;

    void Awake()
    {
        _blok = new MaterialPropertyBlock();
        _ruimte = GetComponentInParent<EchteRuimte>();
    }

    void LateUpdate()
    {
        if (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame) _altijd = !_altijd;
        Sterkste = 0f;
        if (!_ruimte.Hoofd(out var hoofd)) return;

        for (int i = 0; i < 4; i++)
        {
            float sterkte = Mathf.InverseLerp(hoofdBegin, hoofdVol, Afstand(i, hoofd));
            Vector3 punt = hoofd;
            if (handen != null)
                foreach (var h in handen)
                {
                    if (h == null || !h.gameObject.activeInHierarchy) continue;
                    Vector3 p = _ruimte.transform.InverseTransformPoint(h.position);
                    float s = Mathf.InverseLerp(handBegin, handVol, Afstand(i, p));
                    if (s > sterkte) { sterkte = s; punt = p; }
                }
            if (_altijd) sterkte = 1f;
            Sterkste = Mathf.Max(Sterkste, sterkte);

            muren[i].enabled = sterkte > 0.001f;
            Vector3 w = _ruimte.transform.TransformPoint(punt);
            _blok.SetFloat(Sterkte, sterkte);
            _blok.SetVector(Punt, new Vector4(w.x, w.y, w.z, _altijd ? 50f : 1.5f));
            muren[i].SetPropertyBlock(_blok);
        }
    }

    float Afstand(int muur, Vector3 p) => muur switch
    {
        0 => _ruimte.HalfB - p.x,
        1 => _ruimte.HalfL - p.z,
        2 => _ruimte.HalfB + p.x,
        _ => _ruimte.HalfL + p.z,
    };
}
