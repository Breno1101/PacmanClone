using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ScoreHUD : MonoBehaviour
{
    const string SceneName = "Fase2";

    [SerializeField] private TextMeshProUGUI scoreLabel;
    [SerializeField] private bool createUiIfMissing = true;

    void OnEnable()
    {
        if (!IsFase2())
        {
            enabled = false;
            return;
        }

        if (scoreLabel == null && createUiIfMissing)
            scoreLabel = BuildScorePanel();
        else if (scoreLabel != null)
            ApplySideLayout(scoreLabel.transform.parent as RectTransform, scoreLabel);

        GameManager.OnPointsChanged += HandlePointsChanged;
        RefreshLabel();
    }

    void OnDisable()
    {
        GameManager.OnPointsChanged -= HandlePointsChanged;
    }

    static bool IsFase2()
    {
        return SceneManager.GetActiveScene().name == SceneName;
    }

    void HandlePointsChanged(int score)
    {
        RefreshLabel();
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
        tmp.text = "PONTOS\n0 / 0";
        ApplySideLayout(panelRt, tmp);

        return tmp;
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

    public static void EnsureInFase2()
    {
        if (!IsFase2())
            return;

        if (FindFirstObjectByType<ScoreHUD>() != null)
            return;

        GameObject host = new GameObject("ScoreHUD");
        host.AddComponent<ScoreHUD>();
    }
}
