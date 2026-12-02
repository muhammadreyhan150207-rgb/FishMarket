using UnityEngine;

public class FishingAudioManager : MonoBehaviour
{
    public static FishingAudioManager Instance { get; private set; }

    [Header("Audio Sources (3 Komponen Terpisah)")]
    [Tooltip("Centang Loop & Play On Awake di Inspector untuk BGM")]
    public AudioSource bgmSource;

    [Tooltip("Untuk efek sekali bunyi: lempar umpan & strike")]
    public AudioSource sfxOneShotSource;

    [Tooltip("Centang Loop (matikan Play On Awake) untuk suara roll pancingan")]
    public AudioSource reelLoopSource;

    [Header("4 Klip Audio Scene Mancing")]
    public AudioClip fishingBgmClip;
    public AudioClip castBaitClip;
    public AudioClip strikeClip;
    public AudioClip reelSpinClip;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        PlayBgm();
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
}