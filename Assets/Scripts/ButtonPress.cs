using UnityEngine;
using UnityEngine.SceneManagement;

public class ButtonPress : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public void Play()
    {
        SceneManager.LoadScene("How To Play");
    }

    public void ReturnToMenu()
    {
        SceneManager.LoadScene("Main Menu");
    }

        public void Continue()
    {
        SceneManager.LoadScene("House");
    }
}
