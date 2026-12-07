using UnityEngine;
using UnityEngine.UI;

// Minimal "Level 2 — The Pantry" hand-off: confirms Mina's arrival and shows the Moonberry carried over from Level One
// through GameSession (Lab 7 static carry-over). The real Level 2 belongs to its own team member.
public class PantryArrival : MonoBehaviour
{
    public Text statusText;
    public Text ingredientCountText;
    public Image moonberryIcon;

    public bool arrivedWithMoonberry { get; private set; }

    void Start()
    {
        arrivedWithMoonberry = GameSession.hasMoonberry;
        moonberryIcon.color = arrivedWithMoonberry ? Color.white : new Color(0f, 0f, 0f, 0.45f);
        ingredientCountText.text = "INGREDIENTS  " + GameSession.ingredientsCollected + "/" + GameSession.totalIngredients;
        statusText.text = arrivedWithMoonberry
            ? "Mina has arrived in the pantry carrying the glowing Moonberry.\nFour ingredients are still missing..."
            : "Mina reached the pantry without the Moonberry.\nPlay Level 1 first to collect it.";
        Debug.Log("Pantry reached. Moonberry carried: " + arrivedWithMoonberry);
    }
}
