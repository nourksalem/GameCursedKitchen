using UnityEngine;

// Same as Lab 4 Exercise #12 - Camera Follow
public class CameraFollowPart2 : MonoBehaviour
{
    public Transform target;       // drag Mina (TestMina) here
    public float CameraSpeed = 5f;

    public float minX;
    public float maxX;
    public float minY;
    public float maxY;

    void FixedUpdate()
    {
        if (target != null)
        {
            Vector2 newCamPosition = Vector2.Lerp(transform.position, target.position, Time.deltaTime * CameraSpeed);

            float ClampX = Mathf.Clamp(newCamPosition.x, minX, maxX);
            float ClampY = Mathf.Clamp(newCamPosition.y, minY, maxY);

            transform.position = new Vector3(ClampX, ClampY, -10f);
        }
    }
}
