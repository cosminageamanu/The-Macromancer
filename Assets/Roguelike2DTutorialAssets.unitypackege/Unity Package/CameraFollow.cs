using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target; // drags the player into this slot in the inspector
    public float smoothSpeed = 5f;

    void LateUpdate()
    {
        if (target != null)
        {
            // follow the player's x and y, but keep the camera's original z position
            Vector3 desiredPosition = new Vector3(target.position.x, target.position.y, transform.position.z);

            // smoothly glide towards the player
            transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        }
    }
}