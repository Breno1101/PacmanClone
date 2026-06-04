using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverManager : MonoBehaviour
{
    public static GameOverManager instance;

    public GameObject gameOverPopup;
    [SerializeField] private bool showScoreOnGameOver = true;
    [SerializeField] private TextMeshProUGUI scoreText;

    private bool isShowing;

    void Awake()
    {
        instance = this;
        isShowing = false;
    }

    public void ShowGameOver()
    {
        if (isShowing || gameOverPopup == null)
            return;

        isShowing = true;
        gameOverPopup.SetActive(true);
        ActivatePopupBlur(gameOverPopup);
        UpdateScoreText();

        Time.timeScale = 0f;
    }

    void UpdateScoreText()
    {
        int score = GameManager.instance != null ? GameManager.instance.score : 0;
        bool newRecord = LevelProgression.TrySetHighScore(score);

        EnsureScoreText();
        if (scoreText == null)
            return;

        scoreText.text = newRecord
            ? $"Pontos: {score}\n<color=#FFEB0D>NOVO RECORDE!</color>"
            : $"Pontos: {score}\nRecorde: {LevelProgression.LoadHighScore()}";
    }

    void EnsureScoreText()
    {
        if (scoreText != null)
            return;

        GameObject scoreObject = GameObject.Find("GameOverScore");
        if (scoreObject != null)
            scoreText = scoreObject.GetComponent<TextMeshProUGUI>();

        if (scoreText != null || gameOverPopup == null)
            return;

        // Cria a linha de pontos em runtime dentro do popup.
        GameObject textObject = new GameObject("GameOverScore", typeof(RectTransform));
        textObject.transform.SetParent(gameOverPopup.transform, false);

        RectTransform rt = textObject.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -150f);
        rt.sizeDelta = new Vector2(520f, 90f);

        scoreText = textObject.AddComponent<TextMeshProUGUI>();
        scoreText.fontSize = 30;
        scoreText.fontStyle = FontStyles.Bold;
        scoreText.alignment = TextAlignmentOptions.Center;
        scoreText.color = Color.white;
        scoreText.raycastTarget = false;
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
        LevelProgression.BeginRun();
        MazeRuntimeState.RequestNewSeed();

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene("Menu");
    }
}
