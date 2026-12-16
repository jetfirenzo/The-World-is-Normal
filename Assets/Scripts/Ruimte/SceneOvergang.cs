using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Overgang naar de volgende wereld. De speler blijft op dezelfde plek in de echte ruimte staan:
/// alleen de wereld eromheen verandert.
/// Zonder portaal: het beeld vervaagt naar wit en weer terug zodra je in de zone staat.
/// Met een <see cref="Portaal"/> in de scene: dat portaal regelt de wissel, hier wordt alleen geladen en het beeld afgedekt.
/// </summary>
public class SceneOvergang : MonoBehaviour
{
    [Tooltip("Pad van de volgende scene. Leeg = alleen invagen.")]
    public string scenePad;
    [Tooltip("Zone in de echte ruimte: x min, z min, x max, z max. Niet gebruikt als er een portaal is.")]
    public Vector4 zone;
    public Material vervaagMateriaal;
    public float duur = 0.5f;

    /// <summary>Stand van de desktopspeler bij de vorige overgang (x, z, draaiing). In VR is dit niet nodig.</summary>
    public static Vector3? Meegenomen;
    public static SceneOvergang Actief { get; private set; }

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    Renderer _vlak;
    MaterialPropertyBlock _blok;
    bool _bezig, _viaPortaal;

    void Awake()
    {
        Actief = this;
        _blok = new MaterialPropertyBlock();
        _viaPortaal = Portaal.Aangekomen; // voor alle Start(): het portaal zet de vlag daar weer uit
    }

    void OnDestroy()
    {
        if (Actief == this) Actief = null;
    }

    IEnumerator Start()
    {
        if (_viaPortaal) { Toon(0.9f, Color.black); yield break; } // het portaal flikkert zelf het beeld weer open
        yield return Vervaag(1f, 0f);
    }

    void Update()
    {
        if (_bezig || string.IsNullOrEmpty(scenePad)) return;
        if (EchteRuimte.Actief == null || !EchteRuimte.Actief.Hoofd(out var p)) return;
        if (p.x < zone.x || p.z < zone.y || p.x > zone.z || p.z > zone.w) return;
        _bezig = true;
        StartCoroutine(Ga());
    }

    IEnumerator Ga()
    {
        yield return Vervaag(0f, 1f);
        LaadVolgende(scenePad);
    }

    /// <summary>Onthoudt waar de speler staat en laadt de volgende scene.</summary>
    public static void LaadVolgende(string pad)
    {
        if (EchteRuimte.Actief != null && EchteRuimte.Actief.Hoofd(out var p) && Camera.main != null)
            Meegenomen = new Vector3(p.x, p.z, Camera.main.transform.eulerAngles.y);
        if (SpelerKeuze.Actief != null) SpelerKeuze.Actief.BewaarVoorOvergang();
#if UNITY_EDITOR
        // In de Editor werkt dit ook als de scene niet in de Build Settings staat.
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(pad, new LoadSceneParameters(LoadSceneMode.Single));
#else
        if (SceneUtility.GetBuildIndexByScenePath(pad) >= 0) SceneManager.LoadScene(pad);
        else
        {
            Debug.LogError($"[SceneOvergang] {pad} staat niet in de Build Settings.");
            if (Actief != null) Actief.Toon(0f);
        }
#endif
    }

    IEnumerator Vervaag(float van, float naar)
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / duur)
        {
            Toon(Mathf.Lerp(van, naar, t));
            yield return null;
        }
        Toon(naar);
    }

    public void Toon(float a) => Toon(a, Color.white);

    /// <summary>Dekt het beeld van de speler af met een kleur. a = 0: niets, 1: helemaal.</summary>
    public void Toon(float a, Color kleur)
    {
        var cam = Camera.main;
        if (cam == null) return;
        if (_vlak == null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "Vervaging";
            Destroy(go.GetComponent<Collider>());
            go.transform.localScale = Vector3.one * 2f;
            _vlak = go.GetComponent<Renderer>();
            _vlak.sharedMaterial = vervaagMateriaal;
            _vlak.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        if (_vlak.transform.parent != cam.transform)
        {
            _vlak.transform.SetParent(cam.transform, false);
            _vlak.transform.localPosition = new Vector3(0f, 0f, 0.2f);
            _vlak.transform.localRotation = Quaternion.identity;
        }
        _vlak.enabled = a > 0.001f;
        kleur.a = a;
        _blok.SetColor(BaseColor, kleur);
        _vlak.SetPropertyBlock(_blok);
    }
}
