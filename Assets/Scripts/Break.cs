using UnityEngine;
using UnityEngine.InputSystem;

public class Break : MonoBehaviour
{
    public GameObject fractured;
    public float breakForce;
    public float minBreakSpeed = 8f;
    private bool isBroken;
    public Score scoreScript;
    public float breakScoreAdd;
    public AudioClip shatterSound; 

    void Awake()
    {
        scoreScript = GameObject.Find("Score").GetComponent<Score>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        float impactSpeed = collision.relativeVelocity.magnitude;

        if (isBroken == true) return;

        if (impactSpeed >= minBreakSpeed)
        {
            BreakTheThing();
        }
    }

    public void BreakTheThing()
    {
        if (isBroken) return;
        isBroken = true;
        GameObject frac = Instantiate(fractured, transform.position, transform.rotation);

        foreach(Rigidbody rb in frac.GetComponentsInChildren<Rigidbody>())
        {
            Vector3 force = (rb.transform.position - transform.position).normalized * breakForce;
            rb.AddForce(force);
        }
        
        if (shatterSound != null)
        {
            AudioSource.PlayClipAtPoint(shatterSound, transform.position);
        }
       if (!scoreScript.isGameOver)
{
    scoreScript.thingsBroken += 1;
    scoreScript.score = scoreScript.score + breakScoreAdd;
}

        Destroy(gameObject);
    }
}
