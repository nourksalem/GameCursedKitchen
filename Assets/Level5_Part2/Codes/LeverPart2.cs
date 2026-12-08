using UnityEngine;

public class LeverPart2 : MonoBehaviour
{
    public bool isUp = false;
    public Sprite upSprite;
    public Sprite downSprite;
    public KeyCode useKey = KeyCode.E;

    public AudioClip leverSound;      // click when it goes up or down

    private bool playerNear = false;
    private SpriteRenderer sr;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        UpdateSprite();
    }

    void Update()
    {
        if (playerNear == true && Input.GetKeyDown(useKey))
        {
            isUp = !isUp;
            UpdateSprite();
            PlaySound(leverSound);
        }
    }

    void UpdateSprite()
    {
        if (isUp == true)
        {
            sr.sprite = upSprite;
        }
        else
        {
            sr.sprite = downSprite;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerNear = true;
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerNear = false;
        }
    }

    void PlaySound(AudioClip clip)
    {
        if (clip != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMusicSFX(clip);
        }
    }
}