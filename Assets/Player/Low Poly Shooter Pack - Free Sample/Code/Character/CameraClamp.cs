using UnityEngine;
using UnityEngine.InputSystem;

public class CameraClamp : MonoBehaviour
{
    public float minAngle = -80f;
    public float maxAngle = 80f;

    float xRotation = 0f;

    void Update()
    {
        float mouseY = Mouse.current.delta.ReadValue().y;

        xRotation -= mouseY * 0.1f; // sensitivity
        xRotation = Mathf.Clamp(xRotation, minAngle, maxAngle);

        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
    }
}