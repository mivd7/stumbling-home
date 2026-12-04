using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class StumbleController : MonoBehaviour
{
    [SerializeField] float lurchForce = 8f;
    [Header("Tilt")]
    [SerializeField] Transform visual;   // drag the Visual object in here
    [SerializeField] Vector2 tilt;       // x = sideways (right +), y = forward (+), in degrees
    Rigidbody rb;
    bool forwardHeld;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        if (Keyboard.current != null) {
            forwardHeld = Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed;
        }
        ApplyTiltToVisual();
    }

    void FixedUpdate()
    {
        if (forwardHeld)
        {
            rb.AddForce(transform.forward * lurchForce, ForceMode.Force);
        }
    }
    void ApplyTiltToVisual()
    {
        visual.localRotation = Quaternion.Euler(tilt.y, 0f, -tilt.x);
    }

}