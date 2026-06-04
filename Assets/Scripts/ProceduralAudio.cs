using UnityEngine;

public static class ProceduralAudio
{
    const int SampleRate = 44100;

    public static AudioClip CreateCollectClip()
    {
        return BuildClip("collect", Concat(
            Tone(880f, 0.04f, 0.35f),
            Tone(1320f, 0.03f, 0.2f)));
    }

    public static AudioClip CreateDeathClip()
    {
        return BuildClip("death", Sweep(440f, 80f, 0.45f, 0.4f));
    }

    public static AudioClip CreateWinClip()
    {
        return BuildClip("win", Concat(
            Tone(523f, 0.1f, 0.3f),
            Tone(659f, 0.1f, 0.3f),
            Tone(784f, 0.1f, 0.3f),
            Tone(1047f, 0.28f, 0.35f)));
    }

    public static AudioClip CreateStealthClip()
    {
        return BuildClip("stealth", Concat(
            Tone(440f, 0.07f, 0.22f),
            Tone(880f, 0.12f, 0.28f),
            Tone(1760f, 0.1f, 0.2f)));
    }

    public static AudioClip CreateGhostEatenClip()
    {
        return BuildClip("ghost_eaten", Concat(
            Sweep(1200f, 400f, 0.12f, 0.3f),
            Tone(1568f, 0.1f, 0.3f)));
    }

    public static AudioClip CreateFruitClip()
    {
        return BuildClip("fruit", Concat(
            Tone(660f, 0.07f, 0.3f),
            Tone(990f, 0.12f, 0.32f)));
    }

    public static AudioClip CreateReadyJingleClip()
    {
        return BuildClip("ready", Concat(
            Tone(392f, 0.09f, 0.28f),
            Tone(523f, 0.09f, 0.28f),
            Tone(659f, 0.09f, 0.28f),
            Tone(784f, 0.2f, 0.32f)));
    }

    // Sirene em loop: frequência sobe e desce em triângulo, fase contínua
    // (sem cliques no meio) e bordas suavizadas para o loop.
    public static AudioClip CreateSirenLoopClip()
    {
        return BuildClip("siren", SirenWave(280f, 460f, 0.7f, 0.16f));
    }

    public static AudioClip CreateFrightenedLoopClip()
    {
        return BuildClip("frightened", SirenWave(180f, 340f, 0.3f, 0.15f));
    }

    static float[] SirenWave(float lowHz, float highHz, float duration, float volume)
    {
        int count = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
        float[] data = new float[count];
        double phase = 0.0;
        int edgeSamples = Mathf.RoundToInt(SampleRate * 0.005f);

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            float triangle = t < 0.5f ? t * 2f : (1f - t) * 2f;
            float freq = Mathf.Lerp(lowHz, highHz, triangle);
            phase += 2.0 * Mathf.PI * freq / SampleRate;

            float edgeIn = Mathf.Clamp01(i / (float)edgeSamples);
            float edgeOut = Mathf.Clamp01((count - i) / (float)edgeSamples);
            data[i] = (float)System.Math.Sin(phase) * volume * edgeIn * edgeOut;
        }

        return data;
    }

    public static AudioClip CreateMusicLoopClip()
    {
        float[] notes = { 262f, 330f, 392f, 523f, 392f, 330f };
        float noteLen = 0.22f;
        float gap = 0.02f;
        int samplesPerNote = Mathf.RoundToInt(SampleRate * noteLen);
        int gapSamples = Mathf.RoundToInt(SampleRate * gap);
        int total = (samplesPerNote + gapSamples) * notes.Length;
        float[] data = new float[total];
        int index = 0;

        foreach (float freq in notes)
        {
            float[] note = Tone(freq, noteLen, 0.12f);
            for (int i = 0; i < note.Length; i++)
                data[index++] = note[i];

            for (int i = 0; i < gapSamples; i++)
                data[index++] = 0f;
        }

        return BuildClip("music", data);
    }

    static float[] Concat(params float[][] parts)
    {
        int length = 0;
        foreach (float[] part in parts)
            length += part.Length;

        float[] result = new float[length];
        int index = 0;
        foreach (float[] part in parts)
        {
            for (int i = 0; i < part.Length; i++)
                result[index++] = part[i];
        }

        return result;
    }

    static float[] Tone(float frequency, float duration, float volume)
    {
        int count = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
        float[] data = new float[count];

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)SampleRate;
            float attack = Mathf.Clamp01(i / (SampleRate * 0.01f));
            float release = Mathf.Clamp01((count - i) / (SampleRate * 0.05f));
            float envelope = attack * release;
            data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * volume * envelope;
        }

        return data;
    }

    static float[] Sweep(float fromHz, float toHz, float duration, float volume)
    {
        int count = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
        float[] data = new float[count];

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            float freq = Mathf.Lerp(fromHz, toHz, t);
            float envelope = (1f - t) * volume;
            data[i] = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)SampleRate)) * envelope;
        }

        return data;
    }

    static AudioClip BuildClip(string name, float[] data)
    {
        for (int i = 0; i < data.Length; i++)
            data[i] = Mathf.Clamp(data[i], -1f, 1f);

        AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
