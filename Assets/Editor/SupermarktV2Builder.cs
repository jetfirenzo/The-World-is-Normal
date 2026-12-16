using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

/// <summary>
/// Bouwt supermarkt v2: LifeMart, een parodie op een Nederlandse supermarkt. Alle teksten in de winkel zijn Engels.
/// Menu: LifeLine/Bouw Supermarkt v2 (LifeMart). Opnieuw bouwen overschrijft alleen Supermarkt_LifeMart.unity;
/// v1 (Supermarkt_Publiek) blijft ongemoeid. Pas je de scene met de hand aan, bouw hem dan niet opnieuw.
///
/// Assen: de speler komt binnen in het zuiden (-Z) en loopt naar de klapdeur in het noorden (+Z).
/// Muren en plafond zijn enkelzijdige vlakken die naar binnen kijken: de speler ziet een dichte winkel,
/// de publiekscamera kijkt er van bovenaf doorheen.
/// </summary>
public static class SupermarktV2Builder
{
    public const string ScenePath = "Assets/Supermarkt_LifeMart.unity";
    const string Root = "Assets/LifeLine/SupermarktV2";
    const string TexDir = Root + "/Textures";
    const string MatDir = Root + "/Materials";
    const string MeshPath = Root + "/Pak.asset";

    const float Breed = 16f, Diep = 26f, Hoog = 3.5f;   // zaal in meters
    const float HalfB = Breed / 2f, HalfD = Diep / 2f;
    const float DeurB = 1.9f, DeurH = 2.3f;             // opening klapdeur
    const float GangH = 2.6f;

    const int Delen = 6;                                // schapdelen per rij
    const float DeelL = 2.4f, SchapD = 1.1f, SchapH = 2f;
    const float SchapStartZ = -5.2f;                    // midden van het eerste deel

    // Van links naar rechts. Vanaf de publiekscamera lees je dit als vier regels.
    static readonly float[] RijX = { -5.45f, -2.55f, 2.55f, 5.45f };
    static readonly string[] RijTekst = { "THIS", "IS", "NOT", "NORMAL" };

    // Per schapdeel steeds minder keuze: voorin gevarieerd, achterin alleen nog melk met Sam.
    static readonly string[][] Aanbod =
    {
        new[] { "melk", "brood", "pasta", "koffie", "soep", "rijst", "water", "iets" },
        new[] { "brood", "pasta", "koffie", "soep", "water", "iets", "nogiets" },
        new[] { "pasta", "soep", "iets", "nogiets", "melk" },
        new[] { "iets", "nogiets", "sam", "melk" },
        new[] { "melk", "sam", "melk_sam", "melk_sam" },
        new[] { "melk_sam" },
    };

    internal static readonly Dictionary<string, Material> M = new();
    internal static Mesh s_pak;
    internal static Random s_rng;

    // ---------------------------------------------------------------- menu

    [MenuItem("LifeLine/Bouw Supermarkt v2 (LifeMart)")]
    public static void BouwMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Supermarkt v2 opnieuw bouwen",
                $"Dit overschrijft {ScenePath}. Aanpassingen die je met de hand in die scene hebt gedaan, gaan verloren.",
                "Overschrijven", "Annuleren")) return;
        Bouw();
    }

    /// <summary>Bouwt zonder vragen (voor scripts). Weigert als er onopgeslagen werk openstaat.</summary>
    public static string Bouw()
    {
        for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            if (EditorSceneManager.GetSceneAt(i).isDirty)
                throw new System.InvalidOperationException("Er staat een scene open met onopgeslagen wijzigingen. Sla die eerst op.");

        s_rng = new Random(11);
        Materialen();
        s_pak = PakMesh();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var winkel = new GameObject("Supermarkt_LifeMart").transform;

        Licht();
        Zaal(Groep("Zaal", winkel));
        Schappen(Groep("Schappen", winkel));
        Koelvakken(Groep("Koelvakken", winkel));
        Kassas(Groep("Kassas", winkel));
        Borden(Groep("Borden", winkel));
        Bloemenhoek(Groep("Bloemenhoek", winkel));
        KlapdeurEnGang(Groep("Klapdeur_Backrooms", winkel));
        Klanten(Groep("Klanten", winkel));
        Speler();
        PubliekCamera();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        string info = $"[LifeLine] LifeMart gebouwd: {ScenePath} ({winkel.GetComponentsInChildren<Renderer>().Length} renderers)";
        Debug.Log(info);
        return info;
    }

    // ---------------------------------------------------------------- licht en zaal

    static void Licht()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.79f, 0.79f, 0.75f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.reflectionIntensity = 0f;

        // Eén zachte lamp recht van boven geeft het vlakke tl-licht en de schaduw onder de schappen.
        var l = new GameObject("TL_Hoofdlicht").AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = new Color(1f, 1f, 0.95f);
        l.intensity = 0.5f;
        l.shadows = LightShadows.Soft;
        l.shadowStrength = 0.55f;
        l.transform.rotation = Quaternion.Euler(68f, -35f, 0f);
    }

    static void Zaal(Transform t)
    {
        Vlak("Vloer", t, Vector3.zero, Breed, Diep, Vector3.up, Vector3.forward, "Vloer");
        Blok(t, "Botsing_Vloer", new Vector3(0, -0.1f, 3f), new Vector3(Breed + 2f, 0.2f, Diep + 8f));
        Vlak("Plafond", t, new Vector3(0, Hoog, 0), Breed, Diep, Vector3.down, Vector3.forward, "Plafond");

        Muur(t, "Muur_West", new Vector3(-HalfB, Hoog / 2, 0), Diep, Hoog, Vector3.right, "Muur");
        Muur(t, "Muur_Oost", new Vector3(HalfB, Hoog / 2, 0), Diep, Hoog, Vector3.left, "Muur");
        Muur(t, "Muur_Zuid", new Vector3(0, Hoog / 2, -HalfD), Breed, Hoog, Vector3.forward, "Muur");
        float zij = HalfB - DeurB / 2;
        Muur(t, "Muur_Noord_L", new Vector3(-(DeurB / 2 + zij / 2), Hoog / 2, HalfD), zij, Hoog, Vector3.back, "Muur");
        Muur(t, "Muur_Noord_R", new Vector3(DeurB / 2 + zij / 2, Hoog / 2, HalfD), zij, Hoog, Vector3.back, "Muur");
        Muur(t, "Muur_Noord_Boven", new Vector3(0, (Hoog + DeurH) / 2, HalfD), DeurB, Hoog - DeurH, Vector3.back, "Muur");

        // Merkband langs de zijmuren.
        Vlak("Band_West", t, new Vector3(-HalfB + 0.01f, 2.75f, 0), Diep, 0.35f, Vector3.right, Vector3.up, "Salie");
        Vlak("Band_Oost", t, new Vector3(HalfB - 0.01f, 2.75f, 0), Diep, 0.35f, Vector3.left, Vector3.up, "Salie");

        // Ingang: dichte schuifdeuren met fel wit erachter. Je komt er niet meer uit.
        Vlak("Ingang_Glas", t, new Vector3(0, 1.2f, -HalfD + 0.02f), 3f, 2.4f, Vector3.forward, Vector3.up, "Buiten");
        foreach (float x in new[] { -1.53f, 0f, 1.53f })
            Blok(t, "Ingang_Stijl", new Vector3(x, 1.22f, -HalfD + 0.05f), new Vector3(0.07f, 2.44f, 0.08f), "Donker");
        Blok(t, "Ingang_Balk", new Vector3(0, 2.46f, -HalfD + 0.05f), new Vector3(3.13f, 0.09f, 0.08f), "Donker");

        // Tl-bakken. Achterin vallen er steeds meer uit.
        var tl = Groep("TL", t);
        foreach (float x in new[] { -6.9f, -4f, 0f, 4f, 6.9f })
            for (int i = 0; i < 8; i++)
            {
                float z = -11f + i * 3.1f;
                bool uit = i >= 5 && s_rng.NextDouble() < 0.35;
                Vlak(uit ? "TL_uit" : "TL", tl, new Vector3(x, Hoog - 0.01f, z), 0.3f, 2.2f, Vector3.down, Vector3.forward, uit ? "TL_uit" : "TL");
            }
    }

    // ---------------------------------------------------------------- schappen

    static void Schappen(Transform t)
    {
        for (int r = 0; r < RijX.Length; r++)
        {
            var rij = Groep($"Rij_{r + 1}_{RijTekst[r]}", t, new Vector3(RijX[r], 0, 0));
            for (int d = 0; d < Delen; d++)
            {
                var deel = Groep($"Deel_{d + 1}", rij, new Vector3(0, 0, SchapStartZ + d * DeelL));
                SchapDeel(deel, d);

                string letter = d < RijTekst[r].Length ? "Letter_" + RijTekst[r][d] : "Olijf";
                // Leesbaar vanaf de publiekscamera aan de oostkant: regels lopen van zuid naar noord.
                Vlak("Bovenkant_Publiek", deel, new Vector3(0, SchapH + 0.035f, 0), DeelL, SchapD, Vector3.up, Vector3.left, letter);
            }
        }
    }

    static void SchapDeel(Transform t, int index)
    {
        const float lengte = DeelL - 0.02f;
        Blok(t, "Rug", new Vector3(0, SchapH / 2, 0), new Vector3(0.05f, SchapH, lengte), "Schap");
        Blok(t, "Plint", new Vector3(0, 0.06f, 0), new Vector3(SchapD - 0.1f, 0.12f, lengte), "Olijf");
        Blok(t, "Top", new Vector3(0, SchapH, 0), new Vector3(SchapD, 0.06f, lengte), "Olijf");
        foreach (float z in new[] { -lengte / 2 + 0.015f, lengte / 2 - 0.015f })
            Blok(t, "Wang", new Vector3(0, SchapH / 2, z), new Vector3(SchapD - 0.06f, SchapH, 0.03f), "Schap");
        Botsing(t, new Vector3(0, SchapH / 2, 0), new Vector3(SchapD, SchapH, DeelL));

        for (int p = 0; p < 4; p++)
        {
            float y = 0.14f + p * 0.465f;
            Blok(t, "Plank", new Vector3(0, y, 0), new Vector3(SchapD, 0.03f, lengte), "Schap");
            foreach (int zijde in new[] { -1, 1 })
            {
                Vector3 uit = Vector3.right * zijde;
                Vlak("Prijsstrip", t, new Vector3(zijde * (SchapD / 2 + 0.004f), y - 0.03f, 0), lengte, 0.085f, uit, Vector3.up, "Prijsstrip");
                RijPakken(t, new Vector3(zijde * (SchapD / 2 - 0.12f), y + 0.015f, 0), uit, lengte, Aanbod[index]);
            }
        }

        // Actiebordje dat het pad in steekt, aan twee kanten leesbaar.
        if (index % 2 == 0)
            foreach (int zijde in new[] { -1, 1 })
                DubbelBord("Normaaltje", t, new Vector3(zijde * (SchapD / 2 + 0.15f), 1.52f, zijde * 0.5f), 0.28f, 0.28f,
                    index >= 2 ? "Actie_sam" : "Actie_prijs");
    }

    /// <summary>Een plank vol pakken, in blokken van 4 gelijke, met het label naar 'uit'.</summary>
    internal static void RijPakken(Transform t, Vector3 midden, Vector3 uit, float lengte, string[] aanbod)
    {
        const float stap = 0.29f;
        int n = Mathf.FloorToInt((lengte - 0.06f) / stap);
        Vector3 langs = Vector3.Cross(Vector3.up, uit);
        string soort = null;
        for (int i = 0; i < n; i++)
        {
            if (i % 4 == 0) soort = aanbod[s_rng.Next(aanbod.Length)];
            float s = 0.92f + (float)s_rng.NextDouble() * 0.08f;
            float scheef = ((float)s_rng.NextDouble() - 0.5f) * 7f;
            Pak(t, midden + langs * ((i - (n - 1) / 2f) * stap), uit, soort, s, scheef);
        }
    }

    internal static void Pak(Transform t, Vector3 voet, Vector3 uit, string soort, float s = 1f, float scheef = 0f)
    {
        var maat = new Vector3(0.255f, 0.35f, 0.16f) * s;
        var go = new GameObject("Pak_" + soort);
        go.transform.SetParent(t, false);
        go.transform.localPosition = voet + Vector3.up * (maat.y / 2);
        go.transform.localRotation = Quaternion.LookRotation(-uit, Vector3.up) * Quaternion.Euler(0, scheef, 0);
        go.transform.localScale = maat;
        go.AddComponent<MeshFilter>().sharedMesh = s_pak;
        go.AddComponent<MeshRenderer>().sharedMaterial = M["Pak_" + soort];
        Vast(go);
    }

    static void Koelvakken(Transform t)
    {
        const float b = 6.4f, d = 0.9f, h = 2.15f;
        foreach (int kant in new[] { -1, 1 })
        {
            var k = Groep(kant < 0 ? "Koelvak_L" : "Koelvak_R", t, new Vector3(kant * 4.65f, 0, HalfD - d / 2));
            Blok(k, "Bak", new Vector3(0, 0.15f, 0), new Vector3(b, 0.3f, d), "Salie");
            Blok(k, "Rug", new Vector3(0, h / 2, d / 2 - 0.04f), new Vector3(b, h, 0.06f), "Koel");
            Blok(k, "Kap", new Vector3(0, h + 0.1f, 0), new Vector3(b, 0.22f, d), "Salie");
            foreach (int z in new[] { -1, 1 })
                Blok(k, "Wang", new Vector3(z * (b / 2 - 0.03f), h / 2, 0), new Vector3(0.06f, h, d), "Salie");
            Vlak("Koellicht", k, new Vector3(0, h - 0.02f, -0.2f), b - 0.2f, 0.2f, Vector3.down, Vector3.forward, "TL");
            Botsing(k, new Vector3(0, h / 2, 0), new Vector3(b, h, d));
            for (int p = 0; p < 4; p++)
            {
                float y = 0.32f + p * 0.45f;
                Blok(k, "Plank", new Vector3(0, y, 0.02f), new Vector3(b - 0.12f, 0.03f, d - 0.1f), "Koel");
                RijPakken(k, new Vector3(0, y + 0.015f, -0.28f), Vector3.back, b - 0.2f, new[] { "melk_sam" });
            }
        }
    }

    // ---------------------------------------------------------------- kassa's

    static void Kassas(Transform t)
    {
        float[] xs = { -6.55f, -4.25f, -1.95f, 1.95f, 4.25f, 6.55f };
        for (int i = 0; i < xs.Length; i++)
        {
            bool bemand = i == 3;
            var k = Groep(bemand ? "Kassa_open" : $"Kassa_{i + 1}_gesloten", t, new Vector3(xs[i], 0, -9.4f));
            Blok(k, "Meubel", new Vector3(0, 0.43f, 0), new Vector3(0.8f, 0.86f, 2.3f), "Salie", true);
            Blok(k, "Band", new Vector3(0, 0.87f, 0.25f), new Vector3(0.6f, 0.03f, 1.7f), "Donker");
            Blok(k, "Rand", new Vector3(0, 0.05f, 0), new Vector3(0.84f, 0.1f, 2.34f), "Olijf");
            // Elke kassa heeft nummer 9, net als elke voordeur in de straat.
            Blok(k, "Paal", new Vector3(0, 1.5f, -0.95f), new Vector3(0.05f, 1.3f, 0.05f), "Donker");
            DubbelBord("Nummer_9", k, new Vector3(0, 2.3f, -0.95f), 0.42f, 0.42f, bemand ? "Bord_9_aan" : "Bord_9");

            if (!bemand)
            {
                DubbelBord("Gesloten", k, new Vector3(0, 1.1f, 0.7f), 0.72f, 0.36f, "Bord_gesloten");
                continue;
            }

            ZetKassamedewerker(Houder("Kassamedewerker", k, new Vector3(0.78f, 0, 0.1f), Vector3.left));
            for (int p = 0; p < 3; p++) Pak(k, new Vector3(0.02f, 0.885f, 0.2f + p * 0.32f), Vector3.left, "melk_sam", 0.95f, p * 9f - 8f);

            // Klantenscherm, schuin naar wie van achteren uit de winkel komt.
            Vector3 kijk = new Vector3(-0.75f, 0f, 1f).normalized;
            var houder = Groep("Klantenscherm", k, new Vector3(-0.2f, 1.42f, -0.7f));
            Blok(k, "Schermpaal", new Vector3(-0.2f, 1.1f, -0.7f) - kijk * 0.09f, new Vector3(0.05f, 0.5f, 0.05f), "Donker");
            var achter = Blok(houder, "Behuizing", -kijk * 0.03f, new Vector3(0.84f, 0.54f, 0.05f), "Donker");
            achter.transform.localRotation = Quaternion.LookRotation(-kijk, Vector3.up);
            var beeld = Vlak("Beeld", houder, Vector3.zero, 0.8f, 0.5f, kijk, Vector3.up, "Scherm");
            GameObjectUtility.SetStaticEditorFlags(beeld, 0);
            var ks = houder.gameObject.AddComponent<KassaScherm>();
            ks.scherm = beeld.GetComponent<Renderer>();
            ks.welkom = Tex("scherm_welkom"); ks.vraag = Tex("scherm_vraag"); ks.ja = Tex("scherm_ja"); ks.totaal = Tex("scherm_totaal");
        }
    }

    // ---------------------------------------------------------------- borden

    static void Borden(Transform t)
    {
        // Heenweg: het logo. Terugweg, aan de achterkant: "Tot morgen, Sam."
        HangBord(t, "Logo", new Vector3(0, 2.88f, -7.4f), 4.2f, 1.05f, "Bord_logo", "Bord_totmorgen");
        HangBord(t, "Gang_1", new Vector3(-4f, 2.75f, -6.2f), 1.3f, 0.81f, "Gang_1", "Gang_1");
        HangBord(t, "Gang_2", new Vector3(4f, 2.75f, -6.2f), 1.3f, 0.81f, "Gang_2", "Gang_2");
        HangBord(t, "Gang_3", new Vector3(0, 2.85f, 2f), 1.5f, 0.94f, "Gang_3", "Gang_3");
        Vlak("Vloersticker", t, new Vector3(0, 0.006f, -3.6f), 1.5f, 1.5f, Vector3.up, Vector3.forward, "Vloer_sticker");
    }

    static void HangBord(Transform t, string naam, Vector3 pos, float b, float h, string zuid, string noord)
    {
        var g = Groep(naam, t, pos);
        Blok(g, "Plaat", Vector3.zero, new Vector3(b, h, 0.04f), "Salie");
        Vlak("Zuid", g, new Vector3(0, 0, -0.022f), b, h, Vector3.back, Vector3.up, zuid);
        Vlak("Noord", g, new Vector3(0, 0, 0.022f), b, h, Vector3.forward, Vector3.up, noord);
        float boven = Hoog - pos.y;
        foreach (int s in new[] { -1, 1 })
            Blok(g, "Draad", new Vector3(s * b * 0.4f, (h / 2 + boven) / 2, 0), new Vector3(0.012f, Mathf.Max(0.01f, boven - h / 2), 0.012f), "Donker");
    }

    // ---------------------------------------------------------------- bloemenhoek (aanhaakpunt voor route B)

    static void Bloemenhoek(Transform t)
    {
        t.localPosition = new Vector3(-5.4f, 0, -12.1f);
        Vlak("Bord", t, new Vector3(0, 2.0f, -HalfD + 12.1f + 0.02f), 2.4f, 0.9f, Vector3.forward, Vector3.up, "Bord_bloemen");
        for (int i = 0; i < 8; i++)
        {
            bool achter = i >= 4;
            var e = Groep($"Emmer_{i + 1}", t, new Vector3(-1.2f + (i % 4) * 0.8f, achter ? 0.4f : 0f, achter ? -0.45f : 0.2f));
            if (achter) Blok(e, "Krat", new Vector3(0, -0.2f, 0), new Vector3(0.7f, 0.4f, 0.5f), "Olijf", true);
            Vorm(PrimitiveType.Cylinder, "Emmer", e, new Vector3(0, 0.17f, 0), new Vector3(0.34f, 0.17f, 0.34f), "Salie");
            for (int b = 0; b < 6; b++)
            {
                float a = b * Mathf.PI / 3f;
                var p = new Vector3(Mathf.Cos(a) * 0.12f, 0.55f + (b % 3) * 0.05f, Mathf.Sin(a) * 0.12f);
                Vorm(PrimitiveType.Cylinder, "Steel", e, new Vector3(p.x * 0.7f, 0.4f, p.z * 0.7f), new Vector3(0.015f, 0.16f, 0.015f), "Olijf");
                Vorm(PrimitiveType.Sphere, "Bloem", e, p, Vector3.one * 0.14f, "Bloem");
            }
        }
    }

    // ---------------------------------------------------------------- klapdeur en backrooms

    static void KlapdeurEnGang(Transform t)
    {
        t.localPosition = new Vector3(0, 0, HalfD);

        // Kozijn en deurbladen.
        foreach (int s in new[] { -1, 1 })
            Blok(t, "Kozijn", new Vector3(s * (DeurB / 2 - 0.03f), DeurH / 2, 0), new Vector3(0.06f, DeurH, 0.16f), "Donker", true);
        Blok(t, "Kozijn_Boven", new Vector3(0, DeurH - 0.03f, 0), new Vector3(DeurB, 0.06f, 0.16f), "Donker");

        var deur = Groep("Klapdeur", t).gameObject.AddComponent<Klapdeur>();
        deur.openHoek = 86f;
        deur.scharnierLinks = Deurblad(deur.transform, -1);
        deur.scharnierRechts = Deurblad(deur.transform, 1);

        // Flikkerend bord erboven.
        var bord = Groep("Uitgang", t, new Vector3(0, 2.72f, -0.06f));
        Blok(bord, "Kast", Vector3.zero, new Vector3(1.46f, 0.48f, 0.1f), "Donker");
        var beeld = Vlak("Beeld", bord, new Vector3(0, 0, -0.052f), 1.4f, 0.4375f, Vector3.back, Vector3.up, "Bord_uitgang");
        GameObjectUtility.SetStaticEditorFlags(beeld, 0);
        var lamp = Lamp(bord, new Vector3(0, -0.3f, -0.6f), new Color(0.55f, 1f, 0.68f), 0.9f, 4f);
        var fl = bord.gameObject.AddComponent<FlikkerLicht>();
        fl.bord = beeld.GetComponent<Renderer>();
        fl.lamp = lamp;
        fl.aanKleur = M["Bord_uitgang"].GetColor("_EmissionColor");

        // Gele gang: 6 m rechtdoor, dan een bocht naar links die doodloopt. Hier sluit later 6B aan.
        var g = Groep("Gang", t);
        const float L = 6f, B = DeurB, zij = 3f, hb = B / 2;
        Vlak("Vloer", g, new Vector3(0, 0.001f, L / 2), B, L, Vector3.up, Vector3.forward, "Tapijt");
        Vlak("Vloer_Bocht", g, new Vector3(-hb - zij / 2, 0.001f, L - 1f), zij, 2f, Vector3.up, Vector3.forward, "Tapijt");
        Vlak("Plafond", g, new Vector3(0, GangH, L / 2), B, L, Vector3.down, Vector3.forward, "Geel");
        Vlak("Plafond_Bocht", g, new Vector3(-hb - zij / 2, GangH, L - 1f), zij, 2f, Vector3.down, Vector3.forward, "Geel");
        Muur(g, "Muur_Oost", new Vector3(hb, GangH / 2, L / 2), L, GangH, Vector3.left, "Geel");
        Muur(g, "Muur_West", new Vector3(-hb, GangH / 2, (L - 2f) / 2), L - 2f, GangH, Vector3.right, "Geel");
        Muur(g, "Muur_Eind", new Vector3(-zij / 2, GangH / 2, L), B + zij, GangH, Vector3.back, "Geel");
        Muur(g, "Muur_Bocht", new Vector3(-hb - zij / 2, GangH / 2, L - 2f), zij, GangH, Vector3.forward, "Geel");
        Muur(g, "Muur_Dood", new Vector3(-hb - zij, GangH / 2, L - 1f), 2f, GangH, Vector3.right, "Geel");
        foreach (float z in new[] { 1.4f, 4.6f })
            Vlak("TL", g, new Vector3(0, GangH - 0.01f, z), 0.6f, 1.2f, Vector3.down, Vector3.forward, "TL");
        Lamp(g, new Vector3(0, 1.7f, 1.6f), new Color(1f, 0.88f, 0.5f), 0.5f, 6f);
        Lamp(g, new Vector3(-0.6f, 1.7f, 5f), new Color(1f, 0.88f, 0.5f), 0.5f, 6f);
    }

    static Transform Deurblad(Transform t, int kant)
    {
        const float b = DeurB / 2 - 0.07f, h = DeurH - 0.1f;
        var s = Groep(kant < 0 ? "Scharnier_L" : "Scharnier_R", t, new Vector3(kant * (DeurB / 2 - 0.06f), 0, 0));
        float x = -kant * b / 2;
        var delen = new List<GameObject>
        {
            Blok(s, "Blad", new Vector3(x, h / 2 + 0.02f, 0), new Vector3(b, h, 0.05f), "Deur", true),
            Blok(s, "Stootplaat", new Vector3(x, 0.55f, 0), new Vector3(b * 0.94f, 0.75f, 0.065f), "Schap"),
            Blok(s, "Raam", new Vector3(x, 1.6f, 0), new Vector3(b * 0.6f, 0.42f, 0.06f), "Geel_raam"),
        };
        foreach (var d in delen) GameObjectUtility.SetStaticEditorFlags(d, 0);
        return s;
    }

    // ---------------------------------------------------------------- mensen en camera's

    static void Klanten(Transform t)
    {
        // Vijf verschillende mensen die precies tegelijk dezelfde beweging maken.
        (Vector3 pos, Vector3 kijk)[] plek =
        {
            (new Vector3(-3.75f, 0, -2.8f), Vector3.left),
            (new Vector3(-6.75f, 0, 4.4f), Vector3.right),
            (new Vector3(3.75f, 0, 2f), Vector3.right),
            (new Vector3(6.75f, 0, -2.8f), Vector3.left),
            (new Vector3(2.6f, 0, 11.2f), Vector3.forward),
        };
        for (int i = 0; i < plek.Length; i++)
        {
            ZetKlant(Houder($"Klant_{i + 1}", t, plek[i].pos, plek[i].kijk), i);
        }
    }

    /// <summary>Plek voor een persoon: positie, kijkrichting en botsing. Het model komt eronder.</summary>
    internal static Transform Houder(string naam, Transform t, Vector3 pos, Vector3 kijk)
    {
        var houder = new GameObject(naam);
        houder.transform.SetParent(t, false);
        houder.transform.localPosition = pos;
        houder.transform.localRotation = Quaternion.LookRotation(kijk, Vector3.up);
        var c = houder.AddComponent<CapsuleCollider>();
        c.height = 1.8f; c.radius = 0.28f; c.center = new Vector3(0, 0.9f, 0);
        return houder.transform;
    }

    const string CityPeople = "Assets/DenysAlmaral/CityPeople";
    static readonly string[] KlantModel =
    {
        "elder/elder_Female_A", "city/casual_Male_G", "city/casual_Female_G", "disabilities/prostheticLeg_girl", "downtown/casual_Female_K",
    };

    public static void ZetKlant(Transform houder, int nummer) =>
        ZetPersoon(houder, KlantModel[nummer % KlantModel.Length], "idle_f_1_150f", "Klant");

    /// <summary>De kassamedewerker draagt LifeMart-groen: een eigen kleurpalet (Textures/uniform_palet.png) op een City People-model.</summary>
    public static void ZetKassamedewerker(Transform houder)
    {
        ZetPersoon(houder, "downtown/casual_Male_K", "idle_m_1_200f", "Kassamedewerker");
        var uniform = AssetDatabase.LoadAssetAtPath<Material>("Assets/LifeLine/SupermarktV2/Materials/Uniform.mat");
        if (uniform == null) { Debug.LogWarning("[LifeLine] Uniform.mat ontbreekt"); return; }
        foreach (var r in houder.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = r.sharedMaterials.Select(_ => uniform).ToArray();
    }

    /// <summary>Vervangt het model onder een houder. Plek, richting en collider van de houder blijven zoals ze zijn.</summary>
    static void ZetPersoon(Transform houder, string model, string beweging, string controller)
    {
        string pad = $"{CityPeople}/Prefabs/{model}.prefab";
        string controllerPad = $"Assets/LifeLine/SupermarktV2/{controller}.controller";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(pad);
        var clip = AssetDatabase.LoadAllAssetsAtPath($"{CityPeople}/Animations/{beweging}.fbx")
            .OfType<AnimationClip>().FirstOrDefault(a => !a.name.StartsWith("__"));
        if (prefab == null || clip == null) { Debug.LogWarning($"[LifeLine] City People ontbreekt: {pad}"); return; }

        for (int i = houder.childCount - 1; i >= 0; i--) Object.DestroyImmediate(houder.GetChild(i).gameObject);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, houder);

        // Het script uit het pakket speelt willekeurige clips af (joggen, warming-up). Dat moet hier uit.
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>())
        {
            var so = new SerializedObject(mb);
            var auto = so.FindProperty("AutoPlayAnimations");
            if (auto == null) continue;
            auto.boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        var ctl = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(controllerPad);
        if (ctl == null) ctl = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPathWithClip(controllerPad, clip);
        var an = go.GetComponentInChildren<Animator>();
        an.runtimeAnimatorController = ctl;
        an.applyRootMotion = false;
        an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        // Zet de beginhouding vast in de scene, zodat ze ook buiten Play niet in T-pose staan.
        // Pas na de controller: het toewijzen daarvan zet de botten terug.
        clip.SampleAnimation(go, 0f);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        foreach (var bot in go.GetComponentsInChildren<Transform>())
        {
            EditorUtility.SetDirty(bot);
            PrefabUtility.RecordPrefabInstancePropertyModifications(bot);
        }
    }

    static void Speler()
    {
        var speler = new GameObject("Speler");
        speler.transform.position = new Vector3(0f, 0.02f, -12f);
        var cc = speler.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0f, 0.9f, 0f);

        var cam = new GameObject("Main Camera") { tag = "MainCamera" };
        cam.transform.SetParent(speler.transform, false);
        cam.transform.localPosition = new Vector3(0f, 1.65f, 0f);
        var c = cam.AddComponent<Camera>();
        c.fieldOfView = 70f; c.nearClipPlane = 0.05f; c.farClipPlane = 80f; c.targetDisplay = 0;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Kleur("#D3D0CC");
        cam.AddComponent<AudioListener>();
        speler.AddComponent<SimpleWalker>().cameraTransform = cam.transform;

        // Zichtbaar lijf, zodat het publiek ziet waar de speler loopt.
        var lijf = Vorm(PrimitiveType.Capsule, "Lijf", speler.transform, new Vector3(0, 0.9f, 0), new Vector3(0.6f, 0.9f, 0.6f), "Actie");
        GameObjectUtility.SetStaticEditorFlags(lijf, 0);
    }

    static void PubliekCamera()
    {
        var go = new GameObject("PubliekCamera");
        go.transform.position = new Vector3(11.5f, 20f, 1.6f);
        go.transform.LookAt(new Vector3(0.4f, 0, 1.6f));
        var c = go.AddComponent<Camera>();
        c.fieldOfView = 40f; c.farClipPlane = 80f; c.targetDisplay = 1;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Kleur("#2B2A20");
        go.AddComponent<AudienceDisplay>().orbit = false; // stil, anders is de tekst op de schappen niet te lezen
    }

    // ---------------------------------------------------------------- screenshots

    [MenuItem("LifeLine/Screenshots v2")]
    public static void Screenshots()
    {
        (string naam, Vector3 pos, Vector3 doel)[] s =
        {
            ("1_entree", new Vector3(0, 1.65f, -12f), new Vector3(0, 1.75f, 0)),
            ("2_middenpad", new Vector3(0, 1.65f, -5.8f), new Vector3(0, 1.5f, 10f)),
            ("3_label", new Vector3(-0.6f, 1.45f, -5.2f), new Vector3(-2.2f, 1.35f, -5.2f)),
            ("4_achterin", new Vector3(0, 1.65f, 5.5f), new Vector3(0, 1.5f, 13f)),
            ("5_sam", new Vector3(0.5f, 1.45f, 6.6f), new Vector3(2.1f, 1.35f, 6.9f)),
            ("6_zijpad", new Vector3(-4f, 1.65f, -6.4f), new Vector3(-4f, 1.4f, 6f)),
            ("7_kassa", new Vector3(0.2f, 1.65f, -6.6f), new Vector3(1.9f, 1.3f, -9.8f)),
            ("10_gang", new Vector3(0, 1.65f, 13.4f), new Vector3(-0.3f, 1.3f, 19f)),
            ("8_bloemen", new Vector3(-3f, 1.65f, -10.4f), new Vector3(-5.8f, 1.1f, -12.6f)),
            ("9_terugweg", new Vector3(0, 1.65f, 0f), new Vector3(0, 1.75f, -13f)),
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
        File.WriteAllBytes($"Screenshots/lifemart_{naam}.png", tex.EncodeToPNG());
        RenderTexture.active = actief;
        cam.targetTexture = oud;
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
    }

    // ---------------------------------------------------------------- bouwstenen

    internal static Transform Groep(string naam, Transform ouder, Vector3? pos = null)
    {
        var go = new GameObject(naam);
        go.transform.SetParent(ouder, false);
        go.transform.localPosition = pos ?? Vector3.zero;
        return go.transform;
    }

    internal static void Vast(GameObject go) => GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);

    internal static GameObject Vorm(PrimitiveType type, string naam, Transform t, Vector3 pos, Vector3 maat, string mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = naam;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(t, false);
        go.transform.localPosition = pos;
        go.transform.localScale = maat;
        go.GetComponent<Renderer>().sharedMaterial = M[mat];
        Vast(go);
        return go;
    }

    internal static GameObject Blok(Transform t, string naam, Vector3 pos, Vector3 maat, string mat, bool botsing = false)
    {
        var go = Vorm(PrimitiveType.Cube, naam, t, pos, maat, mat);
        if (botsing) go.AddComponent<BoxCollider>();
        return go;
    }

    /// <summary>Onzichtbaar botsblok als los object.</summary>
    internal static void Blok(Transform t, string naam, Vector3 pos, Vector3 maat) =>
        Groep(naam, t, pos).gameObject.AddComponent<BoxCollider>().size = maat;

    internal static void Botsing(Transform t, Vector3 midden, Vector3 maat)
    {
        var c = t.gameObject.AddComponent<BoxCollider>();
        c.center = midden; c.size = maat;
    }

    /// <summary>Enkelzijdig vlak, alleen zichtbaar vanaf de kant waar 'normaal' heen wijst. Werpt geen schaduw.</summary>
    internal static GameObject Vlak(string naam, Transform t, Vector3 pos, float b, float h, Vector3 normaal, Vector3 boven, string mat)
    {
        var go = Vorm(PrimitiveType.Quad, naam, t, pos, new Vector3(b, h, 1f), mat);
        go.transform.localRotation = Quaternion.LookRotation(-normaal, boven);
        go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    internal static void Muur(Transform t, string naam, Vector3 pos, float b, float h, Vector3 normaal, string mat)
    {
        var go = Vlak(naam, t, pos, b, h, normaal, Vector3.up, mat);
        var c = go.AddComponent<BoxCollider>();
        c.center = new Vector3(0, 0, 0.1f); c.size = new Vector3(1f, 1f, 0.2f); // 20 cm dik, achter het vlak
    }

    internal static void DubbelBord(string naam, Transform t, Vector3 pos, float b, float h, string mat)
    {
        Vlak(naam + "_Z", t, pos + Vector3.back * 0.003f, b, h, Vector3.back, Vector3.up, mat);
        Vlak(naam + "_N", t, pos + Vector3.forward * 0.003f, b, h, Vector3.forward, Vector3.up, mat);
    }

    internal static Light Lamp(Transform t, Vector3 pos, Color kleur, float sterkte, float bereik)
    {
        var l = Groep("Lamp", t, pos).gameObject.AddComponent<Light>();
        l.type = LightType.Point; l.color = kleur; l.intensity = sterkte; l.range = bereik; l.shadows = LightShadows.None;
        return l;
    }

    /// <summary>Doos van 1x1x1 met het label alleen op de voorkant (-Z); de andere kanten pakken de randkleur van het label.</summary>
    internal static Mesh PakMesh()
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        void Kant(Vector3 normaal, Vector3 boven, bool label)
        {
            Vector3 rechts = Vector3.Cross(boven, -normaal);
            int i = v.Count;
            foreach (var (x, y) in new[] { (0f, 0f), (0f, 1f), (1f, 1f), (1f, 0f) })
            {
                v.Add(normaal * 0.5f + rechts * (x - 0.5f) + boven * (y - 0.5f));
                n.Add(normaal);
                uv.Add(label ? new Vector2(x, y) : new Vector2(0.025f, 0.025f));
            }
            tri.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
        Kant(Vector3.back, Vector3.up, true);
        Kant(Vector3.forward, Vector3.up, false);
        Kant(Vector3.left, Vector3.up, false);
        Kant(Vector3.right, Vector3.up, false);
        Kant(Vector3.up, Vector3.forward, false);
        Kant(Vector3.down, Vector3.forward, false);

        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        bool nieuw = mesh == null;
        if (nieuw) mesh = new Mesh { name = "Pak" };
        mesh.Clear();
        mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
        mesh.RecalculateTangents(); mesh.RecalculateBounds();
        if (nieuw) AssetDatabase.CreateAsset(mesh, MeshPath); else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // ---------------------------------------------------------------- materialen

    internal static Color Kleur(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

    internal static Texture2D Tex(string naam)
    {
        string pad = $"{TexDir}/{naam}.png";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(pad);
        if (tex == null) throw new FileNotFoundException("Label ontbreekt: " + pad);
        return tex;
    }

    internal static void Materialen()
    {
        M.Clear();
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Root, "Materials");

        foreach (string pad in Directory.GetFiles(TexDir, "*.png"))
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(pad.Replace('\\', '/'));
            string naam = Path.GetFileNameWithoutExtension(pad);
            var wrap = naam is "vloer_tegel" or "prijsstrip" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (imp.npotScale == TextureImporterNPOTScale.None && imp.anisoLevel == 8 && imp.wrapMode == wrap) continue;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.anisoLevel = 8;
            imp.wrapMode = wrap;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
        }

        // Palet van het Miro-board.
        Mat("Salie", "#92A084"); Mat("Khaki", "#ABA35F"); Mat("Olijf", "#726833"); Mat("Schap", "#D3D0CC");
        Mat("Muur", "#DAD8CF"); Mat("Koel", "#E6E8E4"); Mat("Donker", "#2B2A20"); Mat("Deur", "#8C8F8C");
        Mat("Actie", "#C9773B"); Mat("Bloem", "#C9773B");
        Mat("Geel", "#B8A94F"); Mat("Tapijt", "#8A7B3C");
        Mat("Geel_raam", "#C9B95C", null, 0.6f);
        Mat("TL", "#F6FBEF", null, 1.1f); Mat("TL_uit", "#A9AAA2"); Mat("Buiten", "#FFFFFF", null, 1.2f);
        Mat("Vloer", "#FFFFFF", "vloer_tegel").SetTextureScale("_BaseMap", new Vector2(Breed, Diep));       // tegels van 50 cm
        Mat("Plafond", "#F2F1EA", "vloer_tegel").SetTextureScale("_BaseMap", new Vector2(Breed / 1.2f, Diep / 1.2f));
        Mat("Prijsstrip", "#FFFFFF", "prijsstrip").SetTextureScale("_BaseMap", new Vector2(1.75f, 1f));

        foreach (string p in new[] { "melk", "brood", "pasta", "koffie", "soep", "rijst", "water", "iets", "nogiets", "sam", "melk_sam" })
            Mat("Pak_" + p, "#FFFFFF", "pak_" + p);
        foreach (char c in "THISNORMAL") Mat("Letter_" + c, "#FFFFFF", "letter_" + c);
        foreach (string b in new[] { "bord_logo", "bord_totmorgen", "bord_gesloten", "bord_bloemen", "gang_1", "gang_2", "gang_3", "actie_sam", "actie_prijs", "vloer_sticker" })
            Mat(char.ToUpper(b[0]) + b[1..], "#FFFFFF", b, b.StartsWith("bord_") || b.StartsWith("gang_") ? 0.25f : 0f);
        Mat("Bord_9", "#FFFFFF", "bord_9");
        Mat("Bord_9_aan", "#FFFFFF", "bord_9", 0.8f);
        Mat("Bord_uitgang", "#FFFFFF", "bord_uitgang", 1.4f);
        Mat("Scherm", "#FFFFFF", "scherm_welkom", 0.6f);
    }

    static Material Mat(string naam, string hex, string textuur = null, float gloed = 0f)
    {
        string pad = $"{MatDir}/{naam}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(pad);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, pad);
        }
        var kleur = Kleur(hex);
        var tex = textuur != null ? Tex(textuur) : null;
        mat.SetColor("_BaseColor", kleur);
        mat.SetTexture("_BaseMap", tex);
        mat.SetFloat("_Smoothness", 0.08f);
        mat.enableInstancing = true;
        if (gloed > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // bij None zet URP de gloed uit
            mat.SetColor("_EmissionColor", kleur.linear * gloed);
            mat.SetTexture("_EmissionMap", tex);
        }
        else
        {
            // Alles wissen: URP zet de gloed anders weer aan op basis van deze vlag.
            mat.DisableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            mat.SetColor("_EmissionColor", Color.black);
            mat.SetTexture("_EmissionMap", null);
        }
        EditorUtility.SetDirty(mat);
        return M[naam] = mat;
    }
}
