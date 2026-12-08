using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class KitchenCupboard : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Toggle[] ingredients;
    [SerializeField] private Toggle salt, pepper, butter;
    [SerializeField] private Button confirmButton;
    [SerializeField] private TMP_Text feedback;

    public bool IsOpen => panel && panel.activeSelf;
    public event Action Accepted;
    public event Action Closed;

    public void Open()
    {
        foreach (Toggle ingredient in ingredients)
            ingredient.SetIsOnWithoutNotify(false);

        panel.SetActive(true);
        RefreshSelection();
        EventSystem.current.SetSelectedGameObject(ingredients[0].gameObject);
    }

    public void ReadKeyboard()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            Close();
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            Confirm();
    }

    public void RefreshSelection()
    {
        int selected = 0;
        foreach (Toggle ingredient in ingredients)
        {
            if (ingredient.isOn) selected++;
        }

        foreach (Toggle ingredient in ingredients)
            ingredient.interactable = ingredient.isOn || selected < 3;

        confirmButton.interactable = selected == 3;
        feedback.text = $"{selected} / 3 selected";
    }

    public void Confirm()
    {
        if (!IsOpen || !confirmButton.interactable) return;
        if (!salt.isOn || !pepper.isOn || !butter.isOn)
        {
            feedback.text = "Choose only salt, black pepper, and butter.";
            return;
        }

        Close();
        Accepted?.Invoke();
    }

    public void Close()
    {
        if (!IsOpen) return;
        EventSystem.current.SetSelectedGameObject(null);
        panel.SetActive(false);
        Closed?.Invoke();
    }
}

