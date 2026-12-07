using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PuzzleStone : MonoBehaviour
{
    public KeyCode Interact;
    public int stoneNumber;
    public PuzzleManager puzzleManager;
    public GameObject ePrompt;

    private SpriteRenderer sr;
    private bool playerInRange = false;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();

        if (ePrompt != null)
        {
            ePrompt.SetActive(false);
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(Interact) && playerInRange)
        {
            puzzleManager.PressStone(this);
        }
    }

    public void LightUp()
    {
        sr.color = new Color(1f, 0.85f, 0.3f);
    }

    public void ResetStone()
    {
        sr.color = Color.white;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            playerInRange = true;

            if (ePrompt != null)
            {
                ePrompt.SetActive(true);
            }
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            playerInRange = false;

            if (ePrompt != null)
            {
                ePrompt.SetActive(false);
            }
        }
    }
}