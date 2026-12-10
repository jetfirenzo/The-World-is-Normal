#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Menu: Tools > Audience > Setup AudienceCam in open scene
/// - Zorgt dat de layer "Audience" bestaat (eerste vrije slot vanaf 9).
/// - Main Camera ziet de Audience-layer niet meer.
/// - Maakt/werkt "AudienceCam" bij: Display 2, Target Eye None, geen AudioListener, URP Base camera.
/// </summary>
public static class AudienceCamSetup
{
    const string LayerName = "Audience";
    const string CamName = "AudienceCam";

    [MenuItem("Tools/Audience/Setup AudienceCam in open scene")]
    public static void Setup()
    {
        int layer = EnsureLayer(LayerName);
        if (layer < 0) { Debug.LogError("[AudienceCamSetup] Geen vrije layer-slot gevonden."); return; }
        int bit = 1 << layer;

        // Main Camera: Audience-layer uit de culling mask
        Camera main = Camera.main;
        if (main == null)
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.CompareTag("MainCamera")) { main = c; break; }

        if (main != null)
        {
            Undo.RecordObject(main, "Hide Audience layer from Main Camera");
            main.cullingMask &= ~bit;
            EditorUtility.SetDirty(main);
        }
        else Debug.LogWarning("[AudienceCamSetup] Geen Main Camera (tag MainCamera) gevonden.");

        // AudienceCam
        var go = GameObject.Find(CamName);
        if (go == null)
        {
            go = new GameObject(CamName);
            Undo.RegisterCreatedObjectUndo(go, "Create AudienceCam");
            if (main != null)
                go.transform.SetPositionAndRotation(main.transform.position + new Vector3(0, 1f, -2f), main.transform.rotation);
        }

        // Geen '??' op Unity-objecten: in de Editor geeft GetComponent een "fake null" terug.
        if (!go.TryGetComponent(out Camera cam)) cam = Undo.AddComponent<Camera>(go);
        Undo.RecordObject(cam, "Configure AudienceCam");
        cam.cullingMask = main != null ? (main.cullingMask | bit) : ~0;
        cam.targetDisplay = 1;                       // Display 2
        cam.stereoTargetEye = StereoTargetEyeMask.None; // niet naar de headset
        cam.depth = (main != null ? main.depth : 0) + 1;
        go.tag = "Untagged";

        if (go.TryGetComponent(out AudioListener listener)) Undo.DestroyObjectImmediate(listener);

        // URP-instellingen
        if (!go.TryGetComponent(out UniversalAdditionalCameraData data))
            data = Undo.AddComponent<UniversalAdditionalCameraData>(go);
        Undo.RecordObject(data, "Configure AudienceCam URP");
        data.renderType = CameraRenderType.Base;
        data.allowXRRendering = false;

        if (go.GetComponent<AudienceDisplay>() == null)
        {
            var ad = Undo.AddComponent<AudienceDisplay>(go);
            ad.orbit = false;
        }

        EditorUtility.SetDirty(cam);
        EditorUtility.SetDirty(data);
        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
        Debug.Log($"[AudienceCamSetup] Klaar. Layer '{LayerName}' = {layer}. Sla de scène op (Ctrl+S).");
    }

    static int EnsureLayer(string name)
    {
        int existing = LayerMask.NameToLayer(name);
        if (existing >= 0) return existing;

        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tagManager.FindProperty("layers");
        for (int i = 9; i < layers.arraySize; i++)
        {
            var p = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(p.stringValue))
            {
                p.stringValue = name;
                tagManager.ApplyModifiedProperties();
                return i;
            }
        }
        return -1;
    }
}
#endif
