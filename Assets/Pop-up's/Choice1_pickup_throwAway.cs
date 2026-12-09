using UnityEngine;

public class Choice1_pickup_throwAway : MonoBehaviour
{
    [Header("Optional UI")]

    public void PickUpNote(GameObject noteObject)
    {
        if (noteObject == null) return;

        // 1. Optional: Trigger an animation on the player
        // GetComponent<Animator>()?.SetTrigger("PickUp");


        // 2. Remove or hide the note from the world
        noteObject.SetActive(false);

        Debug.Log("Player automatically picked up: " + noteObject.name);
    }
}