using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Lopen met de controllers: linker stick = lopen in de kijkrichting, rechter stick = draaien in stappen.
/// Echt lopen blijft ook werken. Met de stick bots je tegen muren en schappen en glijd je erlangs.
/// Zit op de XR Origin (de rig); verschuift en draait die.
/// </summary>
public class VRLopen : MonoBehaviour
{
    public bool aan = true;
    [Tooltip("m/s bij een volle stick")]
    public float snelheid = 1.4f;
    [Tooltip("m/s² om op gang te komen en te stoppen")]
    public float versnelling = 6f;
    [Tooltip("Graden per draaistap. 0 = draaien uit.")]
    public float draaiStap = 30f;
    public float straal = 0.22f;

    const float Dood = 0.15f;
    const float Huid = 0.02f;
    Vector3 _snelheid;
    bool _gedraaid;
    Transform _ruimte;

    void Awake() => _ruimte = GetComponentInParent<EchteRuimte>()?.transform;

    void Update()
    {
        var cam = Camera.main;
        if (!aan || cam == null) return;
        Vector2 links = Stick(XRNode.LeftHand), rechts = Stick(XRNode.RightHand);
        if (Klik(XRNode.LeftHand) && Klik(XRNode.RightHand)) links = rechts = Vector2.zero; // bezig met kalibreren
        // Ook met één controller: van elke stick betekent vooruit/achteruit lopen.
        // Links/rechts: rechter stick draait. Is er alleen een linker controller, dan draait die.
        bool heeftRechts = InputDevices.GetDeviceAtXRNode(XRNode.RightHand).isValid;
        float draai = heeftRechts ? rechts.x : links.x;
        links = new Vector2(heeftRechts ? links.x : 0f, Mathf.Clamp(links.y + rechts.y, -1f, 1f));
        rechts = new Vector2(draai, 0f);

        // Draaien in stappen rond het hoofd: geen vloeiend draaien, dat maakt sneller misselijk.
        if (draaiStap > 0f)
        {
            if (Mathf.Abs(rechts.x) > 0.7f && !_gedraaid)
            {
                transform.RotateAround(cam.transform.position, Vector3.up, Mathf.Sign(rechts.x) * draaiStap);
                _gedraaid = true;
            }
            else if (Mathf.Abs(rechts.x) < 0.3f) _gedraaid = false;
        }

        // Lopen in de kijkrichting, alleen horizontaal.
        if (links.magnitude < Dood) links = Vector2.zero;
        Vector3 vooruit = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
        Vector3 rechtsAs = Vector3.Cross(Vector3.up, vooruit);
        Vector3 doel = (rechtsAs * links.x + vooruit * links.y) * snelheid;
        _snelheid = Vector3.MoveTowards(_snelheid, doel, versnelling * Time.deltaTime);
        if (_snelheid.sqrMagnitude < 1e-6f) return;

        Vector3 voet = new Vector3(cam.transform.position.x, transform.position.y, cam.transform.position.z);
        float hoofd = Mathf.Max(0.9f, cam.transform.position.y - transform.position.y);
        Vector3 gedaan = Schuif(voet, hoofd, _snelheid * Time.deltaTime);
        transform.position += gedaan;
        if (Time.deltaTime > 0f && gedaan.sqrMagnitude < (_snelheid * Time.deltaTime).sqrMagnitude * 0.25f)
            _snelheid = Vector3.ClampMagnitude(gedaan / Time.deltaTime, _snelheid.magnitude); // tegen een muur: niet blijven duwen
    }

    /// <summary>Beweegt een staande capsule en glijdt langs wat in de weg staat.</summary>
    Vector3 Schuif(Vector3 voet, float hoofd, Vector3 delta)
    {
        Vector3 totaal = Vector3.zero;
        for (int i = 0; i < 3 && delta.sqrMagnitude > 1e-8f; i++)
        {
            Vector3 p1 = voet + totaal + Vector3.up * (straal + 0.25f); // 25 cm drempel: over lage dingen heen
            Vector3 p2 = voet + totaal + Vector3.up * Mathf.Max(p1.y - voet.y + 0.05f, hoofd - straal);
            float afstand = delta.magnitude;
            Vector3 richting = delta / afstand;
            // Waar je al in staat (echt doorheen gelopen), houdt je niet tegen: zo kun je er altijd uit lopen.
            _binnenAantal = Physics.OverlapCapsuleNonAlloc(p1, p2, straal, s_binnen, ~0, QueryTriggerInteraction.Ignore);
            if (!Raak(p1, p2, richting, afstand + Huid, out var hit)) { totaal += delta; break; }
            float stap = Mathf.Max(0f, hit.distance - Huid);
            totaal += richting * stap;
            Vector3 n = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
            delta = Vector3.ProjectOnPlane(richting * (afstand - stap), n);
        }
        return totaal;
    }

    static readonly RaycastHit[] s_hits = new RaycastHit[16];
    static readonly Collider[] s_binnen = new Collider[16];
    int _binnenAantal;

    bool ZitErIn(Collider c)
    {
        for (int i = 0; i < _binnenAantal; i++) if (s_binnen[i] == c) return true;
        return false;
    }

    bool Raak(Vector3 p1, Vector3 p2, Vector3 richting, float afstand, out RaycastHit beste)
    {
        beste = default;
        float min = float.MaxValue;
        int n = Physics.CapsuleCastNonAlloc(p1, p2, straal, richting, s_hits, afstand, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var h = s_hits[i];
            if (h.distance <= 0f || ZitErIn(h.collider)) continue; // al ergens in: laat je eruit lopen
            if (h.collider.attachedRigidbody != null) continue; // dingen die je vastpakt, zoals de bal
            if (_ruimte != null && h.transform.IsChildOf(_ruimte) && !h.collider.name.StartsWith("Rand_")) continue; // eigen lijf en handen
            if (h.distance < min) { min = h.distance; beste = h; }
        }
        return min < float.MaxValue;
    }

    static Vector2 Stick(XRNode hand)
    {
        var d = InputDevices.GetDeviceAtXRNode(hand);
        return d.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 v) ? v : Vector2.zero;
    }

    static bool Klik(XRNode hand)
    {
        var d = InputDevices.GetDeviceAtXRNode(hand);
        return d.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out bool b) && b;
    }
}
