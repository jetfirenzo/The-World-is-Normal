using UnityEngine;

public class PlayerNoteHandler : MonoBehaviour
{
    [Header("Optional UI")]
    public GameObject noteReaderPanel; // UI panel that shows the note's text

    public void PickUpNote(GameObject noteObject)
    {
        if (noteObject == null) return;

        // 1. Optional: Trigger an animation on the player
        // GetComponent<Animator>()?.SetTrigger("PickUp");

        // 2. Show the note UI (if you have one)
        if (noteReaderPanel != null)
        {
            noteReaderPanel.SetActive(true);
        }

        // 3. Hide the note from the world
        noteObject.SetActive(false);

        Debug.Log("Player automatically picked up: " + noteObject.name);
    }
}