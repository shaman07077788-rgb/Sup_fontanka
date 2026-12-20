using Cinemachine;
using UnityEngine;

public class SupPortraitCamera : MonoBehaviour
{
    [SerializeField] private float distanceMultiplier = 2.5f;

    private void Start()
    {
        CinemachineVirtualCamera[] cameras = FindObjectsOfType<CinemachineVirtualCamera>();
        foreach (CinemachineVirtualCamera virtualCamera in cameras)
        {
            Cinemachine3rdPersonFollow follow =
                virtualCamera.GetCinemachineComponent<Cinemachine3rdPersonFollow>();
            if (follow != null)
                follow.CameraDistance *= distanceMultiplier;
        }
    }
}
