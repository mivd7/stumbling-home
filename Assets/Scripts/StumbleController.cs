using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(PlayerHealth))]
public class StumbleController : MonoBehaviour
{
    enum State { Standing, Fallen, Grabbing }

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
    [SerializeField] float lurchSteer = 1f;   // how much sideways lean turns into sideways movement
    [SerializeField] float dipAmount = 0.25f;       // how far the body drops (metres)
    [SerializeField] float dipRecoverSpeed = 1f;    // how fast it comes back up (metres per second)

    [Header("Falling")]
    [SerializeField] float fallAngle = 60f;     // tilt (degrees) where you can't stay up any more
    [SerializeField] float fallSpeed = 300f;    // how fast the body drops to the ground (degrees per second)
    [SerializeField] float getUpTime = 1.5f;    // seconds lying on the ground

    [Header("Grabbing")]
    [SerializeField] float grabRange = 1.2f;   // how far away you can reach to grab something
    [SerializeField] float grabSteadySpeed = 90f; // how many degrees per second the tilt moves back toward upright while holding on

    State state = State.Standing;
    float fallenTimer;
    Vector2 fallTarget;   // the tilt we're falling toward (90 degrees in the fall direction)
    float noiseTime;
    bool forwardHeld;
    bool grabHeld;
    Rigidbody rb;
    PlayerHealth health;
    Vector2 leanInput;
    Vector3 lurchDirection;
    float lurchTimer;          // counts down to the next lurch
    bool lurchQueued;          // "a lurch should happen at the next physics step"
    float dip;                 // current knee-buckle drop
    Vector3 visualRestPosition;
    Grabbable FindNearbyGrabbable()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, grabRange);

        foreach (Collider hit in hits)
        {
            Grabbable grabbable = hit.GetComponentInParent<Grabbable>();
            if (grabbable != null)
            {
                return grabbable;
            }
        }
        return null; // nothing grabbable in reach
    }

    void Reset()
    {
        // Preserve visual child if it exists
        visual = transform.Find("Visual");
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        health = GetComponent<PlayerHealth>();
        visualRestPosition = visual.localPosition;
    }

    void Update()
    {
        if (Keyboard.current != null) 
        {
            forwardHeld = Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed;
            grabHeld = Keyboard.current.spaceKey.isPressed;
            float right = (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) ? 1f : 0f;
            float left = (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) ? -1f : 0f;
       
            leanInput.x = right + left;
            leanInput.y = (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) ? -1f : 0f;
        }
        switch(state)
        {
            case State.Standing:
                if (grabHeld)
                {
                    Grabbable grabbable = FindNearbyGrabbable();
                    if (grabbable != null)
                    {
                        StartGrab();
                        break;
                    }
                }
                lurchTimer -= Time.deltaTime;
                if (forwardHeld && lurchTimer <= 0f)
                {
                    DoLurch();
                }

                UpdateTilt(Time.deltaTime);

                if (tilt.magnitude > fallAngle)
                {
                    Fall();
                }
                break;
            case State.Fallen:
                tilt = Vector2.MoveTowards(tilt, fallTarget, Time.deltaTime * fallSpeed);
                fallenTimer -= Time.deltaTime;

                if (fallenTimer <= 0f && !health.IsDead)
                {
                    GetUp();
                }
                break;
            case State.Grabbing:
                if(!grabHeld)
                {
                    state = State.Standing;
                }
                else
                {
                    tilt = Vector2.MoveTowards(tilt, Vector2.zero, Time.deltaTime * grabSteadySpeed);
                }
                break;
        }
        ApplyTiltToVisual();
    }

    void FixedUpdate()
    {
        if(lurchQueued)
        {
            rb.AddForce(lurchDirection * lurchImpulse, ForceMode.Impulse);
            lurchQueued = false;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, grabRange);
    }

    void OnCollisionEnter(Collision collision)
    {
        if(state != State.Standing) return;

        Bouncer bouncer = collision.collider.GetComponentInParent<Bouncer>();
        if(bouncer == null) return;
        
        Vector3 normal = collision.GetContact(0).normal;   // away from what player hits, force towards player
        Debug.DrawRay(transform.position, normal * 2f, Color.red, 1f);   // shows the arrow in the Scene view for 1 s
        Vector2 away = new Vector2(Vector3.Dot(normal, transform.right), Vector3.Dot(normal, transform.forward));

        tilt += away * bouncer.TiltKick;
        rb.AddForce(normal * bouncer.PushBack, ForceMode.Impulse);
    }
    void StartGrab()
    {
        state = State.Grabbing;
        rb.linearVelocity = Vector3.zero;
        lurchQueued = false;
    }

    void DoLurch()
    {
        lurchTimer = lurchInterval;
        lurchQueued = true;
        tilt.y += lurchForwardKick;
        tilt.x += Random.Range(-lurchSideKick, lurchSideKick);
        float side = tilt.x / fallAngle;
        lurchDirection = (transform.forward + transform.right * side * lurchSteer).normalized;
        dip = dipAmount;
    }

    void Fall()
    {
        state = State.Fallen;
        fallenTimer = getUpTime;
        fallTarget = tilt.normalized * 90f;
        rb.linearVelocity = Vector3.zero;
        lurchQueued = false;

        health.TakeDamage(1);
    }

    void GetUp()
    {
        state = State.Standing;
        tilt = Vector2.zero;
        dip = dipAmount;
        lurchTimer = lurchInterval;
        Debug.Log("Got back up!");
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