using UnityEngine;
using TMPro;

public class TimeScript : MonoBehaviour
{

    public float timeLimit = 120f;
    public bool timerIsRunning = false;
     public TextMeshProUGUI timerText;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
           timerIsRunning = true;
    }

    // Update is called once per frame
    void Update()
    {
        if(timerIsRunning == true)
        {
            if(timeLimit > 0)
            {
                timeLimit -= Time.deltaTime;
                UpdateTimerDisplay(timeLimit);
            }
            else
            {
                timeLimit = 0;
                timerIsRunning = false;
                UpdateTimerDisplay(timeLimit);
            }
        }
    }

    private void UpdateTimerDisplay(float timeToDisplay)
    {
        if(timerText == null) return;

        timerText.text = Mathf.CeilToInt(timeToDisplay).ToString();
    }
}
