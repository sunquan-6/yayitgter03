using UnityEngine;

public class BackgroundMusic : MonoBehaviour
{
    private static BackgroundMusic instance;
    private AudioSource audioSource;

    [SerializeField] private AudioClip musicClip;
    [SerializeField, Range(0f, 1f)] private float volume = 0.7f;
    [SerializeField] private bool playOnStart = true;

    void Awake()
    {
        // 确保只有一个实例
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            Initialize();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        if (playOnStart && musicClip != null)
        {
            Play();
        }
    }

    void Initialize()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.volume = volume;
        audioSource.clip = musicClip;
    }

    public void Play()
    {
        if (musicClip == null)
        {
            Debug.LogError("没有设置背景音乐文件！请在Inspector中分配音乐文件。");
            return;
        }

        if (audioSource == null)
        {
            Initialize();
        }

        if (!audioSource.isPlaying)
        {
            audioSource.Play();
            Debug.Log("开始播放背景音乐: " + musicClip.name);
        }
    }

    public void Stop()
    {
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
        }
    }

    public void Pause()
    {
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Pause();
        }
    }

    public void Resume()
    {
        if (audioSource != null && !audioSource.isPlaying && audioSource.clip != null)
        {
            audioSource.UnPause();
        }
    }
}