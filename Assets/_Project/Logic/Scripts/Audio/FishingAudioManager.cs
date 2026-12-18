using UnityEngine;

public class FishingAudioManager : MonoBehaviour
{
    public static FishingAudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    [Tooltip("Centang Loop & Play On Awake di Inspector untuk BGM")]
    public AudioSource bgmSource;

    [Tooltip("Untuk efek sekali bunyi: lempar umpan & strike")]
    public AudioSource sfxOneShotSource;

    [Tooltip("Khusus langkah kaki (matikan Play On Awake & Loop agar langsung berhenti saat dilepas)")]
    public AudioSource footstepSource;

    [Tooltip("Centang Loop (matikan Play On Awake) untuk suara roll pancingan")]
    public AudioSource reelLoopSource;

    [Tooltip("Centang Loop (matikan Play On Awake) untuk suara sampan jalan")]
    public AudioSource boatLoopSource;

    [Header("4 Klip Audio Scene Mancing")]
    public AudioClip fishingBgmClip;
    public AudioClip castBaitClip;
    public AudioClip strikeClip;
    public AudioClip reelSpinClip;

    [Header("SFX Langkah Kaki & Sampan")]
    [Tooltip("Bisa isi 1 atau lebih klip langkah kaki di rumput")]
    public AudioClip[] grassFootstepClips;
    [Range(0f, 1.5f)] public float grassStepVolume = 0.8f;

    [Tooltip("Bisa isi 1 atau lebih klip langkah kaki di dermaga kayu")]
    public AudioClip[] woodFootstepClips;
    [Range(0f, 1.5f)] public float woodStepVolume = 0.9f;

    [Tooltip("Klip suara saat sampan jalan (air/dayung)")]
    public AudioClip boatMoveClip;
    [Range(0f, 1.5f)] public float boatMoveVolume = 0.7f;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        PlayBgm();
        StopFootstepSFX();
        StopBoatLoop();
    }

    // 1. Backsound Scene Mancing
    public void PlayBgm()
    {
        if (bgmSource == null || fishingBgmClip == null) return;
        bgmSource.clip = fishingBgmClip;
        bgmSource.loop = true;
        if (!bgmSource.isPlaying)
            bgmSource.Play();
    }

    // 2. SFX Melempar Umpan (sekali bunyi)
    public void PlayCastSFX()
    {
        if (sfxOneShotSource != null && castBaitClip != null)
            sfxOneShotSource.PlayOneShot(castBaitClip);
    }

    // 3. SFX Strike Singkat (sekali bunyi)
    public void PlayStrikeSFX()
    {
        if (sfxOneShotSource != null && strikeClip != null)
            sfxOneShotSource.PlayOneShot(strikeClip);
    }

    // 4a. Mulai SFX Roll Pancingan (saat minigame muncul)
    public void StartReelLoop()
    {
        if (reelLoopSource == null || reelSpinClip == null) return;
        reelLoopSource.clip = reelSpinClip;
        reelLoopSource.loop = true;
        if (!reelLoopSource.isPlaying)
            reelLoopSource.Play();
    }

    // 4b. Hentikan SFX Roll Pancingan (saat minigame selesai/batal)
    public void StopReelLoop()
    {
        if (reelLoopSource != null && reelLoopSource.isPlaying)
            reelLoopSource.Stop();
    }

    // 5a. SFX Langkah Kaki (Rumput / Kayu) - langsung berhenti saat dilepas & tidak numpuk
    public void PlayFootstepSFX(bool isWoodSurface)
    {
        if (footstepSource == null) return;

        AudioClip[] pool = isWoodSurface ? woodFootstepClips : grassFootstepClips;
        float volume = isWoodSurface ? woodStepVolume : grassStepVolume;

        if (pool == null || pool.Length == 0) return;

        int index = Random.Range(0, pool.Length);
        AudioClip chosen = pool[index];
        if (chosen == null) return;

        footstepSource.loop = false;
        footstepSource.volume = volume;

        // Kalau sedang memutar klip yang sama dan belum habis, biarkan jalan biar tidak patah-patah saat A/D ditahan
        if (footstepSource.isPlaying && footstepSource.clip == chosen)
            return;

        footstepSource.clip = chosen;
        footstepSource.Play();
    }

    // 5b. Hentikan SFX Langkah Kaki seketika saat berhenti jalan
    public void StopFootstepSFX()
    {
        if (footstepSource != null && footstepSource.isPlaying)
        {
            footstepSource.Stop();
        }
    }

    // 6. Kontrol Suara Sampan Jalan
    public void SetBoatMoving(bool isMoving)
    {
        if (isMoving)
        {
            StartBoatLoop();
        }
        else
        {
            StopBoatLoop();
        }
    }

    public void StartBoatLoop()
    {
        if (boatLoopSource == null || boatMoveClip == null) return;

        if (boatLoopSource.clip != boatMoveClip)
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