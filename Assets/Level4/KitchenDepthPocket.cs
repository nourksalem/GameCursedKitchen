using UnityEngine;

[ExecuteAlways]
[DefaultExecutionOrder(120)]
public sealed class KitchenDepthPocket : MonoBehaviour
{
    public Camera view;
    public Vector2 archSize;
    public Transform rearPlane;
    public Transform roomPlane;
    public SpriteRenderer[] clippedSprites;

    private static readonly int Pocket = Shader.PropertyToID("_Pocket");
    private static readonly int MainTexture = Shader.PropertyToID("_MainTex");
    private MaterialPropertyBlock properties;
    private Vector3 rearHome, roomHome, origin;

    private void OnEnable()
    {
        if (!rearPlane || !roomPlane || clippedSprites == null) return;
        rearHome = rearPlane.localPosition;
        roomHome = roomPlane.localPosition;
        ApplyAperture();
    }

    private void ApplyAperture()
    {
        origin = transform.position;
        properties ??= new MaterialPropertyBlock();
        properties.SetVector(Pocket, new Vector4(origin.x, origin.y, archSize.x, archSize.y));
        foreach (SpriteRenderer renderer in clippedSprites)
        {
            if (!renderer || !renderer.sprite) continue;
            // Unity 2021 needs the sprite texture on the same property block as the aperture.
            properties.SetTexture(MainTexture, renderer.sprite.texture);
            renderer.SetPropertyBlock(properties);
        }
    }

    private void LateUpdate()
    {
        if (clippedSprites == null || !rearPlane || !roomPlane) return;
        if (origin != transform.position || properties == null) ApplyAperture();
        if (!Application.isPlaying || !view) return;
        Vector3 distance = view.transform.position - (origin + Vector3.up * (archSize.y * .42f));
        rearPlane.localPosition = rearHome + new Vector3(
            Mathf.Clamp(distance.x * .23f, -.94f, .94f), Mathf.Clamp(distance.y * .11f, -.25f, .25f));
        roomPlane.localPosition = roomHome + new Vector3(
            Mathf.Clamp(distance.x * .096f, -.40f, .40f), Mathf.Clamp(distance.y * .055f, -.16f, .16f));
    }
}
