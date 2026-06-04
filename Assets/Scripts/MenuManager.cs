using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[ExecuteAlways]
public class MenuManager : MonoBehaviour
{
    static readonly Color WallBlue = new Color(0.12f, 0.35f, 0.95f, 1f);
    static readonly Color PacYellow = new Color(1f, 0.92f, 0.05f, 1f);
    static readonly Color ButtonBlue = new Color(0.08f, 0.12f, 0.45f, 0.95f);
    static readonly Color BgDark = new Color(0.02f, 0.02f, 0.08f, 1f);

    static readonly Color[] GhostColors =
    {
        new Color(0.95f, 0.15f, 0.15f, 1f),
        new Color(0.95f, 0.45f, 0.75f, 1f),
        new Color(0.15f, 0.85f, 0.95f, 1f),
        new Color(0.95f, 0.55f, 0.12f, 1f)
    };

    const float GhostBaseY = -360f;

    [SerializeField] private Sprite ghostSprite;
    [SerializeField] private Sprite pacmanSprite;

    static bool building;
    static Sprite uiSprite;

    Image pacmanIcon;
    Sprite[] pacmanFrames;
    float animTime;

    void OnEnable()
    {
        if (building)
            return;

        Scene scene = gameObject.scene;
        if (!scene.IsValid() || !scene.path.EndsWith("Menu.unity"))
            return;

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
            return;

        building = true;
        try
        {
#if UNITY_EDITOR
            RemoveMissingScriptsInScene();
#endif
            EnsureUiSprite();
            EnsureSpritesLoaded();
            StyleCamera();

            if (canvas.transform.Find("MenuDecor") == null)
                BuildDecor(canvas.transform);

            RefreshMenuSprites(canvas.transform);
            StyleTitle(canvas.transform);
            StyleButtons(canvas.transform);
            RefreshHighScoreLabel(canvas.transform);
            LoadFrames();
        }
        finally
        {
            building = false;
        }
    }

    void Update()
    {
        if (!Application.isPlaying)
            return;

        animTime += Time.unscaledDeltaTime;

        if (pacmanIcon != null && pacmanFrames != null && pacmanFrames.Length > 0)
        {
            int frame = Mathf.FloorToInt(animTime * 8f) % pacmanFrames.Length;
            pacmanIcon.sprite = pacmanFrames[frame];
        }

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
            return;

        Transform decor = canvas.transform.Find("MenuDecor");
        if (decor == null)
            return;

        for (int i = 0; i < decor.childCount; i++)
        {
            Transform child = decor.GetChild(i);
            if (!child.name.StartsWith("Ghost"))
                continue;

            RectTransform rt = child as RectTransform;
            if (rt == null)
                continue;

            float bob = Mathf.Sin(animTime * 2.5f + i * 1.4f) * 8f;
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, GhostBaseY + bob);
        }
    }

    public void GoToTutorial()
    {
        PowerMode.Reset();
        LevelProgression.BeginRun();
        SceneManager.LoadScene("Fase1");
    }

    public void GoToGame()
    {
        TutorialState.skipTutorial = true;
        PowerMode.Reset();
        LevelProgression.BeginRun();
        SceneManager.LoadScene("Fase2");
    }

    static void EnsureUiSprite()
    {
        if (uiSprite != null)
            return;

        Texture2D tex = Texture2D.whiteTexture;
        uiSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
    }

    static void StyleCamera()
    {
        Camera camera = FindFirstObjectByType<Camera>();
        if (camera == null)
            return;

        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = BgDark;
    }

    void EnsureSpritesLoaded()
    {
#if UNITY_EDITOR
        if (ghostSprite == null)
            ghostSprite = LoadSpriteFromAsset("Assets/Sprites/ghost.png", "ghost");
        if (pacmanSprite == null)
            pacmanSprite = LoadSpriteFromAsset("Assets/Sprites/pacman 1.png", "pacman");
#endif
        if (ghostSprite == null)
            ghostSprite = FindSprite("ghost");
        if (pacmanSprite == null)
            pacmanSprite = FindSprite("pacman");
    }

    void RefreshMenuSprites(Transform canvas)
    {
        Transform decor = canvas.Find("MenuDecor");
        if (decor == null || ghostSprite == null)
            return;

        for (int i = 0; i < GhostColors.Length; i++)
        {
            Transform ghostTransform = decor.Find("Ghost" + i);
            if (ghostTransform == null)
                continue;

            Image img = ghostTransform.GetComponent<Image>();
            if (img == null)
                continue;

            ApplyGhostImage(img, GhostColors[i]);
        }

        Transform iconTransform = decor.Find("PacmanIcon");
        if (iconTransform != null)
        {
            pacmanIcon = iconTransform.GetComponent<Image>();
            if (pacmanIcon != null && pacmanSprite != null)
            {
                pacmanIcon.sprite = pacmanSprite;
                pacmanIcon.preserveAspect = true;
                pacmanIcon.color = Color.white;
            }
        }
    }

    void ApplyGhostImage(Image img, Color bodyColor)
    {
        img.sprite = ghostSprite;
        img.preserveAspect = true;
        img.type = Image.Type.Simple;
        img.color = Color.white;
        GhostAppearance.ApplyBodyColor(img, bodyColor);
    }

    void BuildDecor(Transform canvas)
    {
        RectTransform decorRoot = CreateRect("MenuDecor", canvas, Vector2.zero, Vector2.one);
        decorRoot.offsetMin = Vector2.zero;
        decorRoot.offsetMax = Vector2.zero;
        decorRoot.SetAsFirstSibling();

        CreateBackground(decorRoot);
        CreateWallFrame(decorRoot);
        CreatePelletRow(decorRoot, new Vector2(0f, 120f), 14);
        CreatePelletRow(decorRoot, new Vector2(0f, -280f), 10);
        CreateGhosts(decorRoot);
        CreatePacmanIcon(decorRoot);
        CreateSubtitle(decorRoot);
    }

    static void CreateBackground(RectTransform parent)
    {
        RectTransform rt = CreateRect("Background", parent, Vector2.zero, Vector2.one);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = uiSprite;
        img.color = BgDark;
        img.raycastTarget = false;
    }

    static void CreateWallFrame(RectTransform parent)
    {
        float thickness = 18f;
        CreateBar(parent, "WallTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -thickness * 0.5f), new Vector2(0f, thickness));
        CreateBar(parent, "WallBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, thickness * 0.5f), new Vector2(0f, thickness));
        CreateBar(parent, "WallLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(thickness * 0.5f, 0f), new Vector2(thickness, 0f));
        CreateBar(parent, "WallRight", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-thickness * 0.5f, 0f), new Vector2(thickness, 0f));
        CreateBar(parent, "AccentTop", new Vector2(0.08f, 1f), new Vector2(0.92f, 1f), new Vector2(0f, -38f), new Vector2(0f, 6f));
        CreateBar(parent, "AccentBottom", new Vector2(0.08f, 0f), new Vector2(0.92f, 0f), new Vector2(0f, 38f), new Vector2(0f, 6f));
    }

    static void CreateBar(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        RectTransform rt = CreateRect(name, parent, anchorMin, anchorMax);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = uiSprite;
        img.type = Image.Type.Sliced;
        img.color = WallBlue;
        img.raycastTarget = false;
    }

    static void CreatePelletRow(RectTransform parent, Vector2 center, int count)
    {
        RectTransform row = CreateRect("Pellets", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        row.anchoredPosition = center;
        row.sizeDelta = new Vector2(count * 28f, 20f);

        float startX = -(count - 1) * 14f * 0.5f;
        for (int i = 0; i < count; i++)
        {
            RectTransform pellet = CreateRect("Pellet", row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            pellet.anchoredPosition = new Vector2(startX + i * 14f, 0f);
            pellet.sizeDelta = new Vector2(10f, 10f);
            Image img = pellet.gameObject.AddComponent<Image>();
            img.sprite = uiSprite;
            img.color = PacYellow;
            img.raycastTarget = false;
            pellet.localScale = Vector3.one * (0.85f + 0.15f * Mathf.Sin(i * 0.7f));
        }
    }

    void CreateGhosts(RectTransform parent)
    {
        float[] xs = { -420f, -140f, 140f, 420f };

        for (int i = 0; i < xs.Length; i++)
        {
            RectTransform ghostRt = CreateRect("Ghost" + i, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            ghostRt.anchoredPosition = new Vector2(xs[i], GhostBaseY);
            ghostRt.sizeDelta = new Vector2(90f, 90f);

            Image img = ghostRt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            if (ghostSprite != null)
                ApplyGhostImage(img, GhostColors[i % GhostColors.Length]);
            else
            {
                img.sprite = uiSprite;
                img.color = GhostColors[i % GhostColors.Length];
            }
        }
    }

    void CreatePacmanIcon(RectTransform parent)
    {
        RectTransform rt = CreateRect("PacmanIcon", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        rt.anchoredPosition = new Vector2(-340f, 300f);
        rt.sizeDelta = new Vector2(110f, 110f);
        pacmanIcon = rt.gameObject.AddComponent<Image>();
        pacmanIcon.raycastTarget = false;
        pacmanIcon.preserveAspect = true;
        pacmanIcon.sprite = pacmanSprite;
        pacmanIcon.color = Color.white;
    }

    static void CreateSubtitle(RectTransform parent)
    {
        RectTransform rt = CreateRect("Subtitle", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        rt.anchoredPosition = new Vector2(0f, 210f);
        rt.sizeDelta = new Vector2(700f, 40f);

        TextMeshProUGUI text = rt.gameObject.AddComponent<TextMeshProUGUI>();
        TextMeshProUGUI reference = parent.parent != null
            ? FindDeep(parent.parent, "Packman")?.GetComponent<TextMeshProUGUI>()
            : null;
        if (reference != null)
            text.font = reference.font;

        text.text = "COLETE TODAS AS BOLINHAS!";
        text.fontSize = 26;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.75f, 0.85f, 1f, 0.9f);
        text.raycastTarget = false;
    }

    static void StyleTitle(Transform canvas)
    {
        Transform title = FindDeep(canvas, "Packman");
        if (title == null)
            return;

        RectTransform rt = title.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(40f, 300f);
        rt.sizeDelta = new Vector2(700f, 140f);

        TextMeshProUGUI tmp = title.GetComponent<TextMeshProUGUI>();
        if (tmp == null)
            return;

        tmp.text = "PAC-MAN";
        tmp.fontSize = 96;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = PacYellow;
        tmp.outlineWidth = 0.25f;
        tmp.outlineColor = new Color32(0, 40, 140, 255);
        tmp.characterSpacing = 8f;
    }

    static void RefreshHighScoreLabel(Transform canvas)
    {
        Transform existing = FindDeep(canvas, "HighScoreLabel");
        TextMeshProUGUI label = existing != null ? existing.GetComponent<TextMeshProUGUI>() : null;

        if (label == null)
        {
            RectTransform rt = CreateRect("HighScoreLabel", canvas, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rt.anchoredPosition = new Vector2(0f, 140f);
            rt.sizeDelta = new Vector2(700f, 40f);

            label = rt.gameObject.AddComponent<TextMeshProUGUI>();
            label.fontSize = 30;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(1f, 0.92f, 0.05f, 0.95f);
            label.raycastTarget = false;
        }

        int highScore = LevelProgression.LoadHighScore();
        label.text = highScore > 0 ? $"RECORDE: {highScore}" : string.Empty;
    }

    static void StyleButtons(Transform canvas)
    {
        StyleButton(FindDeep(canvas, "Tutorial"), "TUTORIAL", new Vector2(-180f, -60f), Color.white, new Color(0.45f, 0.08f, 0.12f, 0.95f));
        StyleButton(FindDeep(canvas, "Play"), "JOGAR", new Vector2(180f, -60f), PacYellow, ButtonBlue);
    }

    static void StyleButton(Transform buttonTransform, string label, Vector2 position, Color textColor, Color bgColor)
    {
        if (buttonTransform == null)
            return;

        RectTransform rt = buttonTransform.GetComponent<RectTransform>();
        rt.anchoredPosition = position;
        rt.sizeDelta = new Vector2(320f, 90f);

        Image img = buttonTransform.GetComponent<Image>();
        if (img != null)
        {
            img.color = bgColor;
            img.type = Image.Type.Sliced;
        }

        Button button = buttonTransform.GetComponent<Button>();
        if (button != null)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 0.6f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            if (img != null)
                button.targetGraphic = img;
        }

        TextMeshProUGUI tmp = buttonTransform.GetComponentInChildren<TextMeshProUGUI>();
        if (tmp != null)
        {
            tmp.text = label;
            tmp.fontSize = 42;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = textColor;
            tmp.alignment = TextAlignmentOptions.Center;
        }
    }

    void LoadFrames()
    {
        EnsureSpritesLoaded();

        List<Sprite> frames = new List<Sprite>();
        Sprite[] allSprites = Resources.FindObjectsOfTypeAll<Sprite>();
        foreach (Sprite sprite in allSprites)
        {
            if (sprite.name.StartsWith("pacman"))
                frames.Add(sprite);
        }

        pacmanFrames = frames.Count > 0 ? frames.ToArray() : null;
        if (pacmanFrames == null && pacmanSprite != null)
            pacmanFrames = new[] { pacmanSprite };

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
            return;

        Transform icon = canvas.transform.Find("MenuDecor/PacmanIcon");
        if (icon != null && pacmanIcon == null)
            pacmanIcon = icon.GetComponent<Image>();
    }

#if UNITY_EDITOR
    static Sprite LoadSpriteFromAsset(string path, string namePrefix)
    {
        Object[] assets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path);
        foreach (Object asset in assets)
        {
            if (asset is Sprite sprite && sprite.name.StartsWith(namePrefix))
                return sprite;
        }

        return null;
    }
#endif

    static Sprite FindSprite(string namePrefix)
    {
        Sprite[] allSprites = Resources.FindObjectsOfTypeAll<Sprite>();
        foreach (Sprite sprite in allSprites)
        {
            if (sprite.name.StartsWith(namePrefix))
                return sprite;
        }

        return null;
    }

    static Transform FindDeep(Transform parent, string name)
    {
        if (parent.name == name)
            return parent;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform found = FindDeep(parent.GetChild(i), name);
            if (found != null)
                return found;
        }

        return null;
    }

    static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        return rt;
    }

#if UNITY_EDITOR
    static void RemoveMissingScriptsInScene()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (!scene.isLoaded)
            return;

        foreach (GameObject root in scene.GetRootGameObjects())
            RemoveMissingScriptsRecursive(root);
    }

    static void RemoveMissingScriptsRecursive(GameObject go)
    {
        UnityEditor.GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
        for (int i = 0; i < go.transform.childCount; i++)
            RemoveMissingScriptsRecursive(go.transform.GetChild(i).gameObject);
    }
#endif
}
