using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>
/// Kiest tussen de desktopspeler (WASD) en de VR-speler. In VR loopt de speler echt: er is geen joystick of teleport,
/// want dan klopt de plek in de echte ruimte niet meer.
/// Kalibreren: ga in het midden van de echte ruimte staan, kijk langs de lange kant en druk op K. Dit wordt onthouden.
/// </summary>
[DefaultExecutionOrder(-100)]
public class SpelerKeuze : MonoBehaviour
{
    public GameObject desktop;
    public GameObject vr;
    [Tooltip("Het object dat verschuift bij kalibreren (XR Origin)")]
    public Transform vrOorsprong;
    [Tooltip("Lijf dat het publiek ziet; volgt het hoofd")]
    public Transform vrLijf;

    const string Sleutel = "EchteRuimte.Kalibratie";
    static readonly List<XRDisplaySubsystem> s_schermen = new();

    public bool IsVR { get; private set; }
    public static SpelerKeuze Actief { get; private set; }

    /// <summary>Stand van de VR-rig bij de vorige overgang. Met de stick gelopen of gedraaid? Dan loop je in de volgende scene verder waar je was.</summary>
    public static Pose? VrMeegenomen;

    void Awake()
    {
        Actief = this;
        if (SceneOvergang.Meegenomen is { } m)
        {
            desktop.transform.localPosition = new Vector3(m.x, desktop.transform.localPosition.y, m.y);
            desktop.transform.localRotation = Quaternion.Euler(0f, m.z, 0f);
            SceneOvergang.Meegenomen = null;
        }
        Laad();
        if (VrMeegenomen is { } v && vrOorsprong != null)
        {
            vrOorsprong.localPosition = v.position;
            vrOorsprong.localRotation = v.rotation;
        }
        VrMeegenomen = null;
        Zet(HeeftBril());
    }

    /// <summary>Onthoudt waar de VR-rig staat, voor de volgende scene.</summary>
    public void BewaarVoorOvergang()
    {
        if (IsVR && vrOorsprong != null) VrMeegenomen = new Pose(vrOorsprong.localPosition, vrOorsprong.localRotation);
    }

    void Update()
    {
        if (!IsVR && HeeftBril()) Zet(true); // bril kan iets later klaar zijn dan de scene
        if (IsVR && Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame) Kalibreer();
        if (IsVR) KalibreerMetControllers();
    }

    float _sticksVast;

    /// <summary>Zonder helper aan het toetsenbord: beide sticks 2 seconden indrukken = kalibreren.</summary>
    void KalibreerMetControllers()
    {
        bool l = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand).TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxisClick, out bool a) && a;
        bool r = InputDevices.GetDeviceAtXRNode(XRNode.RightHand).TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxisClick, out bool b) && b;
        if (!(l && r)) { _sticksVast = 0f; return; }
        if (_sticksVast < 0f) return; // al gedaan, eerst loslaten
        _sticksVast += Time.unscaledDeltaTime;
        if (_sticksVast >= 2f) { Kalibreer(); _sticksVast = -1f; }
    }

    void LateUpdate()
    {
        if (!IsVR || vrLijf == null || Camera.main == null) return;
        Vector3 h = transform.InverseTransformPoint(Camera.main.transform.position);
        vrLijf.localPosition = new Vector3(h.x, h.y * 0.5f, h.z);
        vrLijf.localScale = new Vector3(0.45f, Mathf.Max(0.3f, (h.y - 0.1f) * 0.5f), 0.45f);
    }

    static bool HeeftBril()
    {
        SubsystemManager.GetSubsystems(s_schermen);
        foreach (var s in s_schermen) if (s.running) return true;
        return false;
    }

    void Zet(bool isVR)
    {
        IsVR = isVR;
        desktop.SetActive(!isVR);
        vr.SetActive(isVR);
        if (vrLijf != null) vrLijf.gameObject.SetActive(isVR);
        if (isVR) HoudAndereCamerasUitDeBril();
    }

    /// <summary>
    /// Alleen de camera van de rig mag in de bril. Een andere camera (publiek, oude testspeler) geeft anders
    /// een vast beeld dat met je hoofd meebeweegt.
    /// </summary>
    void HoudAndereCamerasUitDeBril()
    {
        foreach (var c in FindObjectsByType<Camera>(FindObjectsInactive.Include))
        {
            if (c.targetTexture != null || c.transform.IsChildOf(vr.transform)) continue;
            var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c);
            if (data.allowXRRendering) Debug.Log($"[SpelerKeuze] Camera '{c.name}' uit de bril gehaald.");
            data.allowXRRendering = false;
        }
    }

    /// <summary>Maakt van de huidige plek het midden van de ruimte, en van de kijkrichting de lange as.</summary>
    public void Kalibreer()
    {
        var cam = Camera.main.transform;
        float draai = Mathf.DeltaAngle(transform.eulerAngles.y, cam.eulerAngles.y);
        vrOorsprong.RotateAround(cam.position, Vector3.up, -draai);
        Vector3 h = transform.InverseTransformPoint(cam.position);
        vrOorsprong.localPosition -= new Vector3(h.x, 0f, h.z);
        Vector3 p = vrOorsprong.localPosition;
        PlayerPrefs.SetString(Sleutel, JsonUtility.ToJson(new Vector3(p.x, p.z, vrOorsprong.localEulerAngles.y)));
        PlayerPrefs.Save();
        Debug.Log("[EchteRuimte] Gekalibreerd.");
    }

    void Laad()
    {
        if (vrOorsprong == null || !PlayerPrefs.HasKey(Sleutel)) return;
        var k = JsonUtility.FromJson<Vector3>(PlayerPrefs.GetString(Sleutel));
        vrOorsprong.localPosition = new Vector3(k.x, 0f, k.y);
        vrOorsprong.localRotation = Quaternion.Euler(0f, k.z, 0f);
    }
}
