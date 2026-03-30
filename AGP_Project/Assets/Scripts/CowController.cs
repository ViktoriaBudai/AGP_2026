using UnityEngine;
using UnityEngine.InputSystem;

public class CowController : CharacterBase
{
    private const float MinimumInputThreshold = 0.01f;

    [Header("Cow-Specific Settings")]
    [SerializeField] private float cowMoveSpeed;
    [SerializeField] private float cowSprintMultiplier;
    
    private Vector2 moveInput;
    private float currentSpeed;

    protected override void Awake()
    {
        base.Awake();
        ApplyCowSpecificSettings();
    }

    private void ApplyCowSpecificSettings()
    {
        moveSpeed = cowMoveSpeed;
        sprintSpeedMultiplier = cowSprintMultiplier;
    }

    protected override void Update()
    {
        if (!shouldProcessInput)
        {
            return;
        }

        base.Update();
        ProcessInput();
        UpdateAnimator();
    }

    private void FixedUpdate()
    {
        Move(moveInput);
    }

    private void ProcessInput()
    {
        ReadMovementInput();
        ProcessJumpInput();
    }

    private void ReadMovementInput()
    {
        if (moveAction?.action != null && moveAction.action.enabled)
        {
            moveInput = moveAction.action.ReadValue<Vector2>();
        }
        else
        {
            moveInput = GetLegacyMovementInput();
        }
    }

    private Vector2 GetLegacyMovementInput()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        return new Vector2(horizontal, vertical);
    }

    private void ProcessJumpInput()
    {
        if (IsJumpPressed())
        {
            Jump();
        }
    }

    private bool IsJumpPressed()
    {
        if (jumpAction?.action != null)
        {
            return jumpAction.action.WasPressedThisFrame();
        }
        
        return Input.GetButtonDown("Jump");
    }

    private void UpdateAnimator()
    {
        if (Animator == null)
        {
            return;
        }
        
        currentSpeed = CalculateAnimationSpeed();
        float normalizedSpeed = currentSpeed / moveSpeed;

        SetAnimatorParameters(normalizedSpeed);
    }

    private float CalculateAnimationSpeed()
    {
        if (!isMoving)
        {
            return 0f;
        }
        
        return isSprinting ? moveSpeed * sprintSpeedMultiplier : moveSpeed;
    }

    private void SetAnimatorParameters(float normalizedSpeed)
    {
        Animator.SetFloat("Speed", normalizedSpeed);
        Animator.SetBool("IsGrounded", isGrounded);
        Animator.SetBool("IsMoving", isMoving);
        Animator.SetBool("IsSprinting", isSprinting && isMoving);
    }

    protected override void OnSwitchOut()
    {
        moveInput = Vector2.zero;
    }

    public bool IsSprintingWithMovement()
    {
        return isSprinting && isMoving;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = isGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
    }
}
