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

    [Header("Flip Sprite")]
    [SerializeField] private Transform visualToFlip;

    private Rigidbody2D rb;
    private float moveInput;
    private bool isGrounded;
    private bool isOnBoat;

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

        if (groundCheck != null)
        {
            isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        }

        FlipCharacter();

        if (allowJump && Input.GetButtonDown("Jump") && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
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