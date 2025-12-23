using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

/// <summary>
/// 全局Button点击音效监听（挂载到GameManager）
/// 自动识别所有Button点击并播放统一音效
/// </summary>
public class GlobalButtonClickSound : MonoBehaviour
{
    // 单例实例（确保全局唯一）
    public static GlobalButtonClickSound Instance;

    [Header("全局Button点击音效配置")]
    public AudioClip buttonClickSound; // 所有Button共用的点击音效
    [Range(0, 1)] public float clickVolume = 1f; // 音效音量
    public bool playSoundOnAllButtons = true; // 是否对所有Button生效

    // 可选：排除不需要播放音效的Button名称（支持模糊匹配）
    [Header("排除配置（可选）")]
    public List<string> excludeButtonNames = new List<string>();

    private AudioSource audioSource; // 全局音效播放组件

    private void Awake()
    {
        // 单例模式：确保场景中只有一个监听实例
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 场景切换不销毁
            InitAudioSource(); // 初始化音效组件
            StartListeningButtonClicks(); // 开始监听Button点击
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 初始化全局音效组件
    /// </summary>
    private void InitAudioSource()
    {
        // 为GameManager添加AudioSource（全局唯一）
        audioSource = gameObject.GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        // 配置音效参数
        audioSource.clip = buttonClickSound;
        audioSource.loop = false;
        audioSource.volume = clickVolume;
        audioSource.spatialBlend = 0; // 2D音效，全局播放
        audioSource.playOnAwake = false;

        // 校验音效资源
        if (buttonClickSound == null)
        {
            Debug.LogWarning("【全局Button音效】未赋值点击音效文件！");
        }
    }

    /// <summary>
    /// 开始全局监听Button点击事件
    /// </summary>
    private void StartListeningButtonClicks()
    {
        // 监听EventSystem的全局点击事件（兼容所有UI点击）
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.sendNavigationEvents = true;

        // 注册全局点击回调（核心：每帧检测点击的物体是否为Button）
        InvokeRepeating("CheckButtonClick", 0.01f, 0.01f);
    }

    /// <summary>
    /// 检测是否点击了Button并播放音效
    /// </summary>
    private void CheckButtonClick()
    {
        if (!playSoundOnAllButtons || buttonClickSound == null || audioSource == null)
        {
            return;
        }

        // 检测鼠标左键点击（移动端可加Input.touchCount判断）
        if (Input.GetMouseButtonDown(0))
        {
            // 获取点击的UI物体
            GameObject clickedObj = EventSystem.current.currentSelectedGameObject;
            if (clickedObj == null)
            {
                // 第二种方式：通过射线检测点击的UI
                PointerEventData pointerEventData = new PointerEventData(EventSystem.current);
                pointerEventData.position = Input.mousePosition;
                List<RaycastResult> results = new List<RaycastResult>();
                EventSystem.current.RaycastAll(pointerEventData, results);

                if (results.Count > 0)
                {
                    clickedObj = results[0].gameObject;
                }
            }

            // 判断点击的物体是否为Button
            if (clickedObj != null && clickedObj.GetComponent<UnityEngine.UI.Button>() != null)
            {
                // 检查是否在排除列表中
                if (IsButtonExcluded(clickedObj.name))
                {
                    Debug.Log($"【全局Button音效】跳过排除的Button：{clickedObj.name}");
                    return;
                }

                // 播放点击音效（PlayOneShot确保多次点击也能触发）
                audioSource.PlayOneShot(buttonClickSound, clickVolume);
                Debug.Log($"【全局Button音效】播放Button点击音效：{clickedObj.name}");
            }
        }
    }

    /// <summary>
    /// 检查Button是否在排除列表中
    /// </summary>
    /// <param name="buttonName">Button名称</param>
    /// <returns>是否排除</returns>
    private bool IsButtonExcluded(string buttonName)
    {
        if (excludeButtonNames == null || excludeButtonNames.Count == 0)
        {
            return false;
        }

        foreach (string excludeName in excludeButtonNames)
        {
            // 支持模糊匹配（如包含"Skip"的Button都排除）
            if (buttonName.Contains(excludeName))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// 公开方法：手动触发全局Button点击音效（可选）
    /// </summary>
    public void PlayButtonClickSound()
    {
        if (buttonClickSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(buttonClickSound, clickVolume);
        }
    }

    private void OnDestroy()
    {
        // 停止监听
        CancelInvoke("CheckButtonClick");
    }
}