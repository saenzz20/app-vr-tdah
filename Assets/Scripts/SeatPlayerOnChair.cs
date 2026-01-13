using UnityEngine;
using Unity.XR.CoreUtils;

public class SeatPlayerOnChair : MonoBehaviour
{
    [Header("Referencia a la carpeta donde se sentará el niño")]
    public Transform chairTransform;

    [Header("Altura de los ojos del niño sentado")]
    public float eyeHeight = 1.15f;

    void Start()
    {
        XROrigin xrOrigin = FindObjectOfType<XROrigin>();
        if (xrOrigin == null || chairTransform == null) return;

        Vector3 seatPosition = chairTransform.position;
        seatPosition.y = 0f;

        xrOrigin.transform.position = seatPosition;
        xrOrigin.CameraYOffset = eyeHeight;
    }
}
