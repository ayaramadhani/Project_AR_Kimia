
using UnityEngine;

public class CompoundIdleAnimation : MonoBehaviour
{
    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 20f;

    [Header("Floating")]
    [SerializeField] private float floatAmplitude = 0.05f;
    [SerializeField] private float floatFrequency = 1f;

    private Vector3 initialLocalPosition;

    private void Start()
    {
        initialLocalPosition = transform.localPosition;
    }

    private void Update()
    {
        // Rotasi perlahan pada sumbu Y
        transform.Rotate(
            Vector3.up,
            rotationSpeed * Time.deltaTime,
            Space.Self
        );

        // Gerakan naik dan turun secara halus
        float verticalMovement =
            Mathf.Sin(Time.time * floatFrequency * Mathf.PI * 2f)
            * floatAmplitude;

        transform.localPosition = initialLocalPosition
            + Vector3.up * verticalMovement;
    }
}
