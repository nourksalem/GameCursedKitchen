using UnityEngine;

public class KitchenMusic : MonoBehaviour
{
    public AudioSource ambience;
    public AudioSource battle;
    public AudioSource victory;

    [Range(0, 1)] public float ambienceVolume = .27f;
    [Range(0, 1)] public float battleVolume = .22f;
    [Range(0, 1)] public float victoryVolume = .28f;

    private bool fighting;
    private bool fadingOut;
    private AudioSource gardenMusic;
    private AudioSource restaurantMusic;
    private bool gardenWasMuted;
    private bool restaurantWasMuted;

    private void Start()
    {
        // The shared music players can carry over from past scenes.
        if (AudioManager.Instance) gardenMusic = AudioManager.Instance.musicSource;
        if (Level1AudioManager.Instance) restaurantMusic = Level1AudioManager.Instance.musicSource;
        if (gardenMusic)
        {
            gardenWasMuted = gardenMusic.mute;
            gardenMusic.mute = true;
        }
        if (restaurantMusic && restaurantMusic != gardenMusic)
        {
            restaurantWasMuted = restaurantMusic.mute;
            restaurantMusic.mute = true;
        }

        ambience.volume = 0;
        ambience.Play();
        battle.volume = 0;
    }

    private void Update()
    {
        float roomVolume = fadingOut ? 0 : ambienceVolume;
        if (fighting || victory.isPlaying) roomVolume *= .10f;

        ambience.volume = Mathf.MoveTowards(ambience.volume, roomVolume, Time.unscaledDeltaTime * .65f);
        battle.volume = Mathf.MoveTowards(battle.volume, fighting ? battleVolume : 0, Time.unscaledDeltaTime * 1.35f);
        if (!fighting && battle.isPlaying && battle.volume == 0) battle.Stop();
        if (fadingOut && ambience.isPlaying && ambience.volume == 0) ambience.Stop();
        if (fadingOut)
            victory.volume = Mathf.MoveTowards(victory.volume, 0, Time.unscaledDeltaTime * 1.4f);
    }

    public void StartFight()
    {
        if (fighting || fadingOut) return;

        fighting = true;
        battle.Play();
    }

    public void WinFight()
    {
        if (!fighting || fadingOut) return;

        fighting = false;
        victory.volume = victoryVolume;
        victory.Play();
    }

    public void FadeOut()
    {
        fighting = false;
        fadingOut = true;
    }

    private void OnDestroy()
    {
        if (gardenMusic) gardenMusic.mute = gardenWasMuted;
        if (restaurantMusic && restaurantMusic != gardenMusic) restaurantMusic.mute = restaurantWasMuted;
    }
}
