using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class StumbleController : MonoBehaviour
{
    [Header("Tilt")]
    [SerializeField] Transform visual;
    [SerializeField] Vector2 tilt;       // x = sideways (right +), y = forward (+), in degrees
    [SerializeField] float driftStrength = 15f;  // how hard the noise pushes (degrees per second)
    [SerializeField] float noiseSpeed = 0.7f;    // how fast the sway changes
    [SerializeField] float forwardBias = 0.3f;   // extra lean forward
    [SerializeField] float instability = 0.8f;   // how fast a lean grows on its own
    [SerializeField] float leanStrength = 60f;   // how strong the lean is

    [Header("Lurch")]
    [SerializeField] float lurchImpulse = 3f;       // forward shove per lurch
    [SerializeField] float lurchInterval = 0.6f;    // seconds between lurches while W is held
    [SerializeField] float lurchForwardKick = 8f;   // extra forward tilt per lurch (degrees)
    [SerializeField] float lurchSideKick = 6f;      // max random sideways tilt per lurch (degrees)
    [SerializeField] float dipAmount = 0.25f;       // how far the body drops (metres)
    [SerializeField] float dipRecoverSpeed = 1f;    // how fast it comes back up (metres per second)

    float noiseTime;
    bool forwardHeld;
    Rigidbody rb;
    Vector2 leanInput;
    float lurchTimer;          // counts down to the next lurch
    bool lurchQueued;          // "a lurch should happen at the next physics step"
    float dip;                 // current knee-buckle drop
    Vector3 visualRestPosition;
  

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        // Store the visual's initial local position so we can dip down and back up
        visualRestPosition = visual.localPosition;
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
        lurchTimer -= Time.deltaTime;
        if(forwardHeld && lurchTimer <= 0f)
        {
            DoLurch();
        }
        UpdateTilt(Time.deltaTime);
        ApplyTiltToVisual();
    }

    void FixedUpdate()
    {
        if(lurchQueued)
        {
            rb.AddForce(transform.forward * lurchImpulse, ForceMode.Impulse);
            lurchQueued = false;
        }
    }
    void DoLurch()
    {
        lurchTimer = lurchInterval;
        lurchQueued = true;
        tilt.y += lurchForwardKick;
        tilt.x += Random.Range(-lurchSideKick, lurchSideKick);
        dip = dipAmount;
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
        dip = Mathf.MoveTowards(dip, 0f, dipRecoverSpeed * Time.deltaTime);
        visual.localPosition = visualRestPosition - new Vector3(0f, dip, 0f);
    }

}