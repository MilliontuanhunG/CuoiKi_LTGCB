using UnityEngine;

public class _VerticalCameraFollow : MonoBehaviour
{
    [SerializeField] private bool followTarget;
    [SerializeField] private Transform target;
    [SerializeField] private float verticalOffset = 2f;
    [SerializeField] private float smoothTime = 0.15f;

    private float highestCameraY;
    private float verticalVelocity;
    private Camera gameplayCamera;

    private void Awake()
    {
        gameplayCamera = GetComponent<Camera>();
    }

    private void Start()
    {
        highestCameraY = transform.position.y;
    }

    private void LateUpdate()
    {
        if (!followTarget || target == null)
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

    private void OnGUI()
    {
        if (gameplayCamera == null || Event.current.type != EventType.Repaint)
        {
            return;
        }

        Rect viewport = gameplayCamera.pixelRect;
        float topHeight = Mathf.Max(0f, Screen.height - viewport.yMax);
        float bottomY = Mathf.Clamp(Screen.height - viewport.yMin, 0f, Screen.height);
        float rightX = Mathf.Clamp(viewport.xMax, 0f, Screen.width);

        Color previousColor = GUI.color;
        GUI.color = Color.black;

        DrawBlackRect(new Rect(0f, 0f, Screen.width, topHeight));
        DrawBlackRect(new Rect(0f, bottomY, Screen.width, Screen.height - bottomY));
        DrawBlackRect(new Rect(0f, topHeight, viewport.xMin, viewport.height));
        DrawBlackRect(new Rect(rightX, topHeight, Screen.width - rightX, viewport.height));

        GUI.color = previousColor;
    }

    private static void DrawBlackRect(Rect rect)
    {
        if (rect.width > 0f && rect.height > 0f)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }
    }
}
