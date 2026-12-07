using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OpenGate : MonoBehaviour
{
    public Sprite[] openGate;
    public SpriteRenderer gateSR;
    public Collider2D gateWall;
    public float frameTime = 0.15f;
    public AudioClip openSound;

    private bool opened = false;

    IEnumerator GateOpening()
    {
        if (openSound != null)
        {
            AudioManager.Instance.PlayMusicSFX(openSound);
        }

        foreach (Sprite frame in openGate)
        {
            gateSR.sprite = frame;
            yield return new WaitForSeconds(frameTime);
        }

        gateWall.enabled = false;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player" && opened == false && Inventory.bucketFull == true)
        {
            opened = true;
            StartCoroutine(GateOpening());
        }
    }
}