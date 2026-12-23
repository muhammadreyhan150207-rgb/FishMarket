using System.Collections;
using UnityEngine;
using TMPro;

public class SleepController : MonoBehaviour
{
    [Header("Interaksi Tempat Tidur")]
    [SerializeField] private KeyCode sleepKey = KeyCode.E;
    [SerializeField] private GameObject promptObject;

    [Header("Referensi UI Transisi")]
    [SerializeField] private CanvasGroup blankScreenGroup;
    [SerializeField] private CanvasGroup dayTextGroup;
    [SerializeField] private TMP_Text dayText;

    [Header("Pengaturan Durasi Transisi")]
    [SerializeField] private float screenFadeDuration = 0.7f;
    [SerializeField] private float textFadeDuration = 0.45f;
    [SerializeField] private float holdDayDuration = 1.2f;

    [Header("Intro Day 1 Saat Mulai Play")]
    [SerializeField] private bool playDayOneIntroOnStart = true;
    [SerializeField] private float startIntroDelay = 0.1f;
    [SerializeField] private bool playExtraSfxOnStartIntro = false;

    [Header("Kunci Gerak Player")]
    [SerializeField] private PlayerController playerController;

    // Static agar tetap tersimpan meskipun pindah scene
    private static int lastShownIntroDay = -1;

    private bool isPlayerInRange = false;
    private bool isSleeping = false;
    private bool isPlayingIntro = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        lastShownIntroDay = -1;
    }

    private void Start()
    {
        if (promptObject != null) promptObject.SetActive(false);

        int currentDay = GetCurrentDayNumber();
        bool alreadyShownThisDay = lastShownIntroDay == currentDay;
        bool shouldPlayIntro = playDayOneIntroOnStart && !alreadyShownThisDay;

        if (blankScreenGroup != null)
        {
            blankScreenGroup.gameObject.SetActive(true);
            blankScreenGroup.alpha = shouldPlayIntro ? 1f : 0f;
            blankScreenGroup.blocksRaycasts = shouldPlayIntro;
        }

        if (dayTextGroup != null)
        {
            dayTextGroup.alpha = 0f;
            dayTextGroup.transform.localScale = Vector3.one * 0.9f;
        }

        if (playerController == null)
            playerController = FindFirstObjectByType<PlayerController>();

        if (shouldPlayIntro)
        {
            lastShownIntroDay = currentDay;
            StartCoroutine(PlayStartDayRoutine());
        }
    }

    private void Update()
    {
        if (isSleeping || isPlayingIntro) return;

        if (isPlayerInRange && Input.GetKeyDown(sleepKey))
        {
            StartCoroutine(SleepRoutine());
        }
    }

    private int GetCurrentDayNumber()
    {
        if (DailyCycleAndMarketManager.Instance != null)
            return DailyCycleAndMarketManager.Instance.currentDay;

        if (DayManager.Instance != null)
            return DayManager.Instance.CurrentDay;

        return 1;
    }

    private IEnumerator PlayStartDayRoutine()
    {
        isPlayingIntro = true;

        if (playerController != null)
            playerController.enabled = false;

        if (blankScreenGroup != null)
        {
            blankScreenGroup.alpha = 1f;
            blankScreenGroup.blocksRaycasts = true;
        }

        if (startIntroDelay > 0f)
            yield return new WaitForSeconds(startIntroDelay);

        if (playExtraSfxOnStartIntro)
            HomeAudioController.Instance?.PlaySleepTransitionExtraSfx();

        int dayNumber = GetCurrentDayNumber();
        if (dayText != null)
            dayText.text = $"Day {dayNumber}";

        if (dayTextGroup != null)
        {
            yield return StartCoroutine(FadeAndScaleText(dayTextGroup, 0f, 1f, 0.92f, 1f, textFadeDuration));
        }

        yield return new WaitForSeconds(holdDayDuration);

        if (dayTextGroup != null)
        {
            yield return StartCoroutine(FadeAndScaleText(dayTextGroup, 1f, 0f, 1f, 1.04f, textFadeDuration));
            dayTextGroup.transform.localScale = Vector3.one * 0.92f;
        }

        if (blankScreenGroup != null)
        {
            yield return StartCoroutine(FadeCanvasGroup(blankScreenGroup, 1f, 0f, screenFadeDuration));
            blankScreenGroup.blocksRaycasts = false;
        }

        if (playerController != null)
            playerController.enabled = true;

        isPlayingIntro = false;

        if (isPlayerInRange && promptObject != null)
            promptObject.SetActive(true);
    }

    private IEnumerator SleepRoutine()
    {
        isSleeping = true;
        if (promptObject != null) promptObject.SetActive(false);

        if (playerController != null)
            playerController.enabled = false;

        if (blankScreenGroup != null)
        {
            blankScreenGroup.blocksRaycasts = true;
            yield return StartCoroutine(FadeCanvasGroup(blankScreenGroup, 0f, 1f, screenFadeDuration));
        }

        if (DayManager.Instance != null)
            DayManager.Instance.AdvanceDay();

        if (DailyCycleAndMarketManager.Instance != null)
        {
            DailyCycleAndMarketManager.Instance.SleepToNextDay();
            if (DayManager.Instance != null)
                DailyCycleAndMarketManager.Instance.currentDay = DayManager.Instance.CurrentDay;
        }

        // Sela transisi blank screen sebelum memunculkan teks "Day X"
        HomeAudioController.Instance?.PlaySleepTransitionExtraSfx();

        int dayNumber = GetCurrentDayNumber();
        lastShownIntroDay = dayNumber;

        if (dayText != null)
            dayText.text = $"Day {dayNumber}";

        if (dayTextGroup != null)
        {
            yield return StartCoroutine(FadeAndScaleText(dayTextGroup, 0f, 1f, 0.92f, 1f, textFadeDuration));
        }

        yield return new WaitForSeconds(holdDayDuration);

        if (dayTextGroup != null)
        {
            yield return StartCoroutine(FadeAndScaleText(dayTextGroup, 1f, 0f, 1f, 1.04f, textFadeDuration));
            dayTextGroup.transform.localScale = Vector3.one * 0.92f;
        }

        if (blankScreenGroup != null)
        {
            yield return StartCoroutine(FadeCanvasGroup(blankScreenGroup, 1f, 0f, screenFadeDuration));
            blankScreenGroup.blocksRaycasts = false;
        }

        if (playerController != null)
            playerController.enabled = true;

        isSleeping = false;
        if (isPlayerInRange && promptObject != null)
            promptObject.SetActive(true);
    }

    private IEnumerator FadeCanvasGroup(CanvasGroup group, float startAlpha, float endAlpha, float duration)
    {
        float elapsed = 0f;
        group.alpha = startAlpha;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            group.alpha = Mathf.Lerp(startAlpha, endAlpha, smoothT);
            yield return null;
        }

        group.alpha = endAlpha;
    }

    private IEnumerator FadeAndScaleText(CanvasGroup group, float startAlpha, float endAlpha, float startScale, float endScale, float duration)
    {
        float elapsed = 0f;
        group.alpha = startAlpha;
        group.transform.localScale = Vector3.one * startScale;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            group.alpha = Mathf.Lerp(startAlpha, endAlpha, smoothT);
            float currentScale = Mathf.Lerp(startScale, endScale, smoothT);
            group.transform.localScale = Vector3.one * currentScale;
            yield return null;
        }

        group.alpha = endAlpha;
        group.transform.localScale = Vector3.one * endScale;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = true;
            if (!isSleeping && !isPlayingIntro && promptObject != null)
                promptObject.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = false;
            if (promptObject != null)
                promptObject.SetActive(false);
        }
    }
}
