using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(_PlayerAnimationController))]
public class _PlayerDeathSequence : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera gameplayCamera;
    private _PlayerAnimationController visuals;
    [SerializeField] private _InfiniteWallScroller infiniteWallScroller;

    [Header("Falling Movement")]
    [SerializeField, Min(0f)] private float horizontalSpeed = 2.5f;
    [SerializeField, Min(0f)] private float centeringFallSpeed = 0.35f;
    [SerializeField, Min(0f)] private float initialFallSpeed = 1.5f;
    [SerializeField, Min(0f)] private float fallAcceleration = 5f;

    [Header("Map Rise Illusion")]
    [SerializeField, Min(0f)] private float mapRiseDuration = 2f;
    [SerializeField, Min(0f)] private float mapRiseSpeed = 3f;
    [SerializeField, Min(0f)] private float exitBelowCamera = 0.25f;
    [SerializeField, Min(1f)] private float maximumSequenceDuration = 8f;

    private bool isRunning;
    private readonly List<Transform> mapAttachedObjects = new();

    private void Awake()
    {
        if (gameplayCamera == null)
        {
            gameplayCamera = Camera.main;
        }

        visuals = GetComponent<_PlayerAnimationController>();

        if (infiniteWallScroller == null)
        {
            infiniteWallScroller = FindAnyObjectByType<_InfiniteWallScroller>();
        }
    }

    public bool BeginDeathSequence(Action onFinished, bool impactOnLeft)
    {
        if (isRunning || gameplayCamera == null || visuals == null)
        {
            return false;
        }

        isRunning = true;
        visuals.PlayFall(impactOnLeft);
        StartCoroutine(RunDeathSequence(onFinished));
        return true;
    }

    private IEnumerator RunDeathSequence(Action onFinished)
    {
        float elapsedTime = 0f;
        float fallSpeed = initialFallSpeed;
        bool mapRiseHasStopped = false;
        CollectMapAttachedObjects();
        infiniteWallScroller?.BeginDeathRise(mapRiseSpeed);

        while (elapsedTime < maximumSequenceDuration)
        {
            float deltaTime = Time.unscaledDeltaTime;
            elapsedTime += deltaTime;

            Vector3 playerPosition = transform.position;
            playerPosition.x = Mathf.MoveTowards(
                playerPosition.x,
                gameplayCamera.transform.position.x,
                horizontalSpeed * deltaTime);

            if (elapsedTime <= mapRiseDuration)
            {
                // Giai doan dau: Player chi ha nhe, tuong chay len tao ao giac roi.
                playerPosition.y -= centeringFallSpeed * deltaTime;
                MoveMapAttachedObjectsUp(mapRiseSpeed * deltaTime);
            }
            else
            {
                if (!mapRiseHasStopped)
                {
                    mapRiseHasStopped = true;
                    infiniteWallScroller?.StopDeathRise();
                }

                fallSpeed += fallAcceleration * deltaTime;
                playerPosition.y -= fallSpeed * deltaTime;
            }

            transform.position = playerPosition;

            if (elapsedTime > mapRiseDuration && IsBelowCamera())
            {
                break;
            }

            yield return null;
        }

        infiniteWallScroller?.StopDeathRise();
        onFinished?.Invoke();
    }

    private void CollectMapAttachedObjects()
    {
        mapAttachedObjects.Clear();
        AddMapObjects(FindObjectsByType<_EnemyPatrol>());
        AddMapObjects(FindObjectsByType<_CrawlerEnemy>());
        AddMapObjects(FindObjectsByType<_UnstablePanel>());
        AddMapObjects(FindObjectsByType<_ShieldPickup>());
    }

    private void AddMapObjects<T>(T[] components) where T : Component
    {
        foreach (T component in components)
        {
            if (component != null && !mapAttachedObjects.Contains(component.transform))
            {
                mapAttachedObjects.Add(component.transform);
            }
        }
    }

    private void MoveMapAttachedObjectsUp(float moveDistance)
    {
        Vector3 movement = Vector3.up * moveDistance;

        for (int index = mapAttachedObjects.Count - 1; index >= 0; index--)
        {
            Transform mapObject = mapAttachedObjects[index];
            if (mapObject == null)
            {
                mapAttachedObjects.RemoveAt(index);
                continue;
            }

            mapObject.position += movement;
        }
    }

    private bool IsBelowCamera()
    {
        float cameraBottom = gameplayCamera.transform.position.y -
            gameplayCamera.orthographicSize;
        return visuals.VisibleTopY() < cameraBottom - exitBelowCamera;
    }

    private void OnValidate()
    {
        horizontalSpeed = Mathf.Max(0f, horizontalSpeed);
        centeringFallSpeed = Mathf.Max(0f, centeringFallSpeed);
        initialFallSpeed = Mathf.Max(0f, initialFallSpeed);
        fallAcceleration = Mathf.Max(0f, fallAcceleration);
        mapRiseDuration = Mathf.Max(0f, mapRiseDuration);
        mapRiseSpeed = Mathf.Max(0f, mapRiseSpeed);
        exitBelowCamera = Mathf.Max(0f, exitBelowCamera);
        maximumSequenceDuration = Mathf.Max(1f, maximumSequenceDuration);
    }
}
