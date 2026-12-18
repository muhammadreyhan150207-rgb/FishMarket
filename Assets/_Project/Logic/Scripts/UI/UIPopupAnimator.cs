using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class UIPopupAnimator : MonoBehaviour
{
    public enum PopupStyle
    {
        SlideFromBottom,
        PaperPop,
        CirclePop
    }

    [Header("Target & Gaya")]
    [SerializeField] private RectTransform panelRect;
    [SerializeField] private CanvasGroup backdropGroup;
    [SerializeField] private PopupStyle style = PopupStyle.SlideFromBottom;

    [Header("Durasi & Offset")]
    [SerializeField] private float openDuration = 0.24f;
    [SerializeField] private float closeDuration = 0.18f;
    [SerializeField] private float slideDistanceY = 700f;
    [SerializeField] private float paperStartScale = 0.9f;
    [SerializeField] private float paperTiltAngle = -2.5f;
    [SerializeField] private float circleStartScale = 0.6f;
    [SerializeField] private float circleOvershootScale = 1.07f;
    [SerializeField] private bool useUnscaledTime = true;

    private CanvasGroup canvasGroup;
    private Vector2 shownAnchoredPos;
    private Vector3 shownScale;
    private Coroutine routine;
    private bool initialized;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (panelRect == null)
            panelRect = GetComponent<RectTransform>();

        shownAnchoredPos = panelRect.anchoredPosition;
        shownScale = panelRect.localScale;
        if (shownScale.sqrMagnitude < 0.0001f)
            shownScale = Vector3.one;

        initialized = true;
    }

    public void Open()
    {
        if (!initialized) Awake();

        gameObject.SetActive(true);
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Animate(true));
    }

    public void Close()
    {
        if (!gameObject.activeInHierarchy) return;
        if (!initialized) Awake();

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Animate(false));
    }

    private IEnumerator Animate(bool opening)
    {
        float duration = opening ? openDuration : closeDuration;
        float elapsed = 0f;

        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        Vector2 hiddenPos = shownAnchoredPos + new Vector2(0f, -slideDistanceY);
        Vector2 startPos = opening ? hiddenPos : panelRect.anchoredPosition;
        Vector2 endPos = opening ? shownAnchoredPos : hiddenPos;

        float startAlpha = opening ? 0f : canvasGroup.alpha;
        float endAlpha = opening ? 1f : 0f;

        float baseScaleX = Mathf.Abs(shownScale.x) > 0.0001f ? Mathf.Abs(shownScale.x) : 1f;
        float currentScaleMult = panelRect.localScale.x / baseScaleX;

        float startScaleMult = opening
            ? (style == PopupStyle.CirclePop ? circleStartScale : paperStartScale)
            : currentScaleMult;
        float endScaleMult = opening
            ? 1f
            : (style == PopupStyle.CirclePop ? circleStartScale : paperStartScale);

        float startRotZ = opening ? paperTiltAngle : panelRect.localEulerAngles.z;
        if (startRotZ > 180f) startRotZ -= 360f;
        float endRotZ = opening ? 0f : paperTiltAngle;

        if (opening)
        {
            canvasGroup.alpha = 0f;
            panelRect.anchoredPosition = shownAnchoredPos;

            if (style == PopupStyle.SlideFromBottom)
            {
                panelRect.anchoredPosition = hiddenPos;
                panelRect.localScale = shownScale;
                panelRect.localEulerAngles = Vector3.zero;
            }
            else if (style == PopupStyle.PaperPop)
            {
                panelRect.localScale = shownScale * paperStartScale;
                panelRect.localEulerAngles = new Vector3(0f, 0f, paperTiltAngle);
            }
            else
            {
                panelRect.localScale = shownScale * circleStartScale;
                panelRect.localEulerAngles = Vector3.zero;
            }
        }

        while (elapsed < duration)
        {
            elapsed += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            float rawT = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
            float eased = opening
                ? 1f - Mathf.Pow(1f - rawT, 3f)
                : rawT * rawT;

            canvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, eased);
            if (backdropGroup != null)
                backdropGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, eased);

            if (style == PopupStyle.SlideFromBottom)
            {
                panelRect.anchoredPosition = Vector2.Lerp(startPos, endPos, eased);
            }
            else if (style == PopupStyle.PaperPop)
            {
                panelRect.anchoredPosition = shownAnchoredPos;
                float mult = Mathf.Lerp(startScaleMult, endScaleMult, eased);
                panelRect.localScale = shownScale * mult;
                float z = Mathf.Lerp(startRotZ, endRotZ, eased);
                panelRect.localEulerAngles = new Vector3(0f, 0f, z);
            }
            else
            {
                panelRect.anchoredPosition = shownAnchoredPos;
                panelRect.localEulerAngles = Vector3.zero;

                float mult;
                if (opening)
                {
                    if (rawT < 0.7f)
                        mult = Mathf.Lerp(circleStartScale, circleOvershootScale, rawT / 0.7f);
                    else
                        mult = Mathf.Lerp(circleOvershootScale, 1f, (rawT - 0.7f) / 0.3f);
                }
                else
                {
                    mult = Mathf.Lerp(startScaleMult, circleStartScale, eased);
                }

                panelRect.localScale = shownScale * mult;
            }

            yield return null;
        }

        canvasGroup.alpha = endAlpha;
        if (backdropGroup != null)
            backdropGroup.alpha = endAlpha;

        if (style == PopupStyle.SlideFromBottom)
        {
            panelRect.anchoredPosition = endPos;
            panelRect.localScale = shownScale;
            panelRect.localEulerAngles = Vector3.zero;
        }
        else if (style == PopupStyle.PaperPop)
        {
            panelRect.anchoredPosition = shownAnchoredPos;
            panelRect.localScale = opening ? shownScale : shownScale * paperStartScale;
            panelRect.localEulerAngles = new Vector3(0f, 0f, opening ? 0f : paperTiltAngle);
        }
        else
        {
            panelRect.anchoredPosition = shownAnchoredPos;
            panelRect.localScale = opening ? shownScale : shownScale * circleStartScale;
            panelRect.localEulerAngles = Vector3.zero;
        }

        if (opening)
        {
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;
        }
        else
        {
            gameObject.SetActive(false);
        }

        routine = null;
    }
}
