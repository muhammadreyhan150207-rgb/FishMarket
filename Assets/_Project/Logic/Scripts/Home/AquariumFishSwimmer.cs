using UnityEngine;

public class AquariumFishSwimmer : MonoBehaviour
{
    [Header("Gerak Kiri-Kanan")]
    [SerializeField] private float swimSpeed = 1.2f;
    [SerializeField] private float minLocalX = -1.5f;
    [SerializeField] private float maxLocalX = 1.5f;
    [SerializeField] private bool spriteFacesRightByDefault = true;

    [Header("Referensi Visual")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    private int direction = 1; // 1 = kanan, -1 = kiri
    private float fixedLocalY;
    private float fixedLocalZ;
    private Vector3 baseScale;

    private void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        baseScale = transform.localScale;
        fixedLocalY = transform.localPosition.y;
        fixedLocalZ = transform.localPosition.z;
    }

    public void InitializeSwim(Sprite fishSprite, float minX, float maxX, float speed, int startDirection = 1)
    {
        minLocalX = Mathf.Min(minX, maxX);
        maxLocalX = Mathf.Max(minX, maxX);
        swimSpeed = Mathf.Max(0.1f, speed);
        direction = startDirection >= 0 ? 1 : -1;

        if (spriteRenderer != null && fishSprite != null)
        {
            spriteRenderer.sprite = fishSprite;
        }

        float startX = Mathf.Clamp(transform.localPosition.x, minLocalX, maxLocalX);
        transform.localPosition = new Vector3(startX, fixedLocalY, fixedLocalZ);
        ApplyFacing();
    }

    private void Update()
    {
        float nextX = transform.localPosition.x + (direction * swimSpeed * Time.deltaTime);

        if (nextX >= maxLocalX)
        {
            nextX = maxLocalX;
            direction = -1;
            ApplyFacing();
        }
        else if (nextX <= minLocalX)
        {
            nextX = minLocalX;
            direction = 1;
            ApplyFacing();
        }

        transform.localPosition = new Vector3(nextX, fixedLocalY, fixedLocalZ);
    }

    private void ApplyFacing()
    {
        float sign = spriteFacesRightByDefault ? direction : -direction;
        float absX = Mathf.Abs(baseScale.x);
        transform.localScale = new Vector3(absX * sign, baseScale.y, baseScale.z);
    }
}