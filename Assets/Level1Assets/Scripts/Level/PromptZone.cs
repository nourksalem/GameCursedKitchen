using UnityEngine;

// A trigger area that shows a short contextual tutorial prompt (e.g. "SPACE  Jump") at the bottom of the HUD.
public class PromptZone : MonoBehaviour
{
    [TextArea] public string message;
    public float displayTime = 4f;
    public bool showOnce = true;

    private bool shown;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag != "Player" || (showOnce && shown)) return;
        Level1PlayerController player = other.GetComponent<Level1PlayerController>();
        if (player != null && !player.canMove) return; //never interrupt the opening or a respawn
        shown = true;
        FindObjectOfType<HUDController>().ShowPrompt(message, displayTime);
    }
}
