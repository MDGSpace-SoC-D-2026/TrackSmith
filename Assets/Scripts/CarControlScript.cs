using UnityEngine;
using UnityEngine.InputSystem;

public class CarControlScript : MonoBehaviour
{
    private float rawVertical;
    private float moveInput;
    private float turnInput;
    private bool isCarGrounded;

    [Header("Drag (Unity 6 linearDamping)")]
    public float airDrag = 0.5f;
    public float groundDrag = 2f;

    [Header("Speed & Steering")]
    public float fwdSpeed = 200f;
    public float revSpeed = 120f;
    public float turnSpeed = 120f;
    public float groundCheckDistance = 1f;
    public LayerMask groundLayer;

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
    }

    private void Update()
    {
        if (sphereRB == null)
        {
            return;
        }

        ReadInput();

        // Adjust speed for forward vs. reverse
        moveInput = rawVertical * (rawVertical > 0f ? fwdSpeed : revSpeed);

        // Follow the sphere's position
        transform.position = sphereRB.position;

        // Turn only when moving (matches your original behavior)
        float newRotation = turnInput * turnSpeed * Time.deltaTime * rawVertical;
        transform.Rotate(0f, newRotation, 0f, Space.World);

        // Raycast ground check
        RaycastHit hit;
        isCarGrounded = Physics.Raycast(
            origin: transform.position,
            direction: -transform.up,
            hitInfo: out hit,
            maxDistance: groundCheckDistance,
            layerMask: groundLayer
        );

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
    }

    private void FixedUpdate()
    {
        if (sphereRB == null)
        {
            return;
        }

        if (isCarGrounded)
        {
            sphereRB.AddForce(transform.forward * moveInput, ForceMode.Acceleration);
        }
        else
        {
            // Extra gravity while airborne
            sphereRB.AddForce(Vector3.down * 20f, ForceMode.Acceleration);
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