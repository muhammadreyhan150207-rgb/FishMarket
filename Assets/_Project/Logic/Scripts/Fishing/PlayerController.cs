using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float acceleration = 45f;
    [SerializeField] private float deceleration = 50f;
    [SerializeField] private float maxFallSpeed = -18f;

    [Header("Jump & Ground Check (Opsional)")]
    [SerializeField] private bool allowJump = true;
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;

    [Header("SFX Langkah Kaki")]
    [SerializeField] private bool enableFootstepSFX = true;
    [SerializeField] private float stepInterval = 0.35f;
    [SerializeField] private string woodSurfaceTag = "WoodDock";

    [Header("Flip Sprite")]
    [SerializeField] private Transform visualToFlip;

    private Rigidbody2D rb;
    private float moveInput;
    private bool isGrounded;
    private bool isOnBoat;
    private bool isOnWoodSurface;
    private float stepTimer;

    public bool IsOnBoat => isOnBoat;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void SetOnBoat(bool onBoat)
    {
        isOnBoat = onBoat;
        if (onBoat)
        {
            moveInput = 0f;
            isGrounded = false;
            stepTimer = 0f;
        }
    }

    private void Update()
    {
        moveInput = Input.GetAxisRaw("Horizontal");

        if (isOnBoat)
        {
            FlipCharacter();
            return;
        }

        CheckGroundAndSurface();
        FlipCharacter();
        HandleFootsteps();

        if (allowJump && Input.GetButtonDown("Jump") && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            stepTimer = 0f;
        }
    }

    private void CheckGroundAndSurface()
    {
        isGrounded = false;
        isOnWoodSurface = false;

        if (groundCheck == null) return;

        Collider2D hit = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        if (hit != null)
        {
            isGrounded = true;
            isOnWoodSurface = hit.CompareTag(woodSurfaceTag);
        }
    }

    private void HandleFootsteps()
    {
        if (!enableFootstepSFX || !isGrounded || isOnBoat)
        {
            stepTimer = 0f;
            return;
        }

        bool isMovingHorizontal = Mathf.Abs(moveInput) > 0.01f && Mathf.Abs(rb.linearVelocity.x) > 0.2f;
        if (!isMovingHorizontal)
        {
            stepTimer = 0f;
            return;
        }

        stepTimer -= Time.deltaTime;
        if (stepTimer <= 0f)
        {
            stepTimer = stepInterval;
            if (FishingAudioManager.Instance != null)
            {
                FishingAudioManager.Instance.PlayFootstepSFX(isOnWoodSurface);
            }
        }
    }

    private void FixedUpdate()
    {
        if (isOnBoat) return;

        float targetSpeedX = moveInput * moveSpeed;
        float speedDiff = targetSpeedX - rb.linearVelocity.x;
        float accelRate = (Mathf.Abs(targetSpeedX) > 0.01f) ? acceleration : deceleration;

        float newX = Mathf.MoveTowards(rb.linearVelocity.x, targetSpeedX, accelRate * Time.fixedDeltaTime);

        // Batasi kecepatan jatuh maksimal (terminal velocity) agar gravitasi tetap terkontrol
        float newY = Mathf.Max(rb.linearVelocity.y, maxFallSpeed);

        rb.linearVelocity = new Vector2(newX, newY);
    }

    private void FlipCharacter()
    {
        if (Mathf.Abs(moveInput) < 0.01f) return;

        Transform targetFlip = visualToFlip != null ? visualToFlip : transform;
        Vector3 scale = targetFlip.localScale;
        scale.x = Mathf.Sign(moveInput) * Mathf.Abs(scale.x);
        targetFlip.localScale = scale;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}