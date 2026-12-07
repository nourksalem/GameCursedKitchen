using UnityEngine;

// Lab 7 Level1AudioManager: one persistent instance with separate music and sound-effect sources.
// A copy is placed in every scene so each scene can be played on its own; on a restart or scene change the
// newcomer destroys itself, so music never doubles up.
public class Level1AudioManager : MonoBehaviour
{
    //Why static? Bc whole game will have only 1 instance of Level1AudioManager
    public static Level1AudioManager Instance;

    public AudioSource musicSource; //source that plays background music
    public AudioSource sfxSource;   //source that plays sound effects

    public AudioClip levelMusic;    //quiet, mysterious piano + creaks (GDD: Level 1 & 2 music)
    [Range(0f, 1f)] public float musicVolume = 0.35f;

    void Awake()
    {
        //make sure the entire game only has one Audio Manager throughout
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        if (Instance != this) return;
        musicSource.loop = true;
        musicSource.volume = musicVolume;
        if (musicSource.clip != levelMusic || !musicSource.isPlaying) PlayMusic(levelMusic);
    }

    //Public in case another object needs to call for a specific soundtrack to begin playing
    public void PlayMusic(AudioClip clip)
    {
        if (clip == null) return;
        musicSource.clip = clip;
        musicSource.Play();
    }

    //Public in case another object needs a sound effect. PlayOneShot lets short effects overlap.
    public void PlayMusicSFX(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        sfxSource.PlayOneShot(clip, volume);
    }

    /// <summary>Null-safe shortcut used by gameplay scripts.</summary>
    public static void PlaySound(AudioClip clip, float volume = 1f)
    {
        if (Instance != null) Instance.PlayMusicSFX(clip, volume);
    }
}
