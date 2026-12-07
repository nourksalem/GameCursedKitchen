using UnityEngine;

// Lab 7 collectable (coin/heart) adapted to the Moonberry: collected on contact, plays a sound and the CollectSparkle
// effect, fills the HUD slot, stores the ingredient in GameSession (carried to the next scene) and unlocks the door.
public class MoonberryPickup : MonoBehaviour
{
    public AudioClip pickupSound;
    public GameObject collectEffect; //CollectSparkle prefab
    public ExitDoor exitDoor;
    public HUDController hud;

    private bool collected;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player" && !collected)
        {
            collected = true;
            GameSession.CollectMoonberry();
            Level1AudioManager.PlaySound(pickupSound);
            if (collectEffect != null) Instantiate(collectEffect, transform.position, Quaternion.identity);
            hud.SetMoonberryCollected(true);
            hud.ShowDialogue("MINA", "There it is... the Moonberry!", 2.4f);
            hud.ShowObjective("Moonberry found  ·  Reach the pantry door at the far end", 3.5f);
            exitDoor.Unlock();
            Debug.Log("Moonberry collected: " + GameSession.ingredientsCollected + "/" + GameSession.totalIngredients);
            Destroy(gameObject);
        }
    }
}
