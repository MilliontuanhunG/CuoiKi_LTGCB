using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(SpriteRenderer))]
public class _InfiniteWallScroller : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private _WorldScroller worldScroller;
    [SerializeField] private Camera gameplayCamera;
    [Tooltip("Mirrored facade, parented to this segment so both recycle together.")]
    [SerializeField] private SpriteRenderer oppositeFacade;

    [Header("Wall Loop")]
    [SerializeField, Min(2)] private int segmentCount = 3;
    [SerializeField, Min(0f)] private float seamOverlap = 0.02f;
    [SerializeField, Min(0f)] private float recycleBelowCamera = 0.25f;

    private readonly List<SpriteRenderer> segments = new();
    private SpriteRenderer templateRenderer;
    private float segmentStep;
    private bool isDeathRiseActive;
    private float deathRiseSpeed;

    private void Awake()
    {
        templateRenderer = GetComponent<SpriteRenderer>();

        if (gameplayCamera == null)
        {
            gameplayCamera = Camera.main;
        }

        if (worldScroller == null)
        {
            worldScroller = _WorldScroller.Instance;
        }
    }

    private void Start()
    {
        if (templateRenderer.sprite == null || gameplayCamera == null || worldScroller == null)
        {
            Debug.LogError(
                "Infinite Wall Scroller thieu Wall Sprite, Main Camera hoac World Scroller.",
                this);
            enabled = false;
            return;
        }

        segmentStep = templateRenderer.bounds.size.y - seamOverlap;
        if (segmentStep <= 0f)
        {
            Debug.LogError("Chieu cao Wall Sprite khong hop le.", this);
            enabled = false;
            return;
        }

        BuildWallSegments();
    }

    private void Update()
    {
        if (isDeathRiseActive)
        {
            MoveSegments(Vector3.up, deathRiseSpeed * Time.deltaTime);
            RecycleSegmentsMovingUp();
            return;
        }

        if (!worldScroller.isActiveAndEnabled)
        {
            return;
        }

        float moveDistance = worldScroller.SimulationSpeed * Time.deltaTime;
        MoveSegments(Vector3.down, moveDistance);
        RecycleSegmentsMovingDown();
    }

    public void BeginDeathRise(float riseSpeed)
    {
        deathRiseSpeed = Mathf.Max(0f, riseSpeed);
        isDeathRiseActive = deathRiseSpeed > 0f;
    }

    public void StopDeathRise()
    {
        isDeathRiseActive = false;
        deathRiseSpeed = 0f;
    }

    private void MoveSegments(Vector3 direction, float moveDistance)
    {
        for (int i = 0; i < segments.Count; i++)
        {
            segments[i].transform.position += direction * moveDistance;
        }
    }

    private void BuildWallSegments()
    {
        segments.Clear();
        segments.Add(templateRenderer);

        for (int i = 1; i < segmentCount; i++)
        {
            GameObject segmentObject = new($"WallSegment{i + 1}");
            segmentObject.transform.SetParent(transform.parent, false);
            CopyTransformAndPlaceAbove(segmentObject.transform, i);

            SpriteRenderer segmentRenderer = segmentObject.AddComponent<SpriteRenderer>();
            CopyRendererSettings(templateRenderer, segmentRenderer);
            if (oppositeFacade != null)
                Instantiate(oppositeFacade.gameObject, segmentObject.transform, false);
            segments.Add(segmentRenderer);
        }
    }

    private void CopyTransformAndPlaceAbove(Transform segmentTransform, int segmentIndex)
    {
        segmentTransform.localRotation = transform.localRotation;
        segmentTransform.localScale = transform.localScale;
        segmentTransform.position = transform.position + Vector3.up * (segmentStep * segmentIndex);
    }

    private static void CopyRendererSettings(SpriteRenderer source, SpriteRenderer destination)
    {
        destination.sprite = source.sprite;
        destination.color = source.color;
        destination.flipX = source.flipX;
        destination.flipY = source.flipY;
        destination.sharedMaterial = source.sharedMaterial;
        destination.sortingLayerID = source.sortingLayerID;
        destination.sortingOrder = source.sortingOrder;
        destination.maskInteraction = source.maskInteraction;
    }

    private void RecycleSegmentsMovingDown()
    {
        float cameraBottom = gameplayCamera.transform.position.y - gameplayCamera.orthographicSize;
        float recycleLine = cameraBottom - recycleBelowCamera;

        float highestTop = float.NegativeInfinity;
        for (int i = 0; i < segments.Count; i++)
        {
            highestTop = Mathf.Max(highestTop, segments[i].bounds.max.y);
        }

        for (int i = 0; i < segments.Count; i++)
        {
            SpriteRenderer segment = segments[i];
            if (segment.bounds.max.y >= recycleLine)
            {
                continue;
            }

            float moveUp = highestTop - segment.bounds.min.y - seamOverlap;
            segment.transform.position += Vector3.up * moveUp;
            highestTop = segment.bounds.max.y;
        }
    }

    private void RecycleSegmentsMovingUp()
    {
        float cameraTop = gameplayCamera.transform.position.y + gameplayCamera.orthographicSize;
        float recycleLine = cameraTop + recycleBelowCamera;

        float lowestBottom = float.PositiveInfinity;
        for (int i = 0; i < segments.Count; i++)
        {
            lowestBottom = Mathf.Min(lowestBottom, segments[i].bounds.min.y);
        }

        for (int i = 0; i < segments.Count; i++)
        {
            SpriteRenderer segment = segments[i];
            if (segment.bounds.min.y <= recycleLine)
            {
                continue;
            }

            float moveDown = segment.bounds.max.y - lowestBottom - seamOverlap;
            segment.transform.position += Vector3.down * moveDown;
            lowestBottom = segment.bounds.min.y;
        }
    }

    private void OnValidate()
    {
        segmentCount = Mathf.Max(2, segmentCount);
        seamOverlap = Mathf.Max(0f, seamOverlap);
        recycleBelowCamera = Mathf.Max(0f, recycleBelowCamera);
    }
}
