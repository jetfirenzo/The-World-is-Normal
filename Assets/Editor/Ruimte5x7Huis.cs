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
/// Het huis: één open, ruime kamer van 6 x 8 m, ingericht zoals de oorspronkelijke kamer, met een aparte badkamer.
/// Zuidoost slapen (bed, nachtkastje met wekker, kledingkast), noordoost wonen (haard, bank, salontafel),
/// noordwest koken en eten, zuid de badkamer (WC, wastafel met spiegel, douche), zuidwest het halletje met de voordeur.
/// Je loopt vrij rond; het midden blijft leeg. De meubels komen uit de oorspronkelijke scene, met hun scripts.
/// </summary>
public static partial class Ruimte5x7Builder
{
    const float KamerH = 2.6f;
    const float WX = HB - 0.1f, WZ = HL - 0.1f;   // binnenkant van de buitenmuren
    const float DeurB = 0.85f, DeurH = 2.05f;
    const string MuurMeshes = Root + "/Huis_Muren.asset";
    const string Toon = "Assets/Claude_dont_touch_this_folder/prefabs_CH1/House (scene1.1)/livingroom/Toon Furniture/Prefabs/";

    // Badkamer langs de zuidmuur, tussen het halletje en de slaaphoek.
    const float BadW = -HB + PortaalZij + 0.12f, BadO = 1.65f, BadN = -HL + 1.55f, BadDeurX = 0.1f;

    static int s_muurNr;

    public static string BouwHuis()
    {
        Controleer();
        LaadMaterialen();
        AssetDatabase.DeleteAsset(MuurMeshes);
        AssetDatabase.CreateAsset(new Mesh { name = "Huis_Muren" }, MuurMeshes);
        s_muurNr = 0;

        AssetDatabase.DeleteAsset(HuisScene);
        if (!AssetDatabase.CopyAsset(HuisBron, HuisScene)) throw new IOException("Kopie van het huis mislukt.");
        var scene = EditorSceneManager.OpenScene(HuisScene, OpenSceneMode.Single);
        var roots = scene.GetRootGameObjects();
        Transform Bron(string naam) => roots.First(r => r != null && r.name == naam).transform;

        var slaap = Bron("bedroom_furniture"); var woon = Bron("livingroom_kitchen_furniture"); var bad = Bron("bathroom_furniture");
        foreach (var r in roots)
            if (r != slaap.gameObject && r != woon.gameObject && r != bad.gameObject && r.name != "sound") Object.DestroyImmediate(r);

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.76f, 0.75f, 0.72f);
        RenderSettings.ambientEquatorColor = new Color(0.67f, 0.65f, 0.61f);
        RenderSettings.ambientGroundColor = new Color(0.50f, 0.47f, 0.43f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.reflectionIntensity = 0f;
        var zon = new GameObject("Daglicht").AddComponent<Light>();
        zon.type = LightType.Directional; zon.intensity = 0.4f; zon.color = new Color(1f, 0.97f, 0.92f);
        zon.shadows = LightShadows.Soft; zon.shadowStrength = 0.45f; zon.transform.rotation = Quaternion.Euler(62f, -120f, 0);

        var huis = new GameObject("Huis_5x7").transform;
        var k = Groep("Kamer", huis);
        Vloer(k, "Vloer", 0, 0, 2 * HB, 2 * HL, "H:Hout", 0f);
        Blok(k, "Botsing_Vloer", new Vector3(0, -0.1f, 0), new Vector3(9f, 0.2f, 11f));
        Vlak("Plafond", k, new Vector3(0, KamerH, 0), 2 * HB, 2 * HL, Vector3.down, Vector3.forward, "H:Plafond");

        // Buitenmuren. Het halletje (zuidwesthoek) heeft eigen muren; langs de badkamer zijn de muren betegeld.
        float w = WX + 0.05f, n = WZ + 0.05f, halO = -HB + PortaalZij, halN = -HL + PortaalZij;
        HuisMuur(k, new Vector2(-HB, n), new Vector2(HB, n), "H:Behang", "H:Behang");
        HuisMuur(k, new Vector2(w, -HL), new Vector2(w, HL), "H:Behang", "H:Behang");
        HuisMuur(k, new Vector2(-w, halN + PortaalDik / 2), new Vector2(-w, HL), "H:Behang", "H:Behang");
        HuisMuur(k, new Vector2(halO, -n), new Vector2(BadO, -n), "H:Tegel", "H:Behang");
        HuisMuur(k, new Vector2(BadO, -n), new Vector2(HB, -n), "H:Behang", "H:Behang");

        // Ramen met gordijnen: twee in de oostmuur (slapen en wonen), één in de noordmuur (boven de eettafel).
        HuisRaam(k, new Vector3(WX - 0.005f, 1.5f, 0.35f), Vector3.left, 1.3f);
        HuisRaam(k, new Vector3(WX - 0.005f, 1.5f, 2.55f), Vector3.left, 1.3f);
        HuisRaam(k, new Vector3(-0.9f, 1.5f, WZ - 0.005f), Vector3.back, 1.3f);
        Lampje(k, new Vector3(0f, KamerH, 0.2f), 0.7f, 4.5f);
        Lampje(k, new Vector3(1.4f, KamerH, 2.2f), 0.7f, 4f);
        Lampje(k, new Vector3(-1.2f, KamerH, 2.3f), 0.7f, 4f);
        Lampje(k, new Vector3(1.9f, KamerH, -1.6f), 0.6f, 3.5f);

        Badkamer(Groep("Badkamer", k), bad);

        // Slapen in de zuidoosthoek: hier begin je. Het hoofdeinde staat tegen de oostmuur.
        slaap.SetParent(k, true);
        Zet(new Vector2(WX - 1.1f, BadN + 0.1f + 0.62f), 90f, slaap.Find("bed"));
        Zet(new Vector2(WX - 0.3f, BadN + 1.6f), 90f, slaap.Find("nightstand"), slaap.Find("clock"), slaap.Find("Clock_letters2 (1)"));
        Vector3 klokPlek = Grens(slaap.Find("clock")).center;
        foreach (Transform c in slaap.Cast<Transform>().ToArray()) // de wekker zelf: geluid, knop en script
            if (c.name.Contains("alarm")) c.position = new Vector3(klokPlek.x, c.position.y, klokPlek.z);
        HuisWekker(slaap.Find("clock"), Bron("sound"));
        Zet(new Vector2((BadO + WX) / 2, -WZ + 0.32f), 90f, slaap.Find("kast_large"));
        Object.DestroyImmediate(slaap.Find("desk").gameObject);
        Object.DestroyImmediate(slaap.Find("old_chair").gameObject);

        // Wonen in de noordoosthoek: de bank kijkt naar de haard, de salontafel ertussen.
        woon.SetParent(k, true);
        var kapstok = woon.GetComponentsInChildren<Transform>(true).First(x => x.name == "kapstok2");
        Object.DestroyImmediate(kapstok.gameObject);                   // de kapstok hangt in het halletje
        const float woonX = 1.45f;
        Zet(new Vector2(woonX, WZ - 0.32f), 0f, woon.Find("fireplace3"), woon.Find("Vase_1"));
        var bank = woon.Find("Couch_1");
        bank.localScale *= 0.8f;
        Zet(new Vector2(woonX, 1.15f), 90f, bank);
        var salon = woon.Find("Coffee_Table_3");
        Zet(new Vector2(woonX, 2.3f), 90f, salon);
        woon.Find("Chair_9").localScale *= 0.85f;
        Zet(new Vector2(WX - 0.5f, WZ - 0.55f), 215f, woon.Find("Chair_9"));
        woon.Find("House_Plant_1_1").localScale *= 0.8f;
        Zet(new Vector2(WX - 0.4f, 0.05f), 0f, woon.Find("House_Plant_1_1"));   // voor het raam
        var bal = woon.Find("bal");
        var salonTop = Grens(salon);
        bal.position = new Vector3(salonTop.center.x + 0.35f, salonTop.max.y + 0.2f, salonTop.center.z);

        // Koken in de noordwesthoek: koelkast in de hoek, aanrecht en fornuis langs de westmuur.
        var keuken = Groep("Keuken", woon, Grens(woon.Find("Counter_2_1"), woon.Find("Counter_2_1 (1)"), woon.Find("Cooker_1")).center);
        keuken.localPosition = new Vector3(keuken.localPosition.x, 0, keuken.localPosition.z);
        foreach (string naam in new[] { "Counter_2_1", "Counter_2_1 (1)", "Cooker_1" })
            woon.Find(naam).SetParent(keuken, true);
        keuken.localScale = new Vector3(1f, 1f, 0.65f);                // een aanrecht van 65 cm diep
        keuken.Rotate(0, 90f, 0);
        var kb = Grens(keuken);
        Zet(new Vector2(-WX + kb.size.x / 2 + 0.02f, WZ - 0.75f - kb.size.z / 2), 0f, keuken);
        var koelkast = Toonmeubel(woon, "Refrigerator_2", 1.85f);
        Zet(new Vector2(-WX + 0.45f, WZ - 0.38f), 0f, koelkast);

        // Eettafel met twee stoelen, onder het raam. Hier staat het ontbijt.
        var eet = Eettafel(Groep("Eettafel", woon), new Vector3(-0.9f, 0, 2.45f));
        woon.Find("Bowlcereal (1)").position = new Vector3(-1.05f, eet, 2.4f);
        woon.Find("nokia").position = new Vector3(-0.6f, eet + 0.01f, 2.55f);

        // Boekenkast tegen de westmuur, tussen keuken en halletje.
        var kast = Toonmeubel(woon, "BookCase_2", 1.85f);
        Zet(new Vector2(-WX + 0.3f, -1.55f), 90f, kast);

        // Botsing alleen voor grote meubels die op de vloer staan (desktop). Plant, vaas en wekker niet.
        foreach (var r in woon.GetComponentsInChildren<Renderer>().Concat(slaap.GetComponentsInChildren<Renderer>()).Concat(bad.GetComponentsInChildren<Renderer>()))
        {
            var b = r.bounds;
            string naam = string.Join("/", r.GetComponentsInParent<Transform>().Select(x => x.name)).ToLowerInvariant();
            if (r.GetComponent<Collider>() != null || r.transform.IsChildOf(bal)) continue;
            if (naam.Contains("plant") || naam.Contains("vase") || naam.Contains("lamp") || naam.Contains("clock") || naam.Contains("mirror")) continue;
            if (b.min.y > 0.3f || b.size.y < 0.4f || b.size.x * b.size.z < 0.12f) continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) r.gameObject.AddComponent<MeshCollider>().convex = true;
            else r.gameObject.AddComponent<BoxCollider>();
        }

        // Halletje in de zuidwesthoek: de enige deur naar buiten. De voordeur gaat pas open in de straat.
        var hal = BouwPortaal(k, new Vector2(-HB + PortaalZij / 2, -HL + PortaalZij / 2), Vector2.up, Vector2.right, false, StraatScene, "H:Behang", KamerH);
        DeurBuiten(hal.uitDeur, "S:Terracotta");

        ZetRuimte(Vector3.zero, new Vector2(1.55f, -0.35f), 110f);
        Overgang("", Vector4.zero);
        Publiek(new Vector3(3.5f, 12.5f, 0f), new Vector3(0, 0, 0f), 44f, "#2B2A20");
        Bewaar(scene, HuisScene);
        return $"{HuisScene}: {huis.GetComponentsInChildren<Renderer>(true).Length} renderers, {s_muurNr} muren";
    }

    /// <summary>
    /// Badkamer langs de zuidmuur: WC, wastafel met spiegel erboven en een douche, van west naar oost.
    /// De deur staat open, recht tegenover de wastafel.
    /// </summary>
    static void Badkamer(Transform t, Transform bad)
    {
        float midZ = (-WZ + BadN) / 2;
        Vloer(t, "Badvloer", (BadW + BadO) / 2, midZ, BadO - BadW, BadN + WZ, "H:Badvloer", 0.004f);
        // Noordmuur met de deur, oostmuur naar de slaaphoek, en een tegelwand voor de achterkant van de voordeur.
        HuisMuur(t, new Vector2(-HB + PortaalZij, BadN), new Vector2(BadO + 0.05f, BadN), "H:Behang", "H:Tegel", BadDeurX + HB - PortaalZij);
        HuisMuur(t, new Vector2(BadO, BadN), new Vector2(BadO, -HL), "H:Behang", "H:Tegel");
        HuisMuur(t, new Vector2(BadW - 0.05f, -HL), new Vector2(BadW - 0.05f, BadN), "H:Tegel", "H:Tegel");

        // De deur: kozijn en een blad dat open naar binnen staat, tegen de WC-kant.
        var deur = Groep("Badkamerdeur", t, new Vector3(BadDeurX, 0, BadN));
        foreach (int s in new[] { -1, 1 })
            Blok(deur, "Kozijn", new Vector3(s * (DeurB / 2 + 0.02f), DeurH / 2, 0), new Vector3(0.05f, DeurH, 0.14f), "H:Kozijn");
        Blok(deur, "Kozijn_Boven", new Vector3(0, DeurH, 0), new Vector3(DeurB + 0.09f, 0.05f, 0.14f), "H:Kozijn");
        Blok(deur, "Blad", new Vector3(-DeurB / 2 + 0.02f, DeurH / 2, -DeurB / 2 - 0.05f), new Vector3(0.036f, DeurH - 0.02f, DeurB), "H:Deur", true);
        Blok(deur, "Klink", new Vector3(-DeurB / 2 + 0.06f, 1.0f, -DeurB + 0.02f), new Vector3(0.03f, 0.03f, 0.12f), "S:Grijs");

        // WC en wastafel uit de oorspronkelijke badkamer, gedraaid naar het noorden.
        bad.SetParent(t, true);
        var wc = bad.Find("Toilet_1_1");
        Zet(new Vector2(BadW + 0.5f, -WZ + 0.36f), 90f, wc);
        Zet(new Vector2(BadDeurX, -WZ + 0.24f), -90f, bad.Find("sink_lowpol"), bad.Find("mirror"));
        var spiegel = bad.Find("mirror");
        foreach (var r in spiegel.GetComponentsInChildren<Renderer>())   // precies tegen de muur
            spiegel.position += new Vector3(0, 0, -WZ + 0.012f - r.bounds.center.z);
        foreach (var luister in bad.GetComponentsInChildren<AudioListener>(true)) Object.DestroyImmediate(luister);
        Blok(t, "Badmat", new Vector3(BadDeurX, 0.008f, -WZ + 0.75f), new Vector3(0.7f, 0.012f, 0.45f), "Salie");
        Blok(t, "Handdoekrek", new Vector3(BadO - 0.06f, 1.2f, midZ + 0.45f), new Vector3(0.03f, 0.03f, 0.55f), "S:Grijs");
        Blok(t, "Handdoek", new Vector3(BadO - 0.08f, 0.98f, midZ + 0.45f), new Vector3(0.04f, 0.45f, 0.45f), "Olijf");

        // Douche in de oosthoek: een tegelbak, een glazen wand en een douchekop.
        const float dz = 0.95f;
        float dx0 = BadO - 0.95f, dmx = (dx0 + BadO) / 2, dmz = -WZ + dz / 2;
        Blok(t, "Douchebak", new Vector3(dmx, 0.02f, dmz), new Vector3(BadO - dx0, 0.04f, dz), "H:Badvloer", true);
        Blok(t, "Putje", new Vector3(dmx, 0.042f, dmz), new Vector3(0.12f, 0.004f, 0.12f), "S:Grijs");
        Blok(t, "Glaswand", new Vector3(dx0, 1.0f, dmz), new Vector3(0.02f, 1.95f, dz), "S:Glas", true);
        Blok(t, "Glaswand_Rand", new Vector3(dx0, 1.98f, dmz), new Vector3(0.03f, 0.03f, dz), "S:Grijs");
        Blok(t, "Douchestang", new Vector3(dmx + 0.15f, 1.45f, -WZ + 0.03f), new Vector3(0.025f, 0.9f, 0.025f), "S:Grijs");
        var kop = Vorm(PrimitiveType.Cylinder, "Douchekop", t, new Vector3(dmx + 0.15f, 1.95f, -WZ + 0.12f), new Vector3(0.16f, 0.015f, 0.16f), "S:Grijs");
        kop.transform.localRotation = Quaternion.Euler(-25f, 0, 0);
        Blok(t, "Kraan", new Vector3(dmx + 0.15f, 1.05f, -WZ + 0.04f), new Vector3(0.14f, 0.05f, 0.05f), "S:Grijs");

        Lampje(t, new Vector3((BadW + BadO) / 2, KamerH, midZ), 0.5f, 2.6f);
    }

    /// <summary>Een meubel uit Toon Furniture, geschaald tot de gewenste hoogte.</summary>
    static Transform Toonmeubel(Transform ouder, string naam, float hoogte)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Toon + naam + ".prefab"), ouder);
        go.transform.localScale *= hoogte / Grens(go.transform).size.y;
        // De pakketmaterialen gebruiken een oude shader (roze in URP): een URP-kopie met hetzelfde plaatje.
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = r.sharedMaterials.Select(m =>
            {
                if (m == null || m.shader.name.StartsWith("Universal")) return m;
                string pad = $"{Root}/Huis_Toon_{m.name}.mat";
                var urp = AssetDatabase.LoadAssetAtPath<Material>(pad);
                if (urp == null) { urp = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(urp, pad); }
                urp.SetTexture("_BaseMap", m.mainTexture);
                urp.SetColor("_BaseColor", m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white);
                urp.SetFloat("_Smoothness", 0.15f);
                EditorUtility.SetDirty(urp);
                return urp;
            }).ToArray();
        go.transform.position = new Vector3(go.transform.position.x, 0, go.transform.position.z);
        var b = Grens(go.transform);
        go.transform.position += Vector3.down * b.min.y;
        return go.transform;
    }

    /// <summary>Houten eettafel (110 x 70 cm) met een stoel aan beide lange kanten. Geeft de hoogte van het blad terug.</summary>
    static float Eettafel(Transform t, Vector3 midden)
    {
        const float b = 1.1f, d = 0.7f, h = 0.75f;
        t.position = midden;
        Blok(t, "Blad", new Vector3(0, h - 0.02f, 0), new Vector3(b, 0.04f, d), "H:Tafel", true);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                Blok(t, "Poot", new Vector3(sx * (b / 2 - 0.06f), (h - 0.04f) / 2, sz * (d / 2 - 0.06f)), new Vector3(0.05f, h - 0.04f, 0.05f), "H:Tafel");
        foreach (int s in new[] { -1, 1 })
        {
            var st = Groep("Stoel", t, new Vector3(s * 0.1f, 0, s * (d / 2 + 0.22f)));
            st.localRotation = Quaternion.LookRotation(new Vector3(0, 0, -s));   // kijkt naar de tafel
            Blok(st, "Zitting", new Vector3(0, 0.45f, 0), new Vector3(0.42f, 0.04f, 0.42f), "H:Tafel", true);
            Blok(st, "Kussen", new Vector3(0, 0.48f, 0.01f), new Vector3(0.38f, 0.03f, 0.36f), "Olijf");
            Blok(st, "Leuning", new Vector3(0, 0.72f, -0.19f), new Vector3(0.42f, 0.5f, 0.04f), "H:Tafel");
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    Blok(st, "Poot", new Vector3(sx * 0.18f, 0.22f, sz * 0.18f), new Vector3(0.035f, 0.44f, 0.035f), "H:Tafel");
        }
        return midden.y + h;
    }

    // ---------------------------------------------------------------- bouwstenen huis

    /// <summary>
    /// Sluit de wekker aan zoals in hermon_clock: na 17 s gaat het alarm (radio). Pak de knop op de wekker vast
    /// (grip) en het alarm stopt; daarna volgt de stem. In de oorspronkelijke kamer waren deze velden leeg.
    /// </summary>
    static void HuisWekker(Transform klok, Transform geluid)
    {
        var alarm = klok.GetComponentInChildren<DelayedLoopingSound>(true);
        var radio = alarm.GetComponent<AudioSource>();
        radio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/sounds/Alarm_sound.wav");
        radio.loop = true; radio.playOnAwake = false; radio.volume = 1f;

        var stem = geluid.Find("Awake first sound").GetComponent<AudioSource>();
        if (stem.clip == null) stem.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/sounds/S1Sen1.wav"); // was sentence1.wav
        // 'sound' staat uit en moet uit blijven: daarin zit ook een oude testspeler met een eigen camera,
        // die anders een vast beeld naar de bril stuurt. Alleen de stem halen we eruit en zetten we aan.
        stem.transform.SetParent(null, true);
        stem.gameObject.SetActive(true);

        var knop = klok.Find("clock_button").gameObject;
        var vorm = knop.AddComponent<BoxCollider>();
        // Ruim genoeg om de knop met de hand te raken, ook al is het model heel klein.
        var b = knop.GetComponent<Renderer>().bounds;
        vorm.center = knop.transform.InverseTransformPoint(b.center);
        Vector3 min = new Vector3(0.12f, 0.08f, 0.12f), s = knop.transform.lossyScale;
        vorm.size = new Vector3(Mathf.Max(b.size.x, min.x) / Mathf.Abs(s.x), Mathf.Max(b.size.y, min.y) / Mathf.Abs(s.y), Mathf.Max(b.size.z, min.z) / Mathf.Abs(s.z));

        var klokScript = knop.AddComponent<AlarmClock>();
        klokScript.radioAudio = radio;
        klokScript.portName = "COM10";
        var knopDing = knop.AddComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
        // Net als in hermon_clock: zodra je de knop vastpakt (focus), stopt het alarm.
        var so0 = new SerializedObject(knopDing);
        var calls = so0.FindProperty("m_FocusEntered.m_PersistentCalls.m_Calls");
        calls.ClearArray(); calls.InsertArrayElementAtIndex(0);
        var call = calls.GetArrayElementAtIndex(0);
        call.FindPropertyRelative("m_Target").objectReferenceValue = alarm;
        call.FindPropertyRelative("m_TargetAssemblyTypeName").stringValue = "DelayedLoopingSound, Assembly-CSharp";
        call.FindPropertyRelative("m_MethodName").stringValue = nameof(DelayedLoopingSound.StopSound);
        call.FindPropertyRelative("m_Mode").intValue = 1; // void, zonder argument
        call.FindPropertyRelative("m_CallState").intValue = 2; // alleen tijdens het spelen
        so0.ApplyModifiedPropertiesWithoutUndo();

        var so = new SerializedObject(alarm);
        so.FindProperty("radioSource").objectReferenceValue = radio;
        so.FindProperty("theVoiceSource").objectReferenceValue = stem;
        so.FindProperty("clockScript").objectReferenceValue = klokScript;
        so.FindProperty("afterPressClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/sounds/S1Sen2.wav");
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Bounds Grens(params Transform[] delen)
    {
        var rs = delen.SelectMany(d => d.GetComponentsInChildren<Renderer>(true)).ToArray();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    /// <summary>Draait en verplaatst een groepje meubels samen, zodat het midden van het eerste meubel op 'doel' komt. Hoogte blijft gelijk.</summary>
    static void Zet(Vector2 doel, float draai, params Transform[] delen)
    {
        Vector3 c = Grens(delen[0]).center;
        foreach (var d in delen) d.RotateAround(c, Vector3.up, draai);
        c = Grens(delen[0]).center;
        foreach (var d in delen) d.position += new Vector3(doel.x - c.x, 0, doel.y - c.z);
    }

    static void Lampje(Transform t, Vector3 pos, float sterkte, float bereik)
    {
        var bol = Vorm(PrimitiveType.Cylinder, "Plafondlamp", t, pos + Vector3.down * 0.04f, new Vector3(0.36f, 0.04f, 0.36f), "H:Lamp");
        bol.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        Lamp(t, pos + Vector3.down * 0.7f, new Color(1f, 0.94f, 0.86f), sterkte, bereik);
    }

    static void HuisRaam(Transform t, Vector3 pos, Vector3 uit, float b)
    {
        const float h = 1.1f;
        var g = Groep("Raam", t, pos);
        g.localRotation = Quaternion.LookRotation(uit);
        Vlak("Lucht", g, new Vector3(0, 0, 0.012f), b, h, Vector3.forward, Vector3.up, "H:Lucht");
        foreach (int k in new[] { -1, 1 })
        {
            Blok(g, "Kozijn", new Vector3(k * b / 2, 0, 0.02f), new Vector3(0.07f, h + 0.07f, 0.05f), "H:Kozijn");
            Blok(g, "Kozijn", new Vector3(0, k * h / 2, 0.02f), new Vector3(b, 0.07f, 0.05f), "H:Kozijn");
            Blok(g, "Gordijn", new Vector3(k * b * 0.42f, -0.03f, 0.05f), new Vector3(b * 0.2f, h + 0.2f, 0.04f), "S:Wit");
        }
        Blok(g, "Stijl", new Vector3(0, 0, 0.02f), new Vector3(0.04f, h, 0.04f), "H:Kozijn");
        Blok(g, "Roede", new Vector3(0, h / 2 + 0.1f, 0.06f), new Vector3(b + 0.2f, 0.03f, 0.03f), "H:Kozijn");
    }

    static SchuifDeur Deur(Transform t, string naam, Vector3 pos, Vector3 langs, float schuif, bool opSlot, float afstand = 1.1f, bool voordeur = false)
    {
        var g = Groep(naam, t, pos);
        g.localRotation = Quaternion.LookRotation(Vector3.Cross(langs, Vector3.up)); // lokaal X loopt langs de muur
        float richting = Vector3.Dot(g.localRotation * Vector3.right, langs);
        foreach (int k in new[] { -1, 1 })
            Blok(g, "Kozijn", new Vector3(k * (DeurB / 2 + 0.02f), DeurH / 2, 0), new Vector3(0.05f, DeurH, 0.13f), "H:Kozijn");
        Blok(g, "Kozijn_Boven", new Vector3(0, DeurH, 0), new Vector3(DeurB + 0.09f, 0.05f, 0.13f), "H:Kozijn");
        var blad = Groep("Blad", g);
        var delen = new List<GameObject> { Blok(blad, "Paneel", new Vector3(0, DeurH / 2, 0), new Vector3(DeurB + 0.02f, DeurH - 0.01f, 0.036f), voordeur ? "S:Terracotta" : "H:Deur", true) };
        foreach (int k in new[] { -1, 1 })
            delen.Add(Blok(blad, "Greep", new Vector3(-Mathf.Sign(schuif * richting) * 0.33f, 1.02f, k * 0.018f), new Vector3(0.05f, 0.2f, 0.006f), "Donker"));
        foreach (var d in delen) GameObjectUtility.SetStaticEditorFlags(d, 0);
        var s = g.gameObject.AddComponent<SchuifDeur>();
        s.blad = blad; s.open = new Vector3(schuif * richting, 0, 0); s.opSlot = opSlot; s.afstand = afstand;
        return s;
    }

    static void Vloer(Transform t, string naam, float x, float z, float b, float l, string mat, float y)
    {
        var bouw = new MuurBouw();
        bouw.Vlak(new Vector3(x - b / 2, y, z - l / 2), Vector3.forward * l, Vector3.right * b, 0);
        bouw.Maak(t, naam, mat, mat, mat);
    }

    /// <summary>
    /// Muur tussen a en b (x,z). Kant 1 is links van a naar b gezien, kant 2 rechts. deurOp = afstand vanaf a tot het
    /// midden van een deuropening; -1 = dicht. Het behang loopt door in meters, dus het rekt nooit uit.
    /// </summary>
    static void HuisMuur(Transform t, Vector2 a, Vector2 b, string kant1, string kant2, float deurOp = -1f, float dik = 0.1f)
    {
        Vector3 A = new(a.x, 0, a.y), B = new(b.x, 0, b.y);
        float l = Vector3.Distance(A, B);
        Vector3 langs = (B - A) / l, links = Vector3.Cross(langs, Vector3.up).normalized * (dik / 2);
        var go = new MuurBouw();
        var dozen = new List<(float, float, float, float)>();
        if (deurOp < 0) dozen.Add((0, l, 0, KamerH));
        else
        {
            dozen.Add((0, deurOp - DeurB / 2, 0, KamerH));
            dozen.Add((deurOp + DeurB / 2, l, 0, KamerH));
            dozen.Add((deurOp - DeurB / 2, deurOp + DeurB / 2, DeurH, KamerH));
        }
        foreach (var (s0, s1, y0, y1) in dozen)
        {
            if (s1 - s0 < 0.01f) continue;
            Vector3 p = A + langs * s0 + Vector3.up * y0, L = langs * (s1 - s0), H = Vector3.up * (y1 - y0);
            go.Vlak(p + links, H, L, 0, s0, y0, true);
            go.Vlak(p - links, H, L, 1, s0, y0);
            go.Vlak(p - links, links * 2, L, 2, 0, 0, true);                 // onderkant (boven de deur)
            go.Vlak(p - links + H, links * 2, L, 2);                        // bovenkant, voor het publiek
            go.Vlak(p - links, H, links * 2, 2, 0, 0, true);
            go.Vlak(p - links + L, H, links * 2, 2);
        }
        var obj = go.Maak(t, "Muur", kant1, kant2, "H:Kozijn");
        foreach (var (s0, s1, y0, y1) in dozen)
        {
            if (s1 - s0 < 0.01f) continue;
            var c = Groep("Botsing", obj.transform, A + langs * ((s0 + s1) / 2) + Vector3.up * ((y0 + y1) / 2));
            c.localRotation = Quaternion.LookRotation(langs);
            c.gameObject.AddComponent<BoxCollider>().size = new Vector3(dik, y1 - y0, s1 - s0);
        }
        // Plinten
        foreach (var (s0, s1, y0, _) in dozen)
            if (y0 == 0 && s1 - s0 > 0.01f)
            {
                var pl = Blok(obj.transform, "Plint", A + langs * ((s0 + s1) / 2) + Vector3.up * 0.05f, new Vector3(dik + 0.02f, 0.1f, s1 - s0), "H:Kozijn");
                pl.transform.localRotation = Quaternion.LookRotation(langs);
            }
    }

    /// <summary>Losse vlakken met textuur op ware grootte (1 tegel = 1,5 m).</summary>
    class MuurBouw
    {
        readonly List<Vector3> _v = new(), _n = new();
        readonly List<Vector2> _uv = new();
        readonly List<int>[] _tri = { new(), new(), new() };

        public void Vlak(Vector3 p, Vector3 omhoog, Vector3 opzij, int sub, float u0 = 0, float v0 = 0, bool keer = false)
        {
            int i = _v.Count;
            Vector3 n = Vector3.Cross(omhoog, opzij).normalized * (keer ? -1 : 1);
            _v.AddRange(new[] { p, p + omhoog, p + omhoog + opzij, p + opzij });
            for (int k = 0; k < 4; k++) _n.Add(n);
            float U = opzij.magnitude, V = omhoog.magnitude; const float s = 1f / 1.5f;
            _uv.AddRange(new[] { new Vector2(u0, v0) * s, new Vector2(u0, v0 + V) * s, new Vector2(u0 + U, v0 + V) * s, new Vector2(u0 + U, v0) * s });
            _tri[sub].AddRange(keer ? new[] { i, i + 2, i + 1, i, i + 3, i + 2 } : new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }

        public GameObject Maak(Transform t, string naam, params string[] mats)
        {
            var mesh = new Mesh { name = $"{naam}_{++s_muurNr}" };
            mesh.SetVertices(_v); mesh.SetNormals(_n); mesh.SetUVs(0, _uv);
            var gebruikt = Enumerable.Range(0, 3).Where(i => _tri[i].Count > 0).ToArray();
            mesh.subMeshCount = gebruikt.Length;
            for (int i = 0; i < gebruikt.Length; i++) mesh.SetTriangles(_tri[gebruikt[i]], i);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(mesh, MuurMeshes);
            var go = Groep(naam, t).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = gebruikt.Select(i => M[mats[i]]).ToArray();
            Vast(go);
            return go;
        }
    }
}