using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HideoutUI : MonoBehaviour
{
    public GameObject dialogue, cooking, panItem, pancakeItem, bossBar;
    public TMP_Text speaker, speech, objective, prompt, toast, candles, bossHint, cookingStep;
    public Button continueButton, eatButton;
    public Slider cookBar, bossHealth;
    public Image[] hearts;
    public Image curtain;

    private string[] lines;
    private int current;
    private float characters;
    private float toastUntil;
    public bool IsTalking => dialogue.activeSelf;

    public void Talk(string[] pages)
    {
        lines = pages;
        current = 0;
        characters = 0;
        speech.text = lines[0];
        speech.maxVisibleCharacters = 0;
        dialogue.SetActive(true);
        EventSystem.current.SetSelectedGameObject(continueButton.gameObject);
    }

    public void Continue()
    {
        if (!IsTalking) return;
        if (speech.maxVisibleCharacters < lines[current].Length)
        {
            speech.maxVisibleCharacters = lines[current].Length;
            characters = lines[current].Length;
            return;
        }

        current++;
        if (current == lines.Length)
        {
            EventSystem.current.SetSelectedGameObject(null);
            dialogue.SetActive(false);
            return;
        }
        characters = 0;
        speech.text = lines[current];
        speech.maxVisibleCharacters = 0;
    }

    public void Notify(string text)
    {
        toast.text = text;
        toast.gameObject.SetActive(true);
        toastUntil = Time.unscaledTime + 3.5f;
    }

    public void Refresh(int health, int maximum, bool pan, bool pancakes)
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            float fill = Mathf.Clamp01(health * (float)hearts.Length / maximum - i);
            hearts[i].fillAmount = Mathf.MoveTowards(hearts[i].fillAmount, fill, Time.unscaledDeltaTime * 3);
        }
        panItem.SetActive(pan);
        pancakeItem.SetActive(pancakes);
        eatButton.interactable = health < maximum;
    }

    public IEnumerator Fade(float alpha, float seconds)
    {
        Color color = curtain.color;
        float from = color.a;
        for (float time = 0; time < seconds; time += Time.unscaledDeltaTime)
        {
            color.a = Mathf.Lerp(from, alpha, time / seconds);
            curtain.color = color;
            yield return null;
        }
        color.a = alpha;
        curtain.color = color;
    }

    private void Update()
    {
        if (IsTalking && speech.maxVisibleCharacters < lines[current].Length)
        {
            characters += Time.unscaledDeltaTime * 43;
            speech.maxVisibleCharacters = (int)characters;
        }
        if (toast.gameObject.activeSelf && Time.unscaledTime >= toastUntil)
            toast.gameObject.SetActive(false);
    }
}
