using UnityEngine;
using System.Collections;

public class AutoHideClickControl : MonoBehaviour
{
    public GameObject conversation;
    private Coroutine hideCoroutine;

    // ====================== 新增：音效相关配置 ======================
    [Header("音效设置")]
    public AudioClip hoverSound;    // 1.鼠标悬停音效（单次）
    public AudioClip clickSound;    // 2.鼠标点击音效（单次）

    private AudioSource hoverAudioSource;  // 悬停音效的AudioSource
    private AudioSource clickAudioSource;  // 点击音效的AudioSource

    void Start()
    {
        // 初始化对话面板（原有逻辑）
        if (conversation != null)
        {
            conversation.SetActive(false);
        }

        // 初始化音效组件（核心新增）
        InitAudioSources();
    }

    // ====================== 新增：鼠标悬停/离开事件 ======================
    private void OnMouseEnter()
    {
        // 鼠标移到物体上时播放悬停音效
        PlayHoverSound();
    }

    private void OnMouseDown()
    {
        // 停止正在进行的隐藏协程（原有逻辑）
        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
        }

        // 播放点击音效（核心新增）
        PlayClickSound();

        if (conversation != null)
        {
            // 显示对话面板（原有逻辑）
            conversation.SetActive(true);

            // 启动协程，0.5秒后隐藏对话面板（原有逻辑）
            hideCoroutine = StartCoroutine(HideAfterDelay(0.5f));
        }
    }

    IEnumerator HideAfterDelay(float delay)
    {
        // 等待指定时间（原有逻辑）
        yield return new WaitForSeconds(delay);

        // 隐藏对话面板（原有逻辑）
        if (conversation != null)
        {
            conversation.SetActive(false);
        }

        // 重置协程引用（原有逻辑）
        hideCoroutine = null;
    }

    // 可选：需要时可以调用这个方法立即隐藏对话面板（原有逻辑）
    public void HideImmediately()
    {
        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
            hideCoroutine = null;
        }

        if (conversation != null)
        {
            conversation.SetActive(false);
        }
    }

    // ====================== 新增：音效管理核心函数 ======================
    /// <summary>
    /// 初始化音效组件（自动添加2个AudioSource，分离管理悬停/点击音效）
    /// </summary>
    private void InitAudioSources()
    {
        // 1. 鼠标悬停音效（单次播放，不循环）
        hoverAudioSource = gameObject.AddComponent<AudioSource>();
        hoverAudioSource.clip = hoverSound;
        hoverAudioSource.loop = false;
        hoverAudioSource.volume = 1f;
        hoverAudioSource.spatialBlend = 0; // 2D音效，不受位置影响

        // 2. 鼠标点击音效（单次播放，不循环）
        clickAudioSource = gameObject.AddComponent<AudioSource>();
        clickAudioSource.clip = clickSound;
        clickAudioSource.loop = false;
        clickAudioSource.volume = 1f;
        clickAudioSource.spatialBlend = 0;

        // 校验音效资源赋值
        if (hoverSound == null) Debug.LogWarning("【点击控制】鼠标悬停音效未赋值！");
        if (clickSound == null) Debug.LogWarning("【点击控制】鼠标点击音效未赋值！");
    }

    /// <summary>
    /// 播放鼠标悬停音效（防止重复播放）
    /// </summary>
    private void PlayHoverSound()
    {
        if (hoverSound == null || hoverAudioSource == null) return;
        // 只有音效未在播放时才播放（避免快速移进移出重复触发）
        if (!hoverAudioSource.isPlaying)
        {
            hoverAudioSource.Play();
            Debug.Log("播放鼠标悬停音效");
        }
    }

    /// <summary>
    /// 播放鼠标点击音效（保证点击时必响）
    /// </summary>
    private void PlayClickSound()
    {
        if (clickSound == null || clickAudioSource == null) return;
        // 使用PlayOneShot，即使音效正在播放也重新触发（确保点击必响）
        clickAudioSource.PlayOneShot(clickSound);
        Debug.Log("播放鼠标点击音效");
    }
}