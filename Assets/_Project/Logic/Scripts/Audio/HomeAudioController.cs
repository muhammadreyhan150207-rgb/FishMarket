using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class HomeAudioController : MonoBehaviour
{
    public static HomeAudioController Instance { get; private set; }

    [Header("Audio Sources (Pastikan 3 komponen berbeda!)")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource aquariumLoopSource;

    [Header("Background Music")]
    [SerializeField] private AudioClip homeBgm;
    [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.5f;
    [Tooltip("Volume BGM saat panel aquarium sedang terbuka")]
    [Range(0f, 1f)] [SerializeField] private float bgmDuckedVolume = 0.2f;

    [Header("Aquarium Loop")]
    [SerializeField] private AudioClip aquariumAmbientLoop;
    [Range(0f, 1f)] [SerializeField] private float aquariumLoopVolume = 0.65f;

    [Header("SFX Clips")]
    [Tooltip("Durasi sekitar 1 detik")]
    [SerializeField] private AudioClip walkSfx;
    [SerializeField] private AudioClip openAquariumSfx;
    [SerializeField] private AudioClip openNewspaperSfx;
    [Tooltip("Sound tambahan di sela transisi blank screen ganti hari")]
    [SerializeField] private AudioClip sleepTransitionExtraSfx;
    [SerializeField] private AudioClip doorTransitionSfx;

    [Header("Walk Settings")]
    [SerializeField] private float walkCooldown = 1.0f;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.9f;

    [Header("Door Transition Settings")]
    [SerializeField] private float doorDelayBeforeLoad = 0.45f;

    private float _lastWalkTime = -999f;
    private bool _isTransitioningScene;
    private bool _isAquariumOpen;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        EnsureDistinctAudioSources();

        ConfigureSource(bgmSource, loop: true, volume: _isAquariumOpen ? bgmDuckedVolume : bgmVolume);
        ConfigureSource(sfxSource, loop: false, volume: sfxVolume);
        ConfigureSource(aquariumLoopSource, loop: true, volume: aquariumLoopVolume);
    }

    private void Start()
    {
        PlayHomeBgm();
    }

    private void OnDisable()
    {
        SetAquariumOpen(false, playOpenSfx: false);
    }

    private void EnsureDistinctAudioSources()
    {
        AudioSource[] sources = GetComponents<AudioSource>();

        bool hasDuplicate =
            (bgmSource != null && bgmSource == sfxSource) ||
            (bgmSource != null && bgmSource == aquariumLoopSource) ||
            (sfxSource != null && sfxSource == aquariumLoopSource);

        if (hasDuplicate && sources.Length >= 3)
        {
            Debug.LogWarning("[HomeAudioController] Slot AudioSource sebelumnya kembar. Otomatis dipisah ke 3 AudioSource berbeda.", this);
            bgmSource = sources[0];
            sfxSource = sources[1];
            aquariumLoopSource = sources[2];
        }
        else if (hasDuplicate)
        {
            Debug.LogWarning("[HomeAudioController] Slot AudioSource kembar! Tambahkan 3 komponen AudioSource terpisah di AudioManager.", this);
        }
    }

    private void ConfigureSource(AudioSource source, bool loop, float volume)
    {
        if (source == null) return;
        source.playOnAwake = false;
        source.spatialBlend = 0f; // 2D UI/Home audio
        source.mute = false;
        source.loop = loop;
        source.volume = volume;
    }

    public void PlayHomeBgm(bool restartIfSame = false)
    {
        if (bgmSource == null || homeBgm == null) return;
        if (!restartIfSame && bgmSource.clip == homeBgm && bgmSource.isPlaying) return;

        bgmSource.clip = homeBgm;
        bgmSource.loop = true;
        bgmSource.volume = _isAquariumOpen ? bgmDuckedVolume : bgmVolume;
        bgmSource.Play();
    }

    public void StopBgm()
    {
        if (bgmSource != null) bgmSource.Stop();
    }

    // Panggil saat panel/pop-up aquarium dibuka (true) atau ditutup (false)
    public void SetAquariumOpen(bool isOpen, bool playOpenSfx = true)
    {
        if (isOpen && !_isAquariumOpen && playOpenSfx)
        {
            PlayOpenAquariumSfx();
        }

        _isAquariumOpen = isOpen;

        if (aquariumLoopSource != null)
        {
            if (isOpen)
            {
                if (aquariumAmbientLoop != null)
                {
                    if (aquariumLoopSource.clip != aquariumAmbientLoop)
                        aquariumLoopSource.clip = aquariumAmbientLoop;

                    aquariumLoopSource.loop = true;
                    aquariumLoopSource.volume = aquariumLoopVolume;
                    if (!aquariumLoopSource.isPlaying)
                        aquariumLoopSource.Play();
                }
            }
            else
            {
                aquariumLoopSource.Stop();
            }
        }

        if (bgmSource != null)
        {
            bgmSource.volume = isOpen ? bgmDuckedVolume : bgmVolume;
        }
    }

    // Panggil saat Reno bergerak (side-scrolling)
    public void PlayWalkSfx()
    {
        if (_isTransitioningScene || sfxSource == null || walkSfx == null) return;
        if (Time.unscaledTime - _lastWalkTime < walkCooldown) return;

        _lastWalkTime = Time.unscaledTime;
        sfxSource.PlayOneShot(walkSfx, sfxVolume);
    }

    public void PlayOpenAquariumSfx()
    {
        PlayOneShotSafe(openAquariumSfx);
    }

    public void PlayOpenNewspaperSfx()
    {
        PlayOneShotSafe(openNewspaperSfx);
    }

    // Panggil di sela transisi blank screen "Day ke-X"
    public void PlaySleepTransitionExtraSfx()
    {
        PlayOneShotSafe(sleepTransitionExtraSfx);
    }

    // Panggil saat mau pindah scene lewat pintu (pakai nama scene)
    public void LoadSceneWithDoorSfx(string targetSceneName)
    {
        if (_isTransitioningScene) return;
        StartCoroutine(DoorTransitionRoutine(targetSceneName, -1));
    }

    // Alternatif jika pindah scene pakai build index
    public void LoadSceneWithDoorSfx(int targetBuildIndex)
    {
        if (_isTransitioningScene) return;
        StartCoroutine(DoorTransitionRoutine(null, targetBuildIndex));
    }

    private IEnumerator DoorTransitionRoutine(string sceneName, int buildIndex)
    {
        _isTransitioningScene = true;
        SetAquariumOpen(false, playOpenSfx: false);
        PlayOneShotSafe(doorTransitionSfx);

        float waitTime = doorTransitionSfx != null
            ? Mathf.Min(doorTransitionSfx.length, doorDelayBeforeLoad)
            : 0f;

        if (waitTime > 0f)
            yield return new WaitForSecondsRealtime(waitTime);

        StopBgm();

        if (!string.IsNullOrEmpty(sceneName))
            SceneManager.LoadScene(sceneName);
        else if (buildIndex >= 0)
            SceneManager.LoadScene(buildIndex);
    }

    private void PlayOneShotSafe(AudioClip clip)
    {
        if (sfxSource == null || clip == null) return;
        sfxSource.PlayOneShot(clip, sfxVolume);
    }

    [ContextMenu("Test / Walk SFX")]
    private void DebugWalk() => PlayWalkSfx();

    [ContextMenu("Test / Newspaper SFX")]
    private void DebugNewspaper() => PlayOpenNewspaperSfx();

    [ContextMenu("Test / Sleep Extra SFX")]
    private void DebugSleepExtra() => PlaySleepTransitionExtraSfx();

    [ContextMenu("Test / Door SFX")]
    private void DebugDoor() => PlayOneShotSafe(doorTransitionSfx);

    [ContextMenu("Test / Aquarium Loop ON")]
    private void DebugAquariumOn() => SetAquariumOpen(true, playOpenSfx: false);

    [ContextMenu("Test / Aquarium Loop OFF")]
    private void DebugAquariumOff() => SetAquariumOpen(false, playOpenSfx: false);
}
