using UnityEngine;

public class StoreAudioController : MonoBehaviour
{
    public static StoreAudioController Instance { get; private set; }

    [Header("Audio Sources (Pisahkan BGM, Ambient, SFX & Footstep)")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource ambientSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource footstepSource;

    [Header("BGM & Ambient")]
    [SerializeField] private AudioClip storeBgm;
    [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float bgmDuckedVolume = 0.25f;

    [SerializeField] private AudioClip storeAmbientLoop;
    [Range(0f, 1f)] [SerializeField] private float ambientVolume = 0.35f;

    [Header("Footstep SFX")]
    [SerializeField] private AudioClip[] storeFootstepClips;
    [SerializeField] private AudioClip walkSfx;
    [SerializeField] private float walkCooldown = 0.24f;
    [Range(0f, 1f)] [SerializeField] private float walkVolume = 0.85f;

    [Header("Store UI & Transaction SFX")]
    [SerializeField] private AudioClip openStorePanelSfx;
    [SerializeField] private AudioClip closeStorePanelSfx;
    [SerializeField] private AudioClip selectFishSfx;
    [SerializeField] private AudioClip openDetailPanelSfx;
    [SerializeField] private AudioClip closeDetailPanelSfx;
    [SerializeField] private AudioClip quantityPlusSfx;
    [SerializeField] private AudioClip quantityMinusSfx;
    [SerializeField] private AudioClip quantityMaxSfx;
    [SerializeField] private AudioClip sellFishSfx;
    [Range(0f, 1.5f)] [SerializeField] private float sfxVolume = 0.9f;

    private float _lastWalkTime = -999f;
    private int _lastWalkIndex = -1;
    private bool _isDetailPanelOpen;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        ConfigureSource(bgmSource, loop: true, volume: bgmVolume);
        ConfigureSource(ambientSource, loop: true, volume: ambientVolume);
        ConfigureSource(sfxSource, loop: false, volume: sfxVolume);
        ConfigureSource(footstepSource, loop: false, volume: walkVolume);
    }

    private void Start()
    {
        PlayStoreBgm();
        PlayStoreAmbient();
    }

    private void OnDisable()
    {
        StopWalkSfx();
    }

    private void ConfigureSource(AudioSource source, bool loop, float volume)
    {
        if (source == null) return;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.mute = false;
        source.loop = loop;
        source.volume = volume;
    }

    public void PlayStoreBgm(bool restartIfSame = false)
    {
        if (bgmSource == null || storeBgm == null) return;
        if (!restartIfSame && bgmSource.clip == storeBgm && bgmSource.isPlaying) return;

        bgmSource.clip = storeBgm;
        bgmSource.loop = true;
        bgmSource.volume = _isDetailPanelOpen ? bgmDuckedVolume : bgmVolume;
        bgmSource.Play();
    }

    public void PlayStoreAmbient(bool restartIfSame = false)
    {
        if (ambientSource == null || storeAmbientLoop == null) return;
        if (!restartIfSame && ambientSource.clip == storeAmbientLoop && ambientSource.isPlaying) return;

        ambientSource.clip = storeAmbientLoop;
        ambientSource.loop = true;
        ambientSource.volume = ambientVolume;
        ambientSource.Play();
    }

    public void PlayWalkSfx(bool forceImmediate = false)
    {
        AudioSource target = footstepSource != null ? footstepSource : sfxSource;
        if (target == null) return;

        if (!forceImmediate && Time.unscaledTime - _lastWalkTime < walkCooldown)
            return;

        AudioClip chosen = PickWalkClip();
        if (chosen == null) return;

        _lastWalkTime = Time.unscaledTime;
        target.loop = false;
        target.volume = walkVolume;
        target.PlayOneShot(chosen, walkVolume);
    }

    public void StopWalkSfx()
    {
        _lastWalkTime = -999f;
        if (footstepSource != null && footstepSource.isPlaying)
            footstepSource.Stop();
    }

    private AudioClip PickWalkClip()
    {
        if (storeFootstepClips != null && storeFootstepClips.Length > 0)
        {
            int idx = Random.Range(0, storeFootstepClips.Length);
            if (storeFootstepClips.Length > 1 && idx == _lastWalkIndex)
                idx = (idx + 1) % storeFootstepClips.Length;

            _lastWalkIndex = idx;
            if (storeFootstepClips[idx] != null)
                return storeFootstepClips[idx];
        }
        return walkSfx;
    }

    // Panel Store
    public void PlayOpenStoreSfx() => PlayOneShotSafe(openStorePanelSfx);
    public void PlayCloseStoreSfx() => PlayOneShotSafe(closeStorePanelSfx);

    // Pilihan ikan & Detail Panel
    public void PlaySelectFishSfx() => PlayOneShotSafe(selectFishSfx);

    public void PlayOpenDetailPanelSfx()
    {
        SetDetailPanelDucked(true);
        PlayOneShotSafe(openDetailPanelSfx);
    }

    public void PlayCloseDetailPanelSfx()
    {
        SetDetailPanelDucked(false);
        PlayOneShotSafe(closeDetailPanelSfx);
    }

    public void SetDetailPanelDucked(bool isOpen)
    {
        _isDetailPanelOpen = isOpen;
        if (bgmSource != null)
            bgmSource.volume = isOpen ? bgmDuckedVolume : bgmVolume;
    }

    // Tombol +, -, Max & Jual
    public void PlayQuantityPlusSfx() => PlayOneShotSafe(quantityPlusSfx);
    public void PlayQuantityMinusSfx() => PlayOneShotSafe(quantityMinusSfx);
    public void PlayQuantityMaxSfx() => PlayOneShotSafe(quantityMaxSfx);
    public void PlaySellFishSfx() => PlayOneShotSafe(sellFishSfx);

    private void PlayOneShotSafe(AudioClip clip)
    {
        if (sfxSource == null || clip == null) return;
        sfxSource.PlayOneShot(clip, sfxVolume);
    }

    [ContextMenu("Test / Walk SFX")]
    private void DebugWalk() => PlayWalkSfx(forceImmediate: true);

    [ContextMenu("Test / Open Store")]
    private void DebugOpenStore() => PlayOpenStoreSfx();

    [ContextMenu("Test / Select Fish")]
    private void DebugSelectFish() => PlaySelectFishSfx();

    [ContextMenu("Test / Open Detail")]
    private void DebugOpenDetail() => PlayOpenDetailPanelSfx();

    [ContextMenu("Test / Plus")]
    private void DebugPlus() => PlayQuantityPlusSfx();

    [ContextMenu("Test / Minus")]
    private void DebugMinus() => PlayQuantityMinusSfx();

    [ContextMenu("Test / Max")]
    private void DebugMax() => PlayQuantityMaxSfx();

    [ContextMenu("Test / Sell Fish")]
    private void DebugSell() => PlaySellFishSfx();

    [ContextMenu("Test / Close Detail (X)")]
    private void DebugCloseDetail() => PlayCloseDetailPanelSfx();
}
