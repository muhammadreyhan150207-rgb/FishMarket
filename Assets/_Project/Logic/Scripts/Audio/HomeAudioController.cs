using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class HomeAudioController : MonoBehaviour
{
    public static HomeAudioController Instance { get; private set; }

    [Header("Audio Sources (Pisahkan BGM, SFX, Footstep & Loop)")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource footstepSource;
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
    [Tooltip("Array footstep Home (jika kosong, otomatis pakai Walk Sfx tunggal)")]
    [SerializeField] private AudioClip[] homeFootstepClips;
    [Tooltip("Fallback tunggal jika Home Footstep Clips kosong")]
    [SerializeField] private AudioClip walkSfx;
    [SerializeField] private AudioClip openAquariumSfx;
    [SerializeField] private AudioClip openNewspaperSfx;
    [Tooltip("Sound tambahan di sela transisi blank screen ganti hari")]
    [SerializeField] private AudioClip sleepTransitionExtraSfx;
    [SerializeField] private AudioClip doorTransitionSfx;

    [Header("Aquarium Drop SFX")]
    [Tooltip("SFX saat ikan berhasil ditaruh ke akuarium")]
    [SerializeField] private AudioClip aquariumDropSuccessSfx;
    [Range(0f, 1.5f)] [SerializeField] private float aquariumDropVolume = 1f;

    [Header("Walk Settings")]
    [SerializeField] private float walkCooldown = 0.35f;
    [Range(0f, 1f)] [SerializeField] private float walkVolume = 0.85f;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.9f;

    [Header("Door Transition Settings")]
    [SerializeField] private float doorDelayBeforeLoad = 0.45f;

    private float _lastWalkTime = -999f;
    private int _lastWalkIndex = -1;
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
        ConfigureSource(footstepSource, loop: false, volume: walkVolume);
        ConfigureSource(aquariumLoopSource, loop: true, volume: aquariumLoopVolume);
    }

    private void Start()
    {
        PlayHomeBgm();
    }

    private void OnDisable()
    {
        SetAquariumOpen(false, playOpenSfx: false);
        StopWalkSfx();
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
            Debug.LogWarning("[HomeAudioController] Slot AudioSource sebelumnya kembar. Otomatis dipisah ke AudioSource berbeda.", this);
            bgmSource = sources[0];
            sfxSource = sources[1];
            aquariumLoopSource = sources[2];
            if (footstepSource == null && sources.Length >= 4)
                footstepSource = sources[3];
        }
        else if (hasDuplicate)
        {
            Debug.LogWarning("[HomeAudioController] Slot AudioSource kembar! Tambahkan komponen AudioSource terpisah di AudioManager.", this);
        }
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

    public void PlayWalkSfx(bool forceImmediate = false)
    {
        if (_isTransitioningScene) return;

        AudioSource targetSource = footstepSource != null ? footstepSource : sfxSource;
        if (targetSource == null) return;

        if (!forceImmediate && Time.unscaledTime - _lastWalkTime < walkCooldown)
            return;

        AudioClip chosen = PickWalkClip();
        if (chosen == null) return;

        _lastWalkTime = Time.unscaledTime;

        targetSource.loop = false;
        targetSource.volume = walkVolume;
        targetSource.PlayOneShot(chosen, walkVolume);
    }

    public void StopWalkSfx()
    {
        _lastWalkTime = -999f;

        if (footstepSource != null && footstepSource.isPlaying)
            footstepSource.Stop();
    }

    private AudioClip PickWalkClip()
    {
        if (homeFootstepClips != null && homeFootstepClips.Length > 0)
        {
            int index = Random.Range(0, homeFootstepClips.Length);
            if (homeFootstepClips.Length > 1 && index == _lastWalkIndex)
                index = (index + 1) % homeFootstepClips.Length;

            _lastWalkIndex = index;
            if (homeFootstepClips[index] != null)
                return homeFootstepClips[index];
        }

        return walkSfx;
    }

    public void PlayOpenAquariumSfx()
    {
        PlayOneShotSafe(openAquariumSfx);
    }

    public void PlayOpenNewspaperSfx()
    {
        PlayOneShotSafe(openNewspaperSfx);
    }

    public void PlayAquariumDropSuccessSfx()
    {
        if (sfxSource == null || aquariumDropSuccessSfx == null) return;
        sfxSource.PlayOneShot(aquariumDropSuccessSfx, sfxVolume * aquariumDropVolume);
    }

    public void PlaySleepTransitionExtraSfx()
    {
        PlayOneShotSafe(sleepTransitionExtraSfx);
    }

    public void LoadSceneWithDoorSfx(string targetSceneName)
    {
        if (_isTransitioningScene) return;
        StartCoroutine(DoorTransitionRoutine(targetSceneName, -1));
    }

    public void LoadSceneWithDoorSfx(int targetBuildIndex)
    {
        if (_isTransitioningScene) return;
        StartCoroutine(DoorTransitionRoutine(null, targetBuildIndex));
    }

    private IEnumerator DoorTransitionRoutine(string sceneName, int buildIndex)
    {
        _isTransitioningScene = true;
        SetAquariumOpen(false, playOpenSfx: false);
        StopWalkSfx();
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
    private void DebugWalk() => PlayWalkSfx(forceImmediate: true);

    [ContextMenu("Test / Drop Success SFX")]
    private void DebugDropSuccess() => PlayAquariumDropSuccessSfx();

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
