using UnityEngine;

/// <summary>
/// Laat een groep NPC's eindeloos hetzelfde rondje over de stoep lopen, op gelijke afstand en precies in de pas.
/// Sta je bij één van hen in de weg, dan staat iedereen in de straat tegelijk stil tot je opzij gaat.
/// Omdat iedereen hetzelfde rondje in hetzelfde tempo loopt, kunnen ze niet tegen elkaar botsen (geen NavMesh nodig).
/// </summary>
public class WandelRonde : MonoBehaviour
{
    [Tooltip("Hoekpunten van het rondje, lokaal. Het laatste punt sluit aan op het eerste.")]
    public Vector3[] route;
    [Tooltip("Iedereen wordt gelijk over het rondje verdeeld, in deze volgorde.")]
    public Transform[] wandelaars;
    [Tooltip("Meter per seconde. 1,3 past bij de loopanimatie; sneller of langzamer geeft glijdende voeten.")]
    public float snelheid = 1.3f;
    [Tooltip("Op deze afstand (m) voor een wandelaar sta je in de weg.")]
    public float stopAfstand = 1.5f;
    [Tooltip("Seconden dat iedereen nog blijft staan nadat je opzij bent gegaan.")]
    public float nawachten = 0.8f;

    public bool Loopt { get; private set; } = true;

    static readonly int s_loopt = Animator.StringToHash("Loopt");
    float[] _tot;       // afgelegde afstand per hoekpunt
    float _lengte, _afstand, _wacht;
    Animator[] _anims;

    void Start()
    {
        Meet();
        _anims = new Animator[wandelaars.Length];
        for (int i = 0; i < wandelaars.Length; i++) _anims[i] = wandelaars[i].GetComponentInChildren<Animator>();
        Plaats();
    }

    void Update()
    {
        _wacht = InDeWeg() ? nawachten : _wacht - Time.deltaTime;
        bool loopt = _wacht <= 0f;
        if (loopt != Loopt)
        {
            Loopt = loopt;
            foreach (var a in _anims) if (a != null) a.SetBool(s_loopt, loopt);
        }
        if (!loopt) return;
        _afstand = Mathf.Repeat(_afstand + snelheid * Time.deltaTime, _lengte);
        Plaats();
    }

    bool InDeWeg()
    {
        var cam = Camera.main;
        if (cam == null) return false;
        foreach (var w in wandelaars)
        {
            Vector3 d = cam.transform.position - w.position;
            d.y = 0f;
            if (d.sqrMagnitude < stopAfstand * stopAfstand && Vector3.Dot(d.normalized, w.forward) > 0.35f) return true;
        }
        return false;
    }

    /// <summary>Zet iedereen op zijn plek in het rondje. De bouwer roept dit ook aan, zodat ze in de scene al goed staan.</summary>
    public void Plaats()
    {
        if (_tot == null || _tot.Length != route.Length) Meet();
        for (int i = 0; i < wandelaars.Length; i++)
        {
            float s = _afstand + _lengte * i / wandelaars.Length;
            Vector3 hier = Punt(s);
            // Kijk een stukje vooruit, dan gaan de bochten vloeiend.
            Vector3 kijk = Punt(s + 0.45f) - Punt(s - 0.15f);
            wandelaars[i].position = transform.TransformPoint(hier);
            if (kijk.sqrMagnitude > 1e-4f) wandelaars[i].rotation = Quaternion.LookRotation(transform.TransformDirection(kijk), Vector3.up);
        }
    }

    void Meet()
    {
        _tot = new float[route.Length];
        _lengte = 0f;
        for (int i = 0; i < route.Length; i++)
        {
            _tot[i] = _lengte;
            _lengte += Vector3.Distance(route[i], route[(i + 1) % route.Length]);
        }
    }

    Vector3 Punt(float s)
    {
        s = Mathf.Repeat(s, _lengte);
        int i = route.Length - 1;
        while (i > 0 && _tot[i] > s) i--;
        Vector3 a = route[i], b = route[(i + 1) % route.Length];
        float stuk = Vector3.Distance(a, b);
        return stuk < 1e-4f ? a : Vector3.Lerp(a, b, (s - _tot[i]) / stuk);
    }

    void OnDrawGizmosSelected()
    {
        if (route == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.matrix = transform.localToWorldMatrix;
        for (int i = 0; i < route.Length; i++) Gizmos.DrawLine(route[i], route[(i + 1) % route.Length]);
    }
}
