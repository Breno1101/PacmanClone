using UnityEngine;
using UnityEngine.SceneManagement;

public class GameAudioManager : MonoBehaviour
{
    public static GameAudioManager Instance { get; private set; }

    [SerializeField] [Range(0f, 1f)] private float musicVolume = 0.35f;
    [SerializeField] [Range(0f, 1f)] private float sfxVolume = 0.7f;

    AudioSource musicSource;
    AudioSource sfxSource;

    AudioClip collectClip;
    AudioClip deathClip;
    AudioClip winClip;
    AudioClip powerClip;
    AudioClip ghostEatenClip;
    AudioClip fruitClip;
    AudioClip musicClip;

    static bool gameplayScenesOnly = true;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.volume = musicVolume;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.volume = sfxVolume;

        LoadClips();
        SceneManager.sceneLoaded += OnSceneLoaded;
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

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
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
        musicClip = LoadClip("Audio/music_loop", ProceduralAudio.CreateMusicLoopClip);
    }

    static AudioClip LoadClip(string resourcePath, System.Func<AudioClip> fallback)
    {
        AudioClip clip = Resources.Load<AudioClip>(resourcePath);
        return clip != null ? clip : fallback();
    }

    void TryStartMusicForCurrentScene()
    {
        string sceneName = SceneManager.GetActiveScene().name;

        if (gameplayScenesOnly && sceneName != "Fase1" && sceneName != "Fase2")
        {
            if (musicSource.isPlaying)
                musicSource.Stop();
            return;
        }

        if (musicClip == null || musicSource == null)
            return;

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

    public void ResumeMusic()
    {
        if (musicSource != null && musicClip != null && !musicSource.isPlaying)
            musicSource.Play();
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
