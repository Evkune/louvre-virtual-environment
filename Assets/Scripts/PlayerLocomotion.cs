using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerLocomotion : MonoBehaviour
{
    public Transform cameraPivot;
    public float walkSpeed = 4.5f;
    public float sprintSpeed = 7.2f;
    public float mouseSensitivity = 0.14f;
    public float gravity = -18f;

    private CharacterController controller;
    private InputAction moveAction;
    private InputAction lookAction;
    private InputAction sprintAction;

    private float pitch;
    private float verticalVelocity;
    private bool movementLocked;

    public bool IsCursorLocked => Cursor.lockState == CursorLockMode.Locked;
    public bool IsMovementLocked => movementLocked;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraPivot == null && Camera.main != null)
        {
            cameraPivot = Camera.main.transform;
        }
    }

    void Start()
    {
        if (InputSystem.actions != null)
        {
            moveAction = InputSystem.actions.FindAction("Move");
            lookAction = InputSystem.actions.FindAction("Look");
            sprintAction = InputSystem.actions.FindAction("Sprint");
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        HandlePointerLock();

        if (movementLocked)
        {
            return;
        }

        HandleLook();
        HandleMovement();
    }

    private void HandlePointerLock()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && IsCursorLocked)
        {
            ReleaseCursor();
            return;
        }

        if (movementLocked || IsCursorLocked || Mouse.current == null)
        {
            return;
        }

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }
            LockCursor();
        }
    }

    private void HandleLook()
    {
        if (!IsCursorLocked || lookAction == null || cameraPivot == null)
        {
            return;
        }

        Vector2 delta = lookAction.ReadValue<Vector2>() * mouseSensitivity;
        transform.Rotate(Vector3.up * delta.x);

        pitch = Mathf.Clamp(pitch - delta.y, -75f, 75f);
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void HandleMovement()
    {
        Vector2 input = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        bool sprinting = sprintAction != null && sprintAction.IsPressed();
        float speed = sprinting ? sprintSpeed : walkSpeed;

        Vector3 move = transform.right * input.x + transform.forward * input.y;
        if (move.sqrMagnitude > 1f)
        {
            move.Normalize();
        }

        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = move * speed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }

    public void SetMovementLocked(bool locked)
    {
        movementLocked = locked;
        if (locked)
        {
            ReleaseCursor();
        }
    }

    public void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void ReleaseCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void TeleportTo(Vector3 targetPosition)
    {
        controller.enabled = false;
        transform.position = targetPosition + Vector3.up * 0.05f;
        verticalVelocity = 0f;
        controller.enabled = true;
    }
}
