using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// HUD de gameplay: nível/pontos/recorde (lateral), vidas (canto inferior
// esquerdo) e barra de tempo do super modo (inferior central).
public class ScoreHUD : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI scoreLabel;
    [SerializeField] private bool createUiIfMissing = true;

    readonly List<Image> lifeIcons = new List<Image>();
    RectTransform livesPanel;
    GameObject powerBarRoot;
    Image powerBarFill;
    Sprite lifeSprite;
    Sprite barSprite;
    int displayedLives = -1;

    void OnEnable()
    {
        if (!IsGameplayScene())
        {
            enabled = false;
            return;
        }

        if (scoreLabel == null && createUiIfMissing)
            scoreLabel = BuildScorePanel();
        else if (scoreLabel != null)
            ApplySideLayout(scoreLabel.transform.parent as RectTransform, scoreLabel);

        BuildLivesPanel();
        BuildPowerBar();

        GameManager.OnPointsChanged += HandlePointsChanged;
        GameManager.OnLivesChanged += HandleLivesChanged;
        RefreshLabel();
        RefreshLives();
    }

    void OnDisable()
    {
        GameManager.OnPointsChanged -= HandlePointsChanged;
        GameManager.OnLivesChanged -= HandleLivesChanged;
    }

    void Update()
    {
        UpdatePowerBar();

        // Garante vidas corretas mesmo se o evento inicial veio antes do HUD.
        if (displayedLives != CurrentLives())
            RefreshLives();
    }

    static bool IsGameplayScene()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        return sceneName == "Fase1" || sceneName == "Fase2";
    }

    static int CurrentLives()
    {
        return GameManager.instance != null ? GameManager.instance.Lives : GameManager.StartingLives;
    }

    void HandlePointsChanged(int score)
    {
        RefreshLabel();
    }

    void HandleLivesChanged(int lives)
    {
        RefreshLives();
    }

    void RefreshLabel()
    {
        if (scoreLabel == null)
            return;

        GameManager manager = GameManager.instance;
        int score = manager != null ? manager.score : 0;
        scoreLabel.text =
            $"NÍVEL {LevelProgression.CurrentLevel}\n" +
            $"PONTOS\n{score}\n" +
            $"RECORDE\n{LevelProgression.LoadHighScore()}";
    }

    void RefreshLives()
    {
        if (livesPanel == null)
            return;

        int lives = Mathf.Clamp(CurrentLives(), 0, 6);
        displayedLives = CurrentLives();

        while (lifeIcons.Count < lives)
        {
            GameObject icon = new GameObject("LifeIcon", typeof(RectTransform));
            icon.transform.SetParent(livesPanel, false);

            RectTransform rt = icon.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(28f, 28f);
            rt.anchoredPosition = new Vector2(lifeIcons.Count * 34f, 0f);

            Image image = icon.AddComponent<Image>();
            image.sprite = lifeSprite;
            image.preserveAspect = true;
            image.color = lifeSprite != null ? Color.white : new Color(1f, 0.92f, 0.05f, 1f);
            image.raycastTarget = false;
            lifeIcons.Add(image);
        }

        for (int i = 0; i < lifeIcons.Count; i++)
            lifeIcons[i].gameObject.SetActive(i < lives);
    }

    void UpdatePowerBar()
    {
        if (powerBarRoot == null)
            return;

        bool active = PowerMode.IsActive;
        if (powerBarRoot.activeSelf != active)
            powerBarRoot.SetActive(active);

        if (!active || powerBarFill == null)
            return;

        float fraction = Mathf.Clamp01(PowerMode.RemainingSeconds / PowerMode.Duration);
        powerBarFill.rectTransform.sizeDelta = new Vector2(346f * fraction, 12f);

        // Pisca quando está acabando.
        if (PowerMode.IsEnding)
        {
            bool blinkOn = Mathf.FloorToInt(PowerMode.RemainingSeconds * 4f) % 2 == 0;
            powerBarFill.color = blinkOn
                ? new Color(1f, 1f, 1f, 1f)
                : new Color(0.15f, 0.85f, 0.95f, 1f);
        }
        else
        {
            powerBarFill.color = new Color(0.15f, 0.85f, 0.95f, 1f);
        }
    }

    TextMeshProUGUI BuildScorePanel()
    {
        Canvas canvas = FindGameplayCanvas();
        if (canvas == null)
            return null;

        GameObject panel = new GameObject("ScoreHUDPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        panel.transform.SetAsLastSibling();

        RectTransform panelRt = panel.GetComponent<RectTransform>();
        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = new Color(0.02f, 0.05f, 0.2f, 0.82f);
        panelImage.raycastTarget = false;

        GameObject textObject = new GameObject("ScoreText", typeof(RectTransform));
        textObject.transform.SetParent(panel.transform, false);

        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        tmp.text = "PONTOS\n0";
        ApplySideLayout(panelRt, tmp);

        return tmp;
    }

    void BuildLivesPanel()
    {
        if (livesPanel != null)
            return;

        Canvas canvas = FindGameplayCanvas();
        if (canvas == null)
            return;

        EnsureLifeSprite();

        GameObject panel = new GameObject("LivesPanel", typeof(RectTransform));
        panel.transform.SetParent(canvas.transform, false);

        livesPanel = panel.GetComponent<RectTransform>();
        livesPanel.anchorMin = new Vector2(0f, 0f);
        livesPanel.anchorMax = new Vector2(0f, 0f);
        livesPanel.pivot = new Vector2(0f, 0f);
        livesPanel.anchoredPosition = new Vector2(20f, 16f);
        livesPanel.sizeDelta = new Vector2(220f, 32f);
    }

    void BuildPowerBar()
    {
        if (powerBarRoot != null)
            return;

        Canvas canvas = FindGameplayCanvas();
        if (canvas == null)
            return;

        EnsureBarSprite();

        powerBarRoot = new GameObject("PowerBar", typeof(RectTransform), typeof(Image));
        powerBarRoot.transform.SetParent(canvas.transform, false);

        RectTransform rootRt = powerBarRoot.GetComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(0.5f, 0f);
        rootRt.anchorMax = new Vector2(0.5f, 0f);
        rootRt.pivot = new Vector2(0.5f, 0f);
        rootRt.anchoredPosition = new Vector2(0f, 18f);
        rootRt.sizeDelta = new Vector2(360f, 18f);

        Image background = powerBarRoot.GetComponent<Image>();
        background.sprite = barSprite;
        background.color = new Color(0.02f, 0.05f, 0.2f, 0.85f);
        background.raycastTarget = false;

        GameObject fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(powerBarRoot.transform, false);

        RectTransform fillRt = fillObject.GetComponent<RectTransform>();
        fillRt.anchorMin = new Vector2(0f, 0.5f);
        fillRt.anchorMax = new Vector2(0f, 0.5f);
        fillRt.pivot = new Vector2(0f, 0.5f);
        fillRt.anchoredPosition = new Vector2(7f, 0f);
        fillRt.sizeDelta = new Vector2(346f, 12f);

        powerBarFill = fillObject.GetComponent<Image>();
        powerBarFill.sprite = barSprite;
        powerBarFill.color = new Color(0.15f, 0.85f, 0.95f, 1f);
        powerBarFill.raycastTarget = false;

        powerBarRoot.SetActive(false);
    }

    void EnsureLifeSprite()
    {
        if (lifeSprite != null)
            return;

        Sprite[] allSprites = Resources.FindObjectsOfTypeAll<Sprite>();
        foreach (Sprite sprite in allSprites)
        {
            if (sprite.name.StartsWith("pacman"))
            {
                lifeSprite = sprite;
                return;
            }
        }
    }

    void EnsureBarSprite()
    {
        if (barSprite != null)
            return;

        Texture2D texture = Texture2D.whiteTexture;
        barSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
    }

    static void ApplySideLayout(RectTransform panelRt, TextMeshProUGUI label)
    {
        if (panelRt == null || label == null)
            return;

        panelRt.anchorMin = new Vector2(0f, 0.5f);
        panelRt.anchorMax = new Vector2(0f, 0.5f);
        panelRt.pivot = new Vector2(0f, 0.5f);
        panelRt.anchoredPosition = new Vector2(20f, 0f);
        panelRt.sizeDelta = new Vector2(170f, 200f);

        RectTransform textRt = label.rectTransform;
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(10f, 10f);
        textRt.offsetMax = new Vector2(-10f, -10f);

        label.fontSize = 22;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(1f, 0.92f, 0.05f, 1f);
        label.lineSpacing = -4f;
        label.raycastTarget = false;
    }

    static Canvas FindGameplayCanvas()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Canvas canvas in canvases)
        {
            if (canvas.gameObject.name == "PopUps")
                return canvas;
        }

        return canvases.Length > 0 ? canvases[0] : null;
    }

    public static void EnsureInGameplay()
    {
        if (!IsGameplayScene())
            return;

        if (FindFirstObjectByType<ScoreHUD>() != null)
            return;

        GameObject host = new GameObject("ScoreHUD");
        host.AddComponent<ScoreHUD>();
    }
}
