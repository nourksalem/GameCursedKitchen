using UnityEngine;

public class KitchenHeartPickup : MonoBehaviour
{
    public MagicalKitchen kitchen;
    public BoxCollider2D landing;
    public Transform heart;

    private Vector3 restingPoint;

    private void Awake() => restingPoint = heart.localPosition;

    private void Update()
    {
        heart.localPosition = restingPoint + Vector3.up * (Mathf.Sin(Time.time * 3f) * .07f);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other != kitchen.mina.Hitbox || other.bounds.min.y < landing.bounds.max.y - .10f) return;
        if (kitchen.TryRestoreHeart(heart.position)) gameObject.SetActive(false);
    }
}

