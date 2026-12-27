using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float acceleration = 45f;
    [SerializeField] private float deceleration = 50f;
    [SerializeField] private float maxFallSpeed = -18f;

    [Header("Batas Mentok Scene (Opsional)")]
    [SerializeField] private bool useHorizontalBounds = false;
    [SerializeField] private float minX = -10f;
    [SerializeField] private float maxX = 10f;
    [SerializeField] private bool zeroVelocityAtBounds = true;

    [Header("Jump & Ground Check (Opsional)")]
    [SerializeField] private bool allowJump = true;
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private bool allowFallbackWithoutGroundCheck = true;

    [Header("SFX Langkah Kaki")]
    [SerializeField] private bool enableFootstepSFX = true;
    [SerializeField] private float stepInterval = 0.35f;
    [SerializeField] private string woodSurfaceTag = "WoodDock";
    [SerializeField] private bool forceHomeAudioController = false;

    [Header("Flip Sprite")]
    [SerializeField] private Transform visualToFlip;

    private Rigidbody2D rb;
    private Collider2D playerCollider;
    private float moveInputX;
    private bool isGrounded;
    private bool isWoodSurface;
    private bool wasWoodSurface;
    private bool hasSurfaceState;
    private bool isOnBoat;
    private float stepTimer;
    private int facingDirection = 1;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        if (visualToFlip == null)
        {
            visualToFlip = transform;
        }
    }

    private void Update()
    {
        if (isOnBoat)
        {
            moveInputX = 0f;
            stepTimer = 0f;
            StopFootstep();
            return;
        }

        moveInputX = Input.GetAxisRaw("Horizontal");

        if (Mathf.Abs(moveInputX) > 0.01f)
        {
            int newDir = moveInputX > 0f ? 1 : -1;
            if (newDir != facingDirection)
            {
                facingDirection = newDir;
                ApplyFlip();
            }
        }
        else
        {
            stepTimer = 0f;
        }

        CheckGroundAndSurface();

        if (allowJump && isGrounded && Input.GetButtonDown("Jump"))
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            isGrounded = false;
            stepTimer = 0f;
            StopFootstep();
        }

        HandleFootstepSFX();
    }

    private void FixedUpdate()
    {
        if (isOnBoat) return;

        float targetSpeedX = moveInputX * moveSpeed;
        float rate = Mathf.Abs(moveInputX) > 0.01f ? acceleration : deceleration;
        float newVelX = Mathf.MoveTowards(rb.linearVelocity.x, targetSpeedX, rate * Time.fixedDeltaTime);

        float newVelY = rb.linearVelocity.y;
        if (newVelY < maxFallSpeed)
        {
            newVelY = maxFallSpeed;
        }

        rb.linearVelocity = new Vector2(newVelX, newVelY);

        ApplyHorizontalBounds();
    }

    private void ApplyHorizontalBounds()
    {
        if (!useHorizontalBounds) return;

        float lower = Mathf.Min(minX, maxX);
        float upper = Mathf.Max(minX, maxX);

        Vector2 pos = rb.position;
        float clampedX = Mathf.Clamp(pos.x, lower, upper);

        if (!Mathf.Approximately(clampedX, pos.x))
        {
            pos.x = clampedX;
            rb.position = pos;

            if (zeroVelocityAtBounds)
            {
                Vector2 vel = rb.linearVelocity;
                if ((clampedX <= lower && vel.x < 0f) || (clampedX >= upper && vel.x > 0f))
                {
                    vel.x = 0f;
                    rb.linearVelocity = vel;
                }
            }
        }
    }

    public void SetHorizontalBounds(float newMinX, float newMaxX, bool enabled = true)
    {
        minX = newMinX;
        maxX = newMaxX;
        useHorizontalBounds = enabled;
    }

    private void CheckGroundAndSurface()
    {
        isGrounded = false;
        isWoodSurface = false;

        Vector2 checkOrigin = groundCheck != null
            ? (Vector2)groundCheck.position
            : (playerCollider != null
                ? new Vector2(playerCollider.bounds.center.x, playerCollider.bounds.min.y - 0.04f)
                : (Vector2)transform.position);

        if (groundCheck != null || allowFallbackWithoutGroundCheck)
        {
            int mask = groundLayer.value != 0 ? groundLayer.value : Physics2D.AllLayers;
            Collider2D[] hits = Physics2D.OverlapCircleAll(checkOrigin, groundCheckRadius, mask);

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];
                if (hit == null || hit.isTrigger) continue;
                if (hit == playerCollider || hit.transform.IsChildOf(transform)) continue;

                isGrounded = true;
                isWoodSurface = IsWoodCollider(hit);
                break;
            }
        }
    }

    private bool IsWoodCollider(Collider2D col)
    {
        if (string.IsNullOrEmpty(woodSurfaceTag)) return false;

        if (col.CompareTag(woodSurfaceTag)) return true;
        if (col.transform.parent != null && col.transform.parent.CompareTag(woodSurfaceTag)) return true;
        if (col.transform.root != null && col.transform.root.CompareTag(woodSurfaceTag)) return true;

        return false;
    }

    private void HandleFootstepSFX()
    {
        bool isActivelyWalking = enableFootstepSFX
            && !isOnBoat
            && isGrounded
            && Mathf.Abs(moveInputX) > 0.01f
            && Mathf.Abs(rb.linearVelocity.x) > 0.05f;

        if (!isActivelyWalking)
        {
            stepTimer = 0f;
            hasSurfaceState = false;
            StopFootstep();
            return;
        }

        if (hasSurfaceState && isWoodSurface != wasWoodSurface)
        {
            StopFootstep();
            PlayFootstepForCurrentSurface();
            stepTimer = stepInterval;
        }
        else if (!hasSurfaceState)
        {
            PlayFootstepForCurrentSurface();
            stepTimer = stepInterval;
        }
        else
        {
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f)
            {
                PlayFootstepForCurrentSurface();
                stepTimer = stepInterval;
            }
        }

        wasWoodSurface = isWoodSurface;
        hasSurfaceState = true;
    }

    private void PlayFootstepForCurrentSurface()
    {
        if (forceHomeAudioController && HomeAudioController.Instance != null)
        {
            HomeAudioController.Instance.PlayWalkSfx();
            return;
        }

        if (FishingAudioManager.Instance != null)
        {
            FishingAudioManager.Instance.PlayFootstepSFX(isWoodSurface);
            return;
        }

        HomeAudioController.Instance?.PlayWalkSfx();
    }

    private void StopFootstep()
    {
        if (!forceHomeAudioController && FishingAudioManager.Instance != null)
        {
            FishingAudioManager.Instance.StopFootstepSFX();
        }
    }

    public void SetFacingDirection(int direction)
    {
        if (direction == 0) return;
        int normalizedDir = direction > 0 ? 1 : -1;
        if (normalizedDir == facingDirection) return;

        facingDirection = normalizedDir;
        ApplyFlip();
    }

    private void ApplyFlip()
    {
        Vector3 scale = visualToFlip.localScale;
        scale.x = Mathf.Abs(scale.x) * facingDirection;
        visualToFlip.localScale = scale;
    }

    public void SetOnBoat(bool onBoat)
    {
        isOnBoat = onBoat;
        if (isOnBoat)
        {
            moveInputX = 0f;
            stepTimer = 0f;
            hasSurfaceState = false;
            StopFootstep();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }
        }
    }

    private void OnDisable()
    {
        hasSurfaceState = false;
        StopFootstep();
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }

        if (useHorizontalBounds)
        {
            float y = transform.position.y;
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(new Vector3(minX, y - 2f, 0f), new Vector3(minX, y + 2f, 0f));
            Gizmos.DrawLine(new Vector3(maxX, y - 2f, 0f), new Vector3(maxX, y + 2f, 0f));
        }
    }
}
