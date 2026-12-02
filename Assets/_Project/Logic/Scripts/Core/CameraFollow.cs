using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target Settings")]
    [SerializeField] private Transform target;
    [SerializeField] private float smoothSpeed = 5f;
    [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);

    [Header("Map Bounds")]
    [SerializeField] private bool useBounds = true;
    [SerializeField] private float minX = -10f;
    [SerializeField] private float maxX = 10f;
    [SerializeField] private float minY = -5f;
    [SerializeField] private float maxY = 5f;

    private Camera cam;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam == null)
            cam = Camera.main;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPosition = target.position + offset;

        if (useBounds && cam != null && cam.orthographic)
        {
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;

            float clampedMinX = minX + halfWidth;
            float clampedMaxX = maxX - halfWidth;
            float clampedMinY = minY + halfHeight;
            float clampedMaxY = maxY - halfHeight;

            if (clampedMinX > clampedMaxX)
                desiredPosition.x = (minX + maxX) * 0.5f;
            else
                desiredPosition.x = Mathf.Clamp(desiredPosition.x, clampedMinX, clampedMaxX);

            if (clampedMinY > clampedMaxY)
                desiredPosition.y = (minY + maxY) * 0.5f;
            else
                desiredPosition.y = Mathf.Clamp(desiredPosition.y, clampedMinY, clampedMaxY);
        }

        desiredPosition.z = offset.z;

        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        transform.position = smoothedPosition;
    }

    private void OnDrawGizmosSelected()
    {
        if (!useBounds) return;

        Gizmos.color = Color.red;
        Vector3 bottomLeft = new Vector3(minX, minY, 0f);
        Vector3 bottomRight = new Vector3(maxX, minY, 0f);
        Vector3 topRight = new Vector3(maxX, maxY, 0f);
        Vector3 topLeft = new Vector3(minX, maxY, 0f);

        Gizmos.DrawLine(bottomLeft, bottomRight);
        Gizmos.DrawLine(bottomRight, topRight);
        Gizmos.DrawLine(topRight, topLeft);
        Gizmos.DrawLine(topLeft, bottomLeft);
    }
}