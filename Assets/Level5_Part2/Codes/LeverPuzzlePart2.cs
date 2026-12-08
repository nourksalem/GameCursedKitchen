using UnityEngine;

// Put this on the LeverPuzzle object. When the 3 levers match the answer, the key appears.
public class LeverPuzzlePart2 : MonoBehaviour
{
    public LeverPart2 lever1;
    public LeverPart2 lever2;
    public LeverPart2 lever3;

    // the right answer (ticked = up). Same as the hint note: up, down, up
    public bool answer1 = true;
    public bool answer2 = false;
    public bool answer3 = true;

    public GameObject key;           // hidden until the puzzle is solved

    public GameObject hintMessage;   // "look at the note..." message on screen
    public float hintTime = 5f;      // seconds the message stays
    private float hintTimer = 0f;
    private bool solved = false;

    void Start()
    {
        if (key != null)
        {
            key.SetActive(false);
        }

        // the puzzle just appeared (the chef died): show the hint
        if (hintMessage != null)
        {
            hintMessage.SetActive(true);
        }
    }

    void Update()
    {
        // hide the hint after a few seconds
        if (hintMessage != null && hintMessage.activeSelf == true)
        {
            hintTimer = hintTimer + Time.deltaTime;
            if (hintTimer >= hintTime)
            {
                hintMessage.SetActive(false);
            }
        }

        if (solved == true)
        {
            return;
        }

        if (lever1.isUp == answer1 && lever2.isUp == answer2 && lever3.isUp == answer3)
        {
            solved = true;
            key.SetActive(true);
            Debug.Log("Puzzle solved! The key appeared.");
        }
    }
}
