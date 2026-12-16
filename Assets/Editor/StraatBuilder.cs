using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>
/// Bouwt scene 1.2: Normal Street, een klein doodlopend straatje met allemaal dezelfde huizen (allemaal nummer 9).
/// Menu: LifeLine/Bouw Straat. Opnieuw bouwen overschrijft Straat_Normal.unity en de prefab Huis9;
/// de supermarktscenes blijven ongemoeid. Pas je de scene met de hand aan, bouw hem dan niet opnieuw.
///
/// Assen: de speler begint in het zuiden (-Z), voor zijn eigen deur, en kijkt naar het noorden (+Z).
/// Keerlus met eiland rond (0,0,0), dan de straat, en op z = MuurZ de muur. LifeMart ligt rechts, vlak voor de muur.
///
/// De muur is een toneeldecor: erop staat de straat zoals die verder zou lopen. Die schildering wordt bij het
/// bouwen gerenderd vanaf OogZ. Daar klopt het perspectief precies; hoe dichter je komt, hoe meer het een muur wordt.
/// </summary>
public static class StraatBuilder
{
    public const string ScenePath = "Assets/Straat_Normal.unity";
    const string Root = "Assets/LifeLine/Straat";
    const string MarktMat = "Assets/LifeLine/SupermarktV2/Materials";
    const string CityPeople = "Assets/DenysAlmaral/CityPeople";

    // Maten in meters.
    const float Weg = 3f, Stoep = 5f;                   // halve breedte: rijbaan, en buitenkant stoep
    const float LusWeg = 8f, LusStoep = 10f;            // straal keerlus
    const float Tuin = 5.5f;                            // van stoep tot gevel
    const float Gevel = Stoep + Tuin;                   // gevels langs de straat op x = ±Gevel
    const float LusGevel = LusStoep + Tuin;             // gevels rond de keerlus
    const float StoepH = 0.1f;
    const float HuisB = 9f, HuisD = 7f, HuisH = 2.8f;
    const float MuurZ = 44f, MuurH = 6f;
    const float OogZ = 14f, OogH = 1.75f;
    const float MarktB = 16.6f, MarktD = 27f, MarktH = 4.6f;  // past precies om de zaal van 16 x 26 uit Supermarkt_LifeMart
    const float MarktZ = MuurZ - 0.3f - MarktB / 2f;

    static readonly float[] HuizenWest = { 14f, 26f, 38f };
    static readonly float[] HuizenOost = { 14f };

    static readonly Color Lucht = Kleur("#A5C6FA");
    static readonly Dictionary<string, Material> M = new();
    static Mesh s_bol, s_gevel, s_dak, s_autoLijf, s_autoCabine;

    // ---------------------------------------------------------------- menu

    [MenuItem("LifeLine/Bouw Straat (Normal Street)")]
    public static void BouwMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Straat opnieuw bouwen",
                $"Dit overschrijft {ScenePath} en de prefab Huis9. Aanpassingen die je daarin met de hand hebt gedaan, gaan verloren.",
                "Overschrijven", "Annuleren")) return;
        Bouw();
    }

    /// <summary>Bouwt zonder vragen (voor scripts). Weigert als er onopgeslagen werk openstaat.</summary>
    public static string Bouw()
    {
        for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            if (EditorSceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Er staat een scene open met onopgeslagen wijzigingen. Sla die eerst op.");

        foreach (string map in new[] { "Materials", "Meshes", "Prefabs" })
            if (!AssetDatabase.IsValidFolder($"{Root}/{map}")) AssetDatabase.CreateFolder(Root, map);
        Materialen();
        Vormen();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var straat = new GameObject("Straat_Normal").transform;

        Licht();
        Grond(Groep("Grond", straat), "", -26f, MuurZ + 0.15f, true);
        var huis = HuisPrefab();
        Huizen(Groep("Huizen", straat), huis);
        Schuttingen(Groep("Schuttingen", straat));
        Straatmeubilair(Groep("Straatmeubilair", straat));
        Wolken(Groep("Wolken", straat));
        Supermarkt(Groep("Supermarkt_Plek", straat, new Vector3(Gevel, StoepH, MarktZ)));
        Muur(Groep("Muur_Decor", straat), huis);
        Bewoners(Groep("Bewoners", straat));
        Speler();
        PubliekCamera();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        string info = $"[LifeLine] Straat gebouwd: {ScenePath} ({straat.GetComponentsInChildren<Renderer>().Length} renderers)";
        Debug.Log(info);
        return info;
    }

    // ---------------------------------------------------------------- licht en grond

    static void Licht()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.74f, 0.77f, 0.82f);
        RenderSettings.ambientEquatorColor = new Color(0.80f, 0.81f, 0.83f);
        RenderSettings.ambientGroundColor = new Color(0.50f, 0.51f, 0.46f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.reflectionIntensity = 0f;
        RenderSettings.fog = false;

        // Strakke middagzon, vanuit de rug van de speler.
        var l = new GameObject("Zon").AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = new Color(1f, 0.97f, 0.9f);
        l.intensity = 0.7f;
        l.shadows = LightShadows.Soft;
        l.shadowStrength = 0.6f;
        l.transform.rotation = Quaternion.Euler(48f, 28f, 0f);
        RenderSettings.sun = l;
    }

    static float WegHalf(float z) => z >= Mathf.Sqrt(LusWeg * LusWeg - Weg * Weg) ? Weg : Mathf.Abs(z) < LusWeg ? Mathf.Sqrt(LusWeg * LusWeg - z * z) : 0f;
    static float StoepHalf(float z) => z >= Mathf.Sqrt(LusStoep * LusStoep - Stoep * Stoep) ? Stoep : Mathf.Abs(z) < LusStoep ? Mathf.Sqrt(LusStoep * LusStoep - z * z) : 0f;

    /// <summary>Rijbaan, stoep en gras als drie aansluitende vlakken tussen z = van en z = tot.</summary>
    static void Grond(Transform t, string achtervoegsel, float van, float tot, bool bewaar)
    {
        float rand = bewaar ? 38.5f : 60f; // echt gras niet breder dan nodig: het publiek ziet het van boven
        var zs = new SortedSet<float> { van, tot };
        void Erbij(float z) { if (z > van && z < tot) zs.Add(z); }
        for (int g = 0; g <= 180; g += 5)
        {
            Erbij(LusWeg * Mathf.Cos(g * Mathf.Deg2Rad));
            Erbij(LusStoep * Mathf.Cos(g * Mathf.Deg2Rad));
        }
        Erbij(Mathf.Sqrt(LusWeg * LusWeg - Weg * Weg));
        Erbij(Mathf.Sqrt(LusStoep * LusStoep - Stoep * Stoep));

        var weg = new Bouwsel(); var stoep = new Bouwsel(); var gras = new Bouwsel();
        var lijst = zs.ToList();
        for (int i = 0; i < lijst.Count - 1; i++)
        {
            float z0 = lijst[i], z1 = lijst[i + 1];
            float w0 = WegHalf(z0), w1 = WegHalf(z1), s0 = StoepHalf(z0), s1 = StoepHalf(z1);
            if (w0 + w1 > 0) weg.Vierhoek(new(-w0, 0, z0), new(-w1, 0, z1), new(w1, 0, z1), new(w0, 0, z0), Vector3.up);
            foreach (int k in new[] { -1, 1 })
            {
                if (s0 + s1 > 0) stoep.Vierhoek(new(k * w0, StoepH, z0), new(k * w1, StoepH, z1), new(k * s1, StoepH, z1), new(k * s0, StoepH, z0), Vector3.up);
                if (w0 + w1 > 0) stoep.Vierhoek(new(k * w0, 0, z0), new(k * w1, 0, z1), new(k * w1, StoepH, z1), new(k * w0, StoepH, z0), new Vector3(-k, 0, 0));
                gras.Vierhoek(new(k * s0, StoepH, z0), new(k * s1, StoepH, z1), new(k * rand, StoepH, z1), new(k * rand, StoepH, z0), Vector3.up);
            }
        }
        foreach (var (naam, b, mat) in new[] { ("Rijbaan", weg, "Asfalt"), ("Stoep", stoep, "Stoep"), ("Gras", gras, "Gras") })
        {
            var mesh = b.Mesh(naam + achtervoegsel);
            if (bewaar) mesh = Bewaar(mesh);
            var go = MeshObject(naam, t, mesh, mat, Vector3.zero);
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            if (bewaar) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        // Witte strepen op de weg.
        for (float z = 12f; z < tot - 1f; z += 4f)
            if (z > van && Mathf.Abs(z - ZebraZ) > 3f) Plat(t, "Streep", new Vector3(0, 0.01f, z), 0.14f, 1.8f, "Wit");
    }

    // ---------------------------------------------------------------- huizen

    /// <summary>Eén huis met tuin, oprit en auto. Oorsprong: midden van de voorgevel op tuinhoogte, +Z wijst naar de straat.</summary>
    static GameObject HuisPrefab()
    {
        var h = new GameObject("Huis9").transform;

        Blok(h, "Muren", new Vector3(0, HuisH / 2, -HuisD / 2), new Vector3(HuisB, HuisH, HuisD), "Wit");
        Blok(h, "Plint", new Vector3(0, 0.12f, -HuisD / 2), new Vector3(HuisB + 0.06f, 0.24f, HuisD + 0.06f), "Grijs");
        Botsing(h, new Vector3(0, 2.5f, -HuisD / 2), new Vector3(HuisB, 5f, HuisD));
        MeshObject("Topgevel", h, s_gevel, "Wit", new Vector3(0, HuisH, 0));
        MeshObject("Dak", h, s_dak, "Dak", new Vector3(0, HuisH, 0));
        Blok(h, "Schoorsteen", new Vector3(-2.4f, HuisH + 2f, -4.4f), new Vector3(0.75f, 1.5f, 0.65f), "Terracotta");
        Blok(h, "Schoorsteen_Rand", new Vector3(-2.4f, HuisH + 2.78f, -4.4f), new Vector3(0.87f, 0.1f, 0.77f), "Grijs");

        // Voordeur met nummer 9.
        Blok(h, "Kozijn", new Vector3(0, 1.1f, 0.02f), new Vector3(1.2f, 2.2f, 0.08f), "Donker");
        Blok(h, "Deur", new Vector3(0, 1.07f, 0.05f), new Vector3(1f, 2.08f, 0.08f), "Terracotta");
        Blok(h, "Klink", new Vector3(0.38f, 1.02f, 0.11f), new Vector3(0.12f, 0.04f, 0.05f), "Wit");
        Vlak("Nummer_9", h, new Vector3(0, 1.62f, 0.095f), 0.34f, 0.34f, Vector3.forward, "Nummer_9");
        Blok(h, "Luifel", new Vector3(0, 2.4f, 0.5f), new Vector3(1.9f, 0.1f, 1.1f), "Grijs");
        Blok(h, "Stoepje", new Vector3(0, 0.05f, 0.55f), new Vector3(1.7f, 0.1f, 1.1f), "Pad");

        Raam(h, new Vector3(-2.7f, 1.5f, 0), 2.2f, 1.35f, 0f);
        Raam(h, new Vector3(2.75f, 1.5f, 0), 1.6f, 1.35f, 0f);
        Raam(h, new Vector3(-HuisB / 2, 1.6f, -3.5f), 1.4f, 1.1f, -90f);
        Raam(h, new Vector3(HuisB / 2, 1.6f, -3.5f), 1.4f, 1.1f, 90f);

        // Voortuin. Pad en oprit lopen door over de stoep.
        Plat(h, "Pad", new Vector3(0, 0.012f, 1.1f + (Tuin - 1.1f) / 2), 1.2f, Tuin - 1.1f, "Pad");
        Plat(h, "Oprit", new Vector3(3f, 0.012f, 3.7f), 2.7f, 7.4f, "Grind");
        Auto(Groep("Auto", h, new Vector3(3f, 0, 2.75f)));
        Boom(Groep("Boom", h, new Vector3(-3.2f, 0, 3f)), 1f);
        Blok(h, "Heg", new Vector3(-2.75f, 0.35f, Tuin - 0.35f), new Vector3(3.4f, 0.7f, 0.5f), "Heg", true);
        Blok(h, "Brievenbus_Paal", new Vector3(0.95f, 0.5f, Tuin - 0.35f), new Vector3(0.07f, 1f, 0.07f), "Donker");
        Blok(h, "Brievenbus", new Vector3(0.95f, 1.06f, Tuin - 0.35f), new Vector3(0.24f, 0.24f, 0.42f), "Terracotta", true);

        var prefab = PrefabUtility.SaveAsPrefabAsset(h.gameObject, $"{Root}/Prefabs/Huis9.prefab");
        Object.DestroyImmediate(h.gameObject);
        return prefab;
    }

    static void Raam(Transform ouder, Vector3 pos, float b, float h, float draai)
    {
        var r = Groep("Raam", ouder, pos);
        r.localRotation = Quaternion.Euler(0, draai, 0);
        Blok(r, "Kozijn", new Vector3(0, 0, 0.02f), new Vector3(b, h, 0.07f), "Donker");
        Blok(r, "Glas", new Vector3(0, 0, 0.03f), new Vector3(b - 0.14f, h - 0.14f, 0.07f), "Ruit");
        foreach (int k in new[] { -1, 1 }) // gordijnen, overal half dicht
            Blok(r, "Gordijn", new Vector3(k * (b * 0.5f - 0.07f - b * 0.11f), 0, 0.033f), new Vector3(b * 0.22f, h - 0.14f, 0.07f), "Wit");
        Blok(r, "Stijl", new Vector3(0, 0, 0.04f), new Vector3(0.05f, h - 0.1f, 0.07f), "Donker");
        Blok(r, "Dorpel", new Vector3(0, -h / 2 - 0.03f, 0.08f), new Vector3(b + 0.12f, 0.06f, 0.18f), "Grijs");
    }

    static void Auto(Transform a)
    {
        MeshObject("Lijf", a, s_autoLijf, "Auto", Vector3.zero);
        MeshObject("Cabine", a, s_autoCabine, "Auto_Glas", Vector3.zero);
        Blok(a, "Dak", new Vector3(0, 1.41f, -0.3f), new Vector3(1.36f, 0.05f, 1.5f), "Auto");
        foreach (int x in new[] { -1, 1 })
        {
            foreach (float z in new[] { -1.25f, 1.25f })
            {
                var w = Vorm(PrimitiveType.Cylinder, "Wiel", a, new Vector3(x * 0.78f, 0.31f, z), new Vector3(0.62f, 0.1f, 0.62f), "Donker");
                w.transform.localRotation = Quaternion.Euler(0, 0, 90);
                var v = Vorm(PrimitiveType.Cylinder, "Velg", a, new Vector3(x * 0.85f, 0.31f, z), new Vector3(0.34f, 0.04f, 0.34f), "Grijs");
                v.transform.localRotation = Quaternion.Euler(0, 0, 90);
            }
            Blok(a, "Koplamp", new Vector3(x * 0.6f, 0.62f, 2.0f), new Vector3(0.34f, 0.14f, 0.06f), "Wit");
            Blok(a, "Achterlicht", new Vector3(x * 0.6f, 0.68f, -2.0f), new Vector3(0.34f, 0.14f, 0.06f), "Terracotta");
        }
        Botsing(a, new Vector3(0, 0.75f, 0), new Vector3(1.75f, 1.5f, 4.05f));
    }

    static void Boom(Transform b, float s)
    {
        Vorm(PrimitiveType.Cylinder, "Stam", b, new Vector3(0, 0.8f, 0) * s, new Vector3(0.2f, 0.8f, 0.2f) * s, "Stam");
        MeshObject("Kruin", b, s_bol, "Heg", new Vector3(0, 2.35f, 0) * s).transform.localScale = new Vector3(1.9f, 2.2f, 1.9f) * s;
        var c = b.gameObject.AddComponent<CapsuleCollider>();
        c.center = new Vector3(0, 1f, 0); c.radius = 0.2f; c.height = 2f;
    }

    static void ZetHuis(Transform t, GameObject prefab, Vector3 gevel, Vector3 kijk, string naam)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, t);
        go.name = naam;
        go.transform.localPosition = gevel + Vector3.up * StoepH;
        go.transform.localRotation = Quaternion.LookRotation(kijk, Vector3.up);
    }

    static void Huizen(Transform t, GameObject prefab)
    {
        ZetHuis(t, prefab, new Vector3(0, 0, -LusGevel), Vector3.forward, "Huis9_Sam");
        ZetHuis(t, prefab, new Vector3(-LusGevel, 0, 0), Vector3.right, "Huis9_Lus_West");
        ZetHuis(t, prefab, new Vector3(LusGevel, 0, 0), Vector3.left, "Huis9_Lus_Oost");
        foreach (float z in HuizenWest) ZetHuis(t, prefab, new Vector3(-Gevel, 0, z), Vector3.right, "Huis9_West");
        foreach (float z in HuizenOost) ZetHuis(t, prefab, new Vector3(Gevel, 0, z), Vector3.left, "Huis9_Oost");
    }

    // ---------------------------------------------------------------- afsluiting

    /// <summary>Schuttingen dichten elk gat tussen de huizen, zodat je alleen op straat en in de voortuinen kunt komen.</summary>
    static void Schuttingen(Transform t)
    {
        const float h = HuisB / 2;
        float terug = 1f; // een meter achter de gevellijn
        foreach (int k in new[] { -1, 1 })
        {
            Schutting(t, new Vector3(k * (LusGevel + terug), 0, -h), new Vector3(k * h, 0, -LusGevel - terug));                     // huis Sam - huis aan de lus
            Schutting(t, new Vector3(k * (LusGevel + terug), 0, h), new Vector3(k * (Gevel + terug), 0, 14f - h));                  // lus - eerste huis in de straat
        }
        for (int i = 0; i < HuizenWest.Length - 1; i++)
            Schutting(t, new Vector3(-Gevel - terug, 0, HuizenWest[i] + h), new Vector3(-Gevel - terug, 0, HuizenWest[i + 1] - h));
        Schutting(t, new Vector3(-Gevel - terug, 0, HuizenWest[^1] + h), new Vector3(-Gevel - terug, 0, MuurZ));
        Schutting(t, new Vector3(Gevel + terug, 0, HuizenOost[^1] + h), new Vector3(Gevel + terug, 0, MarktZ - MarktB / 2));
    }

    static void Schutting(Transform t, Vector3 a, Vector3 b)
    {
        const float hoog = 1.95f;
        float l = Vector3.Distance(a, b);
        var s = Groep("Schutting", t, (a + b) / 2 + Vector3.up * StoepH);
        s.localRotation = Quaternion.LookRotation(Vector3.Cross((b - a).normalized, Vector3.up), Vector3.up);
        int n = Mathf.Max(1, Mathf.RoundToInt(l / 0.3f));
        float stap = l / n;
        for (int i = 0; i < n; i++)
            Blok(s, "Plank", new Vector3(-l / 2 + (i + 0.5f) * stap, hoog / 2, (i % 2) * 0.03f), new Vector3(stap - 0.015f, hoog, 0.04f), "Hout");
        Blok(s, "Regel", new Vector3(0, hoog, 0.015f), new Vector3(l, 0.07f, 0.12f), "Hout");
        Blok(s, "Achter_Kieren", new Vector3(0, hoog / 2, 0.015f), new Vector3(l, hoog - 0.02f, 0.02f), "Stam");
        Botsing(s, new Vector3(0, 2.5f, 0), new Vector3(l + 0.2f, 5f, 0.3f)); // hoger dan je ziet: je kunt er niet overheen
    }

    static void Muur(Transform t, GameObject huis)
    {
        const float west = -38f, knip = -18f, oost = 12f;
        Schildering(huis, "muur_straat", knip, oost, 4096, 1024);
        Schildering(huis, "muur_west", west, knip, 2048, 512);
        foreach (var (naam, x0, x1) in new[] { ("muur_straat", knip, oost), ("muur_west", west, knip) })
            Vlak(naam, t, new Vector3((x0 + x1) / 2, MuurH / 2, MuurZ), x1 - x0, MuurH, Vector3.back, naam);

        // Van dichtbij: plaatnaden en een plint. Dan zie je dat het een wand is.
        for (float x = -15f; x < oost; x += 3f)
            Blok(t, "Naad", new Vector3(x, MuurH / 2, MuurZ - 0.002f), new Vector3(0.018f, MuurH, 0.006f), "Naad");
        Blok(t, "Plint", new Vector3((knip + oost) / 2, 0.14f, MuurZ - 0.03f), new Vector3(oost - knip, 0.28f, 0.06f), "Wit");

        // Achterkant: kaal hout met schoren. De speler ziet dit nooit, het publiek wel.
        Blok(t, "Achterkant", new Vector3((west + oost) / 2, MuurH / 2, MuurZ + 0.08f), new Vector3(oost - west, MuurH, 0.14f), "Hout_Licht");
        for (float x = west + 1.5f; x < oost; x += 3f)
        {
            Blok(t, "Staander", new Vector3(x, MuurH / 2, MuurZ + 0.25f), new Vector3(0.14f, MuurH, 0.2f), "Hout");
            var schoor = Blok(t, "Schoor", new Vector3(x, 2.35f, MuurZ + 1.5f), new Vector3(0.12f, 5.3f, 0.12f), "Hout");
            schoor.transform.localRotation = Quaternion.Euler(-28f, 0, 0);
        }

        // De echte blokkade: 1 m dik en 12 m hoog.
        Groep("Botsing_Muur", t, new Vector3((west + oost) / 2, 6f, MuurZ + 0.45f)).gameObject.AddComponent<BoxCollider>().size = new Vector3(oost - west, 12f, 1f);
    }

    /// <summary>
    /// Zet tijdelijk een tweede straat achter de muur en fotografeert die door het gat waar de muur komt
    /// (scheve frustum, near plane precies op de muur). Daarna gaat die tweede straat weer weg.
    /// </summary>
    static void Schildering(GameObject huis, string naam, float x0, float x1, int bPx, int hPx)
    {
        var nep = new GameObject("tmp_verder").transform;
        var camGo = new GameObject("tmp_schilder");
        var actief = RenderTexture.active;
        var rt = new RenderTexture(bPx, hPx, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        try
        {
            Grond(nep, "_verder", MuurZ, 210f, false);
            for (float z = MuurZ + 6f; z < 200f; z += 12f)
            {
                ZetHuis(nep, huis, new Vector3(-Gevel, 0, z), Vector3.right, "Huis");
                ZetHuis(nep, huis, new Vector3(Gevel, 0, z), Vector3.left, "Huis");
                Lantaarn(nep, new Vector3(-Stoep + 0.35f, StoepH, z + 6f), 1);
            }
            foreach (int k in new[] { -1, 1 })
                Blok(nep, "Schutting", new Vector3(k * (Gevel + 1f), 1f, 125f), new Vector3(0.1f, 1.95f, 160f), "Hout");

            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Lucht;
            cam.transform.position = new Vector3(0, OogH, OogZ);
            float d = MuurZ - OogZ;
            cam.nearClipPlane = d; cam.farClipPlane = 260f;
            cam.projectionMatrix = Matrix4x4.Frustum(x0, x1, -OogH, MuurH - OogH, d, 260f);
            cam.targetTexture = rt;
            // Mist laat de nepstraat in de verte in de lucht oplossen. In de scene zelf staat geen mist: die zou het publieksbeeld vertroebelen.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Lucht;
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 190f;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(bPx, hPx, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, bPx, hPx), 0, 0);
            tex.Apply();
            File.WriteAllBytes($"{Root}/Textures/{naam}.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
        finally
        {
            RenderSettings.fog = false;
            RenderTexture.active = actief;
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(nep.gameObject);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
        AssetDatabase.ImportAsset($"{Root}/Textures/{naam}.png", ImportAssetOptions.ForceSynchronousImport);
        Textuur(naam, 4096);
        Mat(naam, "#FFFFFF", naam, lit: false);
    }

    // ---------------------------------------------------------------- straatmeubilair

    const float ZebraZ = 40.2f;

    static void Straatmeubilair(Transform t)
    {
        // Eiland in de keerlus, met één lantaarn die alle kanten op schijnt.
        var e = Groep("Eiland", t);
        var rand = Vorm(PrimitiveType.Cylinder, "Rand", e, new Vector3(0, 0.07f, 0), new Vector3(6f, 0.07f, 6f), "Stoep");
        rand.AddComponent<MeshCollider>();
        Vorm(PrimitiveType.Cylinder, "Gras", e, new Vector3(0, 0.09f, 0), new Vector3(5.6f, 0.07f, 5.6f), "Gras");
        Lantaarn(e, new Vector3(0, 0.16f, 0), 4);

        foreach (float z in new[] { 20f, 32f }) Lantaarn(t, new Vector3(-Stoep + 0.35f, StoepH, z), 1);
        Lantaarn(t, new Vector3(Stoep - 0.35f, StoepH, 22.5f), -1);

        for (int i = 0; i < 6; i++)
            Plat(t, "Zebra", new Vector3(-2.5f + i, 0.011f, ZebraZ), 0.5f, 2.6f, "Wit");

        // Straatnaambord bij het begin van de straat, en een bord vlak voor de muur.
        Bord(t, "Straatnaam", new Vector3(5.5f, StoepH, 9.2f), 2.5f, 1.5f, 0.375f, "Straatnaam", -35f);
        Bord(t, "Doodlopend", new Vector3(-Stoep + 0.5f, StoepH, MuurZ - 1.1f), 1.95f, 0.85f, 0.85f, "Doodlopend", 12f);
    }

    static void Bord(Transform t, string naam, Vector3 pos, float hoogte, float b, float h, string mat, float draai)
    {
        var g = Groep(naam, t, pos);
        g.localRotation = Quaternion.Euler(0, draai, 0);
        Blok(g, "Paal", new Vector3(0, hoogte / 2, 0.05f), new Vector3(0.07f, hoogte, 0.07f), "Grijs", true);
        Blok(g, "Plaat", new Vector3(0, hoogte, 0), new Vector3(b + 0.06f, h + 0.06f, 0.03f), "Wit");
        Vlak("Zuid", g, new Vector3(0, hoogte, -0.02f), b, h, Vector3.back, mat);
        Vlak("Noord", g, new Vector3(0, hoogte, 0.02f), b, h, Vector3.forward, mat);
    }

    /// <summary>richting 1 of -1: één arm over de weg. 4: vier armen (eiland).</summary>
    static void Lantaarn(Transform t, Vector3 pos, int richting)
    {
        var g = Groep("Lantaarn", t, pos);
        const float h = 5.2f;
        Blok(g, "Paal", new Vector3(0, h / 2, 0), new Vector3(0.13f, h, 0.13f), "Grijs");
        Botsing(g, new Vector3(0, 1.5f, 0), new Vector3(0.25f, 3f, 0.25f));
        for (int i = 0; i < (richting == 4 ? 4 : 1); i++)
        {
            var arm = Groep("Arm", g, new Vector3(0, h, 0));
            arm.localRotation = Quaternion.Euler(0, richting == 4 ? i * 90f + 45f : richting > 0 ? 0f : 180f, 0);
            Blok(arm, "Buis", new Vector3(0.55f, 0, 0), new Vector3(1.2f, 0.09f, 0.09f), "Grijs");
            Blok(arm, "Kap", new Vector3(1.2f, -0.03f, 0), new Vector3(0.6f, 0.13f, 0.3f), "Grijs");
            Blok(arm, "Lamp", new Vector3(1.2f, -0.11f, 0), new Vector3(0.46f, 0.05f, 0.22f), "Wit");
        }
    }

    /// <summary>Steeds dezelfde wolk, op een net raster.</summary>
    static void Wolken(Transform t)
    {
        for (int r = 0; r < 8; r++)
            for (int k = -3; k <= 3; k++)
            {
                var w = Groep("Wolk", t, new Vector3(k * 19f + (r % 2) * 9.5f, 27f, -28f + r * 22f));
                foreach (var (p, s) in new[] { (Vector3.zero, new Vector3(5f, 1.7f, 3f)), (new Vector3(-2.1f, -0.2f, 0.3f), new Vector3(3f, 1.1f, 2.2f)), (new Vector3(2.2f, -0.1f, -0.2f), new Vector3(3.2f, 1.2f, 2.2f)) })
                {
                    var b = MeshObject("Pluk", w, s_bol, "Wolk", p);
                    b.transform.localScale = s;
                    b.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    b.layer = 1; // TransparentFX: de publiekscamera hangt erboven en slaat deze laag over
                }
            }
    }

    // ---------------------------------------------------------------- supermarkt

    /// <summary>
    /// De plek voor LifeMart: buitenkant op ware grootte (de zaal van 16 x 26 past erin) met werkende schuifdeuren.
    /// Naar binnen stappen laadt Supermarkt_LifeMart. Lokaal wijst +Z naar de straat.
    /// </summary>
    static void Supermarkt(Transform t)
    {
        t.localRotation = Quaternion.LookRotation(Vector3.left, Vector3.up);
        const float gat = 3f, gatH = 2.5f, hal = 1.8f;
        float zij = (MarktB - gat) / 2;

        Blok(t, "Gebouw", new Vector3(0, MarktH / 2, -(hal + MarktD) / 2), new Vector3(MarktB, MarktH, MarktD - hal), "Markt:Muur", true);
        foreach (int k in new[] { -1, 1 })
            Blok(t, "Gevel", new Vector3(k * (gat + zij) / 2, MarktH / 2, -hal / 2), new Vector3(zij, MarktH, hal), "Markt:Muur", true);
        Blok(t, "Gevel_Boven", new Vector3(0, (MarktH + gatH) / 2, -hal / 2), new Vector3(gat, MarktH - gatH, hal), "Markt:Muur", true);

        // Hal achter de deur: fel wit, zoals je de ingang in LifeMart van binnen ziet.
        Vlak("Hal_Achter", t, new Vector3(0, gatH / 2, -hal + 0.01f), gat, gatH, Vector3.forward, "Markt:Buiten");
        Vlak("Hal_Links", t, new Vector3(-gat / 2 + 0.01f, gatH / 2, -hal / 2), hal, gatH, Vector3.right, "Markt:Buiten");
        Vlak("Hal_Rechts", t, new Vector3(gat / 2 - 0.01f, gatH / 2, -hal / 2), hal, gatH, Vector3.left, "Markt:Buiten");
        Plat(t, "Hal_Vloer", new Vector3(0, 0.02f, -hal / 2), gat, hal, "Markt:Koel");

        // Schuifdeuren; open verdwijnen ze in de gevel.
        var ingang = t.gameObject.AddComponent<WinkelIngang>();
        ingang.deurLinks = Schuifdeur(t, -1, gat, gatH);
        ingang.deurRechts = Schuifdeur(t, 1, gat, gatH);
        foreach (int k in new[] { -1, 1 })
            Blok(t, "Kozijn", new Vector3(k * (gat / 2 + 0.05f), gatH / 2, 0.02f), new Vector3(0.1f, gatH + 0.1f, 0.1f), "Markt:Donker");
        Blok(t, "Kozijn_Boven", new Vector3(0, gatH + 0.05f, 0.02f), new Vector3(gat + 0.2f, 0.1f, 0.1f), "Markt:Donker");

        // Etalageramen met actieposters.
        foreach (int k in new[] { -1, 1 })
            foreach (float x in new[] { 3.4f, 6.3f })
            {
                Blok(t, "Etalage_Kozijn", new Vector3(k * x, 1.45f, 0.02f), new Vector3(2.5f, 1.9f, 0.1f), "Markt:Donker");
                Blok(t, "Etalage", new Vector3(k * x, 1.45f, 0.04f), new Vector3(2.34f, 1.74f, 0.1f), "Markt:Koel");
                Vlak("Poster", t, new Vector3(k * x, 1.45f, 0.1f), 1.1f, 1.1f, Vector3.forward, "Markt:Actie_prijs");
            }

        // Merkband met logo.
        Blok(t, "Band", new Vector3(0, 3.75f, 0.2f), new Vector3(MarktB + 0.2f, 1.5f, 0.5f), "Band");
        Vlak("Logo", t, new Vector3(0, 3.75f, 0.46f), 5.8f, 1.45f, Vector3.forward, "Markt:Bord_logo");
        Blok(t, "Dakrand", new Vector3(0, MarktH, -MarktD / 2 + 0.2f), new Vector3(MarktB + 0.3f, 0.12f, MarktD + 0.6f), "Markt:Olijf");
        Vlak("Nummer_9", t, new Vector3(2.0f, 1.75f, 0.01f), 0.34f, 0.34f, Vector3.forward, "Nummer_9");

        Plat(t, "Voorplein", new Vector3(0, 0.013f, Tuin / 2), MarktB - 0.1f, Tuin, "Plein");
        foreach (float x in new[] { -7.6f, -4.6f, 4.6f, 7.6f }) // paaltjes langs de stoep
        {
            Vorm(PrimitiveType.Cylinder, "Paaltje", t, new Vector3(x, 0.45f, Tuin - 0.3f), new Vector3(0.18f, 0.45f, 0.18f), "Markt:Salie").AddComponent<CapsuleCollider>();
        }
    }

    static Transform Schuifdeur(Transform t, int kant, float gat, float h)
    {
        float b = gat / 2;
        var d = Groep(kant < 0 ? "Deur_L" : "Deur_R", t, new Vector3(kant * b / 2, 0, -0.25f));
        var delen = new List<GameObject> { Blok(d, "Glas", new Vector3(0, h / 2, 0), new Vector3(b, h - 0.04f, 0.03f), "Glas", true) };
        foreach (int k in new[] { -1, 1 })
        {
            delen.Add(Blok(d, "Stijl", new Vector3(k * (b / 2 - 0.035f), h / 2, 0), new Vector3(0.07f, h - 0.02f, 0.06f), "Markt:Donker"));
            delen.Add(Blok(d, "Regel", new Vector3(0, k < 0 ? 0.07f : h - 0.06f, 0), new Vector3(b, 0.1f, 0.06f), "Markt:Donker"));
        }
        foreach (var g in delen) GameObjectUtility.SetStaticEditorFlags(g, 0);
        return d;
    }

    // ---------------------------------------------------------------- bewoners

    static void Bewoners(Transform t)
    {
        var man = LoopController("Wandelaar_M", "locom_m_basicWalk_30f", "idle_m_1_200f");
        var vrouw = LoopController("Wandelaar_V", "locom_f_basicWalk_30f", "idle_f_1_150f");

        // Rondje: stoep west omhoog, zebra over, stoep oost omlaag, en om de keerlus langs alle voordeuren.
        const float x = 4f, r = 9f;
        float begin = Mathf.Sqrt(r * r - x * x);
        var route = new List<Vector3> { new(-x, 0, begin), new(-x, 0, ZebraZ - 1f), new(-x + 1f, 0, ZebraZ), new(x - 1f, 0, ZebraZ), new(x, 0, ZebraZ - 1f), new(x, 0, begin) };
        float hoek = Mathf.Atan2(x, begin) * Mathf.Rad2Deg; // gemeten vanaf +Z
        const int stappen = 28;
        for (int i = 1; i < stappen; i++)
        {
            float a = Mathf.Lerp(hoek, 360f - hoek, i / (float)stappen) * Mathf.Deg2Rad;
            route.Add(new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r));
        }

        var ronde = Groep("Wandelronde", t, new Vector3(0, StoepH, 0)).gameObject.AddComponent<WandelRonde>();
        ronde.route = route.ToArray();
        (string model, AnimatorController ctl)[] wie =
        {
            ("city/casual_Male_G", man), ("elder/elder_Female_A", vrouw), ("downtown/casual_Male_K", man),
            ("city/casual_Female_G", vrouw), ("professions/Doctor_Male_B", man), ("downtown/casual_Female_K", vrouw),
        };
        ronde.wandelaars = wie.Select((w, i) => Persoon($"Wandelaar_{i + 1}", ronde.transform, Vector3.zero, Vector3.forward, w.model, w.ctl)).ToArray();
        ronde.Plaats();

        // Een buur die je nakijkt vanuit de voortuin, en een kind dat met het gezicht naar de muur staat.
        var buur = Persoon("Buur", t, new Vector3(-Gevel + 3.4f, StoepH, 25.4f), Vector3.right, "disabilities/prostheticLeg_girl", Stil(vrouw, "Buur", "idle_f_1_150f"));
        buur.gameObject.AddComponent<KijktNaarSpeler>();
        Persoon("Kind_bij_muur", t, new Vector3(1.4f, 0, MuurZ - 0.75f), Vector3.forward, "little_kids/little_boy_B", Stil(man, "Kind", "idle_m_1_200f"));
    }

    static AnimationClip Clip(string naam) =>
        AssetDatabase.LoadAllAssetsAtPath($"{CityPeople}/Animations/{naam}.fbx").OfType<AnimationClip>().First(a => !a.name.StartsWith("__"));

    /// <summary>Animator met twee standen, lopen en stilstaan, geschakeld met de bool 'Loopt'.</summary>
    static AnimatorController LoopController(string naam, string lopen, string stil)
    {
        string pad = $"{Root}/{naam}.controller";
        AssetDatabase.DeleteAsset(pad);
        var c = AnimatorController.CreateAnimatorControllerAtPath(pad);
        c.AddParameter(new AnimatorControllerParameter { name = "Loopt", type = AnimatorControllerParameterType.Bool, defaultBool = true });
        var sm = c.layers[0].stateMachine;
        var loop = sm.AddState("Lopen"); loop.motion = Clip(lopen);
        var sta = sm.AddState("Stil"); sta.motion = Clip(stil);
        sm.defaultState = loop;
        foreach (var (van, naar, modus) in new[] { (loop, sta, AnimatorConditionMode.IfNot), (sta, loop, AnimatorConditionMode.If) })
        {
            var tr = van.AddTransition(naar);
            tr.AddCondition(modus, 0, "Loopt");
            tr.hasExitTime = false; tr.hasFixedDuration = true; tr.duration = 0.2f;
        }
        return c;
    }

    static AnimatorController Stil(AnimatorController _, string naam, string clip)
    {
        string pad = $"{Root}/{naam}.controller";
        AssetDatabase.DeleteAsset(pad);
        return AnimatorController.CreateAnimatorControllerAtPathWithClip(pad, Clip(clip));
    }

    static Transform Persoon(string naam, Transform t, Vector3 pos, Vector3 kijk, string model, AnimatorController ctl)
    {
        var houder = Groep(naam, t, pos);
        houder.localRotation = Quaternion.LookRotation(kijk, Vector3.up);
        bool kind = model.Contains("kids");
        var c = houder.gameObject.AddComponent<CapsuleCollider>();
        c.height = kind ? 1.1f : 1.8f; c.radius = kind ? 0.2f : 0.28f; c.center = new Vector3(0, c.height / 2, 0);
        houder.gameObject.AddComponent<Rigidbody>().isKinematic = true; // beweegt via script

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{CityPeople}/Prefabs/{model}.prefab");
        if (prefab == null) { Debug.LogWarning($"[LifeLine] City People ontbreekt: {model}"); return houder; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, houder);

        // Het script uit het pakket speelt willekeurige clips af (joggen, dansen). Dat moet hier uit.
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>())
        {
            var so = new SerializedObject(mb);
            var auto = so.FindProperty("AutoPlayAnimations");
            if (auto == null) continue;
            auto.boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        var an = go.GetComponentInChildren<Animator>();
        an.runtimeAnimatorController = ctl;
        an.applyRootMotion = false;
        an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        // Beginhouding vastleggen, zodat ze buiten Play niet in T-pose staan.
        ctl.animationClips[0].SampleAnimation(go, 0f);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        foreach (var bot in go.GetComponentsInChildren<Transform>())
        {
            EditorUtility.SetDirty(bot);
            PrefabUtility.RecordPrefabInstancePropertyModifications(bot);
        }
        return houder;
    }

    // ---------------------------------------------------------------- speler en publiek

    static void Speler()
    {
        var speler = new GameObject("Speler");
        speler.transform.position = new Vector3(0f, StoepH + 0.03f, -LusGevel + 1.8f);
        var cc = speler.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0f, 0.9f, 0f);

        var cam = new GameObject("Main Camera") { tag = "MainCamera" };
        cam.transform.SetParent(speler.transform, false);
        cam.transform.localPosition = new Vector3(0f, 1.65f, 0f);
        var c = cam.AddComponent<Camera>();
        c.fieldOfView = 70f; c.nearClipPlane = 0.05f; c.farClipPlane = 220f; c.targetDisplay = 0;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Lucht;
        cam.AddComponent<AudioListener>();
        speler.AddComponent<SimpleWalker>().cameraTransform = cam.transform;

        var lijf = Vorm(PrimitiveType.Capsule, "Lijf", speler.transform, new Vector3(0, 0.9f, 0), new Vector3(0.6f, 0.9f, 0.6f), "Markt:Actie");
        GameObjectUtility.SetStaticEditorFlags(lijf, 0);
    }

    static void PubliekCamera()
    {
        // Hoog achter de muur: het publiek ziet de schoren en weet dus eerder dan de speler dat de straat ophoudt.
        var go = new GameObject("PubliekCamera");
        go.transform.position = new Vector3(-20f, 47f, 67f);
        go.transform.LookAt(new Vector3(1.5f, 0, 16f));
        var c = go.AddComponent<Camera>();
        c.fieldOfView = 44f; c.nearClipPlane = 1f; c.farClipPlane = 260f; c.targetDisplay = 1;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Kleur("#2B2A20");
        c.cullingMask = ~(1 << 1); // geen wolken in beeld
        go.AddComponent<AudienceDisplay>().orbit = false;
    }

    // ---------------------------------------------------------------- screenshots

    [MenuItem("LifeLine/Screenshots Straat")]
    public static void Screenshots()
    {
        (string naam, Vector3 pos, Vector3 doel)[] s =
        {
            ("1_start", new Vector3(0, 1.75f, -13.7f), new Vector3(0, 1.7f, 20f)),
            ("2_oogpunt", new Vector3(0, 1.75f, 14f), new Vector3(0, 1.75f, 44f)),
            ("3_straat", new Vector3(-3.6f, 1.75f, 9f), new Vector3(3f, 1.9f, 36f)),
            ("4_huis", new Vector3(1f, 1.75f, 23f), new Vector3(-10f, 1.8f, 27.5f)),
            ("5_supermarkt", new Vector3(-3f, 1.75f, 33f), new Vector3(10.5f, 2.2f, 35.4f)),
            ("6_muur_dichtbij", new Vector3(-1f, 1.75f, 40.4f), new Vector3(-1.2f, 1.6f, 44f)),
            ("7_muur_schuin", new Vector3(-4f, 1.75f, 34f), new Vector3(4f, 2.2f, 44f)),
            ("8_terug", new Vector3(0.5f, 1.75f, 38f), new Vector3(0, 1.7f, 0)),
            ("9_thuis", new Vector3(4f, 1.75f, -3.5f), new Vector3(-1f, 1.7f, -15.5f)),
        };
        Directory.CreateDirectory("Screenshots");
        var go = new GameObject("tmp_cam") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(Camera.main);
            foreach (var (naam, pos, doel) in s)
            {
                go.transform.position = pos;
                go.transform.LookAt(doel);
                Foto(cam, naam);
            }
            Foto(GameObject.Find("PubliekCamera").GetComponent<Camera>(), "0_publiek");
        }
        finally { Object.DestroyImmediate(go); }
    }

    public static void Foto(Camera cam, string naam)
    {
        var rt = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
        var oud = cam.targetTexture;
        var actief = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        File.WriteAllBytes($"Screenshots/straat_{naam}.png", tex.EncodeToPNG());
        RenderTexture.active = actief;
        cam.targetTexture = oud;
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
    }

    // ---------------------------------------------------------------- bouwstenen

    static Transform Groep(string naam, Transform ouder, Vector3? pos = null)
    {
        var go = new GameObject(naam);
        go.transform.SetParent(ouder, false);
        go.transform.localPosition = pos ?? Vector3.zero;
        return go.transform;
    }

    static void Vast(GameObject go) => GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);

    static GameObject Vorm(PrimitiveType type, string naam, Transform t, Vector3 pos, Vector3 maat, string mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = naam;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(t, false);
        go.transform.localPosition = pos;
        go.transform.localScale = maat;
        go.GetComponent<Renderer>().sharedMaterial = Materiaal(mat);
        Vast(go);
        return go;
    }

    static GameObject Blok(Transform t, string naam, Vector3 pos, Vector3 maat, string mat, bool botsing = false)
    {
        var go = Vorm(PrimitiveType.Cube, naam, t, pos, maat, mat);
        if (botsing) go.AddComponent<BoxCollider>();
        return go;
    }

    static GameObject MeshObject(string naam, Transform t, Mesh mesh, string mat, Vector3 pos)
    {
        var go = Groep(naam, t, pos).gameObject;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = Materiaal(mat);
        Vast(go);
        return go;
    }

    static void Botsing(Transform t, Vector3 midden, Vector3 maat)
    {
        var c = t.gameObject.AddComponent<BoxCollider>();
        c.center = midden; c.size = maat;
    }

    /// <summary>Staand enkelzijdig vlak, zichtbaar vanaf de kant waar 'normaal' heen wijst.</summary>
    static GameObject Vlak(string naam, Transform t, Vector3 pos, float b, float h, Vector3 normaal, string mat)
    {
        var go = Vorm(PrimitiveType.Quad, naam, t, pos, new Vector3(b, h, 1f), mat);
        go.transform.localRotation = Quaternion.LookRotation(-normaal, Vector3.up);
        go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    /// <summary>Liggend vlak: b langs X, l langs Z.</summary>
    static GameObject Plat(Transform t, string naam, Vector3 pos, float b, float l, string mat)
    {
        var go = Vorm(PrimitiveType.Quad, naam, t, pos, new Vector3(b, l, 1f), mat);
        go.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
        go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    // ---------------------------------------------------------------- meshes

    /// <summary>Verzamelt losse vlakken met harde randen (low-poly).</summary>
    class Bouwsel
    {
        readonly List<Vector3> _v = new(), _n = new();
        readonly List<Vector2> _uv = new();
        readonly List<int> _t = new();

        /// <summary>Driehoek; de draairichting wordt omgekeerd als dat nodig is om naar 'buiten' te wijzen.</summary>
        public void Driehoek(Vector3 a, Vector3 b, Vector3 c, Vector3 buiten)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-10f) return;
            if (Vector3.Dot(n, buiten) < 0) { (b, c) = (c, b); n = -n; }
            n.Normalize();
            foreach (var p in new[] { a, b, c })
            {
                _t.Add(_v.Count); _v.Add(p); _n.Add(n);
                _uv.Add(Mathf.Abs(n.y) > 0.7f ? new Vector2(p.x, p.z) : new Vector2(p.x + p.z, p.y)); // 1 uv = 1 meter
            }
        }

        public void Vierhoek(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 buiten) { Driehoek(a, b, c, buiten); Driehoek(a, c, d, buiten); }

        /// <summary>Bolle doorsnede (z, y) uitgetrokken langs X.</summary>
        public void Prisma(Vector2[] p, float x0, float x1)
        {
            Vector2 m = p.Aggregate(Vector2.zero, (s, q) => s + q) / p.Length;
            for (int i = 0; i < p.Length; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % p.Length], uit = (a + b) / 2 - m;
                Vierhoek(new(x0, a.y, a.x), new(x1, a.y, a.x), new(x1, b.y, b.x), new(x0, b.y, b.x), new Vector3(0, uit.y, uit.x));
                Driehoek(new(x0, m.y, m.x), new(x0, a.y, a.x), new(x0, b.y, b.x), Vector3.left);
                Driehoek(new(x1, m.y, m.x), new(x1, a.y, a.x), new(x1, b.y, b.x), Vector3.right);
            }
        }

        public Mesh Mesh(string naam)
        {
            var m = new Mesh { name = naam };
            m.SetVertices(_v); m.SetNormals(_n); m.SetUVs(0, _uv); m.SetTriangles(_t, 0);
            m.RecalculateBounds();
            return m;
        }
    }

    static Mesh Bewaar(Mesh nieuw)
    {
        string pad = $"{Root}/Meshes/{nieuw.name}.asset";
        var oud = AssetDatabase.LoadAssetAtPath<Mesh>(pad);
        if (oud == null) { AssetDatabase.CreateAsset(nieuw, pad); return nieuw; }
        EditorUtility.CopySerialized(nieuw, oud);
        EditorUtility.SetDirty(oud);
        Object.DestroyImmediate(nieuw);
        return oud;
    }

    static void Vormen()
    {
        // Dak en topgevel: nok evenwijdig aan de straat, oorsprong op de bovenrand van de voorgevel.
        const float nok = 2.2f, over = 0.45f, dik = 0.16f, half = HuisD / 2;
        float helling = nok / half;
        var gevel = new Bouwsel();
        gevel.Prisma(new Vector2[] { new(0, 0), new(-half, nok), new(-HuisD, 0) }, -HuisB / 2, HuisB / 2);
        s_gevel = Bewaar(gevel.Mesh("Topgevel"));
        var dak = new Bouwsel();
        float laag = -over * helling;
        dak.Prisma(new Vector2[] { new(over, laag), new(over, laag + dik), new(-half, nok + dik), new(-half, nok) }, -HuisB / 2 - 0.3f, HuisB / 2 + 0.3f);
        dak.Prisma(new Vector2[] { new(-HuisD - over, laag), new(-HuisD - over, laag + dik), new(-half, nok + dik), new(-half, nok) }, -HuisB / 2 - 0.3f, HuisB / 2 + 0.3f);
        s_dak = Bewaar(dak.Mesh("Dak"));

        var lijf = new Bouwsel();
        lijf.Prisma(new Vector2[] { new(2f, 0.3f), new(2.02f, 0.66f), new(1f, 0.88f), new(-1.9f, 0.9f), new(-2.02f, 0.75f), new(-2f, 0.3f) }, -0.85f, 0.85f);
        s_autoLijf = Bewaar(lijf.Mesh("Auto_Lijf"));
        var cabine = new Bouwsel();
        cabine.Prisma(new Vector2[] { new(1.05f, 0.86f), new(0.4f, 1.4f), new(-1.05f, 1.4f), new(-1.65f, 0.88f) }, -0.72f, 0.72f);
        s_autoCabine = Bewaar(cabine.Mesh("Auto_Cabine"));

        // Kantige bol (80 vlakken) voor bomen en wolken; diameter 1.
        float g = (1f + Mathf.Sqrt(5f)) / 2f;
        Vector3[] p =
        {
            new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g),
            new(0, -1, -g), new(0, 1, -g), new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1),
        };
        int[] f = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
        var bol = new Bouwsel();
        for (int i = 0; i < f.Length; i += 3)
        {
            Vector3 a = p[f[i]].normalized / 2, b = p[f[i + 1]].normalized / 2, c = p[f[i + 2]].normalized / 2;
            Vector3 ab = (a + b).normalized / 2, bc = (b + c).normalized / 2, ca = (c + a).normalized / 2;
            foreach (var (u, v, w) in new[] { (a, ab, ca), (ab, b, bc), (ca, bc, c), (ab, bc, ca) }) bol.Driehoek(u, v, w, u + v + w);
        }
        s_bol = Bewaar(bol.Mesh("Bol"));
    }

    // ---------------------------------------------------------------- materialen

    static Color Kleur(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

    /// <summary>"Markt:Naam" pakt een bestaand materiaal van LifeMart, zodat buiten en binnen bij elkaar horen.</summary>
    static Material Materiaal(string naam)
    {
        if (M.TryGetValue(naam, out var m)) return m;
        if (!naam.StartsWith("Markt:")) throw new KeyNotFoundException("Materiaal bestaat niet: " + naam);
        m = AssetDatabase.LoadAssetAtPath<Material>($"{MarktMat}/{naam[6..]}.mat");
        if (m == null) throw new FileNotFoundException("LifeMart-materiaal ontbreekt: " + naam);
        return M[naam] = m;
    }

    static void Textuur(string naam, int max = 2048)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath($"{Root}/Textures/{naam}.png");
        if (imp.npotScale == TextureImporterNPOTScale.None && imp.anisoLevel == 8 && imp.wrapMode == TextureWrapMode.Clamp && imp.maxTextureSize == max) return;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.anisoLevel = 8;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.maxTextureSize = max;
        imp.SaveAndReimport();
    }

    static void Materialen()
    {
        M.Clear();
        foreach (string n in new[] { "nummer_9", "straatnaam", "doodlopend" }) Textuur(n);

        // Palet van het Miro-board: lichtblauw #A5C6FA, groen #8A9F36, grijs #7F8586, gebroken wit #F0F1ED, terracotta #B0622F.
        Mat("Wit", "#F0F1ED"); Mat("Grijs", "#7F8586"); Mat("Terracotta", "#B0622F");
        Mat("Gras", "#8A9F36"); Mat("Heg", "#6F8A2E"); Mat("Wolk", "#F0F1ED", gloed: 0.25f);
        Mat("Dak", "#6A7072"); Mat("Donker", "#3A3D3F"); Mat("Asfalt", "#74797B"); Mat("Grind", "#A3A5A1");
        Mat("Pad", "#C9CAC4"); Mat("Plein", "#BFC1BB"); Mat("Stam", "#7A4A2A");
        Mat("Hout", "#A8643A"); Mat("Hout_Licht", "#C99A6B"); Mat("Naad", "#7D97BF", lit: false);
        Mat("Band", "#92A084", gloed: 0.25f); Mat("Ruit", "#8FB0DE"); Mat("Auto", "#33414F"); Mat("Auto_Glas", "#9DB9DD");
        Mat("Nummer_9", "#FFFFFF", "nummer_9"); Mat("Straatnaam", "#FFFFFF", "straatnaam"); Mat("Doodlopend", "#FFFFFF", "doodlopend");

        // Stoeptegels: de tegeltextuur van LifeMart, hier 1 m per tegelblok.
        var stoep = Mat("Stoep", "#B3BAC2");
        stoep.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/LifeLine/SupermarktV2/Textures/vloer_tegel.png"));

        var glas = Mat("Glas", "#DCE9FF");
        glas.SetColor("_BaseColor", new Color(0.86f, 0.93f, 1f, 0.28f));
        glas.SetFloat("_Surface", 1f);
        glas.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); glas.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); glas.SetFloat("_ZWrite", 0f);
        glas.SetOverrideTag("RenderType", "Transparent");
        glas.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        glas.renderQueue = (int)RenderQueue.Transparent;
    }

    static Material Mat(string naam, string hex, string textuur = null, float gloed = 0f, bool lit = true)
    {
        string pad = $"{Root}/Materials/{naam}.mat";
        var shader = Shader.Find(lit ? "Universal Render Pipeline/Lit" : "Universal Render Pipeline/Unlit");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(pad);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, pad); }
        mat.shader = shader;
        var kleur = Kleur(hex);
        mat.SetColor("_BaseColor", kleur);
        mat.SetTexture("_BaseMap", textuur != null ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/{textuur}.png") : null);
        mat.enableInstancing = true;
        if (lit)
        {
            mat.SetFloat("_Smoothness", 0.05f);
            if (gloed > 0f) mat.EnableKeyword("_EMISSION"); else mat.DisableKeyword("_EMISSION");
            mat.globalIlluminationFlags = gloed > 0f ? MaterialGlobalIlluminationFlags.BakedEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            mat.SetColor("_EmissionColor", kleur.linear * gloed);
        }
        EditorUtility.SetDirty(mat);
        return M[naam] = mat;
    }
}
