using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour  
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource bgmAudioSource;
    [SerializeField] private AudioSource sfxAudioSource;
    [SerializeField] private AudioSource footstepsAudioSource;

    [Header("BGM Settings")]
    [SerializeField] private AudioClip menuBGM;
    [SerializeField] private AudioClip gameBGM;
    [SerializeField] private float bgmVolume = 0.7f;

    [Header("SFX Settings")]
    [SerializeField] private float sfxVolume = 1f;

    [Header("Sound Effects")]
    [SerializeField] private AudioClip gunshotSFX;
    [SerializeField] private AudioClip healSFX;
    [SerializeField] private AudioClip speedSFX;
    [SerializeField] private AudioClip dashSFX;
    [SerializeField] private AudioClip footstepsSFX;
    [SerializeField] private float footstepsVolume = 0.5f;

    private static AudioManager instance;
    private bool hasPlayedMenuBGM = false;

    public static AudioManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<AudioManager>();
                if (instance == null)
                {
                    Debug.LogError("🔊 No AudioManager found in scene! Please add one.");
                }
            }
            return instance;
        }
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.Log("🔊 Duplicate AudioManager found, destroying");
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        Debug.Log("🔊 AudioManager instance created");
    }

    void Start()
    {
        SetupAudioSources();

        SceneManager.sceneLoaded += OnSceneLoaded;

        Debug.Log("🔊 AudioManager initialized successfully");
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Debug.Log($"🔊 Scene loaded: {scene.name}");

        if (scene.name == "GameScene")
        {
            PlayGameBGM();
        }
        else if (scene.name == "LobbyScene")
        {
            hasPlayedMenuBGM = false;
            StopBGM();
            StopFootsteps();
        }
    }

    public void PlayMenuBGM()
    {
        if (hasPlayedMenuBGM) return;

        if (menuBGM != null && bgmAudioSource.clip != menuBGM)
        {
            bgmAudioSource.clip = menuBGM;
            bgmAudioSource.volume = 1f;
            bgmAudioSource.Play();
            hasPlayedMenuBGM = true;
            Debug.Log("🔊 Playing Menu BGM");
        }
    }

    public void PlayGameBGM()
    {
        if (gameBGM != null && bgmAudioSource.clip != gameBGM)
        {
            bgmAudioSource.clip = gameBGM;
            bgmAudioSource.volume = .3f;
            bgmAudioSource.Play();
            Debug.Log("🔊 Playing Game BGM");
        }
    }

    private void SetupAudioSources()
    {
        if (bgmAudioSource == null)
        {
            Transform bgmChild = transform.Find("BGM");
            if (bgmChild != null)
            {
                bgmAudioSource = bgmChild.GetComponent<AudioSource>();
                if (bgmAudioSource == null)
                    bgmAudioSource = bgmChild.gameObject.AddComponent<AudioSource>();
            }
            else
            {
                bgmAudioSource = gameObject.AddComponent<AudioSource>();
            }
        }

        if (sfxAudioSource == null)
        {
            Transform sfxChild = transform.Find("SFX");
            if (sfxChild != null)
            {
                sfxAudioSource = sfxChild.GetComponent<AudioSource>();
                if (sfxAudioSource == null)
                    sfxAudioSource = sfxChild.gameObject.AddComponent<AudioSource>();
            }
            else
            {
                sfxAudioSource = gameObject.AddComponent<AudioSource>();
            }
        }

        if (footstepsAudioSource == null)
        {
            Transform footstepsChild = transform.Find("Footsteps");
            if (footstepsChild != null)
            {
                footstepsAudioSource = footstepsChild.GetComponent<AudioSource>();
                if (footstepsAudioSource == null)
                    footstepsAudioSource = footstepsChild.gameObject.AddComponent<AudioSource>();
            }
            else
            {
                footstepsAudioSource = gameObject.AddComponent<AudioSource>();
            }
        }

        bgmAudioSource.loop = true;
        bgmAudioSource.volume = bgmVolume;
        bgmAudioSource.priority = 64;

        sfxAudioSource.loop = false;
        sfxAudioSource.volume = sfxVolume;
        sfxAudioSource.priority = 128;

        footstepsAudioSource.loop = true;
        footstepsAudioSource.volume = footstepsVolume;
        footstepsAudioSource.priority = 100;
        footstepsAudioSource.clip = footstepsSFX;
    }

    public void PlayGunshotSFX()
    {
        if (gunshotSFX != null)
        {
            sfxAudioSource.PlayOneShot(gunshotSFX, sfxVolume);
            Debug.Log("🔊 Playing gunshot SFX");
        }
        else
        {
            Debug.LogWarning("🔊 Gunshot SFX not assigned!");
        }
    }

    public void PlayHealSFX()
    {
        if (healSFX != null)
        {
            sfxAudioSource.PlayOneShot(healSFX, sfxVolume);
            Debug.Log("🔊 Playing heal SFX");
        }
        else
        {
            Debug.LogWarning("🔊 Heal SFX not assigned!");
        }
    }

    public void PlaySpeedSFX()
    {
        if (speedSFX != null)
        {
            sfxAudioSource.PlayOneShot(speedSFX, sfxVolume);
            Debug.Log("🔊 Playing speed SFX");
        }
        else
        {
            Debug.LogWarning("🔊 Speed SFX not assigned!");
        }
    }

    public void PlayDashSFX()
    {
        if (dashSFX != null)
        {
            sfxAudioSource.PlayOneShot(dashSFX, sfxVolume);
            Debug.Log("🔊 Playing dash SFX");
        }
        else
        {
            Debug.LogWarning("🔊 Dash SFX not assigned!");
        }
    }

    public void PlayFootsteps()
    {
        if (footstepsAudioSource != null && footstepsSFX != null && !footstepsAudioSource.isPlaying)
        {
            footstepsAudioSource.Play();
        }
    }

    public void StopFootsteps()
    {
        if (footstepsAudioSource != null && footstepsAudioSource.isPlaying)
        {
            footstepsAudioSource.Stop();
        }
    }

    public void PlayBGM(string bgmType)
    {
        AudioClip bgmToPlay = null;

        switch (bgmType.ToLower())
        {
            case "menu":
                bgmToPlay = menuBGM;
                break;
            case "game":
                bgmToPlay = gameBGM;
                break;
            default:
                Debug.LogWarning($"🔊 BGM type '{bgmType}' not found");
                return;
        }

        if (bgmToPlay != null && bgmAudioSource.clip != bgmToPlay)
        {
            bgmAudioSource.clip = bgmToPlay;
            bgmAudioSource.Play();
            Debug.Log($"🔊 Playing BGM: {bgmType}");
        }
    }

    public void StopBGM()
    {
        if (bgmAudioSource.isPlaying)
        {
            bgmAudioSource.Stop();
            Debug.Log("🔊 BGM stopped");
        }
    }

    public void SetBGMVolume(float volume)
    {
        bgmVolume = Mathf.Clamp01(volume);
        bgmAudioSource.volume = bgmVolume;
    }

    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        sfxAudioSource.volume = sfxVolume;
    }

    public void SetFootstepsVolume(float volume)
    {
        footstepsVolume = Mathf.Clamp01(volume);
        if (footstepsAudioSource != null)
        {
            footstepsAudioSource.volume = footstepsVolume;
        }
    }

    void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            bgmAudioSource.Pause();
            if (footstepsAudioSource != null)
                footstepsAudioSource.Pause();
        }
        else
        {
            bgmAudioSource.UnPause();
            if (footstepsAudioSource != null)
                footstepsAudioSource.UnPause();
        }
    }
}
