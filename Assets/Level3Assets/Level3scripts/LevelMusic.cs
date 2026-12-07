using System.Collections;
using UnityEngine;

public class LevelMusic : MonoBehaviour
{
    public AudioClip levelMusic;

    IEnumerator Start()
    {
        yield return null;   
        AudioManager.Instance.PlayMusic(levelMusic);
    }
}


