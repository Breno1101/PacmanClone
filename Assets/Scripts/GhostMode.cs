// Agendador global de ondas dos fantasmas: alterna scatter (recuam para seus
// cantos) e chase (perseguem). Avançado pelo GameManager apenas durante Playing,
// então mortes/READY não consomem tempo de onda. Após 4 ciclos: chase permanente.
public static class GhostMode
{
    const int CyclesBeforePermanentChase = 4;

    static float elapsed;

    public static void Reset()
    {
        elapsed = 0f;
    }

    public static void Advance(float deltaTime)
    {
        elapsed += deltaTime;
    }

    public static bool IsChase
    {
        get
        {
            float scatter = LevelProgression.ScatterDuration;
            float cycle = scatter + LevelProgression.ChaseDuration;

            if (elapsed >= cycle * CyclesBeforePermanentChase)
                return true;

            return (elapsed % cycle) >= scatter;
        }
    }
}
