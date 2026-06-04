using System;
using System.Collections;
using UnityEngine;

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

    public static event Action<int, int, bool> OnScoreChanged;
    public static event Action<int> OnLivesChanged;

    public const int StartingLives = 3;

    public int score = 0;
    public int totalCollectibles;
    public WinManager winManager;

    [SerializeField] private float readyDuration = 1.6f;
    [SerializeField] private float deathFreezeDuration = 0.45f;
    [SerializeField] private float deathSpinDuration = 1.1f;

    public GameState State { get; private set; } = GameState.Boot;
    public int Lives { get; private set; } = StartingLives;

    private Vector3 playerScaleBeforeDeath;
    private bool hasStoredPlayerScale;

    // Atores (player/fantasmas) só se movem e matam durante Playing.
    public static bool IsGameplayActive =>
        instance == null || instance.State == GameState.Playing;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        GameAudioManager.EnsureExists();
        ScoreHUD.EnsureInFase2();

        RefreshCollectibleCount();

        if (winManager == null)
            winManager = FindFirstObjectByType<WinManager>();

        StartCoroutine(ReadySequence());
    }

    public void RefreshCollectibleCount()
    {
        score = 0;
        PlayerStealthMode.Reset();
        Collectible[] collectibles = FindObjectsByType<Collectible>(
            FindObjectsInactive.Exclude,
            FindObjectsSortMode.None);
        totalCollectibles = collectibles.Length;
        NotifyScoreChanged(false);
    }

    public void AddScore()
    {
        if (State == GameState.Dying || State == GameState.GameOver)
            return;

        score++;

        bool stealthActivated = PlayerStealthMode.ShouldActivateAtScore(score);
        if (stealthActivated)
            PlayerStealthMode.Activate();

        if (SecondaryEnemySpawner.Instance != null)
            SecondaryEnemySpawner.Instance.TrySpawnAtScore(score);

        NotifyScoreChanged(stealthActivated);

        if (score >= totalCollectibles)
            ShowWin();
    }

    void NotifyScoreChanged(bool stealthActivated)
    {
        OnScoreChanged?.Invoke(score, totalCollectibles, stealthActivated);
    }

    IEnumerator ReadySequence()
    {
        State = GameState.Ready;

        // Espera o popup de tutorial (timeScale 0) fechar antes do READY.
        while (Time.timeScale == 0f)
            yield return null;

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
        PlayerStealthMode.Reset();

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

        PlayerStealthMode.Reset();
    }

    void ShowWin()
    {
        if (winManager == null)
            winManager = FindFirstObjectByType<WinManager>();

        if (winManager != null)
            winManager.ShowWin();
    }
}
