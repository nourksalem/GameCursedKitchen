using UnityEngine;

// Lab 4 CameraFollow: smooth Lerp toward the target, clamped so the camera never shows past the restaurant walls.
// Added a look-ahead in Mina's facing direction so the next jump and its landing area stay on screen.
// Runs in LateUpdate (after Mina's interpolated movement) to avoid jitter.
public class CameraFollow : MonoBehaviour
{
    public Transform Target;
    public float Cameraspeed = 4f;

    //Determine the minimum and maximum values in both directions where the camera can move.
    public float minX, maxX;
    public float minY, maxY;

    public float lookAhead = 2.2f;
    public float yOffset = 1.6f;
    public SpriteRenderer[] levelBounds; //optional: recompute minX/maxX from the background pieces for any screen shape

    private Level1PlayerController player;
    private float currentLook;
    private Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (Target != null) player = Target.GetComponent<Level1PlayerController>();
        if (levelBounds != null && levelBounds.Length > 0 && levelBounds[0] != null)
        {
            Bounds area = levelBounds[0].bounds;
            foreach (SpriteRenderer piece in levelBounds)
                if (piece != null) area.Encapsulate(piece.bounds);
            float halfWidth = cam.orthographicSize * cam.aspect;
            minX = area.min.x + halfWidth;
            maxX = area.max.x - halfWidth;
            if (minX > maxX) minX = maxX = area.center.x;
        }
        if (Target != null) SnapToTarget();
    }

    public void SnapToTarget()
    {
        currentLook = player != null && !player.FacingRight ? -lookAhead : lookAhead;
        transform.position = new Vector3(Mathf.Clamp(Target.position.x + currentLook, minX, maxX),
                                         Mathf.Clamp(Target.position.y + yOffset, minY, maxY), -10f);
    }

    void LateUpdate()
    {
        if (Target != null)
        {
            float wantedLook = player != null && !player.FacingRight ? -lookAhead : lookAhead;
            currentLook = Mathf.Lerp(currentLook, wantedLook, Time.deltaTime * 2f);
            Vector2 desired = new Vector2(Target.position.x + currentLook, Target.position.y + yOffset);
            Vector2 newCamPosition = Vector2.Lerp(transform.position, desired, Time.deltaTime * Cameraspeed);

            float ClampX = Mathf.Clamp(newCamPosition.x, minX, maxX);
            float ClampY = Mathf.Clamp(newCamPosition.y, minY, maxY);

            transform.position = new Vector3(ClampX, ClampY, -10f);
        }
    }
}
