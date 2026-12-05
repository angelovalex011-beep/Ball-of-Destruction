using UnityEngine;
using System.Collections.Generic;

public class ReturnTrigger : MonoBehaviour
{



    public Collider returnTrigger;
    public SpawnManager spawnScript;
    public TimeScript timerScript;
    public Score scoreScript;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if(timerScript.timerIsRunning == false && spawnScript.isReturned == false)
        {
            Debug.Log("Time ran out");
           scoreScript.score *= 0.5f;
           scoreScript.DisplayScore();
            scoreScript.textComponent.enabled = true;
            enabled = false;
        }

        if(timerScript.timerIsRunning == false && spawnScript.isReturned == true)
        {
             Debug.Log("Player Won");
            scoreScript.DisplayScore();
            scoreScript.textComponent.enabled = true;
              enabled = false;
        }
     

    
    }

    void OnTriggerEnter()
    {
        spawnScript.isReturned = true;
    }

        void OnTriggerExit()
    {
         spawnScript.isReturned = false;
    }
}
