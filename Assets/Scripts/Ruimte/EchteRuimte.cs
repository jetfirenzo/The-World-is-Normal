using UnityEngine;

/// <summary>
/// De echte, fysieke ruimte (6 x 8 m). Alles hieronder (speler, grensmuren) beweegt mee als de ruimte verspringt.
/// Lokale assen: X = breedte, Z = lengte, oorsprong = midden van de vloer.
/// </summary>
[DefaultExecutionOrder(-50)]
public class EchteRuimte : MonoBehaviour
{
    public static EchteRuimte Actief { get; private set; }

    public float breedte = 6f;
    public float lengte = 8f;

    public float HalfB => breedte / 2f;
    public float HalfL => lengte / 2f;

    void OnEnable() => Actief = this;

    /// <summary>Plek van het hoofd van de speler in de echte ruimte.</summary>
    public bool Hoofd(out Vector3 plek)
    {
        var cam = Camera.main;
        plek = cam == null ? Vector3.zero : transform.InverseTransformPoint(cam.transform.position);
        return cam != null;
    }

    /// <summary>Verplaatst de ruimte met speler en al naar een andere plek in de virtuele wereld.</summary>
    public void VerplaatsNaar(Vector3 plek)
    {
        var cc = GetComponentInChildren<CharacterController>();
        bool aan = cc != null && cc.enabled;
        if (aan) cc.enabled = false;
        transform.position = plek;
        Physics.SyncTransforms();
        if (aan) cc.enabled = true;
    }

    void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(1f, 0.6f, 0.1f);
        Gizmos.DrawWireCube(new Vector3(0f, 1.25f, 0f), new Vector3(breedte, 2.5f, lengte));
    }
}
