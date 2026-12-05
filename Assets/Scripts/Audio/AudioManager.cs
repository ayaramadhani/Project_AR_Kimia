using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Mixer")]
    [SerializeField] private AudioMixer mixer;

    [Header("Music")]
    [SerializeField] private AudioClip musicMainMenu;
    [SerializeField] private AudioClip musicARScene;
    [SerializeField] private AudioClip musicQuizScene;

    [Header("SFX")]
    [SerializeField] private AudioClip sfxAccept;
    [SerializeField] private AudioClip sfxCancel;
    [SerializeField] private AudioClip sfxDrag;
    [SerializeField] private AudioClip sfxDrop;
    [SerializeField] private AudioClip sfxGabungkan;
    [SerializeField] private AudioClip sfxPopUp;
    [SerializeField] private AudioClip sfxSelect;

    // Nama parameter di Audio Mixer (Exposed Parameters)
    private const string MIXER_MUSIC = "MusicVolume";
    private const string MIXER_SFX   = "SFXVolume";

    // Key PlayerPrefs (sama dengan SettingsController)
    private const string PREF_MUSIC = "MusicVolume";
    private const string PREF_SFX   = "SoundVolume";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        // Terapkan volume tersimpan (skala 0-100, default 100)
        SetMusicVolume(PlayerPrefs.GetFloat(PREF_MUSIC, 100f));
        SetSFXVolume(PlayerPrefs.GetFloat(PREF_SFX, 100f));
        PlayMusicForScene(SceneManager.GetActiveScene().name);
    }

    // ---------- VOLUME (nilai 0 - 100) ----------
    // Hanya menerapkan ke mixer. Penyimpanan ke PlayerPrefs
    // tetap dilakukan oleh SettingsController.
    public void SetMusicVolume(float value100)
    {
        if (mixer != null)
            mixer.SetFloat(MIXER_MUSIC, ToDecibel(value100 / 100f));
    }

    public void SetSFXVolume(float value100)
    {
        if (mixer != null)
            mixer.SetFloat(MIXER_SFX, ToDecibel(value100 / 100f));
    }

    private float ToDecibel(float value01)
    {
        return Mathf.Log10(Mathf.Clamp(value01, 0.0001f, 1f)) * 20f;
    }

    // ---------- MUSIK ----------
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayMusicForScene(scene.name);
    }

    private void PlayMusicForScene(string sceneName)
    {
        // GANTI nama scene sesuai nama scene di project kalian
        if (musicSource == null) return;
        AudioClip target = null;
        switch (sceneName)
        {
            case "MainMenu":  target = musicMainMenu;  break;
            case "GameMode":  target = musicMainMenu;  break;
            case "ARScene":   target = musicARScene;   break;
            case "QuizScene": target = musicQuizScene; break;
        }
        if (target == null) return;
        if (musicSource.clip == target && musicSource.isPlaying) return;

        musicSource.clip = target;
        musicSource.Play();
    }

    // ---------- SFX ----------
    public void PlayAccept()    => Play(sfxAccept);
    public void PlayCancel()    => Play(sfxCancel);
    public void PlayDrag()      => Play(sfxDrag);
    public void PlayDrop()      => Play(sfxDrop);
    public void PlayGabungkan() => Play(sfxGabungkan);
    public void PlayPopUp()     => Play(sfxPopUp);
    public void PlaySelect()    => Play(sfxSelect);

    private void Play(AudioClip clip)
    {
        if (clip != null && sfxSource != null) sfxSource.PlayOneShot(clip);
    }
}