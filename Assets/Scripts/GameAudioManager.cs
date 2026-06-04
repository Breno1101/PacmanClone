using UnityEngine;
using UnityEngine.SceneManagement;

public class GameAudioManager : MonoBehaviour
{
    public static GameAudioManager Instance { get; private set; }

    const string MusicVolumeKey = "PacmanClone.MusicVolume";
    const string SfxVolumeKey = "PacmanClone.SfxVolume";

    [SerializeField] [Range(0f, 1f)] private float musicVolume = 0.35f;
    [SerializeField] [Range(0f, 1f)] private float sfxVolume = 0.7f;

    AudioSource musicSource;
    AudioSource sfxSource;
    AudioSource sirenSource;
    AudioSource frightenedSource;

    AudioClip collectClip;
    AudioClip deathClip;
    AudioClip winClip;
    AudioClip powerClip;
    AudioClip ghostEatenClip;
    AudioClip fruitClip;
    AudioClip readyClip;
    AudioClip musicClip;
    AudioClip sirenClip;
    AudioClip frightenedClip;

    bool musicSuppressed;

    public float MusicVolume
    {
        get => musicVolume;
        set
        {
            musicVolume = Mathf.Clamp01(value);
            if (musicSource != null)
                musicSource.volume = musicVolume;
            PlayerPrefs.SetFloat(MusicVolumeKey, musicVolume);
        }
    }

    public float SfxVolume
    {
        get => sfxVolume;
        set
        {
            sfxVolume = Mathf.Clamp01(value);
            ApplySfxVolumes();
            PlayerPrefs.SetFloat(SfxVolumeKey, sfxVolume);
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        musicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, musicVolume);
        sfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, sfxVolume);

        musicSource = CreateSource(loop: true);
        sfxSource = CreateSource(loop: false);
        sirenSource = CreateSource(loop: true);
        frightenedSource = CreateSource(loop: true);

        musicSource.volume = musicVolume;
        ApplySfxVolumes();

        LoadClips();
        sirenSource.clip = sirenClip;
        frightenedSource.clip = frightenedClip;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    AudioSource CreateSource(bool loop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.loop = loop;
        source.playOnAwake = false;
        return source;
    }

    void ApplySfxVolumes()
    {
        if (sfxSource != null)
            sfxSource.volume = sfxVolume;
        if (sirenSource != null)
            sirenSource.volume = sfxVolume * 0.5f;
        if (frightenedSource != null)
            frightenedSource.volume = sfxVolume * 0.5f;
    }

    void OnDestroy()
    {
        GameManager.OnPelletEaten -= PlayCollect;
        GameManager.OnPowerModeStarted -= PlayPower;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this)
            Instance = null;
    }

    void Start()
    {
        GameManager.OnPelletEaten += PlayCollect;
        GameManager.OnPowerModeStarted += PlayPower;
        TryStartMusicForCurrentScene();
    }

    void Update()
    {
        UpdateGameplayLoops();
    }

    // Sirene durante o jogo (pitch sobe conforme o labirinto esvazia);
    // tema próprio durante o super modo.
    void UpdateGameplayLoops()
    {
        GameManager manager = GameManager.instance;
        bool gameplay = manager != null
            && manager.State == GameState.Playing
            && Time.timeScale > 0f;

        bool frightened = gameplay && PowerMode.IsActive;
        bool siren = gameplay && !frightened;

        SetLoopActive(sirenSource, siren);
        SetLoopActive(frightenedSource, frightened);

        if (siren && manager.totalCollectibles > 0)
        {
            float progress = manager.PelletsEaten / (float)manager.totalCollectibles;
            sirenSource.pitch = 0.9f + 0.5f * progress;
        }
    }

    static void SetLoopActive(AudioSource source, bool active)
    {
        if (source == null || source.clip == null)
            return;

        if (active && !source.isPlaying)
            source.Play();
        else if (!active && source.isPlaying)
            source.Stop();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        musicSuppressed = false;
        TryStartMusicForCurrentScene();
    }

    void LoadClips()
    {
        collectClip = LoadClip("Audio/collect", ProceduralAudio.CreateCollectClip);
        deathClip = LoadClip("Audio/death", ProceduralAudio.CreateDeathClip);
        winClip = LoadClip("Audio/win", ProceduralAudio.CreateWinClip);
        powerClip = LoadClip("Audio/stealth", ProceduralAudio.CreateStealthClip);
        ghostEatenClip = LoadClip("Audio/ghost_eaten", ProceduralAudio.CreateGhostEatenClip);
        fruitClip = LoadClip("Audio/fruit", ProceduralAudio.CreateFruitClip);
        readyClip = LoadClip("Audio/ready", ProceduralAudio.CreateReadyJingleClip);
        musicClip = LoadClip("Audio/music_loop", ProceduralAudio.CreateMusicLoopClip);
        sirenClip = LoadClip("Audio/siren", ProceduralAudio.CreateSirenLoopClip);
        frightenedClip = LoadClip("Audio/frightened", ProceduralAudio.CreateFrightenedLoopClip);
    }

    static AudioClip LoadClip(string resourcePath, System.Func<AudioClip> fallback)
    {
        AudioClip clip = Resources.Load<AudioClip>(resourcePath);
        return clip != null ? clip : fallback();
    }

    static bool IsGameplayScene(string sceneName)
    {
        return sceneName == "Fase1" || sceneName == "Fase2";
    }

    // Música só no menu — durante o jogo a ambiência é a sirene (como no arcade).
    void TryStartMusicForCurrentScene()
    {
        if (musicClip == null || musicSource == null)
            return;

        string sceneName = SceneManager.GetActiveScene().name;

        if (IsGameplayScene(sceneName) || musicSuppressed)
        {
            if (musicSource.isPlaying)
                musicSource.Stop();
            return;
        }

        if (musicSource.clip != musicClip)
            musicSource.clip = musicClip;

        if (!musicSource.isPlaying)
            musicSource.Play();
    }

    public void PlayCollect()
    {
        PlaySfx(collectClip, 0.95f + Random.Range(-0.05f, 0.05f));
    }

    public void PauseMusic()
    {
        musicSuppressed = true;

        if (musicSource != null && musicSource.isPlaying)
            musicSource.Pause();
    }

    public void PlayDeath()
    {
        PauseMusic();
        PlaySfx(deathClip);
    }

    public void PlayWin()
    {
        PlaySfx(winClip);
    }

    public void PlayPower()
    {
        PlaySfx(powerClip);
    }

    public void PlayGhostEaten()
    {
        PlaySfx(ghostEatenClip);
    }

    public void PlayFruit()
    {
        PlaySfx(fruitClip);
    }

    public void PlayReady()
    {
        PlaySfx(readyClip);
    }

    public void ResumeMusic()
    {
        musicSuppressed = false;
        TryStartMusicForCurrentScene();
    }

    void PlaySfx(AudioClip clip, float pitch = 1f)
    {
        if (clip == null || sfxSource == null)
            return;

        sfxSource.pitch = pitch;
        sfxSource.PlayOneShot(clip);
    }

    public static void EnsureExists()
    {
        if (Instance != null)
            return;

        GameObject audioObject = new GameObject("GameAudioManager");
        audioObject.AddComponent<GameAudioManager>();
    }
}
