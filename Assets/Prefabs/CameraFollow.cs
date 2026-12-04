using UnityEngine;

public class CameraFollow : MonoBehaviour {
    public Transform target;
    public float smoothSpeed = 5f;
    public float zoomSize = 9f; // Lower = more zoomed in

    void Start() {
        Camera cam = GetComponent<Camera>();
        if (cam != null) cam.orthographicSize = zoomSize;
    }

    void LateUpdate() {
        if (target == null) {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
            else return;
        }

        Vector3 desiredPosition = new Vector3(target.position.x, target.position.y, transform.position.z);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
    }
}