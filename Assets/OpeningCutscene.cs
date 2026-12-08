using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class OpeningCutscene : MonoBehaviour
{
    public Transform shadow;
    public GameObject dialogueBox;
    public TextMeshProUGUI textDisplay;
    public Image fadeImage;

    public float walkSpeed = 2f;
    public float shadowSpeed = 5f;
    public float typingSpeed = 0.04f;

    private Animator anim;
    private SpriteRenderer sr;

    void Start()
    {
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();

        dialogueBox.SetActive(false);
        shadow.gameObject.SetActive(false);

        StartCoroutine(PlayCutscene());
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SceneManager.LoadScene(2);
        }
    }

    public IEnumerator PlayCutscene()
    {
        yield return StartCoroutine(Fade(1f, 0f));

        yield return StartCoroutine(WalkTo(-3f));
        yield return StartCoroutine(TypeDialogue("Mina: Grandpa's restaurant... why does it feel so strange tonight?"));

        shadow.gameObject.SetActive(true);
        yield return StartCoroutine(MoveShadowTo(-7.5f));

        yield return StartCoroutine(WalkTo(-5.5f));
        shadow.gameObject.SetActive(false);
        yield return StartCoroutine(TypeDialogue("Mina: Who's there?! ...It's gone."));

        yield return StartCoroutine(WalkTo(2.5f));
        yield return StartCoroutine(TypeDialogue("Mina: The ingredients for my special order... they're all gone!"));
        yield return StartCoroutine(TypeDialogue("Mina: Something is very wrong... this restaurant has been cursed!"));

        yield return StartCoroutine(Fade(0f, 1f));
        SceneManager.LoadScene(2);
    }

    public IEnumerator WalkTo(float targetX)
    {
        Vector3 target = new Vector3(targetX, transform.position.y, transform.position.z);

        sr.flipX = targetX < transform.position.x;
        anim.SetFloat("Speed", walkSpeed);

        while (transform.position != target)
        {
            transform.position = Vector3.MoveTowards(transform.position, target, walkSpeed * Time.deltaTime);
            yield return null;
        }

        anim.SetFloat("Speed", 0f);
    }

    public IEnumerator MoveShadowTo(float targetX)
    {
        Vector3 target = new Vector3(targetX, shadow.position.y, shadow.position.z);

        while (shadow.position != target)
        {
            shadow.position = Vector3.MoveTowards(shadow.position, target, shadowSpeed * Time.deltaTime);
            yield return null;
        }
    }

    public IEnumerator TypeDialogue(string sentence)
    {
        dialogueBox.SetActive(true);
        textDisplay.text = "";

        foreach (char letter in sentence.ToCharArray())
        {
            textDisplay.text += letter;
            yield return new WaitForSeconds(typingSpeed);
        }

        yield return new WaitForSeconds(2f);
        dialogueBox.SetActive(false);
    }

    public IEnumerator Fade(float from, float to)
    {
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime;
            fadeImage.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t));
            yield return null;
        }
    }
}
