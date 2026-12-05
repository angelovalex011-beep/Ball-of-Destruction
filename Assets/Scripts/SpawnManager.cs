using UnityEngine;
using System.Collections.Generic;
public class SpawnManager : MonoBehaviour
{


    public List<GameObject> spawners = new List<GameObject>();
    public GameObject Player;
    public bool isReturned;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
         GameObject playerSpawner = spawners[Random.Range(0, spawners.Count)];
         Instantiate(Player, playerSpawner.transform.position, playerSpawner.transform.rotation);


         foreach(GameObject spawner in spawners)
        {
            if(spawner != playerSpawner)
            {
                Destroy(spawner);
            }
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }


}
