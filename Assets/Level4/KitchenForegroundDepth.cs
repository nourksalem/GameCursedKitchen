using UnityEngine;

[DefaultExecutionOrder(125)]
public sealed class KitchenForegroundDepth : MonoBehaviour
{
    public Transform mina;
    public SpriteRenderer[] pierFaces;

    private void LateUpdate()
    {
        foreach (SpriteRenderer pier in pierFaces)
        {
            float distance = Mathf.Abs(mina.position.x - pier.transform.position.x);
            Color tint = pier.color;
            tint.a = Mathf.Lerp(.16f, .94f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.82f, 2.36f, distance)));
            pier.color = tint;
        }
    }
}
