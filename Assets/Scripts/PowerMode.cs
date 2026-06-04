using UnityEngine;

// Super modo: ativado ao comer um power pellet. Fantasmas ficam assustados
// (azuis, fogem, comíveis em cadeia de pontos). Substitui o antigo stealth.
public static class PowerMode
{
    public const float EndingWarningSeconds = 3f;

    static float endTime;
    static int ghostChain;

    public static bool IsActive => Time.time < endTime;

    public static float RemainingSeconds =>
        IsActive ? Mathf.Max(0f, endTime - Time.time) : 0f;

    public static float Duration { get; private set; } = 10f;

    public static bool IsEnding => IsActive && RemainingSeconds <= EndingWarningSeconds;

    public static void Activate(float duration)
    {
        endTime = Time.time + duration;
        Duration = Mathf.Max(0.01f, duration);
        ghostChain = 0;
    }

    // Cadeia clássica: 200, 400, 800, 1600.
    public static int NextGhostPoints()
    {
        int points = 200 << Mathf.Min(ghostChain, 3);
        ghostChain++;
        return points;
    }

    public static void Reset()
    {
        endTime = 0f;
        ghostChain = 0;
    }
}
