using UnityEngine;

// Nível atual (sobrevive a reload de cena por ser estático) e parâmetros de
// dificuldade derivados dele. High score persistido em PlayerPrefs.
public static class LevelProgression
{
    const string HighScoreKey = "PacmanClone.HighScore";

    public static int CurrentLevel { get; private set; } = 1;

    // Pontos/vidas carregados de um nível para o próximo (a cena recarrega).
    public static int CarriedScore { get; private set; }
    public static int CarriedLives { get; private set; } = 3;

    public static void BeginRun()
    {
        CurrentLevel = 1;
        CarriedScore = 0;
        CarriedLives = 3;
    }

    public static void CarryToNextLevel(int score, int lives)
    {
        CarriedScore = score;
        CarriedLives = lives;
        CurrentLevel++;
    }

    // 0 no nível 1 → 1 no nível 7+.
    static float DifficultyT => Mathf.Clamp01((CurrentLevel - 1) / 6f);

    public static float GhostSpeedMultiplier => Mathf.Lerp(1f, 1.45f, DifficultyT);
    public static float FrightenedDuration => Mathf.Lerp(10f, 4f, DifficultyT);
    public static float ScatterDuration => Mathf.Lerp(6f, 2.5f, DifficultyT);
    public static float ChaseDuration => Mathf.Lerp(18f, 30f, DifficultyT);
    public static float FrightenedSpeedMultiplier => 0.55f;
    public static float EatenSpeedMultiplier => 1.9f;

    public static int GhostCount(bool isTutorial)
    {
        if (isTutorial)
            return 1;

        return Mathf.Min(2 + (CurrentLevel - 1), 4);
    }

    public static int FruitPoints => 100 * CurrentLevel;

    public static int LoadHighScore()
    {
        return PlayerPrefs.GetInt(HighScoreKey, 0);
    }

    public static bool TrySetHighScore(int score)
    {
        if (score <= LoadHighScore())
            return false;

        PlayerPrefs.SetInt(HighScoreKey, score);
        PlayerPrefs.Save();
        return true;
    }
}
