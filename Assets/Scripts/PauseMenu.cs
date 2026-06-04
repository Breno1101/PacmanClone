using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu de pausa (Esc): continuar, reiniciar, menu e volumes. Construído em
// runtime no canvas de gameplay; vive por cena (recriado pelo GameManager).
public class PauseMenu : MonoBehaviour
{
    static PauseMenu instance;

    GameObject root;
    bool isPaused;

    public static void Ensure()
    {
        if (instance != null)
            return;

        GameObject host = new GameObject("PauseMenu");
        instance = host.AddComponent<PauseMenu>();
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        if (isPaused)
            Resume();
        else
            TryPause();
    }

    void TryPause()
    {
        if (GameManager.instance == null || GameManager.instance.State != GameState.Playing)
            return;

        // timeScale 0 sem estar pausado = popup aberto; não pausa por cima.
        if (Time.timeScale == 0f)
            return;

        BuildUiIfNeeded();
        if (root == null)
            return;

        isPaused = true;
        root.SetActive(true);
        root.transform.SetAsLastSibling();
        Time.timeScale = 0f;
    }

    public void Resume()
    {
        if (!isPaused)
            return;

        isPaused = false;
        if (root != null)
            root.SetActive(false);
        Time.timeScale = 1f;
    }

    void Restart()
    {
        Time.timeScale = 1f;
        TutorialState.skipTutorial = true;
        LevelProgression.BeginRun();
        MazeRuntimeState.RequestNewSeed();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
    }

    void BuildUiIfNeeded()
    {
        if (root != null)
            return;

        Canvas canvas = FindGameplayCanvas();
        if (canvas == null)
            return;

        root = new GameObject("PausePanel", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(canvas.transform, false);

        RectTransform rootRt = root.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        Image dim = root.GetComponent<Image>();
        dim.color = new Color(0f, 0f, 0.05f, 0.82f);

        CreateLabel(root.transform, "PAUSADO", new Vector2(0f, 240f), 64,
            new Color(1f, 0.92f, 0.05f, 1f));

        CreateButton(root.transform, "CONTINUAR", new Vector2(0f, 110f), Resume);
        CreateButton(root.transform, "REINICIAR", new Vector2(0f, 20f), Restart);
        CreateButton(root.transform, "MENU", new Vector2(0f, -70f), GoToMenu);

        float music = GameAudioManager.Instance != null ? GameAudioManager.Instance.MusicVolume : 0.35f;
        float sfx = GameAudioManager.Instance != null ? GameAudioManager.Instance.SfxVolume : 0.7f;

        CreateVolumeRow(root.transform, "MÚSICA", new Vector2(0f, -180f), music, value =>
        {
            if (GameAudioManager.Instance != null)
                GameAudioManager.Instance.MusicVolume = value;
        });

        CreateVolumeRow(root.transform, "SONS", new Vector2(0f, -240f), sfx, value =>
        {
            if (GameAudioManager.Instance != null)
                GameAudioManager.Instance.SfxVolume = value;
        });

        root.SetActive(false);
    }

    static void CreateLabel(Transform parent, string text, Vector2 position, int fontSize, Color color)
    {
        GameObject labelObject = new GameObject("Label", typeof(RectTransform));
        labelObject.transform.SetParent(parent, false);

        RectTransform rt = labelObject.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = new Vector2(640f, fontSize + 26f);

        TextMeshProUGUI tmp = labelObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.raycastTarget = false;
    }

    void CreateButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObject = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform rt = buttonObject.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = new Vector2(320f, 72f);

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.08f, 0.12f, 0.45f, 0.95f);

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1f, 1f, 0.6f, 1f);
        colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;

        GameObject textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(buttonObject.transform, false);

        RectTransform textRt = textObject.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 34;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.92f, 0.05f, 1f);
        tmp.raycastTarget = false;
    }

    static void CreateVolumeRow(
        Transform parent,
        string label,
        Vector2 position,
        float initialValue,
        UnityEngine.Events.UnityAction<float> onChanged)
    {
        GameObject row = new GameObject(label + "Row", typeof(RectTransform));
        row.transform.SetParent(parent, false);

        RectTransform rowRt = row.GetComponent<RectTransform>();
        rowRt.anchorMin = new Vector2(0.5f, 0.5f);
        rowRt.anchorMax = new Vector2(0.5f, 0.5f);
        rowRt.anchoredPosition = position;
        rowRt.sizeDelta = new Vector2(460f, 40f);

        GameObject labelObject = new GameObject("Label", typeof(RectTransform));
        labelObject.transform.SetParent(row.transform, false);

        RectTransform labelRt = labelObject.GetComponent<RectTransform>();
        labelRt.anchorMin = new Vector2(0f, 0.5f);
        labelRt.anchorMax = new Vector2(0f, 0.5f);
        labelRt.pivot = new Vector2(0f, 0.5f);
        labelRt.anchoredPosition = Vector2.zero;
        labelRt.sizeDelta = new Vector2(140f, 40f);

        TextMeshProUGUI labelTmp = labelObject.AddComponent<TextMeshProUGUI>();
        labelTmp.text = label;
        labelTmp.fontSize = 24;
        labelTmp.fontStyle = FontStyles.Bold;
        labelTmp.alignment = TextAlignmentOptions.MidlineLeft;
        labelTmp.color = Color.white;
        labelTmp.raycastTarget = false;

        // Slider: fundo + fill + handle, montados na mão.
        GameObject sliderObject = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        sliderObject.transform.SetParent(row.transform, false);

        RectTransform sliderRt = sliderObject.GetComponent<RectTransform>();
        sliderRt.anchorMin = new Vector2(1f, 0.5f);
        sliderRt.anchorMax = new Vector2(1f, 0.5f);
        sliderRt.pivot = new Vector2(1f, 0.5f);
        sliderRt.anchoredPosition = Vector2.zero;
        sliderRt.sizeDelta = new Vector2(280f, 24f);

        GameObject background = new GameObject("Background", typeof(RectTransform), typeof(Image));
        background.transform.SetParent(sliderObject.transform, false);
        RectTransform bgRt = background.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.3f);
        bgRt.anchorMax = new Vector2(1f, 0.7f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        background.GetComponent<Image>().color = new Color(0.1f, 0.12f, 0.3f, 1f);

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObject.transform, false);
        RectTransform fillAreaRt = fillArea.GetComponent<RectTransform>();
        fillAreaRt.anchorMin = new Vector2(0f, 0.3f);
        fillAreaRt.anchorMax = new Vector2(1f, 0.7f);
        fillAreaRt.offsetMin = new Vector2(6f, 0f);
        fillAreaRt.offsetMax = new Vector2(-6f, 0f);

        GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(fillArea.transform, false);
        RectTransform fillRt = fill.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        fill.GetComponent<Image>().color = new Color(1f, 0.92f, 0.05f, 1f);

        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderObject.transform, false);
        RectTransform handleAreaRt = handleArea.GetComponent<RectTransform>();
        handleAreaRt.anchorMin = Vector2.zero;
        handleAreaRt.anchorMax = Vector2.one;
        handleAreaRt.offsetMin = new Vector2(10f, 0f);
        handleAreaRt.offsetMax = new Vector2(-10f, 0f);

        GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handle.transform.SetParent(handleArea.transform, false);
        RectTransform handleRt = handle.GetComponent<RectTransform>();
        handleRt.sizeDelta = new Vector2(20f, 20f);
        handle.GetComponent<Image>().color = Color.white;

        Slider slider = sliderObject.GetComponent<Slider>();
        slider.fillRect = fillRt;
        slider.handleRect = handleRt;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = initialValue;
        slider.onValueChanged.AddListener(onChanged);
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
}
