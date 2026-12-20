using Cinemachine;
using UnityEngine;

public class SupPortraitCamera : MonoBehaviour
{
    [SerializeField] private float distanceMultiplier = 2.5f;
    [SerializeField] private float positionSharpness = 8f;
    [SerializeField] private float rotationSharpness = 1.6f;

    private Transform player;
    private Transform cameraAnchor;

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
            if (cameraAnchor != null)
                virtualCamera.Follow = cameraAnchor;
            if (player != null)
                virtualCamera.LookAt = player;
        }
    }

    private void LateUpdate()
    {
        if (player == null || cameraAnchor == null) return;

        float deltaTime = Time.deltaTime;
        float positionBlend = 1f - Mathf.Exp(-positionSharpness * deltaTime);
        float rotationBlend = 1f - Mathf.Exp(-rotationSharpness * deltaTime);
        cameraAnchor.position = Vector3.Lerp(cameraAnchor.position, player.position, positionBlend);
        cameraAnchor.rotation = Quaternion.Slerp(cameraAnchor.rotation, player.rotation, rotationBlend);
    }
}
