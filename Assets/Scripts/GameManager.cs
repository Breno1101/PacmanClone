using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    public static event Action<int, int, bool> OnScoreChanged;

    public int score = 0;
    public int totalCollectibles;
    public WinManager winManager;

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

    void ShowWin()
    {
        if (winManager == null)
            winManager = FindFirstObjectByType<WinManager>();

        if (winManager != null)
            winManager.ShowWin();
    }
}
