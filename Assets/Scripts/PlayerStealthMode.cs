using UnityEngine;

public static class PlayerStealthMode
{
    public const int PelletsPerActivation = 40;
    public const float DurationSeconds = 10f;

    static float stealthEndTime;

    public static bool IsActive => Time.time < stealthEndTime;

    public static float RemainingSeconds =>
        IsActive ? Mathf.Max(0f, stealthEndTime - Time.time) : 0f;

    public static void Activate(float duration = DurationSeconds)
    {
        stealthEndTime = Time.time + duration;
    }

    public static bool ShouldActivateAtScore(int score)
    {
        return score > 0 && score % PelletsPerActivation == 0;
    }

    public static void Reset()
    {
        stealthEndTime = 0f;
    }
}
