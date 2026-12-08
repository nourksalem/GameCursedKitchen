using UnityEngine;

// Put this on the final ingredient. Mina stands next to it and presses E to pick it up.
// Then the final cutscene starts.
public class IngredientPart2 : MonoBehaviour
{
    public GameObject cutscene;      // the cutscene object (we make it in the next step)
    public GameObject ingredientIcon; // the jar picture in the tools box (hidden at the start)
    public KeyCode useKey = KeyCode.E;
    private bool playerNear = false;

    void Update()
    {
        if (playerNear == true && Input.GetKeyDown(useKey))
        {
            Debug.Log("Mina got the final ingredient!");
            if (ingredientIcon != null)
            {
                ingredientIcon.SetActive(true);
            }
            if (cutscene != null)
            {
                cutscene.SetActive(true);
            }
            Destroy(this.gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            playerNear = true;
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            playerNear = false;
        }
    }
}