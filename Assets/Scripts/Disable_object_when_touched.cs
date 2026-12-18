using UnityEngine;

public class AfvalCollision : MonoBehaviour
{
    [SerializeField] private GameObject object2;
    [SerializeField] private AudioClip geluid;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject == object2 && collision.collider is BoxCollider)
        {
            if (geluid != null)
            {
                AudioSource.PlayClipAtPoint(geluid, transform.position, volume);
            }

            gameObject.SetActive(false);
        }
    }
}