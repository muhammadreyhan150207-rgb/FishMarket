using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class UIAquariumFishMover : MonoBehaviour
{
    [Header("Gerak di Dalam Area UI")]
    public float moveSpeedX = 45f;
    public float bobAmplitudeY = 10f;
    public float bobFrequencyY = 2.5f;
    public bool spriteFacesRightByDefault = true;

    [Header("Jarak Aman dari Pinggir Akuarium")]
    public float paddingX = 12f;
    public float paddingY = 12f;

    private RectTransform rectTransform;
    private RectTransform swimBounds;
    private float baseY;
    private float directionX = 1f;
    private float phaseOffset;
    private float halfWidth;
    private float halfHeight;

    public void Initialize(RectTransform bounds, Sprite fishSprite, Vector2 startPos, float scaleMultiplier = 1f)
    {
        rectTransform = GetComponent<RectTransform>();
        swimBounds = bounds;

        Image img = GetComponent<Image>();
        if (img != null && fishSprite != null)
        {
            img.sprite = fishSprite;
            img.SetNativeSize();
            img.preserveAspect = true;
        }

        float finalScale = Mathf.Max(0.1f, scaleMultiplier);
        rectTransform.localScale = new Vector3(finalScale, finalScale, 1f);

        halfWidth = (rectTransform.rect.width * finalScale) * 0.5f;
        halfHeight = (rectTransform.rect.height * finalScale) * 0.5f;

        directionX = Random.value > 0.5f ? 1f : -1f;
        phaseOffset = Random.Range(0f, Mathf.PI * 2f);

        Rect area = swimBounds.rect;
        float minX = area.xMin + halfWidth + paddingX;
        float maxX = area.xMax - halfWidth - paddingX;
        float minY = area.yMin + halfHeight + bobAmplitudeY + paddingY;
        float maxY = area.yMax - halfHeight - bobAmplitudeY - paddingY;

        float clampedX = minX < maxX ? Mathf.Clamp(startPos.x, minX, maxX) : area.center.x;
        float clampedY = minY < maxY ? Mathf.Clamp(startPos.y, minY, maxY) : area.center.y;

        rectTransform.anchoredPosition = new Vector2(clampedX, clampedY);
        baseY = clampedY;

        UpdateFacing();
    }

    private void Update()
    {
        if (rectTransform == null || swimBounds == null) return;

        Rect area = swimBounds.rect;
        float minX = area.xMin + halfWidth + paddingX;
        float maxX = area.xMax - halfWidth - paddingX;

        float nextX = rectTransform.anchoredPosition.x + directionX * moveSpeedX * Time.deltaTime;

        if (minX < maxX)
        {
            if (nextX >= maxX)
            {
                nextX = maxX;
                directionX = -1f;
                UpdateFacing();
            }
            else if (nextX <= minX)
            {
                nextX = minX;
                directionX = 1f;
                UpdateFacing();
            }
        }
        else
        {
            nextX = area.center.x;
        }

        float minY = area.yMin + halfHeight + bobAmplitudeY + paddingY;
        float maxY = area.yMax - halfHeight - bobAmplitudeY - paddingY;
        float clampedBaseY = minY < maxY ? Mathf.Clamp(baseY, minY, maxY) : area.center.y;

        float offsetY = Mathf.Sin((Time.time * bobFrequencyY) + phaseOffset) * bobAmplitudeY;
        rectTransform.anchoredPosition = new Vector2(nextX, clampedBaseY + offsetY);
    }

    private void UpdateFacing()
    {
        bool faceRight = directionX >= 0f;
        float signX = spriteFacesRightByDefault ? (faceRight ? 1f : -1f) : (faceRight ? -1f : 1f);
        rectTransform.localScale = new Vector3(
            Mathf.Abs(rectTransform.localScale.x) * signX,
            rectTransform.localScale.y,
            rectTransform.localScale.z
        );
    }
}
