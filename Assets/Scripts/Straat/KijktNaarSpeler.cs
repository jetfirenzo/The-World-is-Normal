using UnityEngine;

/// <summary>Een buur die stilstaat en langzaam met je meedraait zolang je in de buurt bent. Daarna draait hij terug.</summary>
public class KijktNaarSpeler : MonoBehaviour
{
    [Tooltip("Afstand in meters waarop hij je in de gaten krijgt")]
    public float afstand = 14f;
    [Tooltip("Graden per seconde")]
    public float draaisnelheid = 35f;

    Quaternion _begin;

    void Start() => _begin = transform.rotation;

    void Update()
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 d = cam.transform.position - transform.position;
        d.y = 0f;
        bool ziet = d.sqrMagnitude < afstand * afstand && d.sqrMagnitude > 0.04f;
        var doel = ziet ? Quaternion.LookRotation(d, Vector3.up) : _begin;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, doel, draaisnelheid * Time.deltaTime);
    }
}
