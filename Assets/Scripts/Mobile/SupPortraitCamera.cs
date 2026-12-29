using System.Collections.Generic;
using Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;

public class SupPortraitCamera : MonoBehaviour
{
    [SerializeField] private float distanceMultiplier = 2.5f;
    [SerializeField] private float positionSharpness = 8f;
    [SerializeField] private float rotationSharpness = 1.6f;
    [SerializeField] private float zoomSharpness = 10f;
    [SerializeField] private float minZoomFactor = 0.78f;
    [SerializeField] private float maxZoomFactor = 1.3f;

    private readonly List<Cinemachine3rdPersonFollow> follows =
        new List<Cinemachine3rdPersonFollow>();
    private readonly List<float> baseDistances = new List<float>();

    private Transform player;
    private Transform cameraAnchor;
    private bool pinchActive;
    private float previousPinchDistance;
    private float targetZoomFactor = 1f;
    private float currentZoomFactor = 1f;

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
            player = playerObject.transform;

        if (player != null)
        {
            GameObject anchor = new GameObject("SUP Smooth Camera Anchor");
            cameraAnchor = anchor.transform;
            cameraAnchor.position = player.position;
            cameraAnchor.rotation = player.rotation;
        }

        CinemachineVirtualCamera[] cameras = FindObjectsOfType<CinemachineVirtualCamera>();
        foreach (CinemachineVirtualCamera virtualCamera in cameras)
        {
            Cinemachine3rdPersonFollow follow =
                virtualCamera.GetCinemachineComponent<Cinemachine3rdPersonFollow>();
            if (follow == null) continue;

            follow.CameraDistance *= distanceMultiplier;
            follow.Damping = new Vector3(0.65f, 0.45f, 0.65f);
            follows.Add(follow);
            baseDistances.Add(follow.CameraDistance);
            if (cameraAnchor != null)
                virtualCamera.Follow = cameraAnchor;
            if (player != null)
                virtualCamera.LookAt = player;
        }
    }

    private void LateUpdate()
    {
        UpdatePinchZoom();

        float deltaTime = Time.deltaTime;
        bool runIsResolving = SupRunSession.Instance != null && SupRunSession.Instance.IsResolving;
        if (!runIsResolving && player != null && cameraAnchor != null)
        {
            float positionBlend = 1f - Mathf.Exp(-positionSharpness * deltaTime);
            float rotationBlend = 1f - Mathf.Exp(-rotationSharpness * deltaTime);
            cameraAnchor.position = Vector3.Lerp(cameraAnchor.position, player.position, positionBlend);
            cameraAnchor.rotation = Quaternion.Slerp(cameraAnchor.rotation, player.rotation, rotationBlend);
        }

        float zoomBlend = 1f - Mathf.Exp(-zoomSharpness * deltaTime);
        currentZoomFactor = Mathf.Lerp(currentZoomFactor, targetZoomFactor, zoomBlend);
        for (int i = 0; i < follows.Count; i++)
            follows[i].CameraDistance = baseDistances[i] * currentZoomFactor;
    }

    private void UpdatePinchZoom()
    {
        if (EndGame.HasEnded || Time.timeScale <= 0f ||
            (SupRunSession.Instance != null && SupRunSession.Instance.IsResolving))
        {
            EndPinch();
            return;
        }

        if (Input.touchCount != 2)
        {
            EndPinch();
            return;
        }

        Touch first = Input.GetTouch(0);
        Touch second = Input.GetTouch(1);
        if (IsFinished(first) || IsFinished(second))
        {
            EndPinch();
            return;
        }

        if (!pinchActive)
        {
            if (IsOverInterface(first.fingerId) || IsOverInterface(second.fingerId)) return;
            pinchActive = true;
            previousPinchDistance = Vector2.Distance(first.position, second.position);
            SupControlState.Reset();
            return;
        }

        SupControlState.Reset();
        float distance = Vector2.Distance(first.position, second.position);
        if (previousPinchDistance > 1f && distance > 1f)
        {
            float pinchRatio = distance / previousPinchDistance;
            targetZoomFactor = Mathf.Clamp(targetZoomFactor / pinchRatio,
                minZoomFactor, maxZoomFactor);
        }
        previousPinchDistance = distance;
    }

    private static bool IsFinished(Touch touch)
    {
        return touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
    }

    private static bool IsOverInterface(int fingerId)
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(fingerId);
    }

    private void EndPinch()
    {
        pinchActive = false;
        previousPinchDistance = 0f;
    }

    public void ResetForNewRun()
    {
        EndPinch();
        targetZoomFactor = 1f;
        currentZoomFactor = 1f;
        if (player != null && cameraAnchor != null)
        {
            cameraAnchor.position = player.position;
            cameraAnchor.rotation = player.rotation;
        }
        for (int i = 0; i < follows.Count; i++)
            follows[i].CameraDistance = baseDistances[i];
    }

    private void OnDisable()
    {
        EndPinch();
    }
}
