using UnityEngine;

public sealed class KitchenCheckpoint : MonoBehaviour
{
    public Transform respawn;
    public SpriteRenderer lantern;
    public Sprite lit;
    public TextMesh label;
    public int minimumStage;

    public void Activate()
    {
        lantern.sprite = lit;
        label.text = "Checkpoint active";
        label.color = new Color(.71f, 1, .84f);
    }
}
