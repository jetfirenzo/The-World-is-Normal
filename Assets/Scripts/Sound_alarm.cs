using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Sound_alarm : MonoBehaviour

{
    public float duration = 20f;
    private float timeLeft;
    private bool running = true;
    [SerializeField]
    public AudioSource alarm;


    void Start()
    {
        timeLeft = duration;
    }

    void Update()
    {
        if (!running) return;

        timeLeft -= Time.deltaTime;
        Debug.Log(Mathf.CeilToInt(timeLeft));

        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            running = false;
            Debug.Log("Time's up!");
            // do something here
            alarm.Play();
        }
    }
}

/*
    public class PlaySound : MonoBehaviour
    {
        public Collider player;
        public AudioSource audioSource;
        public AudioClip audioClip;
        private void OnTriggerEnter(Collider player)
                } }
*/