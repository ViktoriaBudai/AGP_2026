using UnityEngine;
using UnityEngine.InputSystem;

public abstract class CharacterBase : MonoBehaviour
{
    private const float GroundCheckSkinWidth = 0.01f;
    private const float GroundCheckRayDistance = 0.15f;
    private const float GroundCheckCornerInset = 0.05f;
    private const float MinimumMovementThreshold = 0.001f;
    private const float GroundNormalThreshold = 0.5f;

    [Header("Common Input Actions")]
    [SerializeField] protected InputActionReference moveAction;
    [SerializeField] protected InputActionReference jumpAction;
    [SerializeField] private InputActionReference sprintAction;

    [Header("Movement Settings")]
    [SerializeField] protected float moveSpeed = 5f;
    [SerializeField] protected float jumpForce = 5f;
    [SerializeField] protected float sprintSpeedMultiplier = 1.5f;

    [Header("Rotation Settings")]
    [SerializeField] protected float rotationSpeed = 10f;

    [Header("Audio Settings")]
    [SerializeField] private AudioClip sprintSound;
    [Range(0f, 1f)]
    [SerializeField] private float sprintSoundVolume = 1f;
    [SerializeField] private AudioSource audioSource;

    protected Rigidbody rb;
    protected Animator animator;
    protected Camera cam;

    protected bool isGrounded = true;
    protected bool isMoving = false;
    protected bool isSprinting = false;
    protected bool shouldProcessInput = false;

    public Animator Animator => animator;

    public bool IsCurrentCharacter() => shouldProcessInput;

    public float MoveSpeed
    {
        get => moveSpeed;
        set => moveSpeed = Mathf.Max(0f, value);
    }

    protected virtual void Awake()
    {
        InitializeComponents();
        ConfigureRigidbody();
    }

    private void InitializeComponents()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();
        cam = Camera.main;
    }

    private void ConfigureRigidbody()
    {
        if (rb != null)
        {
            rb.freezeRotation = true;
        }
    }

    public virtual void SwitchIn()
    {
        gameObject.SetActive(true);
        enabled = true;
        EnableInputActions();
        OnSwitchIn();
    }

    public virtual void SwitchOut()
    {
        OnSwitchOut();
        DisableInputActions();
    }

    protected virtual void OnSwitchIn() { }
    protected virtual void OnSwitchOut() { }

    public virtual void EnableInputActions()
    {
        EnableAction(moveAction);
        EnableAction(jumpAction);
        shouldProcessInput = true;
    }

    public virtual void DisableInputActions()
    {
        shouldProcessInput = false;
    }

    private void EnableAction(InputActionReference actionReference)
    {
        if (actionReference?.action != null)
        {
            actionReference.action.Enable();
        }
    }

    protected virtual void Update()
    {
        bool sprintPressed = GetSprintInput();
        SetSprinting(sprintPressed);
    }

    private bool GetSprintInput()
    {
        if (sprintAction?.action != null && sprintAction.action.enabled)
        {
            return sprintAction.action.IsPressed();
        }

        return Input.GetKey(KeyCode.LeftShift);
    }

    public virtual void Move(Vector2 input)
    {
        CheckGrounded();

        Vector3 direction = GetCameraRelativeDirection(input.x, input.y);
        isMoving = direction.sqrMagnitude > MinimumMovementThreshold;

        ApplyMovementVelocity(direction);
        HandleMovementEffects(direction);
    }

    private void ApplyMovementVelocity(Vector3 direction)
    {
        float currentSpeed = CalculateCurrentSpeed();
        Vector3 targetVelocity = direction * currentSpeed;

        Vector3 velocity = rb.linearVelocity;
        velocity.x = targetVelocity.x;
        velocity.z = targetVelocity.z;
        rb.linearVelocity = velocity;
    }

    private float CalculateCurrentSpeed()
    {
        return isSprinting ? moveSpeed * sprintSpeedMultiplier : moveSpeed;
    }

    protected virtual void CheckGrounded()
    {
        Collider collider = GetComponent<Collider>();
        if (collider == null)
        {
            isGrounded = false;
            return;
        }

        Vector3[] corners = GetGroundCheckCorners(collider.bounds);
        isGrounded = IsAnyCornerGrounded(corners);
    }

    private Vector3[] GetGroundCheckCorners(Bounds bounds)
    {
        float yOrigin = bounds.min.y + GroundCheckSkinWidth;

        return new Vector3[4]
        {
            new Vector3(bounds.min.x + GroundCheckCornerInset, yOrigin, bounds.min.z + GroundCheckCornerInset),
            new Vector3(bounds.max.x - GroundCheckCornerInset, yOrigin, bounds.min.z + GroundCheckCornerInset),
            new Vector3(bounds.min.x + GroundCheckCornerInset, yOrigin, bounds.max.z - GroundCheckCornerInset),
            new Vector3(bounds.max.x - GroundCheckCornerInset, yOrigin, bounds.max.z - GroundCheckCornerInset)
        };
    }

    private bool IsAnyCornerGrounded(Vector3[] corners)
    {
        foreach (Vector3 corner in corners)
        {
            if (Physics.Raycast(corner, Vector3.down, GroundCheckRayDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return true;
            }
        }
        return false;
    }

    public virtual void SetSprinting(bool sprint)
    {
        isSprinting = sprint;

        if (isSprinting && isMoving)
        {
            PlaySprintSound();
        }
        else
        {
            StopSprintSound();
        }
    }

    private void PlaySprintSound()
    {
        if (sprintSound == null || audioSource == null || audioSource.isPlaying)
        {
            return;
        }

        audioSource.PlayOneShot(sprintSound, sprintSoundVolume);
    }

    private void StopSprintSound()
    {
        if (audioSource != null)
        {
            audioSource.Stop();
        }
    }

    protected Vector3 GetCameraRelativeDirection(float horizontal, float vertical)
    {
        if (cam == null)
        {
            return new Vector3(horizontal, 0f, vertical).normalized;
        }

        Vector3 camForward = GetFlattenedDirection(cam.transform.forward);
        Vector3 camRight = GetFlattenedDirection(cam.transform.right);

        Vector3 direction = camForward * vertical + camRight * horizontal;
        return direction.sqrMagnitude > MinimumMovementThreshold ? direction.normalized : Vector3.zero;
    }

    private Vector3 GetFlattenedDirection(Vector3 direction)
    {
        direction.y = 0f;
        return direction.normalized;
    }

    protected virtual void HandleMovementEffects(Vector3 direction)
    {
        if (isMoving)
        {
            RotateTowardsMovementDirection(direction);
        }
    }

    private void RotateTowardsMovementDirection(Vector3 direction)
    {
        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime);
    }

    public virtual void Jump()
    {
        if (!isGrounded)
        {
            return;
        }

        ResetVerticalVelocity();
        ApplyJumpForce();
        TriggerJumpAnimation();

        isGrounded = false;
    }

    private void ResetVerticalVelocity()
    {
        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0f;
        rb.linearVelocity = velocity;
    }

    private void ApplyJumpForce()
    {
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
    }

    private void TriggerJumpAnimation()
    {
        if (animator != null)
        {
            animator.SetTrigger("Jump");
        }
    }

    protected virtual void OnCollisionEnter(Collision collision)
    {
        foreach (ContactPoint contact in collision.contacts)
        {
            if (IsGroundContact(contact))
            {
                isGrounded = true;
                break;
            }
        }
    }

    private bool IsGroundContact(ContactPoint contact)
    {
        return Vector3.Dot(contact.normal, Vector3.up) > GroundNormalThreshold;
    }
}