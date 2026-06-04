using UnityEngine;
using UnityEngine.SceneManagement;

public class WinManager : MonoBehaviour
{
    public GameObject winPopup;

    public void ShowWin()
    {
        if (winPopup == null)
            return;

        winPopup.SetActive(true);
        ActivatePopupBlur(winPopup);
        Time.timeScale = 0f;

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayWin();
    }

    static void ActivatePopupBlur(GameObject popup)
    {
        TutorialPopup tutorial = popup.GetComponent<TutorialPopup>();
        if (tutorial != null)
            tutorial.ShowOverlay();
    }

    public void RestartGame()
    {
        TutorialState.skipTutorial = true;
        LevelProgression.BeginRun();
        MazeRuntimeState.RequestNewSeed();
        Time.timeScale = 1f;

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.ResumeMusic();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
    }
}
