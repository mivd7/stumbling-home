using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class StumbleController : MonoBehaviour
{
    [SerializeField] float lurchForce = 8f;

    Rigidbody rb;
    bool forwardHeld;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        if (Keyboard.current == null) return;
        forwardHeld = Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed;
    }

    void FixedUpdate()
    {
        if (forwardHeld)
        {
            rb.AddForce(transform.forward * lurchForce, ForceMode.Force);
        }
    }
}