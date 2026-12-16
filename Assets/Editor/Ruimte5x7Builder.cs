using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static SupermarktV2Builder;
using Object = UnityEngine.Object;

/// <summary>
/// Bouwt de drie werelden voor een echte loopruimte van 6 x 8 m: huis, straat en LifeMart (bestanden heten nog _5x7).
/// Menu: LifeLine/5x7. De oorspronkelijke scenes worden alleen gelezen, nooit overschreven.
///
/// In alle scenes geldt: midden van de ruimte = oorsprong van 'EchteRuimte', X = breedte (6 m), Z = lengte (8 m), +Z = noord.
/// De wissel naar de volgende scene gebeurt in een portaal in een hoek: een kamertje van 1,5 x 1,5 m dat in beide scenes gelijk is.
/// De route: huis (één open kamer, halletje zuidwest) → straat (om de hoek van huis 9 → LifeMart-sluis noordoost) → LifeMart (één rondje).
/// </summary>
public static partial class Ruimte5x7Builder
{
    public const string HuisScene = "Assets/Scenes/Rens_livingroom_5x7.unity";
    public const string StraatScene = "Assets/Straat_Normal_5x7.unity";
    public const string WinkelScene = "Assets/Supermarkt_LifeMart_5x7.unity";
    const string HuisBron = "Assets/Scenes/Rens_livingroom_CameraTest.unity";
    const string StraatBron = "Assets/Straat_Normal.unity";

    const string Root = "Assets/LifeLine/Ruimte";
    const string SpelerPrefab = Root + "/Speler_5x7.prefab";
    const string RigBron = "Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";

    const float HB = 3f, HL = 4f;           // halve breedte en lengte van de echte ruimte (6 x 8 m)

    // ---------------------------------------------------------------- menu

    [MenuItem("LifeLine/5x7/Bouw huis, straat en LifeMart")]
    public static void BouwMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!EditorUtility.DisplayDialog("5x7-scenes opnieuw bouwen",
                "Dit overschrijft de drie scenes met _5x7 in de naam en de prefab Speler_5x7. Aanpassingen die je daarin met de hand hebt gedaan, gaan verloren. De oorspronkelijke scenes blijven zoals ze zijn.",
                "Overschrijven", "Annuleren")) return;
        BouwSpeler(); BouwHuis(); BouwStraat(); BouwWinkel();
    }

    static void Controleer()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("De Editor staat in Play.");
        for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            if (EditorSceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Er staat een scene open met onopgeslagen wijzigingen. Sla die eerst op.");
    }

    static void LaadMaterialen()
    {
        Materialen();
        s_pak = PakMesh();
        s_rng = new System.Random(11);
        foreach (string pad in Directory.GetFiles("Assets/LifeLine/Straat/Materials", "*.mat"))
            M["S:" + Path.GetFileNameWithoutExtension(pad)] = AssetDatabase.LoadAssetAtPath<Material>(pad.Replace('\\', '/'));
        // Materialen van het huis: dezelfde plaatjes als in de oorspronkelijke kamer.
        const string h = "Assets/Claude_dont_touch_this_folder/prefabs_CH1/House (scene1.1)/textures/";
        EigenMat("H:Behang", "#F6EEE6", h + "wallpaper_striped 4.jpeg");
        EigenMat("H:Tegel", "#FFFFFF", h + "Tiles105_1K-PNG_Color.png");
        EigenMat("H:Hout", "#FFFFFF", h + "WoodFloor051_1K-PNG_Color.png");
        EigenMat("H:Badvloer", "#FFFFFF", h + "Tiles138_1K-PNG_Color.png");
        EigenMat("H:Tafel", "#FFFFFF", h + "Wood049_1K-PNG_Color.png");
        EigenMat("H:Deur", "#FFFFFF", h + "Wood026_1K-PNG_Color.png");
        EigenMat("H:Kozijn", "#9C7B58", null);
        EigenMat("H:Plafond", "#EFE9DC", null);
        EigenMat("H:Lucht", "#A5C6FA", null, 0.9f);
        EigenMat("H:Lamp", "#FFF3D6", null, 1.3f);
        EigenMat("H:Wit", "#FFFFFF", null, 1.2f);
    }

    static void EigenMat(string sleutel, string hex, string textuur, float gloed = 0f)
    {
        string pad = $"{Root}/{(sleutel[0] == 'W' ? "Winkel" : "Huis")}_{sleutel[2..]}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(pad);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, pad);
        }
        mat.SetColor("_BaseColor", Kleur(hex));
        if (textuur != null)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(textuur);
            if (tex == null)
            {
                string guid = AssetDatabase.FindAssets(Path.GetFileNameWithoutExtension(textuur) + " t:Texture2D").FirstOrDefault();
                if (guid == null) throw new FileNotFoundException(textuur);
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid));
            }
            mat.SetTexture("_BaseMap", tex);
        }
        mat.SetFloat("_Smoothness", 0.1f);
        if (gloed > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            mat.SetColor("_EmissionColor", Kleur(hex).linear * gloed);
        }
        EditorUtility.SetDirty(mat);
        M[sleutel] = mat;
    }

    /// <summary>Kopie van een LifeMart-materiaal met een eigen tegelmaat, voor een vloer of plafond van 5 x 7 m.</summary>
    static void KopieMat(string bron, string sleutel, Vector2 schaal, string kleur = null)
    {
        string pad = $"{Root}/Winkel_{sleutel[2..]}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(pad);
        if (mat == null) { mat = new Material(M[bron]); AssetDatabase.CreateAsset(mat, pad); }
        else mat.CopyPropertiesFromMaterial(M[bron]);
        mat.SetTextureScale("_BaseMap", schaal);
        if (kleur != null) mat.SetColor("_BaseColor", Kleur(kleur));
        EditorUtility.SetDirty(mat);
        M[sleutel] = mat;
    }

    static Material ShaderMat(string naam, string shader)
    {
        string pad = $"{Root}/{naam}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(pad);
        if (mat == null) { mat = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(mat, pad); }
        return mat;
    }

    // ---------------------------------------------------------------- speler, ruimte en grensmuren

    public static string BouwSpeler()
    {
        Controleer();
        LaadMaterialen();
        var root = new GameObject("EchteRuimte_5x7");
        try
        {
            var ruimte = root.AddComponent<EchteRuimte>();
            ruimte.breedte = HB * 2; ruimte.lengte = HL * 2;
            var keuze = root.AddComponent<SpelerKeuze>();

            // Desktop: WASD, om te bouwen en te testen zonder bril.
            var d = Groep("Speler_Desktop", root.transform, new Vector3(0, 0.02f, 0)).gameObject;
            var cc = d.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.22f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.2f; cc.skinWidth = 0.03f;
            var cam = new GameObject("Main Camera") { tag = "MainCamera" };
            cam.transform.SetParent(d.transform, false);
            cam.transform.localPosition = new Vector3(0, 1.65f, 0);
            var c = cam.AddComponent<Camera>();
            c.fieldOfView = 75f; c.nearClipPlane = 0.03f; c.farClipPlane = 300f;
            cam.AddComponent<AudioListener>();
            var sw = d.AddComponent<SimpleWalker>();
            sw.cameraTransform = cam.transform; sw.walkSpeed = 1.3f; sw.runSpeed = 2.4f; sw.versnelling = 6f;
            GameObjectUtility.SetStaticEditorFlags(Vorm(PrimitiveType.Capsule, "Lijf", d.transform, new Vector3(0, 0.9f, 0), new Vector3(0.45f, 0.85f, 0.45f), "Actie"), 0);

            // VR: de rig uit de Starter Assets, zonder teleport of zwaartekracht. Lopen met de sticks via VRLopen.
            var vr = Groep("Speler_VR", root.transform).gameObject;
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(RigBron), vr.transform);
            rig.transform.Find("Locomotion").gameObject.SetActive(false);
            rig.GetComponent<CharacterController>().enabled = false;
            rig.AddComponent<VRLopen>();
            rig.GetComponent<Unity.XR.CoreUtils.XROrigin>().RequestedTrackingOriginMode = Unity.XR.CoreUtils.XROrigin.TrackingOriginMode.Floor;
            rig.GetComponentInChildren<Camera>().nearClipPlane = 0.03f;
            foreach (var ray in rig.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor>(true))
                if (ray.name.StartsWith("Teleport")) ray.gameObject.SetActive(false);
            foreach (var m in rig.GetComponentsInChildren<MonoBehaviour>(true)) // leest de joystick uit om de teleportstraal weer aan te zetten
                if (m != null && m.GetType().Name == "ControllerInputActionManager") m.enabled = false;
            foreach (var n in rig.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.NearFarInteractor>(true))
                n.interactionLayers = ~0;
            new GameObject("XR Interaction Manager").AddComponent<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>().transform.SetParent(vr.transform, false);

            var lijf = Vorm(PrimitiveType.Capsule, "Lijf_VR", root.transform, new Vector3(0, 0.9f, 0), new Vector3(0.45f, 0.85f, 0.45f), "Actie");
            GameObjectUtility.SetStaticEditorFlags(lijf, 0);

            keuze.desktop = d; keuze.vr = vr; keuze.vrOorsprong = rig.transform; keuze.vrLijf = lijf.transform;

            // Grensmuren en, voor de desktopspeler, een harde rand.
            var g = Groep("Grensmuren", root.transform).gameObject.AddComponent<GrensMuren>();
            var mat = ShaderMat("GrensMuur", "LifeLine/GrensMuur");
            (string naam, Vector3 pos, float b, Vector3 n)[] wanden =
            {
                ("Oost", new Vector3(HB, 1.3f, 0), HL * 2, Vector3.left), ("Noord", new Vector3(0, 1.3f, HL), HB * 2, Vector3.back),
                ("West", new Vector3(-HB, 1.3f, 0), HL * 2, Vector3.right), ("Zuid", new Vector3(0, 1.3f, -HL), HB * 2, Vector3.forward),
            };
            for (int i = 0; i < 4; i++)
            {
                var w = Vorm(PrimitiveType.Quad, "Grens_" + wanden[i].naam, g.transform, wanden[i].pos, new Vector3(wanden[i].b, 2.6f, 1), "Actie");
                w.transform.localRotation = Quaternion.LookRotation(-wanden[i].n);
                GameObjectUtility.SetStaticEditorFlags(w, 0);
                var r = w.GetComponent<Renderer>();
                r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.enabled = false;
                g.muren[i] = r;
                Blok(g.transform, "Rand_" + wanden[i].naam, wanden[i].pos - wanden[i].n * 0.1f, wanden[i].n.x != 0 ? new Vector3(0.2f, 3f, HL * 2) : new Vector3(HB * 2, 3f, 0.2f));
            }
            g.handen = new[] { "Left Controller", "Right Controller" }.Select(n => rig.GetComponentsInChildren<Transform>(true).First(x => x.name == n)).ToArray();
            foreach (var oog in new[] { c, rig.GetComponentInChildren<Camera>() })
            {
                oog.clearFlags = CameraClearFlags.SolidColor; oog.backgroundColor = Kleur("#A5C6FA"); // de lucht van de straat
            }
            vr.SetActive(false); lijf.SetActive(false);

            ShaderMat("Vervaging", "LifeLine/Vervaging");
            PrefabUtility.SaveAsPrefabAsset(root, SpelerPrefab);
        }
        finally { Object.DestroyImmediate(root); }
        AssetDatabase.SaveAssets();
        return SpelerPrefab;
    }

    /// <summary>Zet speler, ruimte en grensmuren neer. start = plek in de ruimte, alleen voor desktop.</summary>
    static EchteRuimte ZetRuimte(Vector3 pos, Vector2 start, float kijk)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SpelerPrefab));
        go.transform.position = pos;
        var d = go.GetComponent<SpelerKeuze>().desktop.transform;
        d.localPosition = new Vector3(start.x, 0.02f, start.y);
        d.localRotation = Quaternion.Euler(0, kijk, 0);
        return go.GetComponent<EchteRuimte>();
    }

    static SceneOvergang Overgang(string naar, Vector4 zone)
    {
        var o = new GameObject("SceneOvergang").AddComponent<SceneOvergang>();
        o.scenePad = naar; o.zone = zone; o.vervaagMateriaal = ShaderMat("Vervaging", "LifeLine/Vervaging");
        return o;
    }

    // ---------------------------------------------------------------- ring en portaal

    // Portalen zijn 1,5 x 1,5 m, in een hoek. Op straat en in LifeMart zijn de gangen om de kern even breed.
    const float PortaalZij = 1.5f;
    const float KernX = HB - PortaalZij, KernZ = HL - PortaalZij;   // straat en LifeMart: je loopt om deze kern heen
    const float PortaalPlafond = 2.3f, PortaalDeurB = 0.75f, PortaalDeurH = 2.05f, PortaalDik = 0.14f;

    /// <summary>
    /// Klein kamertje in een hoek van de ring, waar de volgende scene ongemerkt wordt geladen.
    /// binnen = richting van het midden naar de deur waardoor je binnenkomt; verder = naar de deur waardoor je verder loopt (90 graden linksom).
    /// Van binnen is het in beide scenes precies gelijk. Alleen de buitenkant (buitenMuur, dak) past bij de scene.
    /// </summary>
    static Portaal BouwPortaal(Transform t, Vector2 midden, Vector2 binnen, Vector2 verder, bool sluis, string naar, string buitenMuur, float muurH, string dak = null)
    {
        if (sluis) { EigenMat("W:Wit", "#F7F7F3", null); EigenMat("W:Folie", "#DCE4E5", null, 0.12f); }
        var p = Groep(sluis ? "Portaal_Sluis" : "Portaal_Halletje", t, new Vector3(midden.x, 0, midden.y));
        string muur = sluis ? "W:Wit" : "H:Behang";
        float h = PortaalZij / 2;
        Vector3 V(Vector2 v) => new(v.x, 0, v.y);

        Vlak("Vloer", p, new Vector3(0, 0.008f, 0), PortaalZij, PortaalZij, Vector3.up, Vector3.forward, sluis ? "S:Grijs" : "H:Tegel");
        Vlak("Plafond", p, new Vector3(0, PortaalPlafond, 0), PortaalZij, PortaalZij, Vector3.down, Vector3.forward, sluis ? "W:Wit" : "H:Plafond");
        if (dak != null) Blok(p, "Dak", new Vector3(0, muurH + 0.06f, 0), new Vector3(PortaalZij + 0.34f, 0.12f, PortaalZij + 0.34f), dak);

        PortaalMuur(p, -binnen, Vector2.zero, muur, buitenMuur, muurH, sluis);
        PortaalMuur(p, -verder, Vector2.zero, muur, buitenMuur, muurH, sluis);
        var inDeur = PortaalMuur(p, binnen, verder, muur, buitenMuur, muurH, sluis);
        var uitDeur = PortaalMuur(p, verder, binnen, muur, buitenMuur, muurH, sluis);

        // Licht: een lamp die straks even flikkert.
        Light lamp;
        if (sluis)
        {
            Vlak("TL", p, new Vector3(0, PortaalPlafond - 0.005f, 0), 0.12f, 1.0f, Vector3.down, V(binnen), "TL");
            lamp = Lamp(p, new Vector3(0, 2.0f, 0), new Color(0.95f, 0.98f, 1f), 1.1f, 2.6f);
        }
        else
        {
            var kap = Vorm(PrimitiveType.Cylinder, "Plafondlamp", p, new Vector3(0, PortaalPlafond - 0.04f, 0), new Vector3(0.32f, 0.04f, 0.32f), "H:Lamp");
            kap.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            lamp = Lamp(p, new Vector3(0, 1.8f, 0), new Color(1f, 0.88f, 0.68f), 1.0f, 2.6f);
        }

        // Deurmat voor de deur waar je verder gaat.
        var mat = Blok(p, "Deurmat", V(verder) * (h - 0.38f) + Vector3.up * 0.012f, Vector3.one, "Donker");
        mat.transform.localRotation = Quaternion.LookRotation(V(verder));
        mat.transform.localScale = new Vector3(0.8f, 0.012f, 0.5f);

        // Tegen de muur waar je naar kijkt als je binnenkomt.
        var wand = Groep("Wand", p, -V(binnen) * (h - PortaalDik / 2));
        wand.localRotation = Quaternion.LookRotation(V(binnen));
        if (sluis)
        {
            Vlak("Poster", wand, new Vector3(-0.15f, 1.45f, 0.005f), 0.6f, 0.6f, Vector3.forward, Vector3.up, "Actie_prijs");
            Vlak("Logo", wand, new Vector3(-0.15f, 2.0f, 0.005f), 0.9f, 0.225f, Vector3.forward, Vector3.up, "Bord_logo");
            for (int i = 0; i < 4; i++) // stapel mandjes
                Blok(wand, "Mandje", new Vector3(0.45f, 0.1f + i * 0.06f, 0.25f), new Vector3(0.36f, 0.05f, 0.26f), "Salie");
        }
        else
        {
            Blok(wand, "Kapstok", new Vector3(0, 1.75f, 0.03f), new Vector3(0.9f, 0.05f, 0.05f), "H:Kozijn");
            foreach (float x in new[] { -0.3f, 0f, 0.3f })
                Blok(wand, "Haak", new Vector3(x, 1.71f, 0.07f), new Vector3(0.025f, 0.025f, 0.08f), "Donker");
            Blok(wand, "Jas", new Vector3(-0.3f, 1.3f, 0.1f), new Vector3(0.42f, 0.82f, 0.14f), "Olijf");
            Blok(wand, "Jas", new Vector3(0.02f, 1.34f, 0.1f), new Vector3(0.38f, 0.74f, 0.12f), "S:Terracotta");
            Blok(wand, "Bankje", new Vector3(0, 0.22f, 0.17f), new Vector3(0.9f, 0.05f, 0.32f), "H:Kozijn");
            foreach (int k in new[] { -1, 1 })
                Blok(wand, "Poot", new Vector3(k * 0.4f, 0.1f, 0.17f), new Vector3(0.04f, 0.2f, 0.28f), "H:Kozijn");
        }

        var portaal = p.gameObject.AddComponent<Portaal>();
        portaal.scenePad = naar; portaal.inDeur = inDeur; portaal.uitDeur = uitDeur; portaal.lamp = lamp; portaal.half = 0.4f;
        return portaal;
    }

    /// <summary>Muur van het portaal aan de kant 'kant'. Met naarHoek: een schuifdeur vlak bij de hoek van de kern, die de muur in schuift.</summary>
    static SchuifDeur PortaalMuur(Transform p, Vector2 kant, Vector2 naarHoek, string muur, string buiten, float muurH, bool sluis)
    {
        float h = PortaalZij / 2, d = PortaalDik, L = PortaalZij + d, B = PortaalDeurB, H = PortaalDeurH;
        var n = new Vector3(kant.x, 0, kant.y);
        var g = Groep(naarHoek == Vector2.zero ? "Muur" : "Deurmuur", p, n * h);
        g.localRotation = Quaternion.LookRotation(n);                  // lokaal +Z = naar buiten, X = langs de muur
        void Stuk(float x0, float x1, float y0, float y1)
        {
            if (x1 - x0 < 0.005f) return;
            Blok(g, "Muur", new Vector3((x0 + x1) / 2, (y0 + y1) / 2, 0), new Vector3(x1 - x0, y1 - y0, d), muur, true);
            Vlak("Buiten", g, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, d / 2 + 0.002f), x1 - x0, y1 - y0, Vector3.forward, Vector3.up, buiten);
        }
        if (naarHoek == Vector2.zero) { Stuk(-L / 2, L / 2, 0, muurH); return null; }

        // s loopt langs de muur naar de hoek van de kern; k zet s om naar lokaal X.
        float k = Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, n), new Vector3(naarHoek.x, 0, naarHoek.y)));
        float o1 = h - 0.06f, o0 = o1 - B;
        void StukS(float s0, float s1, float y0, float y1) => Stuk(Mathf.Min(k * s0, k * s1), Mathf.Max(k * s0, k * s1), y0, y1);
        StukS(-L / 2, o0, 0, muurH);           // hierin schuift de deur weg
        StukS(o1, L / 2, 0, muurH);
        StukS(o0, o1, H, muurH);
        string lijst = sluis ? "Donker" : "H:Kozijn";
        foreach (float s in new[] { o0, o1 })
            Blok(g, "Kozijn", new Vector3(k * s, H / 2, 0), new Vector3(0.05f, H, d + 0.02f), lijst);
        Blok(g, "Kozijn_Boven", new Vector3(k * (o0 + o1) / 2, H, 0), new Vector3(B + 0.05f, 0.05f, d + 0.02f), lijst);

        var deur = Groep("Deur", g, new Vector3(k * (o0 + o1) / 2, 0, 0));
        var blad = Groep("Blad", deur);
        string binnenkant = sluis ? "W:Folie" : "H:Deur";
        var delen = new List<GameObject>
        {
            Blok(blad, "Paneel", new Vector3(0, H / 2, 0), new Vector3(B, H - 0.01f, 0.04f), binnenkant, true),
            Vlak("Paneel_Buiten", blad, new Vector3(0, H / 2, 0.0215f), B, H - 0.01f, Vector3.forward, Vector3.up, binnenkant),
        };
        foreach (int z in new[] { -1, 1 })
        {
            delen.Add(Blok(blad, "Greep", new Vector3(k * (B / 2 - 0.09f), 1.02f, z * 0.03f), new Vector3(0.03f, 0.24f, 0.02f), sluis ? "Donker" : "S:Grijs"));
            if (sluis) delen.Add(Blok(blad, "Band", new Vector3(0, 1.05f, z * 0.0215f), new Vector3(B, 0.12f, 0.004f), "Salie"));
        }
        foreach (var x in delen) GameObjectUtility.SetStaticEditorFlags(x, 0);
        var s0 = deur.gameObject.AddComponent<SchuifDeur>();
        s0.blad = blad; s0.open = new Vector3(-k * B, 0, 0); s0.afstand = 1.1f; s0.duur = 0.8f;
        return s0;
    }

    /// <summary>Andere kleur voor de buitenkant van een deur, alleen waar het verhaal dat vraagt (de voordeur van huis 9).</summary>
    static void DeurBuiten(SchuifDeur deur, string mat) =>
        deur.blad.Find("Paneel_Buiten").GetComponent<Renderer>().sharedMaterial = M[mat];

    static void Publiek(Vector3 pos, Vector3 kijkNaar, float fov, string achtergrond)
    {
        var go = new GameObject("PubliekCamera");
        go.transform.position = pos;
        go.transform.LookAt(kijkNaar);
        var c = go.AddComponent<Camera>();
        c.fieldOfView = fov; c.farClipPlane = 120f; c.targetDisplay = 1;
        c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Kleur(achtergrond);
        go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().allowXRRendering = false; // niet in de bril
        go.AddComponent<AudienceDisplay>().orbit = false;
    }

    static void Bewaar(UnityEngine.SceneManagement.Scene s, string pad)
    {
        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s, pad);
        AssetDatabase.SaveAssets();
    }

    // ---------------------------------------------------------------- LifeMart

    const float WinkelH = 2.8f, BandY = 2.0f, SchapDiep = 0.35f, KoelDiep = 0.6f;
    const float OudB = 2.5f, OudL = 3.5f;   // koffie en kassa zijn ooit voor 5 x 7 m getekend; ze hangen aan de noordoosthoek
    const float GangX = (HB - KoelDiep + 0.4f) / 2;      // midden van het westelijke gangpad, onder de lichtlijnen
    const float GangOost = (HB - SchapDiep + 0.4f) / 2;  // midden van het oostelijke gangpad
    const string Lettertype = "Assets/VRTemplateAssets/Fonts/Inter/Inter-Regular SDF.asset";

    static readonly string[] Alles = { "melk", "brood", "pasta", "koffie", "soep", "rijst", "water", "iets" };
    static readonly string[] Koud = { "melk", "water", "melk", "iets" };
    static readonly string[] Minder = { "iets", "nogiets", "melk", "soep" };
    static readonly string[] Iets = { "iets", "nogiets", "koffie" };
    static readonly string[] MetSam = { "melk", "melk_sam", "sam", "iets" };
    static readonly string[] AlleenSam = { "melk_sam" };

    /// <summary>
    /// Een kleine to-go winkel van 6 x 8 m. Je komt binnen via de sluis in de noordoosthoek, EXIT-deur achterin.
    /// Links een koelwand, in het midden een laag schap waar je overheen kijkt, rechts schappen, koffie en de kassa.
    /// Langs het fruit, heen langs de koelwand (gewoon → Sam), terug langs de rechterwand (Sam → bijna leeg) naar de kassa.
    /// </summary>
    public static string BouwWinkel()
    {
        Controleer();
        LaadMaterialen();
        KopieMat("Vloer", "W:Vloer", new Vector2(2 * HB / 1.2f, 2 * HL / 1.2f), "#C9CAC4");   // grijze tegels van 60 cm
        EigenMat("W:Wand", "#EFEFEB", null);
        EigenMat("W:Wit", "#F7F7F3", null);
        EigenMat("W:Appel", "#B5362B", null); EigenMat("W:Sinaas", "#E08A22", null);
        EigenMat("W:Banaan", "#E6CB45", null); EigenMat("W:Peer", "#9CB24A", null);
        EigenMat("W:Warm", "#FFE2B0", null, 1.6f);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.84f, 0.85f, 0.82f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.reflectionIntensity = 0f;
        var l = new GameObject("Hoofdlicht").AddComponent<Light>();
        l.type = LightType.Directional; l.color = new Color(1f, 1f, 0.97f); l.intensity = 0.45f;
        l.shadows = LightShadows.Soft; l.shadowStrength = 0.4f;
        l.transform.rotation = Quaternion.Euler(75f, -35f, 0f);

        var t = new GameObject("LifeMart_5x7").transform;
        WinkelZaal(Groep("Zaal", t));
        WinkelKoelwand(Groep("Koelwand", t));
        WinkelSchappen(Groep("Schappen", t));
        WinkelFruit(Groep("Fruit", t));
        // Koffie en kassa staan nu langs de oostwand, op de terugweg naar de sluis.
        var koffie = Groep("Koffiehoek", t);
        WinkelKoffie(koffie);
        koffie.localPosition = new Vector3(HB - OudB, 0, HL - OudL - 2.475f);   // vast aan de noordoosthoek
        var kassa = Groep("Kassa", t);
        WinkelKassa(kassa);
        kassa.localRotation = Quaternion.Euler(0, 90f, 0);             // was: in de noordwand, nu: in de oostwand
        kassa.localPosition = new Vector3(-1.0f + HB - OudB, 0, 2.825f + HL - OudL);
        WinkelExit(Groep("Exit", t));
        ZetKlant(Houder("Klant", t, new Vector3(-HB + 0.55f, 0, HL - 0.8f), Vector3.forward), 0);

        // Sluis in de noordoosthoek: hier kom je binnen vanaf de straat.
        var sluis = BouwPortaal(t, new Vector2(HB - PortaalZij / 2, HL - PortaalZij / 2), Vector2.down, Vector2.left, true, "", "W:Wand", WinkelH);
        Muur(t, "Wand_Voor_Sluis", new Vector3(KernX + PortaalZij / 2, WinkelH / 2, KernZ - PortaalDik / 2 - 0.02f), PortaalZij + PortaalDik, WinkelH, Vector3.back, "W:Wand"); // de deur naar de straat zie je hier niet
        DeurBuiten(sluis.inDeur, "W:Folie");

        ZetRuimte(Vector3.zero, new Vector2(HB - PortaalZij / 2, HL - PortaalZij / 2), 270f);
        Overgang("", Vector4.zero);
        Publiek(new Vector3(2.8f, 11.5f, 0f), new Vector3(-0.1f, 0, 0f), 40f, "#2B2A20");
        Bewaar(scene, WinkelScene);
        return $"{WinkelScene}: {t.GetComponentsInChildren<Renderer>(true).Length} renderers";
    }

    static void WinkelZaal(Transform t)
    {
        Vlak("Vloer", t, Vector3.zero, 2 * HB, 2 * HL, Vector3.up, Vector3.forward, "W:Vloer");
        Blok(t, "Botsing_Vloer", new Vector3(0, -0.1f, 0.5f), new Vector3(8f, 0.2f, 12f));
        // Donker plafond met lange lichtlijnen, zoals in een kleine stadswinkel.
        Vlak("Plafond", t, new Vector3(0, WinkelH, 0), 2 * HB, 2 * HL, Vector3.down, Vector3.forward, "Donker");
        foreach (float x in new[] { -GangX, GangOost })
            Vlak("Lichtlijn", t, new Vector3(x, WinkelH - 0.01f, -0.2f), 0.09f, 2 * HL - 0.8f, Vector3.down, Vector3.forward, "TL");
        Vlak("Lichtlijn_Noord", t, new Vector3(-0.4f, WinkelH - 0.01f, HL - 1.05f), 2 * HB - 2.4f, 0.09f, Vector3.down, Vector3.forward, "TL");
        Vlak("Lichtlijn_Zuid", t, new Vector3(0, WinkelH - 0.01f, -HL + 0.95f), 2 * HB - 1.6f, 0.09f, Vector3.down, Vector3.forward, "TL");

        // Muren. De sluis (noordoosthoek, 1,5 x 1,5 m) heeft eigen muren; het kassaraam zit in de oostwand.
        float h = WinkelH, kz0 = HL - 3.175f, kz1 = HL - 1.625f;
        Muur(t, "Muur_West", new Vector3(-HB, h / 2, 0), 2 * HL, h, Vector3.right, "W:Wand");
        Muur(t, "Muur_Oost", new Vector3(HB, h / 2, (-HL + kz0) / 2), kz0 + HL, h, Vector3.left, "W:Wand");
        Muur(t, "Muur_Oost_Noord", new Vector3(HB, h / 2, (kz1 + KernZ) / 2), KernZ - kz1, h, Vector3.left, "W:Wand");
        Muur(t, "Muur_Boven_Kassa", new Vector3(HB, (h + 2.2f) / 2, (kz0 + kz1) / 2), kz1 - kz0, h - 2.2f, Vector3.left, "W:Wand");
        Muur(t, "Muur_Zuid", new Vector3(0, h / 2, -HL), 2 * HB, h, Vector3.forward, "W:Wand");
        Muur(t, "Muur_Noord", new Vector3((-HB + KernX) / 2, h / 2, HL), HB + KernX, h, Vector3.back, "W:Wand");
        Vlak("Logo", t, new Vector3((KernX - HB) / 2, 2.55f, HL - 0.005f), 1.3f, 0.325f, Vector3.back, Vector3.up, "Bord_logo");
        Vlak("Vloersticker", t, new Vector3(-GangX, 0.006f, 1.0f), 0.9f, 0.9f, Vector3.up, Vector3.back, "Vloer_sticker");

        // Hangborden boven de paden.
        Hangbord(t, new Vector3(-GangX, 2.3f, 0.3f), 1.2f, 0.28f, "Fresh & cold");
        Hangbord(t, new Vector3(GangOost, 2.3f, -1.9f), 1.2f, 0.28f, "Snacks & more");

        // Hoeken zonder schap.
        Blok(t, "Hoek_Zuidwest", new Vector3(-HB + KoelDiep / 2, BandY / 2, -HL + SchapDiep / 2), new Vector3(KoelDiep, BandY, SchapDiep), "W:Wand", true);
        Blok(t, "Hoek_Zuidoost", new Vector3(HB - SchapDiep / 2, BandY / 2, -HL + SchapDiep / 2), new Vector3(SchapDiep, BandY, SchapDiep), "W:Wand", true);
    }

    /// <summary>Tekst in het lettertype van de winkel, leesbaar vanaf de kant waar 'uit' heen wijst.</summary>
    static void Tekst(Transform t, string naam, Vector3 pos, Vector3 uit, float b, float h, string tekst, Color kleur)
    {
        var go = new GameObject(naam);
        go.transform.SetParent(t, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.LookRotation(-uit);
        var tmp = go.AddComponent<TMPro.TextMeshPro>();
        tmp.font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(Lettertype);
        tmp.rectTransform.sizeDelta = new Vector2(b, h);
        tmp.text = tekst;
        tmp.enableAutoSizing = true; tmp.fontSizeMin = 0.05f; tmp.fontSizeMax = 30f;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.fontStyle = TMPro.FontStyles.Bold;
        tmp.color = kleur;
        tmp.ForceMeshUpdate();
    }

    /// <summary>Groen bord aan twee draadjes, met aan beide kanten dezelfde tekst (noord en zuid).</summary>
    static void Hangbord(Transform t, Vector3 pos, float b, float h, string tekst)
    {
        var g = Groep("Hangbord", t, pos);
        Blok(g, "Bord", Vector3.zero, new Vector3(b, h, 0.03f), "Salie");
        foreach (int k in new[] { -1, 1 })
        {
            Blok(g, "Draad", new Vector3(k * (b / 2 - 0.08f), (WinkelH - pos.y + h / 2) / 2, 0), new Vector3(0.008f, WinkelH - pos.y - h / 2, 0.008f), "Donker");
            Tekst(g, "Tekst", new Vector3(0, 0, k * 0.017f), new Vector3(0, 0, k), b - 0.08f, h - 0.06f, tekst, Color.white);
        }
    }

    /// <summary>Schap. midden = voorkant op de vloer, uit = kant waar je staat.</summary>
    static Transform Schap(Transform ouder, Vector3 midden, Vector3 uit, float lengte, float diep, string[] aanbod, float hoog = BandY, int planken = 4)
    {
        var t = Groep("Schap", ouder, midden);
        t.localRotation = Quaternion.LookRotation(uit);
        float m = -diep / 2, stap = (hoog - 0.2f) / planken;
        Blok(t, "Rug", new Vector3(0, hoog / 2, -diep + 0.02f), new Vector3(lengte, hoog, 0.04f), "Schap");
        Blok(t, "Plint", new Vector3(0, 0.06f, m - 0.01f), new Vector3(lengte, 0.12f, diep - 0.02f), "Donker");
        Blok(t, "Top", new Vector3(0, hoog - 0.03f, m), new Vector3(lengte, 0.06f, diep), "Salie");
        foreach (int k in new[] { -1, 1 })
            Blok(t, "Wang", new Vector3(k * (lengte / 2 - 0.015f), hoog / 2, m), new Vector3(0.03f, hoog, diep - 0.02f), "W:Wit");
        for (int p = 0; p < planken; p++)
        {
            float y = 0.14f + p * stap;
            Blok(t, "Plank", new Vector3(0, y, m), new Vector3(lengte - 0.06f, 0.03f, diep - 0.01f), "Schap");
            Vlak("Prijsstrip", t, new Vector3(0, y - 0.03f, 0.002f), lengte - 0.06f, 0.085f, Vector3.forward, Vector3.up, "Prijsstrip");
            RijPakken(t, new Vector3(0, y + 0.015f, -0.12f), Vector3.forward, lengte - 0.08f, aanbod);
        }
        Botsing(t, new Vector3(0, hoog / 2, m), new Vector3(lengte, hoog, diep));
        return t;
    }

    /// <summary>Open koelmeubel: verlichte kap, schuin oplopende planken en een rooster onderin.</summary>
    static void Koeling(Transform ouder, Vector3 midden, Vector3 uit, float lengte, string[] aanbod)
    {
        const float h = 2.0f, d = KoelDiep;
        var t = Groep("Koeling", ouder, midden);
        t.localRotation = Quaternion.LookRotation(uit);
        Blok(t, "Sokkel", new Vector3(0, 0.14f, -d / 2 + 0.03f), new Vector3(lengte, 0.28f, d - 0.06f), "Donker");
        Blok(t, "Rooster", new Vector3(0, 0.29f, -0.07f), new Vector3(lengte - 0.04f, 0.03f, 0.12f), "Donker");
        Blok(t, "Rug", new Vector3(0, h / 2, -d + 0.02f), new Vector3(lengte, h, 0.04f), "Koel");
        Blok(t, "Kap", new Vector3(0, h - 0.09f, -d / 2 + 0.02f), new Vector3(lengte, 0.18f, d - 0.04f), "Salie");
        Vlak("Kaplicht", t, new Vector3(0, h - 0.185f, -0.12f), lengte - 0.04f, 0.05f, Vector3.down, Vector3.forward, "TL");
        foreach (int k in new[] { -1, 1 })
            Blok(t, "Wang", new Vector3(k * (lengte / 2 - 0.02f), h / 2, -d / 2), new Vector3(0.04f, h, d), "Salie");
        for (int p = 0; p < 4; p++)
        {
            float y = 0.32f + p * 0.37f, diep = 0.52f - p * 0.07f, voor = -d + 0.04f + diep;
            Blok(t, "Plank", new Vector3(0, y, voor - diep / 2), new Vector3(lengte - 0.08f, 0.025f, diep), "Schap");
            Vlak("Prijsstrip", t, new Vector3(0, y - 0.025f, voor + 0.002f), lengte - 0.08f, 0.07f, Vector3.forward, Vector3.up, "Prijsstrip");
            RijPakken(t, new Vector3(0, y + 0.013f, voor - 0.1f), Vector3.forward, lengte - 0.1f, aanbod);
        }
        Botsing(t, new Vector3(0, h / 2, -d / 2), new Vector3(lengte, h, d));
    }

    static void WinkelKoelwand(Transform t)
    {
        // Westwand, van noord naar zuid: gewoon → met Sam → alleen Sam.
        string[][] aanbod = { Koud, MetSam, AlleenSam };
        const float noord = HL - 0.9f, zuid = -HL + SchapDiep, l = (noord - zuid) / 3;
        for (int i = 0; i < 3; i++)
            Koeling(t, new Vector3(-HB + KoelDiep, 0, noord - l * (i + 0.5f)), Vector3.right, l, aanbod[i]);
    }

    static void Actiebord(Transform t, Vector3 pos, Vector3 uit, string mat) => Vlak("Normaaltje", t, pos, 0.24f, 0.24f, uit, Vector3.up, mat);

    static void WinkelSchappen(Transform t)
    {
        // Middenschap van 1,4 m: je kijkt eroverheen de hele winkel in.
        const float hoog = 1.4f, half = 0.4f;
        Schap(t, new Vector3(-half, 0, 0.75f), Vector3.left, 1.5f, half, Alles, hoog, 3);
        Schap(t, new Vector3(-half, 0, -0.75f), Vector3.left, 1.5f, half, MetSam, hoog, 3);
        Schap(t, new Vector3(half, 0, -0.75f), Vector3.right, 1.5f, half, AlleenSam, hoog, 3);
        Schap(t, new Vector3(half, 0, 0.75f), Vector3.right, 1.5f, half, Minder, hoog, 3);
        Schap(t, new Vector3(0, 0, 1.8f), Vector3.forward, 0.78f, 0.3f, Alles, hoog, 3);
        Schap(t, new Vector3(0, 0, -1.8f), Vector3.back, 0.78f, 0.3f, AlleenSam, hoog, 3);
        Actiebord(t, new Vector3(0, hoog + 0.14f, 1.79f), Vector3.forward, "Actie_prijs");
        Blok(t, "Actiebord_Voet", new Vector3(0, hoog + 0.01f, 1.75f), new Vector3(0.03f, 0.03f, 0.03f), "Donker");
        Actiebord(t, new Vector3(-half - 0.01f, hoog - 0.06f, -0.75f), Vector3.left, "Actie_sam");
        Actiebord(t, new Vector3(half + 0.01f, hoog - 0.06f, 0.75f), Vector3.right, "Actie_sam");

        // Alleen voor het publiek: bovenop het middenschap, vier regels.
        string[] woorden = { "THIS", "IS", "NOT", "NORMAL" };
        for (int r = 0; r < woorden.Length; r++)
        {
            float x = -0.33f + r * 0.22f, stap = 0.3f;
            for (int i = 0; i < woorden[r].Length; i++)
                Vlak("Letter", t, new Vector3(x, hoog + 0.004f, (i - (woorden[r].Length - 1) / 2f) * stap), stap, 0.21f, Vector3.up, Vector3.left, "Letter_" + woorden[r][i]);
        }

        // Oostwand (terug, van zuid naar noord): alleen Sam → bijna niets meer. Daarna koffie en de kassa.
        const float noord = HL - 4.9f, zuid = -HL + SchapDiep, l = (noord - zuid) / 2;
        string[][] oost = { Iets, AlleenSam };
        for (int i = 0; i < 2; i++)
            Schap(t, new Vector3(HB - SchapDiep, 0, noord - l * (i + 0.5f)), Vector3.left, l, SchapDiep, oost[i]);
        // Zuidwand naast de EXIT-deur.
        const float w0 = -HB + KoelDiep, o1 = HB - SchapDiep;
        Schap(t, new Vector3((w0 - 0.75f) / 2, 0, -HL + SchapDiep), Vector3.forward, -0.75f - w0, SchapDiep, AlleenSam);
        Schap(t, new Vector3((0.75f + o1) / 2, 0, -HL + SchapDiep), Vector3.forward, o1 - 0.75f, SchapDiep, AlleenSam);
    }

    /// <summary>Fruit in kistjes op een trapje, links van de ingang.</summary>
    static void WinkelFruit(Transform t)
    {
        const float x0 = -HB + 0.05f, x1 = -0.9f, kist = (x1 - x0) / 3;
        string[] soorten = { "W:Appel", "W:Sinaas", "W:Banaan", "W:Peer", "W:Appel", "W:Sinaas", "W:Peer", "W:Banaan", "W:Appel" };
        var rng = new System.Random(3);
        for (int trede = 0; trede < 3; trede++)
        {
            float y = 0.5f + trede * 0.2f, z = HL - 0.37f + trede * 0.13f;
            Blok(t, "Trede", new Vector3((x0 + x1) / 2, y / 2, z), new Vector3(x1 - x0, y, 0.3f), "S:Hout_Licht", true);
            for (int k = 0; k < 3; k++)
            {
                float mx = x0 + kist * (k + 0.5f);
                var g = Groep("Kist", t, new Vector3(mx, y, z));
                Blok(g, "Bodem", new Vector3(0, 0.01f, 0), new Vector3(kist - 0.03f, 0.02f, 0.28f), "S:Hout");
                foreach (int s in new[] { -1, 1 })
                {
                    Blok(g, "Rand", new Vector3(0, 0.05f, s * 0.135f), new Vector3(kist - 0.03f, 0.09f, 0.015f), "S:Hout");
                    Blok(g, "Rand", new Vector3(s * (kist / 2 - 0.022f), 0.05f, 0), new Vector3(0.015f, 0.09f, 0.28f), "S:Hout");
                }
                string mat = soorten[trede * 3 + k];
                bool banaan = mat == "W:Banaan";
                for (int a = 0; a < 5; a++)
                    for (int b = 0; b < 3; b++)
                    {
                        var v = new Vector3(-0.18f + a * 0.09f, 0.06f + (float)rng.NextDouble() * 0.02f, -0.08f + b * 0.08f);
                        Vorm(PrimitiveType.Sphere, "Fruit", g, v, banaan ? new Vector3(0.05f, 0.05f, 0.15f) : Vector3.one * 0.08f, mat);
                    }
            }
        }
        Vlak("Prijsbordje", t, new Vector3((x0 + x1) / 2, 0.32f, HL - 0.525f), 0.3f, 0.3f, Vector3.back, Vector3.up, "Actie_prijs");
    }

    /// <summary>Koffie om mee te nemen: toonbank met twee automaten, bekers en drie warme hanglampen.</summary>
    static void WinkelKoffie(Transform t)
    {
        const float HB = OudB, x0 = 1.9f, z0 = 1.1f, z1 = 2.75f, hoog = 0.92f;   // getekend voor 5 x 7; de groep schuift mee
        float mx = (x0 + HB) / 2, mz = (z0 + z1) / 2;
        Blok(t, "Toonbank", new Vector3(mx, hoog / 2, mz), new Vector3(HB - x0, hoog, z1 - z0), "S:Hout_Licht", true);
        Blok(t, "Blad", new Vector3(mx, hoog + 0.015f, mz), new Vector3(HB - x0 + 0.04f, 0.03f, z1 - z0 + 0.04f), "W:Wit");
        foreach (float z in new[] { 2.3f, 1.75f })
        {
            var m = Groep("Koffieautomaat", t, new Vector3(2.2f, hoog + 0.03f, z));
            Blok(m, "Kast", new Vector3(0, 0.35f, 0), new Vector3(0.42f, 0.7f, 0.45f), "Donker");
            Blok(m, "Front", new Vector3(-0.215f, 0.48f, 0), new Vector3(0.01f, 0.36f, 0.38f), "Salie");
            Blok(m, "Uitloop", new Vector3(-0.2f, 0.2f, 0), new Vector3(0.06f, 0.04f, 0.12f), "Schap");
            Vorm(PrimitiveType.Cylinder, "Beker", m, new Vector3(-0.19f, 0.05f, 0), new Vector3(0.08f, 0.05f, 0.08f), "W:Wit");
            Tekst(m, "Tekst", new Vector3(-0.222f, 0.52f, 0), Vector3.left, 0.34f, 0.2f, "coffee\nto go", Color.white);
        }
        for (int i = 0; i < 6; i++)
            Vorm(PrimitiveType.Cylinder, "Bekers", t, new Vector3(2.1f + (i % 2) * 0.12f, hoog + 0.16f, 1.25f + (i / 2) * 0.1f), new Vector3(0.085f, 0.13f, 0.085f), "W:Wit");
        // Broodjes in een mand, net bij het pad.
        Blok(t, "Mand", new Vector3(2.15f, hoog + 0.07f, 1.45f + 0.12f), new Vector3(0.3f, 0.1f, 0.06f), "S:Hout");
        Tekst(t, "Bord_Koffie", new Vector3(HB - 0.01f, 2.05f, mz), Vector3.left, 1.4f, 0.3f, "Coffee to go", Kleur("#726833"));
        Blok(t, "Wandplank", new Vector3(HB - 0.12f, 1.62f, mz), new Vector3(0.24f, 0.03f, 1.5f), "S:Hout_Licht");
        for (int i = 0; i < 8; i++)
            Vorm(PrimitiveType.Cylinder, "Bekers_Plank", t, new Vector3(HB - 0.12f, 1.72f, mz - 0.6f + i * 0.17f), new Vector3(0.09f, 0.09f, 0.09f), "W:Wit");
        foreach (float z in new[] { 1.3f, 1.92f, 2.55f })
        {
            Blok(t, "Snoer", new Vector3(2.05f, (WinkelH + 2.15f) / 2, z), new Vector3(0.01f, WinkelH - 2.15f, 0.01f), "Donker");
            Vorm(PrimitiveType.Cylinder, "Hanglamp", t, new Vector3(2.05f, 2.12f, z), new Vector3(0.2f, 0.05f, 0.2f), "Donker");
            Vlak("Hanglamp_Licht", t, new Vector3(2.05f, 2.068f, z), 0.17f, 0.17f, Vector3.down, Vector3.forward, "W:Warm");
        }
        Lamp(t, new Vector3(2.0f, 1.9f, mz), new Color(1f, 0.86f, 0.64f), 0.7f, 2.2f);
    }

    static void WinkelKassa(Transform t)
    {
        // Toonbank in het kassaraam. De caissière staat net buiten de echte ruimte.
        const float HB = OudB, HL = OudL, z = 3.275f;   // getekend voor 5 x 7; de groep schuift mee
        Blok(t, "Toonbank", new Vector3(1.725f, 0.45f, z), new Vector3(1.55f, 0.9f, 0.45f), "Salie", true);
        Blok(t, "Band", new Vector3(1.8f, 0.91f, z), new Vector3(1.2f, 0.03f, 0.3f), "Donker");
        Blok(t, "Rand", new Vector3(1.725f, 0.05f, z - 0.01f), new Vector3(1.55f, 0.1f, 0.45f), "Donker");
        Vlak("Nummer_9", t, new Vector3(2.2f, 0.5f, z - 0.23f), 0.36f, 0.36f, Vector3.back, Vector3.up, "Bord_9_aan");
        for (int p = 0; p < 3; p++) Pak(t, new Vector3(2.25f - p * 0.28f, 0.925f, z), Vector3.back, "melk_sam", 0.95f, p * 9f - 8f);
        Blok(t, "Botsing_Muur", new Vector3(1.725f, 1.6f, HL + 0.05f), new Vector3(1.55f, 1.4f, 0.1f));

        var hal = Groep("Kassahal", t);
        Vlak("Vloer", hal, new Vector3(1.725f, 0.004f, HL + 0.5f), 1.55f, 1f, Vector3.up, Vector3.forward, "W:Vloer");
        Vlak("Plafond", hal, new Vector3(1.725f, 2.2f, HL + 0.5f), 1.55f, 1f, Vector3.down, Vector3.forward, "TL");
        Vlak("Achter", hal, new Vector3(1.725f, 1.1f, HL + 1f), 1.55f, 2.2f, Vector3.back, Vector3.up, "W:Wand");
        Vlak("Zij_W", hal, new Vector3(0.95f, 1.1f, HL + 0.5f), 1f, 2.2f, Vector3.right, Vector3.up, "W:Wand");
        Vlak("Zij_O", hal, new Vector3(HB, 1.1f, HL + 0.5f), 1f, 2.2f, Vector3.left, Vector3.up, "W:Wand");
        Vlak("Totmorgen", hal, new Vector3(1.725f, 1.75f, HL + 0.99f), 1.4f, 0.35f, Vector3.back, Vector3.up, "Bord_totmorgen");
        ZetKassamedewerker(Houder("Kassamedewerker", hal, new Vector3(1.8f, 0, HL + 0.45f), Vector3.back));
        Tekst(t, "Bord_Kassa", new Vector3(1.725f, 2.5f, HL - 0.01f), Vector3.back, 1.4f, 0.3f, "Checkout", Kleur("#726833"));

        // Klantenscherm, naar wie door het oostelijke gangpad terugkomt.
        Vector3 kijk = new Vector3(0.3f, 0, -1f).normalized;
        var houder = Groep("Klantenscherm", t, new Vector3(1.2f, 1.33f, z - 0.05f));
        Blok(t, "Schermpaal", new Vector3(1.2f, 1.05f, z - 0.05f) - kijk * 0.07f, new Vector3(0.05f, 0.35f, 0.05f), "Donker");
        Blok(houder, "Behuizing", -kijk * 0.03f, new Vector3(0.6f, 0.4f, 0.05f), "Donker").transform.localRotation = Quaternion.LookRotation(-kijk);
        var beeld = Vlak("Beeld", houder, Vector3.zero, 0.56f, 0.35f, kijk, Vector3.up, "Scherm");
        GameObjectUtility.SetStaticEditorFlags(beeld, 0);
        var ks = houder.gameObject.AddComponent<KassaScherm>();
        ks.scherm = beeld.GetComponent<Renderer>(); ks.afstand = 1.4f; ks.winkelVanafZ = -1.5f; ks.eerstAchterin = true;
        ks.welkom = Tex("scherm_welkom"); ks.vraag = Tex("scherm_vraag"); ks.ja = Tex("scherm_ja"); ks.totaal = Tex("scherm_totaal");
    }

    /// <summary>Achterin: een EXIT-deur die niet opengaat, met een flikkerend bord.</summary>
    static void WinkelExit(Transform t)
    {
        float z = -HL + 0.05f;
        Botsing(t, new Vector3(0, BandY / 2, z), new Vector3(1.5f, BandY, 0.1f));
        foreach (int k in new[] { -1, 1 })
        {
            Blok(t, "Deur", new Vector3(k * 0.37f, 1.03f, z), new Vector3(0.72f, 2.06f, 0.05f), "Deur");
            Blok(t, "Stootplaat", new Vector3(k * 0.37f, 0.5f, z + 0.005f), new Vector3(0.66f, 0.75f, 0.05f), "Schap");
            Blok(t, "Raam", new Vector3(k * 0.37f, 1.5f, z + 0.005f), new Vector3(0.4f, 0.42f, 0.05f), "Geel_raam");
        }
        var bord = Groep("Uitgang", t, new Vector3(0, 2.42f, -HL + 0.06f));
        Blok(bord, "Kast", Vector3.zero, new Vector3(1.2f, 0.4f, 0.08f), "Donker");
        var beeld = Vlak("Beeld", bord, new Vector3(0, 0, 0.045f), 1.15f, 0.36f, Vector3.forward, Vector3.up, "Bord_uitgang");
        GameObjectUtility.SetStaticEditorFlags(beeld, 0);
        var fl = bord.gameObject.AddComponent<FlikkerLicht>();
        fl.bord = beeld.GetComponent<Renderer>();
        fl.lamp = Lamp(bord, new Vector3(0, -0.4f, 0.4f), new Color(0.55f, 1f, 0.68f), 0.5f, 1.6f);
        fl.aanKleur = M["Bord_uitgang"].GetColor("_EmissionColor");
    }
}