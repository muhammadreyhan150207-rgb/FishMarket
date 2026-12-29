using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    public enum SurfaceKind
    {
        None,
        Grass,
        Wood
    }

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
    [SerializeField] private float stepInterval = 0.32f;
    [SerializeField] private string grassSurfaceTag = "Grass";
    [SerializeField] private string woodSurfaceTag = "WoodDock";
    [SerializeField] private bool forceHomeAudioController = false;

    [Header("Flip Sprite")]
    [SerializeField] private Transform visualToFlip;

    private Rigidbody2D rb;
    private Collider2D playerCollider;
    private float moveInputX;
    private bool isGrounded;
    private SurfaceKind currentSurface = SurfaceKind.None;
    private SurfaceKind lastPlayedSurface = SurfaceKind.None;
    private bool wasWalking;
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
            wasWalking = false;
            lastPlayedSurface = SurfaceKind.None;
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
            wasWalking = false;
            lastPlayedSurface = SurfaceKind.None;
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
        currentSurface = SurfaceKind.None;

        Vector2 checkOrigin = groundCheck != null
            ? (Vector2)groundCheck.position
            : (playerCollider != null
                ? new Vector2(playerCollider.bounds.center.x, playerCollider.bounds.min.y - 0.04f)
                : (Vector2)transform.position);

        if (groundCheck != null || allowFallbackWithoutGroundCheck)
        {
            int mask = groundLayer.value != 0 ? groundLayer.value : Physics2D.AllLayers;
            Collider2D[] hits = Physics2D.OverlapCircleAll(checkOrigin, groundCheckRadius, mask);

            bool foundWood = false;
            bool foundGrass = false;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];
                if (hit == null || hit.isTrigger) continue;
                if (hit == playerCollider || hit.transform.IsChildOf(transform)) continue;

                isGrounded = true;
                SurfaceKind kind = ResolveSurfaceKind(hit);
                if (kind == SurfaceKind.Wood)
                {
                    foundWood = true;
                }
                else if (kind == SurfaceKind.Grass)
                {
                    foundGrass = true;
                }
            }

            if (foundWood)
                currentSurface = SurfaceKind.Wood;
            else if (foundGrass)
                currentSurface = SurfaceKind.Grass;
            else if (isGrounded)
                currentSurface = SurfaceKind.Grass;
        }
    }

    private SurfaceKind ResolveSurfaceKind(Collider2D col)
    {
        if (HasTagInHierarchy(col.transform, woodSurfaceTag))
            return SurfaceKind.Wood;

        if (HasTagInHierarchy(col.transform, grassSurfaceTag))
            return SurfaceKind.Grass;

        return SurfaceKind.None;
    }

    private bool HasTagInHierarchy(Transform target, string tagToCheck)
    {
        if (target == null || string.IsNullOrEmpty(tagToCheck)) return false;
        if (target.CompareTag(tagToCheck)) return true;
        if (target.parent != null && target.parent.CompareTag(tagToCheck)) return true;
        if (target.root != null && target.root.CompareTag(tagToCheck)) return true;
        return false;
    }

    private void HandleFootstepSFX()
    {
        bool hasMoveInput = Mathf.Abs(moveInputX) > 0.01f;
        bool isActivelyWalking = enableFootstepSFX
            && !isOnBoat
            && isGrounded
            && hasMoveInput;

        if (!isActivelyWalking)
        {
            stepTimer = 0f;
            wasWalking = false;
            lastPlayedSurface = SurfaceKind.None;
            StopFootstep();
            return;
        }

        bool justStartedWalking = !wasWalking;
        bool surfaceChanged = currentSurface != lastPlayedSurface;

        if (justStartedWalking || surfaceChanged)
        {
            PlayFootstepForCurrentSurface(forceImmediate: true);
            stepTimer = stepInterval;
        }
        else
        {
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f)
            {
                PlayFootstepForCurrentSurface(forceImmediate: false);
                stepTimer = stepInterval;
            }
        }

        wasWalking = true;
        lastPlayedSurface = currentSurface;
    }

    private void PlayFootstepForCurrentSurface(bool forceImmediate)
    {
        bool isWood = currentSurface == SurfaceKind.Wood;

        if (forceHomeAudioController && HomeAudioController.Instance != null)
        {
            HomeAudioController.Instance.PlayWalkSfx();
            return;
        }

        if (FishingAudioManager.Instance != null)
        {
            FishingAudioManager.Instance.PlayFootstepSFX(isWood, forceImmediate);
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
            wasWalking = false;
            lastPlayedSurface = SurfaceKind.None;
            StopFootstep();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }
        }
    }

    private void OnDisable()
    {
        wasWalking = false;
        lastPlayedSurface = SurfaceKind.None;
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
