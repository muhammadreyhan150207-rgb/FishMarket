using UnityEngine;

public class FishingAudioManager : MonoBehaviour
{
    public static FishingAudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    [Tooltip("Centang Loop & Play On Awake di Inspector untuk BGM")]
    public AudioSource bgmSource;

    [Tooltip("Ambient pantai/ombak/angin (Loop, terpisah dari BGM)")]
    public AudioSource ambientSource;

    [Tooltip("Untuk efek sekali bunyi: lempar umpan, strike, naik/turun sampan, dapat ikan")]
    public AudioSource sfxOneShotSource;

    [Tooltip("Khusus langkah kaki (matikan Play On Awake & Loop)")]
    public AudioSource footstepSource;

    [Tooltip("Centang Loop (matikan Play On Awake) untuk suara roll pancingan")]
    public AudioSource reelLoopSource;

    [Tooltip("Centang Loop (matikan Play On Awake) untuk suara sampan jalan")]
    public AudioSource boatLoopSource;

    [Header("BGM & Ambient Scene Mancing")]
    public AudioClip fishingBgmClip;
    [Range(0f, 1.5f)] public float bgmVolume = 0.6f;

    public AudioClip coastalAmbientClip;
    [Range(0f, 1.5f)] public float ambientVolume = 0.5f;

    [Header("SFX Gameplay Utama")]
    public AudioClip castBaitClip;
    [Range(0f, 1.5f)] public float castVolume = 1f;

    public AudioClip strikeClip;
    [Range(0f, 1.5f)] public float strikeVolume = 1f;

    public AudioClip reelSpinClip;
    [Range(0f, 1.5f)] public float reelVolume = 0.8f;

    [Header("SFX Langkah Kaki, Transisi Sampan & Notif Ikan")]
    public AudioClip[] grassFootstepClips;
    [Range(0f, 1.5f)] public float grassStepVolume = 0.8f;

    public AudioClip[] woodFootstepClips;
    [Range(0f, 1.5f)] public float woodStepVolume = 0.9f;
    [Tooltip("Jeda minimal antar bunyi langkah kaki (detik)")]
    public float footstepCooldown = 0.25f;

    [Tooltip("Bunyi saat pindah dari dermaga ke sampan atau sebaliknya")]
    public AudioClip boatBoardClip;
    public AudioClip boatDisembarkClip;
    [Range(0f, 1.5f)] public float boatTransitionVolume = 0.9f;

    [Tooltip("Klip suara saat sampan jalan (air/dayung)")]
    public AudioClip boatMoveClip;
    [Range(0f, 1.5f)] public float boatMoveVolume = 0.7f;

    [Tooltip("Notif saat berhasil mendapatkan ikan (utama / Common)")]
    public AudioClip catchFishClip;
    [Tooltip("Opsional: notif khusus ikan Rare; jika kosong pakai Catch Fish Clip")]
    public AudioClip rareCatchFishClip;
    [Tooltip("Opsional: notif khusus ikan Unique; jika kosong fallback ke Rare lalu Common")]
    public AudioClip uniqueCatchFishClip;
    [Range(0f, 1.5f)] public float catchVolume = 1f;

    private float _nextFootstepTime;
    private int _lastFootstepIndex = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        PlayBgm();
        PlayAmbient();
        StopFootstepSFX();
        StopReelLoop();
        StopBoatLoop();
    }

    public void PlayBgm()
    {
        if (bgmSource == null || fishingBgmClip == null) return;
        bgmSource.clip = fishingBgmClip;
        bgmSource.volume = bgmVolume;
        bgmSource.loop = true;
        if (!bgmSource.isPlaying)
            bgmSource.Play();
    }

    public void PlayAmbient()
    {
        if (ambientSource == null || coastalAmbientClip == null) return;
        ambientSource.clip = coastalAmbientClip;
        ambientSource.volume = ambientVolume;
        ambientSource.loop = true;
        if (!ambientSource.isPlaying)
            ambientSource.Play();
    }

    public void SetAmbientVolume(float multiplier)
    {
        if (ambientSource == null) return;
        ambientSource.volume = Mathf.Clamp(ambientVolume * multiplier, 0f, 1.5f);
    }

    public void PlayCastSFX()
    {
        if (sfxOneShotSource != null && castBaitClip != null)
            sfxOneShotSource.PlayOneShot(castBaitClip, castVolume);
    }

    public void PlayStrikeSFX()
    {
        if (sfxOneShotSource != null && strikeClip != null)
            sfxOneShotSource.PlayOneShot(strikeClip, strikeVolume);
    }

    public void PlayBoatTransitionSFX(bool enteringBoat)
    {
        if (sfxOneShotSource == null) return;
        AudioClip clip = enteringBoat
            ? (boatBoardClip != null ? boatBoardClip : boatDisembarkClip)
            : (boatDisembarkClip != null ? boatDisembarkClip : boatBoardClip);

        if (clip != null)
            sfxOneShotSource.PlayOneShot(clip, boatTransitionVolume);
    }

    public void PlayCatchFishSFX(FishRarity rarity)
    {
        if (sfxOneShotSource == null) return;

        AudioClip clip = catchFishClip;
        string rarityName = rarity.ToString().ToLowerInvariant();

        if (rarityName == "unique")
        {
            clip = uniqueCatchFishClip != null
                ? uniqueCatchFishClip
                : (rareCatchFishClip != null ? rareCatchFishClip : catchFishClip);
        }
        else if (rarityName == "rare")
        {
            clip = rareCatchFishClip != null
                ? rareCatchFishClip
                : catchFishClip;
        }

        if (clip != null)
            sfxOneShotSource.PlayOneShot(clip, catchVolume);
    }

    public void PlayCatchFishSFX(bool isRare = false)
    {
        AudioClip clip = (isRare && rareCatchFishClip != null) ? rareCatchFishClip : catchFishClip;
        if (sfxOneShotSource != null && clip != null)
            sfxOneShotSource.PlayOneShot(clip, catchVolume);
    }

    public void StartReelLoop()
    {
        if (reelLoopSource == null || reelSpinClip == null) return;
        reelLoopSource.clip = reelSpinClip;
        reelLoopSource.volume = reelVolume;
        reelLoopSource.loop = true;
        if (!reelLoopSource.isPlaying)
            reelLoopSource.Play();
    }

    public void StopReelLoop()
    {
        if (reelLoopSource != null && reelLoopSource.isPlaying)
            reelLoopSource.Stop();
    }

    public void PlayFootstepSFX(bool isWoodSurface, bool forceImmediate = false)
    {
        if (footstepSource == null) return;
        if (!forceImmediate && Time.time < _nextFootstepTime) return;

        AudioClip[] pool = isWoodSurface ? woodFootstepClips : grassFootstepClips;
        float volume = isWoodSurface ? woodStepVolume : grassStepVolume;
        if (pool == null || pool.Length == 0) return;

        int index = Random.Range(0, pool.Length);
        if (pool.Length > 1 && index == _lastFootstepIndex)
            index = (index + 1) % pool.Length;

        AudioClip chosen = pool[index];
        if (chosen == null) return;

        _lastFootstepIndex = index;
        _nextFootstepTime = Time.time + footstepCooldown;

        footstepSource.Stop();
        footstepSource.loop = false;
        footstepSource.clip = chosen;
        footstepSource.volume = volume;
        footstepSource.Play();
    }

    public void StopFootstepSFX()
    {
        _nextFootstepTime = 0f;
        if (footstepSource != null && footstepSource.isPlaying)
            footstepSource.Stop();
    }

    public void SetBoatMoving(bool isMoving)
    {
        if (isMoving) StartBoatLoop();
        else StopBoatLoop();
    }

    public void StartBoatLoop()
    {
        if (boatLoopSource == null || boatMoveClip == null) return;
        boatLoopSource.clip = boatMoveClip;
        boatLoopSource.loop = true;
        boatLoopSource.volume = boatMoveVolume;
        if (!boatLoopSource.isPlaying)
            boatLoopSource.Play();
    }

    public void StopBoatLoop()
    {
        if (boatLoopSource != null && boatLoopSource.isPlaying)
            boatLoopSource.Stop();
    }
}
