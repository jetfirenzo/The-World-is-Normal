using System.Collections;
using UnityEngine;

public class ZoneActivator : MonoBehaviour
{
    public Keyinput_variable doelScript;
    public float duur = 10f;

    private bool gebruikt = false;

    void OnTriggerEnter(Collider other)
    {
        Debug.Log("collide start check");
        if (gebruikt || !other.CompareTag("Player")) return; //check for player tag
        Debug.Log("collide end check");
        gebruikt = true; // zoneactivator can only be used once "gebruikt" never gets set to false again
        StartCoroutine(ActiveerTijdelijk());
    }

    IEnumerator ActiveerTijdelijk()
    {
        Debug.Log("event IEnumerator started");
        doelScript.enabled = true;
        Debug.Log("vote_window start");
        yield return new WaitForSeconds(duur);
        Debug.Log("vote_window end");
        doelScript.enabled = false;
    }
}