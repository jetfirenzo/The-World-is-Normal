using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Schuifdeuren van de supermarkt: gaan open als de speler dichtbij komt. Stap je naar binnen, dan laadt de winkelscene.
/// Staat op het midden van de ingang, met +Z naar de straat.
/// </summary>
public class WinkelIngang : MonoBehaviour
{
    public Transform deurLinks;
    public Transform deurRechts;
    [Tooltip("Hoe ver elk deurblad opzij schuift (m)")]
    public float opening = 1.4f;
    [Tooltip("Afstand in meters waarop de deuren opengaan")]
    public float afstand = 4f;
    public float snelheid = 1.8f;

    [Header("Naar binnen")]
    [Tooltip("Pad van de scene die laadt als je naar binnen stapt. Leeg = alleen deuren, niets laden.")]
    public string scenePad = "Assets/Supermarkt_LifeMart.unity";
    [Tooltip("Zo ver (m) moet je voorbij de deur zijn")]
    public float diepte = 0.5f;
    public float halveBreedte = 1.5f;

    public float Open { get; private set; }

    Vector3 _links, _rechts;
    bool _laadt;

    void Start()
    {
        _links = deurLinks.localPosition;
        _rechts = deurRechts.localPosition;
    }

    void Update()
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 p = transform.InverseTransformPoint(cam.transform.position);
        p.y = 0f;

        Open = Mathf.MoveTowards(Open, p.sqrMagnitude < afstand * afstand ? opening : 0f, snelheid * Time.deltaTime);
        deurLinks.localPosition = _links + Vector3.left * Open;
        deurRechts.localPosition = _rechts + Vector3.right * Open;

        if (!_laadt && p.z < -diepte && p.z > -diepte - 3f && Mathf.Abs(p.x) < halveBreedte) NaarBinnen();
    }

    void NaarBinnen()
    {
        if (string.IsNullOrEmpty(scenePad)) return;
        _laadt = true;
#if UNITY_EDITOR
        // In de Editor werkt dit ook als de scene niet in de Build Settings staat.
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scenePad, new LoadSceneParameters(LoadSceneMode.Single));
#else
        if (SceneUtility.GetBuildIndexByScenePath(scenePad) >= 0) SceneManager.LoadScene(scenePad);
        else Debug.LogError($"[WinkelIngang] {scenePad} staat niet in de Build Settings.");
#endif
    }
}
