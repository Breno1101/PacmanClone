using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverManager : MonoBehaviour
{
    public static GameOverManager instance;

    public GameObject gameOverPopup;
    [SerializeField] private bool showScoreOnGameOver;
    [SerializeField] private TextMeshProUGUI scoreText;

    private bool isShowing;

    void Awake()
    {
        instance = this;
        isShowing = false;

        if (showScoreOnGameOver && scoreText == null)
        {
            GameObject scoreObject = GameObject.Find("GameOverScore");
            if (scoreObject != null)
                scoreText = scoreObject.GetComponent<TextMeshProUGUI>();
        }
    }

    public void ShowGameOver()
    {
        if (isShowing || gameOverPopup == null)
            return;

        isShowing = true;
        gameOverPopup.SetActive(true);
        ActivatePopupBlur(gameOverPopup);

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayDeath();

        if (showScoreOnGameOver)
            UpdateScoreText();

        Time.timeScale = 0f;
    }

    void UpdateScoreText()
    {
        if (scoreText == null)
            return;

        int pelletsEaten = GameManager.instance != null ? GameManager.instance.score : 0;
        scoreText.text = $"Pontos: {pelletsEaten}";
    }
    static void ActivatePopupBlur(GameObject popup)
    {
        TutorialPopup tutorial = popup.GetComponent<TutorialPopup>();
        if (tutorial != null)
            tutorial.ShowOverlay();
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.ResumeMusic();

        TutorialState.skipTutorial = true;
        MazeRuntimeState.RequestNewSeed();

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene("Menu");
    }
}
