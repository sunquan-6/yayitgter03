using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

/// <summary>
/// 挂载到BackgroundMusicManager的独立脚本
/// 功能：1.全局监听Button点击 → 播放点击音效 2.全局监听Button悬停 → 播放悬停音效
/// 与背景音乐逻辑完全分离，互不干扰
/// </summary>
[DisallowMultipleComponent] // 防止重复挂载
public class BackgroundMusicManager_ButtonSound : MonoBehaviour
{
    [Header("=== 全局Button音效总开关 ===")]
    [Tooltip("是否启用所有Button音效（点击+悬停）")]
    public bool enableAllButtonSound = true;

    [Header("=== 点击音效配置 ===")]
    [Tooltip("所有Button共用的点击音效文件")]
    public AudioClip buttonClickClip;
    [Tooltip("点击音效音量（0-1）")]
    [Range(0f, 1f)] public float clickVolume = 0.8f;
    [Tooltip("点击音效最小播放间隔（防止快速点击重复播放，单位：秒）")]
    public float clickMinInterval = 0.1f;

    [Header("=== 悬停音效配置 ===")]
    [Tooltip("是否启用Button悬停音效")]
    public bool enableHoverSound = true;
    [Tooltip("所有Button共用的悬停音效文件")]
    public AudioClip buttonHoverClip;
    [Tooltip("悬停音效音量（0-1）")]
    [Range(0f, 1f)] public float hoverVolume = 0.5f;
    [Tooltip("是否仅在首次悬停时播放（防止重复触发）")]
    public bool playHoverSoundOnce = true;

    [Header("=== 排除配置（可选） ===")]
    [Tooltip("不需要播放音效的Button名称（支持模糊匹配，如填\"Skip\"则所有含Skip的Button都排除）")]
    public List<string> excludeButtonNames = new List<string>();

    // 独立的AudioSource（分离管理点击/悬停音效，避免冲突）
    private AudioSource clickAudioSource;
    private AudioSource hoverAudioSource;

    // 状态标记
    private bool isInited = false;
    private float lastClickPlayTime = 0f; // 最后一次点击音效播放时间
    private GameObject lastHoveredButton = null; // 上一个悬停的Button（防止重复播放）

    #region 生命周期
    private void Awake()
    {
        if (!enableAllButtonSound) return;

        // 初始化两个独立的AudioSource（点击/悬停分离）
        InitAudioSources();
        isInited = true;
    }

    private void Start()
    {
        if (!enableAllButtonSound || !isInited) return;

        // 自动检查并创建EventSystem（UI必备）
        CheckEventSystem();
    }

    private void Update()
    {
        if (!enableAllButtonSound || !isInited) return;

        // 帧检测：悬停音效 + 点击音效
        CheckButtonHover(); // 检测Button悬停
        CheckButtonClick(); // 检测Button点击
    }

    private void OnDestroy()
    {
        // 销毁时清理资源
        if (clickAudioSource != null) Destroy(clickAudioSource);
        if (hoverAudioSource != null) Destroy(hoverAudioSource);
    }
    #endregion

    #region 核心初始化
    /// <summary>
    /// 初始化点击/悬停音效专用的AudioSource（完全独立，不干扰背景音乐）
    /// </summary>
    private void InitAudioSources()
    {
        // 1. 初始化点击音效AudioSource
        clickAudioSource = CreateAudioSource("ButtonClick_AudioSource", false, clickVolume);
        clickAudioSource.clip = buttonClickClip;

        // 2. 初始化悬停音效AudioSource（仅当启用时创建）
        if (enableHoverSound)
        {
            hoverAudioSource = CreateAudioSource("ButtonHover_AudioSource", false, hoverVolume);
            hoverAudioSource.clip = buttonHoverClip;
        }

        // 资源校验
        if (buttonClickClip == null)
        {
            Debug.LogWarning("[ButtonSound] 未赋值Button点击音效文件！", this);
        }
        if (enableHoverSound && buttonHoverClip == null)
        {
            Debug.LogWarning("[ButtonSound] 未赋值Button悬停音效文件！", this);
        }
    }

    /// <summary>
    /// 通用创建AudioSource的方法（避免重复代码）
    /// </summary>
    private AudioSource CreateAudioSource(string sourceName, bool isLoop, float volume)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.name = sourceName;
        source.loop = isLoop;
        source.volume = volume;
        source.spatialBlend = 0f; // 2D全局音效
        source.playOnAwake = false;
        source.priority = 90; // 优先级略低于背景音乐（100）
        return source;
    }

    /// <summary>
    /// 检查并自动创建EventSystem（UI交互必备）
    /// </summary>
    private void CheckEventSystem()
    {
        if (EventSystem.current == null)
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
            Debug.Log("[ButtonSound] 场景无EventSystem，已自动创建", this);
        }
    }
    #endregion

    #region 悬停音效检测与播放
    /// <summary>
    /// 检测鼠标是否悬停在Button上，并播放悬停音效
    /// </summary>
    private void CheckButtonHover()
    {
        if (!enableHoverSound || buttonHoverClip == null || hoverAudioSource == null) return;

        // 1. 获取当前鼠标悬停的UI物体
        PointerEventData pointerData = new PointerEventData(EventSystem.current);
        pointerData.position = Input.mousePosition;
        List<RaycastResult> raycastResults = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerData, raycastResults);

        GameObject hoveredObj = null;
        foreach (var result in raycastResults)
        {
            if (result.gameObject.GetComponent<UnityEngine.UI.Button>() != null)
            {
                hoveredObj = result.gameObject;
                break;
            }
        }

        // 2. 无悬停的Button → 重置状态
        if (hoveredObj == null)
        {
            lastHoveredButton = null;
            return;
        }

        // 3. 检查是否在排除列表
        if (IsButtonExcluded(hoveredObj.name))
        {
            lastHoveredButton = null;
            return;
        }

        // 4. 播放悬停音效（控制重复触发）
        if (playHoverSoundOnce)
        {
            // 仅当悬停新的Button时播放
            if (lastHoveredButton != hoveredObj)
            {
                PlayHoverSound();
                lastHoveredButton = hoveredObj;
            }
        }
        else
        {
            // 持续悬停时可重复播放（但限制播放间隔）
            if (!hoverAudioSource.isPlaying)
            {
                PlayHoverSound();
            }
        }
    }

    /// <summary>
    /// 播放悬停音效（封装逻辑）
    /// </summary>
    private void PlayHoverSound()
    {
        hoverAudioSource.PlayOneShot(buttonHoverClip, hoverVolume);
        Debug.Log($"[ButtonSound] 播放Button悬停音效：{lastHoveredButton?.name}", this);
    }
    #endregion

    #region 点击音效检测与播放
    /// <summary>
    /// 检测是否点击了Button并播放音效
    /// </summary>
    private void CheckButtonClick()
    {
        if (buttonClickClip == null || clickAudioSource == null) return;

        // 1. 检测点击行为（PC鼠标左键 / 移动端触屏）
        bool isClicked = Input.GetMouseButtonDown(0) || 
                        (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);

        if (!isClicked) return;

        // 2. 射线检测点击的UI物体
        PointerEventData pointerData = new PointerEventData(EventSystem.current);
        pointerData.position = Input.mousePosition;
        List<RaycastResult> raycastResults = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerData, raycastResults);

        // 3. 遍历找到第一个可点击的Button
        foreach (var result in raycastResults)
        {
            GameObject clickedObj = result.gameObject;
            UnityEngine.UI.Button targetButton = clickedObj.GetComponent<UnityEngine.UI.Button>();

            if (targetButton != null)
            {
                // 检查排除列表
                if (IsButtonExcluded(clickedObj.name))
                {
                    Debug.Log($"[ButtonSound] 跳过排除的Button：{clickedObj.name}", this);
                    return;
                }

                // 4. 播放点击音效（限制最小间隔）
                if (Time.time - lastClickPlayTime > clickMinInterval)
                {
                    clickAudioSource.PlayOneShot(buttonClickClip, clickVolume);
                    lastClickPlayTime = Time.time;
                    Debug.Log($"[ButtonSound] 播放Button点击音效：{clickedObj.name}", this);
                }
                break; // 只处理第一个点击的Button
            }
        }
    }
    #endregion

    #region 工具方法
    /// <summary>
    /// 检查Button是否在排除列表中
    /// </summary>
    private bool IsButtonExcluded(string buttonName)
    {
        if (excludeButtonNames == null || excludeButtonNames.Count == 0) return false;

        foreach (string excludeName in excludeButtonNames)
        {
            if (!string.IsNullOrEmpty(excludeName) && buttonName.Contains(excludeName))
            {
                return true;
            }
        }
        return false;
    }
    #endregion

    #region 公开扩展方法（外部脚本可调用）
    /// <summary>
    /// 手动触发Button点击音效
    /// </summary>
    public void PlayButtonClickSound()
    {
        if (enableAllButtonSound && buttonClickClip != null && clickAudioSource != null)
        {
            clickAudioSource.PlayOneShot(buttonClickClip, clickVolume);
        }
    }

    /// <summary>
    /// 手动触发Button悬停音效
    /// </summary>
    public void PlayButtonHoverSound()
    {
        if (enableAllButtonSound && enableHoverSound && buttonHoverClip != null && hoverAudioSource != null)
        {
            hoverAudioSource.PlayOneShot(buttonHoverClip, hoverVolume);
        }
    }

    /// <summary>
    /// 动态调整音效音量
    /// </summary>
    /// <param name="clickVol">点击音量（0-1）</param>
    /// <param name="hoverVol">悬停音量（0-1）</param>
    public void SetSoundVolume(float clickVol, float hoverVol)
    {
        clickVolume = Mathf.Clamp01(clickVol);
        hoverVolume = Mathf.Clamp01(hoverVol);
        
        if (clickAudioSource != null) clickAudioSource.volume = clickVolume;
        if (hoverAudioSource != null) hoverAudioSource.volume = hoverVolume;
    }
    #endregion
}