using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PuzzleManager : MonoBehaviour
{
    public PuzzleStone[] stones;
    public GameObject thornsAroundHerb;
    public AudioClip correctSound;
    public AudioClip wrongSound;
    public float fadeTime = 2f;
    public Sprite[] vanishFrames;

    private int nextStone = 1;
    private bool solved = false;

    public void PressStone(PuzzleStone stone)
    {
        if (solved == true || stone.stoneNumber < nextStone)
        {
            return;
        }

        if (stone.stoneNumber == nextStone)
        {
            stone.LightUp();
            nextStone++;

            if (correctSound != null)
            {
                AudioManager.Instance.PlayMusicSFX(correctSound);
            }

            if (nextStone > stones.Length)
            {
                solved = true;
                StartCoroutine(FadeThorns());
            }
        }
        else
        {
            foreach (PuzzleStone s in stones)
            {
                s.ResetStone();
            }

            nextStone = 1;

            if (wrongSound != null)
            {
                AudioManager.Instance.PlayMusicSFX(wrongSound);
            }
        }
    }
IEnumerator FadeThorns()
{
    SpriteRenderer thornsSR = thornsAroundHerb.GetComponent<SpriteRenderer>();
    float step = fadeTime / vanishFrames.Length;

    foreach (Sprite frame in vanishFrames)
    {
        thornsSR.sprite = frame;
        yield return new WaitForSeconds(step);
    }

    float timer = 0f;

    while (timer < 0.5f)
    {
        timer = timer + Time.deltaTime;
        thornsSR.color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, 0f, timer / 0.5f));
        yield return null;
    }

    thornsAroundHerb.SetActive(false);
}
}