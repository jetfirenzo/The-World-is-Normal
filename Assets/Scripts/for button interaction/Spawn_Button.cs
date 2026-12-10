using UnityEngine;

public class Spawn_Button : MonoBehaviour, IInteractable
{
    [SerializeField]
    GameObject spawnPrefab;

    [SerializeField]
    string objectInteractMessage;

    public string InteractMessage => "Spawn object";

    public void Interact()
    {
        Spawn();
    }

    void Spawn()
    {
        var spawnedObject = Instantiate(spawnPrefab, transform.position + Vector3.up, Quaternion.identity);

        var randomSize = Random.Range(0.1f, 1f);
        spawnedObject.transform.localScale = Vector3.one * randomSize;

        var randomColour = new Color(Random.Range(0f, 1f), Random.Range(0f, 1f), Random.Range(0f, 1f));
        spawnedObject.GetComponent<MeshRenderer>().material.color = randomColour;
    }
}
