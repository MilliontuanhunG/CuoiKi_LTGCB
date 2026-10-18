using UnityEngine;

public class _VerticalCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float verticalOffset = 2f;
    [SerializeField] private float smoothTime = 0.15f;

    private float highestCameraY;
    private float verticalVelocity;

    private void Start()
    {
        highestCameraY = transform.position.y;
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        float wantedY = target.position.y + verticalOffset;
        float smoothedY = Mathf.SmoothDamp(
            transform.position.y,
            wantedY,
            ref verticalVelocity,
            smoothTime
        );

        highestCameraY = Mathf.Max(highestCameraY, smoothedY);
        transform.position = new Vector3(transform.position.x, highestCameraY, transform.position.z);
    }
}
