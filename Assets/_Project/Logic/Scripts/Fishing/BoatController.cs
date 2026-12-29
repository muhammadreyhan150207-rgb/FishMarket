using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BoatController : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private Transform seatPoint;
    [SerializeField] private Transform dockExitPoint; // Titik di atas permukaan jembatan dermaga
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private float boardRadius = 2.2f;
    [SerializeField] private float maxDockExitDistance = 2.5f;

    [Header("Flip Arah Perahu & Player")]
    [SerializeField] private Transform boatVisualToFlip;
    [SerializeField] private bool spriteFacesRightByDefault = true;

    [Header("Gerak Sampan di Atas Air")]
    [SerializeField] private float boatMoveSpeed = 5.5f;
    [SerializeField] private float boatAcceleration = 35f;
    [SerializeField] private float boatDeceleration = 40f;
    [SerializeField] private float minBoatX = -15f;
    [SerializeField] private float maxBoatX = 15f;

    [Header("Cegah Nembus Tanah & Dermaga")]
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField] private float collisionSkin = 0.05f;

    [Header("Offset Keluar ke Jembatan")]
    [SerializeField] private Vector3 exitOffset = new Vector3(0f, 0.25f, 0f);

    [Header("Gravitasi Player Saat Turun")]
    [SerializeField] private float playerExitGravityScale = 2.5f;

    [Header("SFX Sampan Jalan")]
    [SerializeField] private bool enableBoatMoveSFX = true;
    [SerializeField] private float minSpeedForSound = 0.15f;

    private Rigidbody2D boatRb;
    private Transform playerTransform;
    private Rigidbody2D playerRb;
    private Collider2D playerCollider;
    private BoxCollider2D boatBoxCollider;
    private Collider2D boatCollider;
    private PlayerController playerController;

    private bool isPlayerOnBoat = false;
    private float boatInputX;
    private float currentBoatSpeedX;
    private bool lastBoatMovingState = false;
    private int boatFacingDirection = 1;

    private void Awake()
    {
        boatRb = GetComponent<Rigidbody2D>();
        boatRb.bodyType = RigidbodyType2D.Kinematic;
        boatRb.simulated = true;
        boatRb.gravityScale = 0f;
        boatRb.constraints = RigidbodyConstraints2D.FreezeRotation;

        boatCollider = GetComponent<Collider2D>();
        boatBoxCollider = GetComponent<BoxCollider2D>();

        if (boatVisualToFlip == null)
        {
            boatVisualToFlip = transform;
        }

        if (playerController == null)
            playerController = FindFirstObjectByType<PlayerController>();

        if (playerController != null)
        {
            playerTransform = playerController.transform;
            playerRb = playerController.GetComponent<Rigidbody2D>();
            playerCollider = playerController.GetComponent<Collider2D>();
        }
    }

    private void Update()
    {
        if (playerTransform == null) return;

        if (Input.GetKeyDown(interactKey))
        {
            if (isPlayerOnBoat)
            {
                if (CanExitAtDock())
                {
                    ExitBoat();
                }
            }
            else if (CanBoardBoat())
            {
                EnterBoat();
            }
        }

        boatInputX = isPlayerOnBoat ? Input.GetAxisRaw("Horizontal") : 0f;

        if (isPlayerOnBoat && Mathf.Abs(boatInputX) > 0.01f)
        {
            int newDir = boatInputX > 0f ? 1 : -1;
            if (newDir != boatFacingDirection)
            {
                boatFacingDirection = newDir;
                ApplyBoatAndPlayerFlip();
            }
        }
    }

    private void ApplyBoatAndPlayerFlip()
    {
        if (boatVisualToFlip != null)
        {
            float signX = spriteFacesRightByDefault ? boatFacingDirection : -boatFacingDirection;
            Vector3 scale = boatVisualToFlip.localScale;
            scale.x = Mathf.Abs(scale.x) * signX;
            boatVisualToFlip.localScale = scale;
        }

        if (playerController != null)
        {
            playerController.SetFacingDirection(boatFacingDirection);
        }
    }

    private void FixedUpdate()
    {
        float targetSpeedX = isPlayerOnBoat ? boatInputX * boatMoveSpeed : 0f;
        float accelRate = Mathf.Abs(targetSpeedX) > 0.01f ? boatAcceleration : boatDeceleration;
        currentBoatSpeedX = Mathf.MoveTowards(currentBoatSpeedX, targetSpeedX, accelRate * Time.fixedDeltaTime);

        float deltaX = currentBoatSpeedX * Time.fixedDeltaTime;
        float targetX = Mathf.Clamp(boatRb.position.x + deltaX, minBoatX, maxBoatX);
        float actualDeltaX = targetX - boatRb.position.x;

        if (Mathf.Abs(actualDeltaX) > 0.0001f && IsBlockedHorizontally(actualDeltaX))
        {
            actualDeltaX = 0f;
            currentBoatSpeedX = 0f;
        }

        Vector2 nextPos = new Vector2(boatRb.position.x + actualDeltaX, boatRb.position.y);
        boatRb.MovePosition(nextPos);

        bool isActuallyMoving = isPlayerOnBoat
            && Mathf.Abs(actualDeltaX) > 0.0001f
            && Mathf.Abs(currentBoatSpeedX) >= minSpeedForSound;

        UpdateBoatSound(isActuallyMoving);

        if (isPlayerOnBoat && seatPoint != null && playerTransform != null)
        {
            playerTransform.position = seatPoint.position;
        }
    }

    private void UpdateBoatSound(bool isMoving)
    {
        bool shouldPlay = enableBoatMoveSFX && isMoving;
        if (shouldPlay == lastBoatMovingState) return;

        lastBoatMovingState = shouldPlay;
        if (FishingAudioManager.Instance != null)
        {
            FishingAudioManager.Instance.SetBoatMoving(shouldPlay);
        }
    }

    private void StopBoatSoundImmediate()
    {
        lastBoatMovingState = false;
        if (FishingAudioManager.Instance != null)
        {
            FishingAudioManager.Instance.StopBoatLoop();
        }
    }

    private bool IsBlockedHorizontally(float deltaX)
    {
        if (obstacleLayer.value == 0 || boatBoxCollider == null)
            return false;

        Vector2 direction = deltaX > 0f ? Vector2.right : Vector2.left;
        float distance = Mathf.Abs(deltaX) + collisionSkin;

        Bounds bounds = boatBoxCollider.bounds;
        Vector2 boxSize = new Vector2(bounds.size.x * 0.9f, bounds.size.y * 0.8f);
        RaycastHit2D hit = Physics2D.BoxCast(bounds.center, boxSize, 0f, direction, distance, obstacleLayer);

        return hit.collider != null && hit.collider != boatCollider && hit.collider != playerCollider;
    }

    private void LateUpdate()
    {
        if (isPlayerOnBoat && seatPoint != null && playerTransform != null)
        {
            playerTransform.position = seatPoint.position;
        }
    }

    private bool CanBoardBoat()
    {
        float dist = Vector2.Distance(playerTransform.position, transform.position);
        return dist <= boardRadius;
    }

    public bool CanExitAtDock()
    {
        if (dockExitPoint == null) return false;
        float dist = Vector2.Distance(transform.position, dockExitPoint.position);
        return dist <= maxDockExitDistance;
    }

    public void EnterBoat()
    {
        if (isPlayerOnBoat || playerTransform == null) return;

        isPlayerOnBoat = true;
        currentBoatSpeedX = 0f;
        StopBoatSoundImmediate();

        if (FishingAudioManager.Instance != null)
            FishingAudioManager.Instance.PlayBoatTransitionSFX(true);

        if (playerController != null)
            playerController.SetOnBoat(true);

        if (playerRb != null)
        {
            playerRb.simulated = true;
            playerRb.linearVelocity = Vector2.zero;
            playerRb.gravityScale = 0f;
        }

        if (playerCollider != null && boatCollider != null)
            Physics2D.IgnoreCollision(playerCollider, boatCollider, true);

        ApplyBoatAndPlayerFlip();

        if (seatPoint != null)
            playerTransform.position = seatPoint.position;
    }

    public void ExitBoat()
    {
        if (!isPlayerOnBoat || playerTransform == null || !CanExitAtDock()) return;

        isPlayerOnBoat = false;
        boatInputX = 0f;
        currentBoatSpeedX = 0f;
        StopBoatSoundImmediate();

        if (FishingAudioManager.Instance != null)
            FishingAudioManager.Instance.PlayBoatTransitionSFX(false);

        if (playerCollider != null && boatCollider != null)
            Physics2D.IgnoreCollision(playerCollider, boatCollider, false);

        playerTransform.position = dockExitPoint.position + exitOffset;

        if (playerRb != null)
        {
            playerRb.simulated = true;
            playerRb.gravityScale = playerExitGravityScale;
            playerRb.linearVelocity = Vector2.zero;
        }

        if (playerController != null)
            playerController.SetOnBoat(false);
    }

    private void OnDisable()
    {
        StopBoatSoundImmediate();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, boardRadius);

        if (dockExitPoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(dockExitPoint.position, maxDockExitDistance);
        }
    }
}
