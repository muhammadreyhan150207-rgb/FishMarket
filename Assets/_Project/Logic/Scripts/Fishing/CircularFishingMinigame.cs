using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CircularFishingMinigame : MonoBehaviour
{
    public enum FishingState
    {
        Idle,
        WaitingForBite,
        FishHooked,
        MinigameActive,
        Success,
        Failed
    }

    [Header("UI References")]
    public GameObject minigamePanel;
    [SerializeField] private UIPopupAnimator panelAnimator;
    public RectTransform circularTrack;
    public RectTransform catchZone;
    public RectTransform fishIcon;
    public Image progressBarImage;

    [Header("World Space Catch Feed (Atas Kepala Player)")]
    public PlayerCatchFeed playerCatchFeed;

    [Header("Fish Database & Spawn Rates")]
    public List<FishData> allFishList;

    [Range(0f, 100f)] public float commonChance = 80f;
    [Range(0f, 100f)] public float rareChance = 50f;
    [Range(0f, 100f)] public float uniqueChance = 10f;

    [Header("Track Settings")]
    public float trackPadding = 10f;

    [Header("Fish Movement Settings")]
    public float baseFishSpeed = 75f;
    public float directionChangeInterval = 1.3f;
    [Range(0f, 1f)] public float reverseDirectionChance = 0.25f;
    public float radiusBobSpeed = 1.1f;

    [Header("Fish Orientation Settings")]
    [Tooltip("Aktifkan agar rotasi dan arah hadap fishIcon mengikuti gerakan")]
    public bool rotateFishWithMovement = true;
    [Tooltip("Offset sudut jika sprite ikan aslinya tidak menghadap kanan (0 derajat)")]
    public float spriteAngleOffset = 0f;
    [Tooltip("Kecepatan putar halus (semakin besar semakin cepat berbelok)")]
    public float turnSmoothness = 12f;

    [Header("Catch Zone Settings")]
    public float catchZoneRadius = 22f;

    [Header("Progress Balancing")]
    public float baseFillSpeed = 0.5f;
    public float baseDrainSpeed = 0.16f;

    [Header("Rarity Difficulty Multipliers")]
    [Tooltip("Common: lebih mudah diisi & lebih pelan berkurang")]
    public float commonFillMult = 1.35f;
    public float commonDrainMult = 0.65f;
    public float commonSpeedMult = 0.85f;

    [Tooltip("Rare: seimbang / menengah")]
    public float rareFillMult = 1.0f;
    public float rareDrainMult = 1.0f;
    public float rareSpeedMult = 1.05f;

    [Tooltip("Unique: lebih menantang, fill lebih lambat & drain lebih cepat")]
    public float uniqueFillMult = 0.72f;
    public float uniqueDrainMult = 1.35f;
    public float uniqueSpeedMult = 1.25f;

    [Header("Hook Timing Settings")]
    public float minWaitTime = 2f;
    public float maxWaitTime = 5f;
    public float hookWindowTime = 3.5f;

    private FishingState currentState = FishingState.Idle;
    private float fishAngle = 0f;
    private float currentFishSpeed;
    private float activeFishSpeedMagnitude;
    private float speedTimer;
    private float catchProgress = 0f;
    private bool isPlayerInRange = false;
    private Coroutine fishingCoroutine;
    private FishData caughtFishResult;
    private Vector2 prevFishPos;
    private bool hasPrevFishPos = false;

    private void Awake()
    {
        ResolvePanelAnimator();
    }

    private void ResolvePanelAnimator()
    {
        if (panelAnimator == null && minigamePanel != null)
        {
            panelAnimator = minigamePanel.GetComponent<UIPopupAnimator>();
        }
    }

    private void Start()
    {
        ResolvePanelAnimator();

        if (minigamePanel != null)
            minigamePanel.SetActive(false);

        if (playerCatchFeed == null)
            playerCatchFeed = FindFirstObjectByType<PlayerCatchFeed>();
    }

    private void Update()
    {
        switch (currentState)
        {
            case FishingState.Idle:
                if (isPlayerInRange && Input.GetKeyDown(KeyCode.Space))
                {
                    StartFishingSequence();
                }
                break;

            case FishingState.FishHooked:
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    if (fishingCoroutine != null)
                        StopCoroutine(fishingCoroutine);

                    StartMinigame();
                }
                break;

            case FishingState.MinigameActive:
                UpdateCatchZonePositionWithMouse();
                UpdateFishMovement();
                CheckCatchStatus();
                UpdateProgressBar();
                break;
        }
    }

    public void StartFishingSequence()
    {
        if (currentState != FishingState.Idle) return;

        currentState = FishingState.WaitingForBite;
        FishingAudioManager.Instance?.PlayCastSFX();
        Debug.Log("Melempar kail... Menunggu ikan menggigit...");
        fishingCoroutine = StartCoroutine(WaitBetweenBite());
    }

    private IEnumerator WaitBetweenBite()
    {
        float waitDuration = Random.Range(minWaitTime, maxWaitTime);
        yield return new WaitForSeconds(waitDuration);

        DecideHookedFish();

        currentState = FishingState.FishHooked;
        FishingAudioManager.Instance?.PlayStrikeSFX();
        Debug.Log("HOOK! Ikan menggigit kail! Tekan [SPACE] sekarang!");

        float timer = 0f;
        while (timer < hookWindowTime)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        if (currentState == FishingState.FishHooked)
        {
            Debug.Log("Ikan terlepas! Terlambat menekan Space.");
            EndFishing(FishingState.Failed);
        }
    }

    private void DecideHookedFish()
    {
        caughtFishResult = null;

        if (allFishList == null || allFishList.Count == 0)
        {
            Debug.LogWarning("All Fish List masih kosong di Inspector!");
            return;
        }

        List<FishData> validFishList = allFishList.FindAll(fish => fish != null);
        if (validFishList.Count == 0)
        {
            Debug.LogError("Tidak ada asset FishData yang valid di dalam list!");
            return;
        }

        float roll = Random.Range(0f, 100f);
        FishRarity chosenRarity = FishRarity.Common;

        if (roll <= uniqueChance)
        {
            chosenRarity = FishRarity.Unique;
        }
        else if (roll <= rareChance)
        {
            chosenRarity = FishRarity.Rare;
        }
        else
        {
            chosenRarity = FishRarity.Common;
        }

        List<FishData> eligibleFish = validFishList.FindAll(fish => fish.rarity == chosenRarity);
        if (eligibleFish.Count == 0)
        {
            eligibleFish = validFishList;
        }

        caughtFishResult = eligibleFish[Random.Range(0, eligibleFish.Count)];

        float baseSpeed = caughtFishResult.movementSpeed > 0f ? caughtFishResult.movementSpeed : baseFishSpeed;
        float raritySpeedMult = GetRaritySpeedMultiplier(caughtFishResult.rarity);

        activeFishSpeedMagnitude = Mathf.Clamp(baseSpeed * 0.65f * raritySpeedMult, 35f, 220f);

        Debug.Log($"Ikan terpancing: {caughtFishResult.fishName} ({caughtFishResult.rarity})");
    }

    private float GetRaritySpeedMultiplier(FishRarity rarity)
    {
        switch (rarity)
        {
            case FishRarity.Common:
                return commonSpeedMult;
            case FishRarity.Rare:
                return rareSpeedMult;
            case FishRarity.Unique:
                return uniqueSpeedMult;
            default:
                return 1f;
        }
    }

    private void GetRarityProgressMultipliers(FishRarity rarity, out float fillMult, out float drainMult)
    {
        switch (rarity)
        {
            case FishRarity.Common:
                fillMult = commonFillMult;
                drainMult = commonDrainMult;
                break;
            case FishRarity.Rare:
                fillMult = rareFillMult;
                drainMult = rareDrainMult;
                break;
            case FishRarity.Unique:
                fillMult = uniqueFillMult;
                drainMult = uniqueDrainMult;
                break;
            default:
                fillMult = 1f;
                drainMult = 1f;
                break;
        }
    }

    public void StartMinigame()
    {
        currentState = FishingState.MinigameActive;
        catchProgress = 0.3f;
        fishAngle = Random.Range(0f, 360f);
        speedTimer = 0f;
        hasPrevFishPos = false;

        if (activeFishSpeedMagnitude <= 0f)
            activeFishSpeedMagnitude = baseFishSpeed;

        currentFishSpeed = Random.value > 0.5f ? activeFishSpeedMagnitude : -activeFishSpeedMagnitude;

        if (fishIcon != null)
            fishIcon.localScale = Vector3.one;

        ResolvePanelAnimator();
        if (panelAnimator != null)
        {
            panelAnimator.Open();
        }
        else if (minigamePanel != null)
        {
            minigamePanel.SetActive(true);
        }

        FishingAudioManager.Instance?.StartReelLoop();
        Debug.Log("Minigame dimulai!");
    }

    private void UpdateCatchZonePositionWithMouse()
    {
        if (circularTrack == null || catchZone == null) return;

        Vector2 localMousePos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            circularTrack,
            Input.mousePosition,
            null,
            out localMousePos
        );

        float maxRadius = Mathf.Max(0f, (circularTrack.rect.width / 2f) - trackPadding);
        if (localMousePos.magnitude > maxRadius)
        {
            catchZone.anchoredPosition = localMousePos.normalized * maxRadius;
        }
        else
        {
            catchZone.anchoredPosition = localMousePos;
        }
    }

    private void UpdateFishMovement()
    {
        if (circularTrack == null || fishIcon == null) return;

        speedTimer += Time.deltaTime;
        if (speedTimer >= directionChangeInterval)
        {
            float directionSign = Mathf.Sign(currentFishSpeed);
            if (Random.value < reverseDirectionChance)
            {
                directionSign *= -1f;
            }

            float speedJitter = Random.Range(0.85f, 1.15f);
            currentFishSpeed = directionSign * activeFishSpeedMagnitude * speedJitter;
            speedTimer = 0f;
        }

        fishAngle += currentFishSpeed * Time.deltaTime;
        fishAngle %= 360f;

        float rad = fishAngle * Mathf.Deg2Rad;
        float currentTrackMaxRadius = Mathf.Max(0f, (circularTrack.rect.width / 2f) - trackPadding);

        float bobFactor = Mathf.Abs(Mathf.Sin(Time.time * radiusBobSpeed));
        float dynamicFishRadius = (currentTrackMaxRadius * 0.65f) + (currentTrackMaxRadius * 0.35f * bobFactor);

        Vector2 fishPos = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * dynamicFishRadius;
        fishIcon.anchoredPosition = fishPos;

        if (rotateFishWithMovement)
        {
            UpdateFishOrientation(fishPos);
        }

        prevFishPos = fishPos;
        hasPrevFishPos = true;
    }

    private void UpdateFishOrientation(Vector2 currentPos)
    {
        Vector2 moveDir;
        if (hasPrevFishPos && (currentPos - prevFishPos).sqrMagnitude > 0.0001f)
        {
            moveDir = (currentPos - prevFishPos).normalized;
        }
        else
        {
            float rad = fishAngle * Mathf.Deg2Rad;
            Vector2 tangent = new Vector2(-Mathf.Sin(rad), Mathf.Cos(rad));
            if (currentFishSpeed < 0f) tangent = -tangent;
            moveDir = tangent.normalized;
        }

        float targetAngle = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg + spriteAngleOffset;
        targetAngle = Mathf.Repeat(targetAngle + 180f, 360f) - 180f;

        bool movingDown = targetAngle < -10f;
        Vector3 scale = fishIcon.localScale;
        scale.x = Mathf.Abs(scale.x);
        scale.y = movingDown ? -Mathf.Abs(scale.y) : Mathf.Abs(scale.y);
        fishIcon.localScale = scale;

        Quaternion targetRot = Quaternion.Euler(0f, 0f, targetAngle);
        fishIcon.localRotation = Quaternion.Lerp(fishIcon.localRotation, targetRot, Time.deltaTime * turnSmoothness);
    }

    private void CheckCatchStatus()
    {
        if (catchZone == null || fishIcon == null) return;

        float distance = Vector2.Distance(catchZone.anchoredPosition, fishIcon.anchoredPosition);
        bool isOverlapping = distance <= catchZoneRadius;

        float rarityFillMult = 1f;
        float rarityDrainMult = 1f;

        if (caughtFishResult != null)
        {
            GetRarityProgressMultipliers(caughtFishResult.rarity, out rarityFillMult, out rarityDrainMult);
        }

        float currentFillSpeed = baseFillSpeed * rarityFillMult;
        float currentDrainSpeed = baseDrainSpeed * rarityDrainMult;

        if (catchProgress < 0.2f)
        {
            currentDrainSpeed *= 0.5f;
            currentFillSpeed *= 1.2f;
        }

        if (isOverlapping)
        {
            catchProgress += currentFillSpeed * Time.deltaTime;
        }
        else
        {
            catchProgress -= currentDrainSpeed * Time.deltaTime;
        }

        catchProgress = Mathf.Clamp01(catchProgress);

        if (catchProgress >= 1f)
        {
            EndFishing(FishingState.Success);
        }
        else if (catchProgress <= 0f)
        {
            EndFishing(FishingState.Failed);
        }
    }

    private void UpdateProgressBar()
    {
        if (progressBarImage != null)
        {
            progressBarImage.fillAmount = catchProgress;
        }
    }

    public void EndFishing(FishingState resultState)
    {
        currentState = resultState;
        FishingAudioManager.Instance?.StopReelLoop();

        if (fishingCoroutine != null)
        {
            StopCoroutine(fishingCoroutine);
            fishingCoroutine = null;
        }

        ResolvePanelAnimator();
        if (panelAnimator != null && minigamePanel != null && minigamePanel.activeInHierarchy)
        {
            panelAnimator.Close();
        }
        else if (minigamePanel != null)
        {
            minigamePanel.SetActive(false);
        }

        if (resultState == FishingState.Success)
        {
            Debug.Log("Hooray! Ikan Berhasil Ditangkap!");
            HandleFishCaught();
            Invoke(nameof(ResetToIdle), 0.25f);
        }
        else if (resultState == FishingState.Failed)
        {
            Debug.Log("Sayang sekali, Ikan Berhasil Kabur!");
            Invoke(nameof(ResetToIdle), 1.0f);
        }
    }

    private void HandleFishCaught()
    {
        if (caughtFishResult == null) return;

        InventoryManager invManager = InventoryManager.Instance != null
            ? InventoryManager.Instance
            : FindFirstObjectByType<InventoryManager>();

        bool added = false;
        if (invManager != null)
        {
            added = invManager.AddFish(caughtFishResult);
        }

        if (!added)
        {
            Debug.LogWarning("[FISHING] Tas penuh (5/5), ikan tidak masuk ke inventory!");
            return;
        }

        if (playerCatchFeed == null)
            playerCatchFeed = FindFirstObjectByType<PlayerCatchFeed>();

        if (playerCatchFeed != null)
        {
            playerCatchFeed.MainkanEfekTangkapan(caughtFishResult.fishName, caughtFishResult.fishIcon);
        }
    }

    private void ResetToIdle()
    {
        currentState = FishingState.Idle;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = true;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = false;
            if (currentState != FishingState.Idle)
            {
                EndFishing(FishingState.Failed);
            }
        }
    }
}
