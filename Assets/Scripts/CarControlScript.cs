using UnityEngine;
using UnityEngine.InputSystem;

public class CarControlScript : MonoBehaviour
{
  private float rawVertical;
  private float moveForce;
  private float turnInput;
  private bool isCarGrounded;

  [Header("Drag (Unity 6 linearDamping)")]
  public float airDrag = 0.2f;
  public float groundDrag = 1.6f;

  [Header("Speed, Steering & Grip")]
  public float fwdAccel = 35f;
  public float revAccel = 22f;
  public float maxForwardSpeed = 24f;
  public float maxReverseSpeed = 12f;
  public float turnSpeed = 140f;
  public float lateralGrip = 12f;
  public float airGravity = 20f;

  [Header("Ground Check")]
  public float groundCheckOriginOffset = 0.25f;
  public float groundCheckDistance = 1.5f;
  public LayerMask groundLayer = ~0;

  [Header("Physics")]
  public Rigidbody sphereRB;

  private void Start()
  {
    if (sphereRB == null)
    {
      return;
    }

    // Detach the physics sphere from the car root so position sync doesn't fight child transforms
    sphereRB.transform.SetParent(null);
    sphereRB.interpolation = RigidbodyInterpolation.Interpolate;
  }

  private void Update()
  {
    if (sphereRB == null)
    {
      return;
    }

    ReadInput();

    // Follow the sphere's position
    transform.position = sphereRB.position;

    // Raycast ground check from slightly above sphere center so slopes don't cause false misses
    Vector3 rayOrigin = transform.position + Vector3.up * groundCheckOriginOffset;
    RaycastHit hit;
    isCarGrounded = Physics.Raycast(
        origin: rayOrigin,
        direction: -Vector3.up,
        hitInfo: out hit,
        maxDistance: groundCheckDistance,
        layerMask: groundLayer,
        queryTriggerInteraction: QueryTriggerInteraction.Ignore
    );

    // Turn only when there is throttle input, scaling smoothly with speed
    float flatSpeed = new Vector3(sphereRB.linearVelocity.x, 0f, sphereRB.linearVelocity.z).magnitude;
    float speedFactor = Mathf.Clamp01(flatSpeed / 4f);
    float reverseSign = rawVertical < -0.01f ? -1f : 1f;

    if (Mathf.Abs(rawVertical) > 0.01f && isCarGrounded)
    {
      float newRotation = turnInput * turnSpeed * speedFactor * reverseSign * Time.deltaTime;
      transform.Rotate(0f, newRotation, 0f, Space.World);
    }

    // Align car to ground normal only when grounded
    if (isCarGrounded)
    {
      Quaternion targetAlign = Quaternion.FromToRotation(transform.up, hit.normal) * transform.rotation;
      transform.rotation = Quaternion.Slerp(transform.rotation, targetAlign, 12f * Time.deltaTime);
      sphereRB.linearDamping = groundDrag;
    }
    else
    {
      sphereRB.linearDamping = airDrag;
    }

    moveForce = rawVertical * (rawVertical > 0f ? fwdAccel : revAccel);
  }

  private void FixedUpdate()
  {
    if (sphereRB == null)
    {
      return;
    }

    Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
    if (flatForward.sqrMagnitude < 0.001f)
    {
      flatForward = transform.forward;
    }

    if (isCarGrounded)
    {
      sphereRB.AddForce(flatForward * moveForce, ForceMode.Acceleration);

      // Kill sideways ice-skating so corners carve like tires
      float lateralSpeed = Vector3.Dot(sphereRB.linearVelocity, transform.right);
      sphereRB.AddForce(-transform.right * lateralSpeed * lateralGrip, ForceMode.Acceleration);
    }
    else
    {
      sphereRB.AddForce(Vector3.down * airGravity, ForceMode.Acceleration);
    }

    // Clamp horizontal speed so acceleration stays controllable
    Vector3 vel = sphereRB.linearVelocity;
    Vector3 flatVel = new Vector3(vel.x, 0f, vel.z);
    float speedLimit = rawVertical < -0.01f ? maxReverseSpeed : maxForwardSpeed;

    if (flatVel.magnitude > speedLimit)
    {
      Vector3 clamped = flatVel.normalized * speedLimit;
      sphereRB.linearVelocity = new Vector3(clamped.x, vel.y, clamped.z);
    }
  }

  private void ReadInput()
  {
    rawVertical = 0f;
    turnInput = 0f;

    Keyboard keyboard = Keyboard.current;
    if (keyboard == null)
    {
      return;
    }

    if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
    {
      rawVertical += 1f;
    }
    if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
    {
      rawVertical -= 1f;
    }

    if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
    {
      turnInput += 1f;
    }
    if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
    {
      turnInput -= 1f;
    }
  }
}
