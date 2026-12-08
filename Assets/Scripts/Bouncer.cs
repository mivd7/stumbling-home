using UnityEngine;

// Anything with this component knocks the player's balance when they bump into it.
public class Bouncer : MonoBehaviour
{
    [SerializeField] float tiltKick = 20f;   // degrees of tilt added on impact
    [SerializeField] float pushBack = 2f;    // physical shove away from the object (impulse)

    // TODO: two read-only properties, TiltKick and PushBack, that return the fields above
    //       hint: the same => pattern as IsDead in PlayerHealth
    public float TiltKick => tiltKick;
    public float PushBack => pushBack;
}