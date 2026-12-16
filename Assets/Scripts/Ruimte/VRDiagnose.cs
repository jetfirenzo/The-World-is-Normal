#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Tijdelijk logboek voor VR-problemen: schrijft elke halve seconde naar Logs/vr_diagnose.txt
/// wat de bril en de controllers aan Unity doorgeven. Alleen in de Editor.
/// </summary>
public class VRDiagnose : MonoBehaviour
{
    static string Pad => Path.Combine(Application.dataPath, "..", "Logs", "vr_diagnose.txt");
    float _volgende;
    readonly StringBuilder _sb = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Start2()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Pad));
        File.WriteAllText(Pad, $"start {System.DateTime.Now:HH:mm:ss}\n");
        var go = new GameObject("VRDiagnose") { hideFlags = HideFlags.HideAndDontSave };
        DontDestroyOnLoad(go);
        go.AddComponent<VRDiagnose>();
    }

    void Update()
    {
        if (Time.unscaledTime < _volgende) return;
        _volgende = Time.unscaledTime + 0.5f;
        _sb.Clear();
        var cam = Camera.main;
        var k = SpelerKeuze.Actief;
        _sb.Append($"{Time.unscaledTime,6:0.0} focus={Application.isFocused} VR={(k != null && k.IsVR)}");
        if (cam != null) _sb.Append($" cam={cam.name} lp={cam.transform.localPosition:F2} rot={cam.transform.localEulerAngles:F0}");
        var devs = new System.Collections.Generic.List<InputDevice>();
        InputDevices.GetDevices(devs);
        foreach (var d in devs)
        {
            _sb.Append($" | {d.name}");
            if (d.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 p)) _sb.Append($" p{p:F2}");
            if (d.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion r)) _sb.Append($" r{r.eulerAngles:F0}");
            if (d.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 s)) _sb.Append($" stick{s:F1}");
        }
        _sb.Append(" || IS:");
        foreach (var d in UnityEngine.InputSystem.InputSystem.devices)
        {
            if (!(d is UnityEngine.InputSystem.XR.XRHMD || d is UnityEngine.InputSystem.XR.XRController || d.layout.Contains("XR") || d.layout.Contains("Hand"))) continue;
            _sb.Append($" {d.name}{(d.enabled ? "" : "(UIT)")}");
            if (d is UnityEngine.InputSystem.XR.XRHMD h) _sb.Append($" eye{h.centerEyePosition.ReadValue():F2}/{h.centerEyeRotation.ReadValue().eulerAngles:F0}");
        }
        File.AppendAllText(Pad, _sb.Append('\n').ToString());
    }
}
#endif
