using UnityEngine;

/// <summary>
/// Simpele klant: loopt langs een rij punten (heen en terug of in een rondje), blijft bij elk punt even
/// staan en kijkt dan naar een schap. Geen NavMesh nodig: de punten liggen in vrije gangpaden.
/// Laat waypoints leeg voor een NPC die stilstaat (bijvoorbeeld een caissière); die kijkt dan alleen rond.
/// </summary>
public class NpcShopper : MonoBehaviour
{
    public Transform[] waypoints;
    public float walkSpeed = 1.1f;
    public Vector2 waitSeconds = new Vector2(1.5f, 4f);
    [Tooltip("Heen en terug lopen in plaats van een rondje")]
    public bool pingPong = true;
    [Tooltip("Als de NPC stilstaat: draai af en toe het hoofd (kijkt rond)")]
    public Transform head;

    int _index, _dir = 1;
    float _waitUntil;
    Quaternion _lookTarget;
    float _phase; // eigen startmoment voor het rondkijken, zodat niet alle hoofden tegelijk draaien

    void Start()
    {
        _lookTarget = transform.rotation;
        _phase = Random.Range(0f, 100f);
        _waitUntil = Time.time + Random.Range(0f, waitSeconds.y); // niet iedereen tegelijk vertrekken
    }

    void Update()
    {
        if (head != null)
            head.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 0.6f + _phase) * 25f, 0f);

        if (waypoints == null || waypoints.Length == 0) return;

        if (Time.time < _waitUntil)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, _lookTarget, Time.deltaTime * 3f);
            return;
        }

        Vector3 target = waypoints[_index].position;
        target.y = transform.position.y;
        Vector3 to = target - transform.position;

        if (to.magnitude < 0.05f)
        {
            // Aangekomen: even stilstaan en naar links of rechts (het schap) kijken.
            _waitUntil = Time.time + Random.Range(waitSeconds.x, waitSeconds.y);
            _lookTarget = Quaternion.LookRotation(waypoints[_index].right * (Random.value > 0.5f ? 1f : -1f));
            NextIndex();
            return;
        }

        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 6f);
        transform.position = Vector3.MoveTowards(transform.position, target, walkSpeed * Time.deltaTime);
    }

    void NextIndex()
    {
        if (waypoints.Length == 1) return;
        if (pingPong)
        {
            if (_index + _dir >= waypoints.Length || _index + _dir < 0) _dir = -_dir;
            _index += _dir;
        }
        else
        {
            _index = (_index + 1) % waypoints.Length;
        }
    }
}
