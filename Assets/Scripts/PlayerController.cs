using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Stats")]
    public float moveSpeed = 5f;
    public float jumpForce = 7f;

    [Header("Ground Check")]
    public Transform groundCheckPoint;
    public float groundCheckRadius = 0.25f;
    public LayerMask groundMask;

    [Header("Jump Tuning")]
    public float coyoteTime = 0.15f;
    public float jumpBufferTime = 0.15f;
    public float jumpCutMultiplier = 0.5f;
    public float apexHangGravityMultiplier = 0.5f;
    public float apexHangThreshold = 0.2f;

    [Header("Combat")]
    public GameObject projectilePrefab;
    public Transform firePoint;

    [Header("Rotation")]
    public float rotationSpeed = 15f;
    public float rightStickDeadzone = 0.1f;
    private float mouseDeadzone = 0.01f;

    private Rigidbody rb;
    private Camera mainCam;
    private PlayerInputActions inputActions;

    private Vector2 moveInput;
    private Vector2 lookInput;

    private Vector3 lastLookDir = Vector3.forward;
    private float baseGravity;

    private bool isGrounded;
    private float lastGroundedTime = -999f;
    private float lastJumpInputTime = -999f;

    private Vector2 lastMousePosition;

    private enum ActiveInput { Mouse, Controller }
    private ActiveInput currentInput = ActiveInput.Mouse;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        mainCam = Camera.main;

        inputActions = new PlayerInputActions();
        baseGravity = Physics.gravity.y;
        lastMousePosition = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
    }

    void OnEnable()
    {
        inputActions.Enable();
        inputActions.Player.Fire.performed += OnFire;
        inputActions.Player.Jump.performed += OnJumpPressed;
        inputActions.Player.Jump.canceled += OnJumpReleased;
    }

    void OnDisable()
    {
        inputActions.Player.Fire.performed -= OnFire;
        inputActions.Player.Jump.performed -= OnJumpPressed;
        inputActions.Player.Jump.canceled -= OnJumpReleased;
        inputActions.Disable();
    }

    void Update()
    {
        moveInput = inputActions.Player.Move.ReadValue<Vector2>();
        lookInput = inputActions.Player.Look.ReadValue<Vector2>();

        // --- Ground check ---
        isGrounded = Physics.CheckSphere(groundCheckPoint.position, groundCheckRadius, groundMask);
        if (isGrounded) lastGroundedTime = Time.time;

        // --- Jump buffer + coyote time ---
        if (Time.time - lastJumpInputTime <= jumpBufferTime &&
            Time.time - lastGroundedTime <= coyoteTime)
        {
            PerformJump();
            lastJumpInputTime = -999f;
        }

        // --- Apex hang ---
        if (!isGrounded && Mathf.Abs(rb.linearVelocity.y) < apexHangThreshold)
        {
            rb.AddForce(Vector3.up * (-baseGravity * (1 - apexHangGravityMultiplier)) * Time.deltaTime,
                        ForceMode.VelocityChange);
        }

        // --- Hybrid input detection ---
        Vector2 mousePos = Mouse.current != null ? Mouse.current.position.ReadValue() : lastMousePosition;
        Vector2 mouseDelta = mousePos - lastMousePosition;
        bool mouseMoved = mouseDelta.sqrMagnitude > mouseDeadzone;
        lastMousePosition = mousePos;

        bool stickUsed = Gamepad.current != null && lookInput.sqrMagnitude > rightStickDeadzone * rightStickDeadzone;

        // Switch input only on actual movement
        if (mouseMoved && currentInput != ActiveInput.Mouse)
        {
            currentInput = ActiveInput.Mouse;

            // Immediately update look direction from mouse
            Ray ray = mainCam.ScreenPointToRay(mousePos);
            Plane playerPlane = new Plane(Vector3.up, transform.position);
            if (playerPlane.Raycast(ray, out float distance))
            {
                Vector3 targetPoint = ray.GetPoint(distance);
                Vector3 lookDirMouse = targetPoint - transform.position;
                lookDirMouse.y = 0f;
                if (lookDirMouse.sqrMagnitude > 0.01f)
                    lastLookDir = lookDirMouse.normalized;
            }
        }
        else if (stickUsed && currentInput != ActiveInput.Controller)
        {
            currentInput = ActiveInput.Controller;

            // Immediately update look direction from controller
            Vector3 lookDir = new Vector3(lookInput.x, 0, lookInput.y);
            if (lookDir.sqrMagnitude > 0.01f)
                lastLookDir = lookDir.normalized;
        }

        // --- Rotation ---
        if (currentInput == ActiveInput.Controller)
        {
            if (lookInput.sqrMagnitude > 0.01f)
                lastLookDir = new Vector3(lookInput.x, 0, lookInput.y).normalized;

            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(lastLookDir, Vector3.up),
                rotationSpeed * Time.deltaTime);
        }
        else
        {
            if (Mouse.current != null)
            {
                Ray ray = mainCam.ScreenPointToRay(mousePos);
                Plane playerPlane = new Plane(Vector3.up, transform.position);
                if (playerPlane.Raycast(ray, out float distance))
                {
                    Vector3 targetPoint = ray.GetPoint(distance);
                    Vector3 lookDirMouse = targetPoint - transform.position;
                    lookDirMouse.y = 0f;
                    if (lookDirMouse.sqrMagnitude > 0.01f)
                    {
                        lastLookDir = lookDirMouse.normalized;
                        transform.forward = lastLookDir; // snap instantly
                    }
                }
            }
        }
    }

    void FixedUpdate()
    {
        Vector3 move = new Vector3(moveInput.x, 0, moveInput.y).normalized;
        Vector3 currentVel = rb.linearVelocity;
        Vector3 targetVel = move * moveSpeed;
        rb.linearVelocity = new Vector3(targetVel.x, currentVel.y, targetVel.z);
    }

    private void OnFire(InputAction.CallbackContext ctx)
    {
        if (ctx.performed)
        {
            GameObject proj = Instantiate(projectilePrefab, firePoint.position, Quaternion.LookRotation(transform.forward));
            Rigidbody rbProj = proj.GetComponent<Rigidbody>();
            if (rbProj != null) rbProj.linearVelocity = transform.forward * 10f;
        }
    }

    private void OnJumpPressed(InputAction.CallbackContext ctx)
    {
        if (ctx.performed) lastJumpInputTime = Time.time;
    }

    private void OnJumpReleased(InputAction.CallbackContext ctx)
    {
        if (ctx.canceled && rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x,
                                      rb.linearVelocity.y * jumpCutMultiplier,
                                      rb.linearVelocity.z);
        }
    }

    private void PerformJump()
    {
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        lastGroundedTime = -999f;
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheckPoint != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(groundCheckPoint.position, groundCheckRadius);
        }
    }
}
