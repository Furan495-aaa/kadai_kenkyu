using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(AudioSource))]
public class TitleBgmPlayer : MonoBehaviour
{
    [Header("BGM設定")]
    [SerializeField] private AudioClip bgmClip;
    [SerializeField] [Range(0f, 1f)] private float volume = 0.6f;
    [SerializeField] private bool loop = true;
    [SerializeField] private bool playOnStart = true;

    [Header("再生タイミング・フェード（任意）")]
    [SerializeField] [Min(0f)] private float startDelaySeconds = 0f;
    [SerializeField] [Min(0f)] private float fadeInSeconds = 0f;

    [Header("シーン遷移時の挙動")]
    [SerializeField] private bool stopOnSceneLoad = true;
    [SerializeField] private bool dontDestroyOnLoad = false;

    private AudioSource audioSource;
    private Coroutine playRoutine;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = loop;
        audioSource.volume = 0f;

        if (dontDestroyOnLoad)
        {
            DontDestroyOnLoad(gameObject);
        }
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    void Start()
    {
        if (playOnStart)
        {
            PlayBgm();
        }
    }

    void OnValidate()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (audioSource != null)
        {
            audioSource.loop = loop;
            if (Application.isPlaying && audioSource.isPlaying && fadeInSeconds <= 0f)
            {
                audioSource.volume = volume;
            }
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (stopOnSceneLoad)
        {
            StopBgm();
        }
    }

    public void PlayBgm()
    {
        if (bgmClip == null) return;

        if (playRoutine != null)
        {
            StopCoroutine(playRoutine);
        }

        playRoutine = StartCoroutine(PlayBgmRoutine());
    }

    public void StopBgm()
    {
        if (playRoutine != null)
        {
            StopCoroutine(playRoutine);
            playRoutine = null;
        }

        if (audioSource != null)
        {
            audioSource.Stop();
        }
    }

    private IEnumerator PlayBgmRoutine()
    {
        audioSource.clip = bgmClip;
        audioSource.loop = loop;

        if (startDelaySeconds > 0f)
        {
            audioSource.volume = 0f;
            yield return new WaitForSeconds(startDelaySeconds);
        }

        if (fadeInSeconds > 0f)
        {
            audioSource.volume = 0f;
            audioSource.Play();

            float elapsed = 0f;
            while (elapsed < fadeInSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeInSeconds);
                audioSource.volume = Mathf.Lerp(0f, volume, t);
                yield return null;
            }

            audioSource.volume = volume;
        }
        else
        {
            audioSource.volume = volume;
            audioSource.Play();
        }

        playRoutine = null;
    }
}