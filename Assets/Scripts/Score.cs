using UnityEngine;
using TMPro;
using Unity.Cinemachine;

public class Score : MonoBehaviour
{


    public float score;
    public bool isGameOver = false;
    public float thingsBroken;
    public TMP_Text textComponent;
    public GameObject canvas;
    public TMP_Text penaltyText;
    public TMP_Text thingsBrokenText;
    public BouncyBallController playerMovement;
    public CinemachineInputAxisController cameraInput; 


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        canvas.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void DisplayScore()
    {
        if (isGameOver) return;
        isGameOver = true;
        canvas.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
         textComponent.text = score.ToString("F0");
         penaltyText.text = score.ToString("F0");
         thingsBrokenText.text = thingsBroken.ToString("F0");
         if (playerMovement == null)
        {
            playerMovement = FindFirstObjectByType<BouncyBallController>();
        }

        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }


         if (cameraInput == null)
        {
            cameraInput = FindFirstObjectByType<CinemachineInputAxisController>();
        }

        if (cameraInput != null)
        {
            cameraInput.enabled = false;
        }
    }
}
