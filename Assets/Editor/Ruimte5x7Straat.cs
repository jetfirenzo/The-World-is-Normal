using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SupermarktV2Builder;
using Object = UnityEngine.Object;

/// <summary>
/// De straat: een open straathoek. Je komt uit het halletje van huis 9 (zuidwesthoek) en loopt over de stoep of door de
/// voortuin naar LifeMart, de winkel op de hoek. De sluis van LifeMart is de noordoosthoek. Huis 9 staat langs de westkant,
/// de winkel langs de noordkant; het midden is een open voortuin met een plein voor de winkel. Over de lage heggen zie je de straat.
/// </summary>
public static partial class Ruimte5x7Builder
{
    const float GrondY = 0.1f, RuimteX = -7.5f, RuimteZ = 22f;   // midden van de echte ruimte in de straat

    public static string BouwStraat()
    {
        Controleer();
        LaadMaterialen();
        AssetDatabase.DeleteAsset(StraatScene);
        if (!AssetDatabase.CopyAsset(StraatBron, StraatScene)) throw new IOException("Kopie van de straat mislukt.");
        var scene = EditorSceneManager.OpenScene(StraatScene, OpenSceneMode.Single);
        var roots = scene.GetRootGameObjects();
        var straat = roots.First(r => r.name == "Straat_Normal").transform;
        Object.DestroyImmediate(roots.First(r => r.name == "Speler"));

        // Ruimte maken: de westelijke huizen en de oude winkel gaan weg. Aan de overkant komen er twee huizen bij.
        var huizen = straat.Find("Huizen");
        foreach (Transform h in huizen.Cast<Transform>().ToArray())
            if (h.name == "Huis9_West") Object.DestroyImmediate(h.gameObject);
        Object.DestroyImmediate(straat.Find("Supermarkt_Plek").gameObject);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LifeLine/Straat/Prefabs/Huis9.prefab");
        foreach (float z in new[] { 25.5f, 37f })
        {
            var h = (GameObject)PrefabUtility.InstantiatePrefab(prefab, huizen);
            h.name = "Huis9_Oost";
            h.transform.localPosition = new Vector3(10.5f, GrondY, z);
            h.transform.localRotation = Quaternion.LookRotation(Vector3.left);
        }
        var buur = straat.GetComponentsInChildren<KijktNaarSpeler>(true).First().transform; // aan de overkant, kijkt je na
        buur.position = new Vector3(7.1f, GrondY, RuimteZ - 1.5f);
        buur.rotation = Quaternion.LookRotation(Vector3.left);

        var plek = Groep("Straathoek_5x7", straat, new Vector3(RuimteX, GrondY, RuimteZ));
        StraatGrond(Groep("Grond", plek));
        Huis9(Groep("Huis_9", plek));
        Markt(Groep("LifeMart", plek));

        // Portaal 1: het halletje van huis 9, met de voordeur naar de stoep. Van binnen precies als in het huis.
        var hal = BouwPortaal(plek, new Vector2(-HB + PortaalZij / 2, -HL + PortaalZij / 2), Vector2.up, Vector2.right, false, "", "S:Wit", KamerH, "S:Dak");
        DeurBuiten(hal.uitDeur, "S:Terracotta");
        // Portaal 2: de sluis van LifeMart. Van binnen precies als in de winkel.
        var sluis = BouwPortaal(plek, new Vector2(HB - PortaalZij / 2, HL - PortaalZij / 2), Vector2.down, Vector2.left, true, WinkelScene, "Muur", KamerH);
        DeurBuiten(sluis.inDeur, "W:Folie");

        ZetRuimte(plek.position, new Vector2(-HB + PortaalZij / 2, -HL + PortaalZij / 2), 90f);
        Overgang("", Vector4.zero);
        var pub = roots.First(r => r != null && r.name == "PubliekCamera").transform;
        pub.position = new Vector3(RuimteX + 9f, 13f, RuimteZ - 7f);     // schuin boven de hoek: stoep, huis 9 en LifeMart in één beeld
        pub.LookAt(new Vector3(RuimteX, 0, RuimteZ));
        pub.GetComponent<Camera>().fieldOfView = 45f;
        Bewaar(scene, StraatScene);
        return $"{StraatScene}: {plek.GetComponentsInChildren<Renderer>(true).Length} nieuwe renderers";
    }

    static void Vloer5(Transform t, string naam, float x0, float x1, float z0, float z1, string mat) =>
        Vlak(naam, t, new Vector3((x0 + x1) / 2, 0.012f, (z0 + z1) / 2), x1 - x0, z1 - z0, Vector3.up, Vector3.forward, mat);

    /// <summary>Stoep langs de zuid- en oostkant, gras en een lage heg (80 cm) erbuiten, een lantaarnpaal op de hoek.</summary>
    static void StraatGrond(Transform t)
    {
        Vloer5(t, "Stoep_Zuid", -KernX, HB, -HL, -KernZ, "S:Stoep");
        Vloer5(t, "Stoep_Oost", KernX, HB, -KernZ, KernZ, "S:Stoep");
        Vloer5(t, "Gras_Zuid", -HB - 2f, HB + 1.2f, -HL - 1.2f, -HL, "S:Gras");
        Vloer5(t, "Gras_Oost", HB, HB + 1.2f, -HL, HL + 1f, "S:Gras");
        const float h = 0.8f, d = 0.34f;
        Blok(t, "Heg_Zuid", new Vector3(0.3f, h / 2, -HL - d / 2 - 0.05f), new Vector3(2 * HB + 1f, h, d), "S:Heg", true);
        Blok(t, "Heg_Oost", new Vector3(HB + d / 2 + 0.05f, h / 2, (KernZ - HL - 0.3f) / 2), new Vector3(d, h, KernZ + HL + 0.3f), "S:Heg", true);

        // Het open midden: een voortuin met gras, stoepen eromheen en een plein voor de winkel.
        const float tuinN = 1.0f;
        Vloer5(t, "Stoep_Winkel", -KernX, KernX, tuinN, KernZ, "S:Stoep");
        Vloer5(t, "Gras_Tuin", -KernX, KernX, -KernZ, tuinN, "S:Gras");
        foreach (var (x, z, b, l) in new[] { (0f, -KernZ, 2 * KernX, 0.08f), (0f, tuinN, 2 * KernX, 0.08f), (KernX, (tuinN - KernZ) / 2, 0.08f, tuinN + KernZ) })
            Blok(t, "Band", new Vector3(x, 0.03f, z), new Vector3(b, 0.05f, l), "S:Grijs");
        // Border met bloemen langs de zijgevel van huis 9.
        Blok(t, "Border", new Vector3(-KernX + 0.25f, 0.06f, (tuinN - KernZ) / 2), new Vector3(0.5f, 0.12f, tuinN + KernZ - 0.2f), "S:Hout");
        EigenMat("W:Appel", "#B5362B", null); EigenMat("W:Banaan", "#E6CB45", null);
        var rng = new System.Random(9);
        for (int i = 0; i < 14; i++)
        {
            float z = -KernZ + 0.25f + i * (tuinN + KernZ - 0.5f) / 13f;
            Vorm(PrimitiveType.Sphere, "Struikje", t, new Vector3(-KernX + 0.25f, 0.2f, z), Vector3.one * (0.22f + (float)rng.NextDouble() * 0.1f), "S:Heg");
            if (i % 2 == 0) Vorm(PrimitiveType.Sphere, "Bloem", t, new Vector3(-KernX + 0.3f, 0.34f, z + 0.1f), Vector3.one * 0.08f, i % 4 == 0 ? "W:Appel" : "W:Banaan");
        }
        // Bankje voor de winkel.
        var bank = Groep("Bankje", t, new Vector3(-0.4f, 0, KernZ - 0.35f));
        Blok(bank, "Zitting", new Vector3(0, 0.45f, 0), new Vector3(1.3f, 0.05f, 0.4f), "S:Hout_Licht", true);
        Blok(bank, "Leuning", new Vector3(0, 0.75f, 0.18f), new Vector3(1.3f, 0.3f, 0.04f), "S:Hout_Licht");
        foreach (int s in new[] { -1, 1 }) Blok(bank, "Poot", new Vector3(s * 0.55f, 0.22f, 0), new Vector3(0.05f, 0.44f, 0.36f), "S:Donker");

        // Lantaarnpaal met straatnaambord, net buiten de hoek.
        var paal = Groep("Lantaarnpaal", t, new Vector3(HB + 0.45f, 0, -HL - 0.45f));
        Blok(paal, "Paal", new Vector3(0, 1.7f, 0), new Vector3(0.09f, 3.4f, 0.09f), "S:Donker", true);
        Blok(paal, "Kap", new Vector3(0, 3.45f, 0), new Vector3(0.3f, 0.12f, 0.3f), "S:Donker");
        Vlak("Lamp", paal, new Vector3(0, 3.385f, 0), 0.24f, 0.24f, Vector3.down, Vector3.forward, "TL");
        var bord = Groep("Straatnaam", paal, new Vector3(0, 2.4f, 0));
        bord.localRotation = Quaternion.Euler(0, -45f, 0);
        Blok(bord, "Bord", Vector3.zero, new Vector3(0.75f, 0.2f, 0.02f), "S:Donker");
        Vlak("Naam_Voor", bord, new Vector3(0, 0, -0.012f), 0.72f, 0.18f, Vector3.back, Vector3.up, "S:Straatnaam");
        Vlak("Naam_Achter", bord, new Vector3(0, 0, 0.012f), 0.72f, 0.18f, Vector3.forward, Vector3.up, "S:Straatnaam");
    }

    /// <summary>
    /// Huis 9: langs de westkant (x -9..-1,5, z -2,5..1,9), met een zadeldak. Zo blijft het midden een open voortuin. Het halletje steekt naar voren uit in de zuidwesthoek;
    /// de voordeur zit in de oostkant ervan, naar de stoep.
    /// </summary>
    static void Huis9(Transform t)
    {
        const float west = -9f, oost = -KernX, zuid = -KernZ, noord = 1.9f, hoog = 2.8f, steil = 0.7f;   // langs de westkant: het midden blijft open
        float mx = (west + oost) / 2, mz = (zuid + noord) / 2, diep = noord - zuid;
        Blok(t, "Huis", new Vector3(mx, hoog / 2, mz), new Vector3(oost - west, hoog, diep), "S:Wit", true);
        Blok(t, "Plint", new Vector3(mx, 0.12f, mz), new Vector3(oost - west + 0.06f, 0.24f, diep + 0.06f), "S:Grijs");

        // Zadeldak met de nok van west naar oost, en een driehoekige topgevel aan de oostkant (die zie je vanaf de stoep).
        float over = 0.25f, half = diep / 2 + over, hoek = Mathf.Atan(steil) * Mathf.Rad2Deg, lang = half / Mathf.Cos(hoek * Mathf.Deg2Rad);
        foreach (int k in new[] { -1, 1 })
        {
            var dak = Blok(t, "Dak", new Vector3(mx, hoog + half * steil / 2 - over * steil, mz + k * half / 2), new Vector3(oost - west + 2 * over, 0.1f, lang), "S:Dak");
            dak.transform.localRotation = Quaternion.Euler(k * hoek, 0, 0);
        }
        var top = Groep("Topgevel", t, new Vector3(oost - 0.1f, hoog, mz));
        top.localScale = new Vector3(1f, steil, 1f);
        Blok(top, "Driehoek", Vector3.zero, new Vector3(0.2f, diep / Mathf.Sqrt(2f), diep / Mathf.Sqrt(2f)), "S:Wit").transform.localRotation = Quaternion.Euler(45f, 0, 0);
        Blok(t, "Schoorsteen", new Vector3(-5.6f, hoog + 1.4f, mz + 0.6f), new Vector3(0.6f, 1.4f, 0.55f), "S:Terracotta");

        // Ramen: in de voorgevel (zuid) en in de zijgevel (oost).
        var voor = Groep("Voorgevel", t, new Vector3(0, 0, zuid));
        voor.localRotation = Quaternion.LookRotation(Vector3.back);   // lokaal X = west
        foreach (float x in new[] { 4.0f, 6.2f, 8.0f }) Raampje(voor, new Vector3(x, 1.45f, 0), 1.3f, 1.25f);
        var zij = Groep("Zijgevel", t, new Vector3(oost, 0, 0));
        zij.localRotation = Quaternion.LookRotation(Vector3.right);   // lokaal X = zuid
        Raampje(zij, new Vector3(1.0f, 1.45f, 0), 1.2f, 1.25f);
        Raampje(zij, new Vector3(-0.9f, 1.45f, 0), 1.2f, 1.25f);
        Blok(t, "Regenpijp", new Vector3(oost + 0.05f, hoog / 2, noord - 0.1f), new Vector3(0.08f, hoog, 0.08f), "S:Grijs");

        // Bij de voordeur (oostkant van het halletje): nummer, brievenbus, luifel en stoepje.
        float deurX = -KernX + PortaalDik / 2, deurZ = -HL + PortaalZij / 2 + 0.33f;
        Vlak("Nummer_9", t, new Vector3(deurX + 0.004f, 1.65f, -HL + 0.35f), 0.26f, 0.26f, Vector3.right, Vector3.up, "S:Nummer_9");
        Blok(t, "Brievenbus", new Vector3(deurX + 0.05f, 1.05f, -HL + 0.35f), new Vector3(0.1f, 0.26f, 0.36f), "S:Donker");
        Blok(t, "Luifel", new Vector3(deurX + 0.28f, 2.3f, deurZ), new Vector3(0.56f, 0.06f, 1.1f), "S:Grijs");
        Blok(t, "Stoepje", new Vector3(deurX + 0.18f, 0.03f, deurZ), new Vector3(0.36f, 0.06f, 0.95f), "S:Grijs");
    }

    static void Raampje(Transform t, Vector3 pos, float b, float h)
    {
        var r = Groep("Raam", t, pos);
        Blok(r, "Kozijn", new Vector3(0, 0, 0.02f), new Vector3(b, h, 0.07f), "S:Donker");
        Blok(r, "Glas", new Vector3(0, 0, 0.03f), new Vector3(b - 0.14f, h - 0.14f, 0.07f), "S:Ruit");
        foreach (int k in new[] { -1, 1 })
            Blok(r, "Gordijn", new Vector3(k * (b * 0.5f - 0.07f - b * 0.11f), 0, 0.033f), new Vector3(b * 0.22f, h - 0.14f, 0.07f), "S:Wit");
        Blok(r, "Dorpel", new Vector3(0, -h / 2 - 0.03f, 0.08f), new Vector3(b + 0.1f, 0.06f, 0.16f), "S:Grijs");
    }

    /// <summary>LifeMart: een hoekpand ten noorden van huis 9. De sluis is de hoek van het pand, met de deur naar het zuiden.</summary>
    static void Markt(Transform t)
    {
        const float hoog = 4.6f, west = -7f, z0 = KernZ, z1 = KernZ + 10f;
        void Massa(string naam, float x0, float x1, float y0, float y1, float zA, float zB) =>
            Blok(t, naam, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (zA + zB) / 2), new Vector3(x1 - x0, y1 - y0, zB - zA), "Muur", true);
        Massa("Pand", west, KernX, 0, hoog, z0, z1);
        Massa("Pand_Achter_Sluis", KernX, HB, 0, hoog, HL, z1);
        Massa("Pand_Boven_Sluis", KernX, HB, KamerH, hoog, z0, HL);
        Blok(t, "Dakrand", new Vector3((west + HB) / 2, hoog, (z0 + z1) / 2), new Vector3(HB - west + 0.3f, 0.12f, z1 - z0 + 0.3f), "Olijf");

        // Merkband rondom, met het logo boven de sluis (dat zie je als je de hoek om komt) en naar de straat.
        Blok(t, "Band_Zuid", new Vector3((west + HB) / 2, 3.75f, z0 - 0.1f), new Vector3(HB - west + 0.2f, 1.3f, 0.3f), "Salie");
        Vlak("Logo_Zuid", t, new Vector3(HB - PortaalZij / 2 - 0.4f, 3.75f, z0 - 0.26f), 3.2f, 0.8f, Vector3.back, Vector3.up, "Bord_logo");
        Blok(t, "Band_Oost", new Vector3(HB + 0.1f, 3.75f, (z0 + z1) / 2), new Vector3(0.3f, 1.3f, z1 - z0 + 0.2f), "Salie");
        Vlak("Logo_Oost", t, new Vector3(HB + 0.26f, 3.75f, (z0 + z1) / 2), 4f, 1f, Vector3.right, Vector3.up, "Bord_logo");
        Blok(t, "Luifel_Sluis", new Vector3(HB - PortaalZij / 2, KamerH + 0.05f, z0 - 0.35f), new Vector3(PortaalZij + 0.2f, 0.08f, 0.6f), "Olijf");

        // Etalage aan het plein: grote ramen in de gevel.
        Blok(t, "Etalage_Kozijn", new Vector3(-0.15f, 1.35f, z0 - 0.04f), new Vector3(2.5f, 1.9f, 0.08f), "Olijf");
        Blok(t, "Etalage", new Vector3(-0.15f, 1.35f, z0 - 0.06f), new Vector3(2.3f, 1.7f, 0.08f), "S:Ruit");
        Vlak("Etalage_Poster", t, new Vector3(0.6f, 1.3f, z0 - 0.105f), 0.6f, 0.6f, Vector3.back, Vector3.up, "Actie_prijs");

        // Naast de deur van de sluis: een aanbieding, zodat je ziet dat het een winkel is.
        Vlak("Poster", t, new Vector3(HB - 0.33f, 1.45f, z0 - PortaalDik / 2 - 0.005f), 0.5f, 0.5f, Vector3.back, Vector3.up, "Actie_prijs");
        Vlak("Open", t, new Vector3(HB - 0.33f, 1.95f, z0 - PortaalDik / 2 - 0.005f), 0.5f, 0.125f, Vector3.back, Vector3.up, "Bord_logo");
    }
}
