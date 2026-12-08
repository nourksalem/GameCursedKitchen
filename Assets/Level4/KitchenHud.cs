using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class KitchenHud : MonoBehaviour
{
    [SerializeField] private MagicalKitchen kitchen;
    [SerializeField] private GameObject content;
    [SerializeField] private TextMeshProUGUI livesText, objectiveText, feedbackText, interactionText, controlsText;
    [SerializeField] private Image[] heartFills;
    [SerializeField] private Image saltSlot, pepperSlot, butterSlot, eggSlot, dishSlot, panSlot, bucketSlot;

    private void LateUpdate()
    {
        if (!kitchen) return;

        bool visible = !kitchen.IsCupboardOpen;
        if (content.activeSelf != visible) content.SetActive(visible);
        if (!visible) return;

        for (int index = 0; index < heartFills.Length; index++)
            heartFills[index].fillAmount = Mathf.Clamp01((kitchen.Health - index * 2) / 2f);

        SetText(livesText, $"Lives  ×{kitchen.Lives}");
        SetText(objectiveText, kitchen.Objective());
        SetText(feedbackText, kitchen.HudFeedback);
        SetText(interactionText, kitchen.Prompt());
        controlsText.enabled = kitchen.IsPlayingRun;

        SetSlot(saltSlot, kitchen.CollectedSalt);
        SetSlot(pepperSlot, kitchen.CollectedPepper);
        SetSlot(butterSlot, kitchen.CollectedButter);
        SetSlot(eggSlot, kitchen.CollectedEggs);
        SetSlot(dishSlot, kitchen.CookedDish);
        SetSlot(panSlot, kitchen.CollectedPan);
        SetSlot(bucketSlot, kitchen.CarriedBucket);
    }

    private static void SetText(TextMeshProUGUI label, string value)
    {
        if (label.text != value) label.text = value;
    }

    private static void SetSlot(Image slot, Sprite icon)
    {
        if (slot.sprite != icon) slot.sprite = icon;
        slot.enabled = icon != null;
    }
}

