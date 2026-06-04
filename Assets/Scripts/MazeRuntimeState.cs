public static class MazeRuntimeState
{
    public static int NextSeed { get; set; }

    public static bool UseNextSeed { get; set; }

    public static void RequestNewSeed()
    {
        UseNextSeed = true;
    }

    public static int ConsumeSeedForGeneration(int fallbackSeed)
    {
        if (!UseNextSeed)
            return fallbackSeed;

        UseNextSeed = false;
        if (NextSeed != 0)
            return NextSeed;

        return System.Environment.TickCount;
    }
}
