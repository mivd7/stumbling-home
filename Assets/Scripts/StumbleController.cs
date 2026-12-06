using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class StumbleController : MonoBehaviour
{
    [SerializeField] float lurchForce = 8f;
    [Header("Tilt")]
    [SerializeField] Transform visual;
    [SerializeField] Vector2 tilt;       // x = sideways (right +), y = forward (+), in degrees
    [SerializeField] float driftStrength = 15f;  // how hard the noise pushes (degrees per second)
    [SerializeField] float noiseSpeed = 0.7f;    // how fast the sway changes
    [SerializeField] float forwardBias = 0.3f;   // extra lean forward
    [SerializeField] float instability = 0.8f;   // how fast a lean grows on its own
    [SerializeField] float leanStrength = 60f;   // how strong the lean is

    float noiseTime;
    Rigidbody rb;
    Vector2 leanInput;
    bool forwardHeld;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        if (Keyboard.current != null) 
        {
            forwardHeld = Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed;
            float right = (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) ? 1f : 0f;
            float left = (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) ? -1f : 0f;

            leanInput.x = right + left;
            leanInput.y = (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) ? -1f : 0f;
        }

        UpdateTilt(Time.deltaTime);
        ApplyTiltToVisual();
    }

    void FixedUpdate()
    {
        if (forwardHeld) 
        {
            rb.AddForce(transform.forward * lurchForce, ForceMode.Force);
        }
    }

    void UpdateTilt(float dt)
    {
        noiseTime += dt * noiseSpeed;

        float sideNoise = Mathf.PerlinNoise(noiseTime, 0f) * 2f - 1f;
        float forwardNoise = Mathf.PerlinNoise(noiseTime, 100f) * 2f - 1f;
        Vector2 drift = new Vector2(sideNoise, forwardNoise + forwardBias);

        tilt += drift * driftStrength * dt;
        tilt += tilt * instability * dt;
        tilt += leanInput * leanStrength * dt;
        tilt = Vector2.ClampMagnitude(tilt, 90f);
    }

    void ApplyTiltToVisual()
    {
        visual.localRotation = Quaternion.Euler(tilt.y, 0f, -tilt.x);
    }

}