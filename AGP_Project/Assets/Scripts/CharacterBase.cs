using UnityEngine;
using UnityEngine.InputSystem;

public abstract class CharacterBase : MonoBehaviour
{

    [Header("Common Input Actions")]
    [SerializeField] protected InputActionReference moveAction;
    [SerializeField] protected InputActionReference jumpAction;
    [SerializeField] private InputActionReference sprintAction;


    [Header("Movement Settings")]
    [SerializeField] protected float moveSpeed = 5f;
    [SerializeField] protected float jumpForce = 5f;
    [SerializeField] protected float sprintSpeedMultiplier = 1.5f;

    protected Rigidbody rb;
    protected Animator animator;
    protected Camera cam;

    protected bool isGrounded = true;
    protected bool isMoving = false;
    protected bool isSprinting = false;
    protected bool shouldProcessInput = false;

    [Header("Rotation Settings")]
    [SerializeField] protected float rotationSpeed = 10f;

    [Header("Audio Settings")]
    [Tooltip("Audio clip to play when sprinting")]
    [SerializeField] private AudioClip sprintSound;
    [Tooltip("Volume for sprint sound (0-1)")]
    [Range(0f, 1f)]
    [SerializeField] private float sprintSoundVolume = 1f;
    [Tooltip("AudioSource for playing sprint sounds (must be assigned manually)")]
    [SerializeField] private AudioSource audioSource;

    public Animator Animator => animator;



    // Returns true if this character is the current active character 
    public bool IsCurrentCharacter()
    {
        return shouldProcessInput;
    }


    public float MoveSpeed
    {
        get => moveSpeed;
        set => moveSpeed = value;
    }

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();
        cam = Camera.main;

        if (rb != null)
        {
            //rb.interpolation = RigidbodyInterpolation.Interpolate;
            //rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.freezeRotation = true; // prevent torque spin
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
        //enabled = false;
        // Note: We don't deactivate the GameObject to keep other components working
    }

    // Override these in derived classes for custom switch behavior
    protected virtual void OnSwitchIn() { }
    protected virtual void OnSwitchOut() { }

    // Input action management - override in derived classes if needed
    public virtual void EnableInputActions()
    {
        if (moveAction != null && moveAction.action != null)
            moveAction.action.Enable();
        if (jumpAction != null && jumpAction.action != null)
            jumpAction.action.Enable();

        shouldProcessInput = true;
    }

    public virtual void DisableInputActions()
    {
        shouldProcessInput = false;
        // if (moveAction != null && moveAction.action != null)
        //     moveAction.action.Disable();
        // if (jumpAction != null && jumpAction.action != null)
        //     jumpAction.action.Disable();
    }



    protected virtual void Update()
    {
        // Sprint input handling (Input System + fallback)
        bool sprintPressed = false;
        if (sprintAction != null && sprintAction.action.enabled)
        {
            sprintPressed = sprintAction.action.IsPressed();
        }
        else
        {
            // Fallback for keyboard
            sprintPressed = Input.GetKey(KeyCode.LeftShift);
        }
        SetSprinting(sprintPressed);
    }


    // Physics-based move (XZ only)
    public virtual void Move(Vector2 input)
    {
        // Update ground detection
        CheckGrounded();

        Vector3 direction = GetCameraRelativeDirection(input.x, input.y);

        isMoving = direction.sqrMagnitude > 0.001f;

        float currentSpeed = isSprinting ? moveSpeed * sprintSpeedMultiplier : moveSpeed;
        Vector3 targetVelocity = direction * currentSpeed;

        Vector3 v = rb.linearVelocity;
        v.x = targetVelocity.x;
        v.z = targetVelocity.z;
        rb.linearVelocity = v;

        HandleMovementEffects(direction);
    }

    /// <summary>
    /// Check if character is grounded using raycasts from four corners of collider
    /// </summary>
    protected virtual void CheckGrounded()
    {
        if (rb != null)
        {
            var col = GetComponent<Collider>();
            if (col != null)
            {
                Bounds bounds = col.bounds;
                float skinWidth = 0.01f;
                float rayDistance = 0.15f;
                float yOrigin = bounds.min.y + skinWidth;

                // Inset corners slightly to avoid edge cases
                float inset = 0.05f;
                Vector3[] corners = new Vector3[4]
                {
                    new Vector3(bounds.min.x + inset, yOrigin, bounds.min.z + inset), // Front-left
                    new Vector3(bounds.max.x - inset, yOrigin, bounds.min.z + inset), // Front-right
                    new Vector3(bounds.min.x + inset, yOrigin, bounds.max.z - inset), // Back-left
                    new Vector3(bounds.max.x - inset, yOrigin, bounds.max.z - inset)  // Back-right
                };

                // Check if any corner detects ground
                isGrounded = false;
                RaycastHit hit;
                for (int i = 0; i < corners.Length; i++)
                {
                    bool hitGround = Physics.Raycast(corners[i], Vector3.down, out hit, rayDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

                    if (hitGround)
                    {
                        isGrounded = true;
                    }

                    // Visualize each raycast
                    //Debug.DrawRay(corners[i], Vector3.down * rayDistance, hitGround ? Color.green : Color.red);
                }
            }
            else
            {
                isGrounded = false;
            }
        }
    }

    #region Sprinting
    public virtual void SetSprinting(bool sprint)
    {
        isSprinting = sprint;
        if (isSprinting)
        {
            if (isMoving)
            {
                PlaySprintSound();
            }
            Debug.Log("Sprinting");
        }
        else
        {
            audioSource.Stop();
            Debug.Log("Not sprinting");
        }
    }

    private void PlaySprintSound()
    {
        if (sprintSound != null && audioSource != null)
        {
            // If the audio is not already playing, play the sprint sound
            if (!audioSource.isPlaying)
            {
                audioSource.PlayOneShot(sprintSound, sprintSoundVolume);
            }
        }
    }
    #endregion

    protected Vector3 GetCameraRelativeDirection(float horizontal, float vertical)
    {
        if (cam == null) return new Vector3(horizontal, 0f, vertical).normalized;

        Vector3 camForward = cam.transform.forward; camForward.y = 0f; camForward.Normalize();
        Vector3 camRight = cam.transform.right; camRight.y = 0f; camRight.Normalize();

        Vector3 dir = camForward * vertical + camRight * horizontal;
        return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.zero;
    }

    protected virtual void HandleMovementEffects(Vector3 direction)
    {
        if (isMoving)
        {
            Quaternion target = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, rotationSpeed * Time.fixedDeltaTime);
        }

        // NOTE: Do not set animation Speed here. Derived controllers (e.g., MouseController)
        // handle animator parameters to avoid conflicting writes.
    }

    public virtual void Jump()
    {
        if (!isGrounded)
        {
            Debug.Log("Cannot jump: not grounded");
            return;
        }

        Vector3 v = rb.linearVelocity;
        v.y = 0f;
        rb.linearVelocity = v;

        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        isGrounded = false; // prevent multiple jumps until landing

        if (animator != null)
            animator.SetTrigger("Jump");
    }

    protected virtual void OnCollisionEnter(Collision collision)
    {
        foreach (var contact in collision.contacts)
        {
            if (Vector3.Dot(contact.normal, Vector3.up) > 0.5f)
            {
                isGrounded = true;
                break;
            }
        }
    }
}