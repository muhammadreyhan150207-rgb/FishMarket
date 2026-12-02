using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BoatController : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private Transform seatPoint;
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private float boardRadius = 2.2f;

    [Header("Gerak Sampan di Atas Air")]
    [SerializeField] private float boatMoveSpeed = 5.5f;
    [SerializeField] private float boatAcceleration = 35f;
    [SerializeField] private float boatDeceleration = 40f;
    [SerializeField] private float minBoatX = -15f;
    [SerializeField] private float maxBoatX = 15f;

    [Header("Offset Keluar Sampan")]
    [SerializeField] private Vector3 exitOffset = new Vector3(0f, 0.4f, 0f);

    [Header("Gravitasi Player Saat Turun")]
    [SerializeField] private float playerExitGravityScale = 2.5f;

    private Rigidbody2D boatRb;
    private Transform playerTransform;
    private Rigidbody2D playerRb;
    private Collider2D playerCollider;
    private Collider2D boatCollider;
    private PlayerController playerController;

    private bool isPlayerOnBoat = false;
    private float boatInputX;
    private float currentBoatSpeedX;

    private void Awake()
    {
        boatRb = GetComponent<Rigidbody2D>();
        boatRb.bodyType = RigidbodyType2D.Kinematic;
        boatRb.simulated = true;
        boatRb.gravityScale = 0f;
        boatRb.constraints = RigidbodyConstraints2D.FreezeRotation;

        boatCollider = GetComponent<Collider2D>();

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
                ExitBoat();
            }
            else if (CanBoardBoat())
            {
                EnterBoat();
            }
        }

        boatInputX = isPlayerOnBoat ? Input.GetAxisRaw("Horizontal") : 0f;
    }

    private void FixedUpdate()
    {
        float targetSpeedX = isPlayerOnBoat ? boatInputX * boatMoveSpeed : 0f;
        float accelRate = Mathf.Abs(targetSpeedX) > 0.01f ? boatAcceleration : boatDeceleration;
        currentBoatSpeedX = Mathf.MoveTowards(currentBoatSpeedX, targetSpeedX, accelRate * Time.fixedDeltaTime);

        Vector2 nextPos = boatRb.position + new Vector2(currentBoatSpeedX * Time.fixedDeltaTime, 0f);
        nextPos.x = Mathf.Clamp(nextPos.x, minBoatX, maxBoatX);

        boatRb.MovePosition(nextPos);

        if (isPlayerOnBoat && seatPoint != null && playerTransform != null)
        {
            playerTransform.position = seatPoint.position;
        }
    }

    private void LateUpdate()
    {
        // Kunci posisi tepat di SeatPoint tiap frame agar tidak meleset saat sampan bergerak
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

    public void EnterBoat()
    {
        if (isPlayerOnBoat || playerTransform == null) return;

        isPlayerOnBoat = true;
        currentBoatSpeedX = 0f;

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

        if (seatPoint != null)
            playerTransform.position = seatPoint.position;
    }

    public void ExitBoat()
    {
        if (!isPlayerOnBoat || playerTransform == null) return;

        isPlayerOnBoat = false;
        boatInputX = 0f;
        currentBoatSpeedX = 0f;

        if (playerCollider != null && boatCollider != null)
            Physics2D.IgnoreCollision(playerCollider, boatCollider, false);

        if (seatPoint != null)
            playerTransform.position = seatPoint.position + exitOffset;

        if (playerRb != null)
        {
            playerRb.simulated = true;
            playerRb.gravityScale = playerExitGravityScale;
            playerRb.linearVelocity = Vector2.zero;
        }

        if (playerController != null)
            playerController.SetOnBoat(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, boardRadius);
    }
}