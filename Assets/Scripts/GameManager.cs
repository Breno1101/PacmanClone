using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState
{
    Boot,
    Ready,
    Playing,
    Dying,
    LevelClear,
    GameOver
}

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    public static event Action<int> OnPointsChanged;
    public static event Action<int> OnLivesChanged;
    public static event Action OnPelletEaten;
    public static event Action OnPowerModeStarted;

    public const int StartingLives = 3;

    public int score = 0;            // pontos acumulados no jogo
    public int totalCollectibles;    // bolinhas (incl. power pellets) do nível
    public WinManager winManager;

    [SerializeField] private float readyDuration = 1.6f;
    [SerializeField] private float deathFreezeDuration = 0.45f;
    [SerializeField] private float deathSpinDuration = 1.1f;

    public GameState State { get; private set; } = GameState.Boot;
    public int Lives { get; private set; } = StartingLives;
    public int PelletsEaten { get; private set; }

    private Vector3 playerScaleBeforeDeath;
    private bool hasStoredPlayerScale;
    private bool fruit30Spawned;
    private bool fruit70Spawned;
    private bool introJinglePlayed;

    // Atores (player/fantasmas) só se movem e matam durante Playing.
    public static bool IsGameplayActive =>
        instance == null || instance.State == GameState.Playing;

    bool IsTutorialScene => gameObject.scene.name == "Fase1";

    void Awake()
    {
        instance = this;
        Lives = LevelProgression.CarriedLives;
    }

    void Start()
    {
        GameAudioManager.EnsureExists();
        ScoreHUD.EnsureInGameplay();
        PauseMenu.Ensure();
        ScreenFader.FadeIn();

        RefreshCollectibleCount();

        if (winManager == null)
            winManager = FindFirstObjectByType<WinManager>();

        StartCoroutine(ReadySequence());
    }

    void Update()
    {
        // Ondas scatter/chase só avançam com o jogo rolando.
        if (State == GameState.Playing)
            GhostMode.Advance(Time.deltaTime);
    }

    public void RefreshCollectibleCount()
    {
        score = LevelProgression.CarriedScore;
        PelletsEaten = 0;
        fruit30Spawned = false;
        fruit70Spawned = false;
        PowerMode.Reset();
        GhostMode.Reset();

        Collectible[] collectibles = FindObjectsByType<Collectible>(
            FindObjectsInactive.Exclude,
            FindObjectsSortMode.None);
        totalCollectibles = collectibles.Length;
        OnPointsChanged?.Invoke(score);
    }

    public void OnCollectibleEaten(Collectible collectible)
    {
        if (State == GameState.Dying || State == GameState.LevelClear || State == GameState.GameOver)
            return;

        PelletsEaten++;
        AddPoints(collectible.PointValue);
        OnPelletEaten?.Invoke();

        bool isPower = collectible is PowerPellet;
        CollectPopEffect.Spawn(
            collectible.transform.position,
            new Color(1f, 0.92f, 0.05f, 1f),
            isPower ? 0.7f : 0.35f);

        if (isPower)
            StartPowerMode();

        TrySpawnFruit();

        if (PelletsEaten >= totalCollectibles)
            HandleLevelComplete();
    }

    public void OnGhostEaten(EnemyMovement ghost)
    {
        int points = PowerMode.NextGhostPoints();
        AddPoints(points);
        FloatingText.Spawn(ghost.transform.position, points.ToString());

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayGhostEaten();
    }

    public void OnFruitCollected(Vector3 position)
    {
        int points = LevelProgression.FruitPoints;
        AddPoints(points);
        FloatingText.Spawn(position, points.ToString());

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayFruit();
    }

    void AddPoints(int points)
    {
        score += points;
        OnPointsChanged?.Invoke(score);
    }

    void StartPowerMode()
    {
        PowerMode.Activate(LevelProgression.FrightenedDuration);

        foreach (EnemyMovement ghost in FindObjectsByType<EnemyMovement>(
                     FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            ghost.OnPowerModeStarted();

        OnPowerModeStarted?.Invoke();
    }

    void TrySpawnFruit()
    {
        if (totalCollectibles <= 0)
            return;

        float progress = (float)PelletsEaten / totalCollectibles;

        if (!fruit30Spawned && progress >= 0.3f)
        {
            fruit30Spawned = true;
            SpawnFruit();
        }
        else if (!fruit70Spawned && progress >= 0.7f)
        {
            fruit70Spawned = true;
            SpawnFruit();
        }
    }

    void SpawnFruit()
    {
        ProceduralLevelBuilder builder = ProceduralLevelBuilder.Instance;
        if (builder == null)
            return;

        BonusFruit.Spawn(builder.GetFruitSpawnWorld(), builder.GetFruitScale());
    }

    IEnumerator ReadySequence()
    {
        State = GameState.Ready;

        // Espera o popup de tutorial (timeScale 0) fechar antes do READY.
        while (Time.timeScale == 0f)
            yield return null;

        if (!introJinglePlayed && GameAudioManager.Instance != null)
        {
            introJinglePlayed = true;
            GameAudioManager.Instance.PlayReady();
        }

        if (!IsTutorialScene)
        {
            HudBanner.Show($"NÍVEL {LevelProgression.CurrentLevel}", 0.9f);
            yield return new WaitForSeconds(0.9f);
        }

        HudBanner.Show("READY!", readyDuration);
        yield return new WaitForSeconds(readyDuration);

        State = GameState.Playing;
    }

    public void OnPlayerCaught()
    {
        if (State != GameState.Playing)
            return;

        StartCoroutine(DeathSequence());
    }

    IEnumerator DeathSequence()
    {
        State = GameState.Dying;
        PowerMode.Reset();
        CameraShake.Shake(0.18f, 0.35f);

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PauseMusic();

        // Hit-stop: tudo congelado por um instante dramático.
        yield return new WaitForSeconds(deathFreezeDuration);

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayDeath();

        yield return PlayDeathAnimation();

        Lives--;
        OnLivesChanged?.Invoke(Lives);

        if (Lives > 0)
        {
            RespawnActors();
            StartCoroutine(ReadySequence());
        }
        else
        {
            State = GameState.GameOver;

            if (GameOverManager.instance == null)
                GameOverManager.instance = FindFirstObjectByType<GameOverManager>();

            if (GameOverManager.instance != null)
                GameOverManager.instance.ShowGameOver();
        }
    }

    IEnumerator PlayDeathAnimation()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null)
            yield break;

        Transform playerTransform = playerObject.transform;
        playerScaleBeforeDeath = playerTransform.localScale;
        hasStoredPlayerScale = true;

        float elapsed = 0f;
        while (elapsed < deathSpinDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / deathSpinDuration);
            playerTransform.rotation = Quaternion.Euler(0f, 0f, 720f * t);
            playerTransform.localScale = playerScaleBeforeDeath * (1f - t);
            yield return null;
        }
    }

    void RespawnActors()
    {
        ProceduralLevelBuilder builder = ProceduralLevelBuilder.Instance;

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            Transform playerTransform = playerObject.transform;

            if (hasStoredPlayerScale)
                playerTransform.localScale = playerScaleBeforeDeath;

            if (builder != null)
                playerTransform.position = builder.PlayerSpawnWorld;

            PlayerMovement movement = playerObject.GetComponent<PlayerMovement>();
            if (movement != null)
                movement.ResetForRespawn();

            PlayerStealthVisual stealthVisual = playerObject.GetComponent<PlayerStealthVisual>();
            if (stealthVisual != null)
                stealthVisual.RefreshBaseScale();
        }

        foreach (EnemyMovement ghost in FindObjectsByType<EnemyMovement>(
                     FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            ghost.ResetForRespawn();

        PowerMode.Reset();
    }

    void HandleLevelComplete()
    {
        State = GameState.LevelClear;
        LevelProgression.TrySetHighScore(score);

        if (IsTutorialScene)
            ShowWin();
        else
            StartCoroutine(LevelClearSequence());
    }

    // Níveis infinitos: interstitial e recarrega a cena com seed nova e
    // dificuldade maior, carregando pontos e vidas.
    IEnumerator LevelClearSequence()
    {
        if (GameAudioManager.Instance != null)
        {
            GameAudioManager.Instance.PauseMusic();
            GameAudioManager.Instance.PlayWin();
        }

        HudBanner.Show($"NÍVEL {LevelProgression.CurrentLevel} COMPLETO!");
        yield return new WaitForSeconds(2.2f);

        LevelProgression.CarryToNextLevel(score, Lives);
        TutorialState.skipTutorial = true;
        MazeRuntimeState.RequestNewSeed();

        Coroutine fade = ScreenFader.FadeOut(0.4f);
        if (fade != null)
            yield return fade;

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void ShowWin()
    {
        if (winManager == null)
            winManager = FindFirstObjectByType<WinManager>();

        if (winManager != null)
            winManager.ShowWin();
    }
}
