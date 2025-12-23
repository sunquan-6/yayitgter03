using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Zsd : MonoBehaviour
{
    // ====================== 第一部分：拖拽功能相关 ======================
    [Header("拖拽设置")]
    public GameObject pandingfanwei;      // 目标判定物体
    public GameObject animTarget;         // 滋水的物体动画载体

    private Vector3 defaultPosition;      // 物体的默认初始位置
    private Vector3 dragStartPosition;    // 每次拖拽前的位置
    private bool isInPandingfanwei = false; // 标记是否在目标范围内
    private bool isCoroutineStarted = false; // 标记是否已经启动过动画归位协程
    private Coroutine resetCoroutine;

    // ====================== 第二部分：滋水的物体动画相关 ======================
    [Header("滋水的物体动画设置")]
    public float animDuration = 5f;       // 动画播放时长
    private Animator anim;                // 动画控制器组件

    // 滋水的物体动画参数
    private const string ANIM_PARAM_IS_IN_AREA = "IsInWaterArea";
    private const string ANIM_STATE_NORMAL = "Zishuidenormal";
    private const string ANIM_STATE_TRIGGER = "Zishuideing";

    // ====================== 第三部分：累计时间触发Small动画 ======================
    [Header("累计时间触发Small动画")]
    public GameObject smallObject;        // Small物体（要播放动画的物体）
    public string smallAnimationTrigger = "G01"; // Small动画触发器名称
    public float requiredAccumulatedTime = 4f; // 需要累计的时间（秒）

    private float currentAccumulatedTime = 0f; // 当前累计时间
    private bool isCounting = false;      // 是否正在计时
    private bool hasTriggeredG01 = false; // G01是否已触发
    private Animator smallAnimator;       // Small物体的动画控制器
    private bool isG01PlayingPermanently = false; // G01是否永久播放
    private bool isG02Playing = false;    // G02是否已触发并永久保持

    // ====================== 新增：音效相关配置 ======================
    [Header("音效设置")]
    public AudioClip selectSound;         // 鼠标悬停音效（选择音效）
    public AudioClip sprayLoopSound;      // 滋水持续音效（循环）
    public AudioClip g01TriggerSound;     // G01触发音效（单次）

    private AudioSource selectAudioSource; // 选择音效的AudioSource
    private AudioSource sprayAudioSource;  // 滋水持续音效的AudioSource
    private AudioSource g01AudioSource;    // G01触发音效的AudioSource

    void Start()
    {
        // 1. 初始化拖拽功能
        defaultPosition = transform.position;

        if (pandingfanwei == null)
        {
            pandingfanwei = GameObject.Find("Pandingfanwei");
            if (pandingfanwei == null) Debug.LogError("未找到Pandingfanwei物体！");
        }

        if (animTarget == null)
        {
            animTarget = GameObject.Find("滋水的");
            if (animTarget == null) animTarget = gameObject;
        }

        anim = animTarget.GetComponent<Animator>();
        if (anim == null) anim = animTarget.GetComponentInChildren<Animator>(true);
        if (anim == null) Debug.LogError("动画载体无Animator组件！");

        // 2. 初始化Small物体累计时间功能
        if (smallObject == null)
        {
            smallObject = GameObject.Find("Small");
            if (smallObject == null) Debug.LogError("未找到Small物体！");
        }
        else
        {
            smallAnimator = smallObject.GetComponent<Animator>();
            if (smallAnimator == null) Debug.LogError("Small物体无Animator组件！");
        }

        // 3. 初始化音效组件（自动添加多个AudioSource，分别管理不同音效）
        InitAudioSources();

        Debug.Log("脚本初始化完成！");
        Debug.Log("滋水的物体动画控制器: " + (anim != null ? "找到" : "未找到"));
        Debug.Log("Small物体动画控制器: " + (smallAnimator != null ? "找到" : "未找到"));
        Debug.Log("默认动画状态: Gn");
    }

    // 初始化音效的AudioSource组件
    private void InitAudioSources()
    {
        // 为选择音效创建AudioSource（单次播放，不循环）
        selectAudioSource = gameObject.AddComponent<AudioSource>();
        selectAudioSource.clip = selectSound;
        selectAudioSource.loop = false;
        selectAudioSource.volume = 1f;
        selectAudioSource.spatialBlend = 0; // 2D音效，不受位置影响

        // 为滋水持续音效创建AudioSource（循环播放）
        sprayAudioSource = gameObject.AddComponent<AudioSource>();
        sprayAudioSource.clip = sprayLoopSound;
        sprayAudioSource.loop = true;
        sprayAudioSource.volume = 1f;
        sprayAudioSource.spatialBlend = 0;

        // 为G01触发音效创建AudioSource（单次播放，不循环）
        g01AudioSource = gameObject.AddComponent<AudioSource>();
        g01AudioSource.clip = g01TriggerSound;
        g01AudioSource.loop = false;
        g01AudioSource.volume = 1f;
        g01AudioSource.spatialBlend = 0;

        // 校验音效资源是否赋值
        if (selectSound == null) Debug.LogWarning("选择音效未赋值！");
        if (sprayLoopSound == null) Debug.LogWarning("滋水持续音效未赋值！");
        if (g01TriggerSound == null) Debug.LogWarning("G01触发音效未赋值！");
    }

    void Update()
    {
        // 如果G02已经触发，不再进行任何计时
        if (isG02Playing) return;

        // 累计时间逻辑：只有在Pandingfanwei范围内且G01未触发时才计时
        if (isInPandingfanwei && isCounting && !hasTriggeredG01)
        {
            currentAccumulatedTime += Time.deltaTime;

            // 检查是否达到要求时间
            if (currentAccumulatedTime >= requiredAccumulatedTime)
            {
                TriggerG01Animation();
                hasTriggeredG01 = true;
                isG01PlayingPermanently = true; // 标记为永久播放

                // G01触发后不再重置，永久保持状态
                Debug.Log("G01已触发并永久循环播放，等待G02触发...");
            }
        }
    }

    // ====================== 拖拽相关函数 ======================
    private void OnMouseDown()
    {
        // 如果G02已经触发，不再重置任何状态
        if (isG02Playing)
        {
            Debug.Log("G02已永久保持，滋水的物体不再响应拖拽");
            return;
        }

        dragStartPosition = transform.position;
        isInPandingfanwei = false;
        isCoroutineStarted = false;
        resetCoroutine = null;

        // 停止所有计时和动画（只重置滋水的物体）
        StopAllCoroutines();
        ResetWaterSprayTimers();

        // 停止滋水持续音效
        StopSpraySound();

        Debug.Log("开始拖拽");
    }

    private void OnMouseDrag()
    {
        if (Camera.main == null)
        {
            Debug.LogError("场景中没有MainCamera！");
            return;
        }

        Vector2 cursorPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        transform.position = new Vector3(cursorPos.x, cursorPos.y, transform.position.z);
    }

    private void OnMouseUp()
    {
        if (isG02Playing) return;

        if (resetCoroutine != null) StopCoroutine(resetCoroutine);

        // 归位逻辑
        if (isCoroutineStarted)
        {
            transform.position = defaultPosition;
            Debug.Log("播放动画时松开鼠标，归位到默认位置！");
        }
        else
        {
            transform.position = dragStartPosition;
            Debug.Log("未触发动画，归位到拖拽前位置！");
        }

        isInPandingfanwei = false;
        isCoroutineStarted = false;

        // 重置滋水的物体动画状态
        ResetWaterSprayTimers();

        // 停止滋水持续音效
        StopSpraySound();
    }

    private void OnMouseEnter()
    {
        // 鼠标悬停时播放选择音效（单次，防止重复播放）
        PlaySelectSound();
        transform.localScale += Vector3.one * 0.07f;
    }

    private void OnMouseExit()
    {
        transform.localScale -= Vector3.one * 0.07f;
    }

    // ====================== 碰撞检测相关函数（滋水的物体） ======================
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject == pandingfanwei && anim != null)
        {
            Debug.Log("滋水的物体进入Pandingfanwei范围");
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        // 如果G02已经触发，不再进行任何检测
        if (isG02Playing) return;

        if (other.gameObject == pandingfanwei && anim != null)
        {
            isInPandingfanwei = true;

            // 第一部分：播放滋水的物体的动画
            anim.SetBool(ANIM_PARAM_IS_IN_AREA, true);
            PlayAnimatorStateSafely(ANIM_STATE_TRIGGER);

            // 播放滋水持续音效
            PlaySpraySound();

            if (!isCoroutineStarted)
            {
                isCoroutineStarted = true;
                resetCoroutine = StartCoroutine(ResetToDefaultPositionAfterAnim(animDuration));
                Debug.Log($"进入目标区域，播放滋水的物体动画，{animDuration}秒后归位");
            }

            // 第二部分：开始累计计时（触发Small动画）
            if (!isCounting && !hasTriggeredG01)
            {
                isCounting = true;
                currentAccumulatedTime = 0f;
                Debug.Log("开始累计计时...");
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        // 如果G02已经触发，不再进行任何检测
        if (isG02Playing) return;

        if (other.gameObject == pandingfanwei && anim != null)
        {
            isInPandingfanwei = false;

            // 第一部分：滋水的物体动画
            anim.SetBool(ANIM_PARAM_IS_IN_AREA, false);
            PlayAnimatorStateSafely(ANIM_STATE_NORMAL);

            // 停止滋水持续音效
            StopSpraySound();

            // 第二部分：停止累计计时（但如果G01已经触发，则不重置）
            if (isCounting && !hasTriggeredG01)
            {
                isCounting = false;
                Debug.Log($"离开目标区域，累计时间: {currentAccumulatedTime:F2}秒");
            }

            // 如果G01未触发，则重置Small计时器
            if (!hasTriggeredG01)
            {
                ResetSmallTimer();
            }

            Debug.Log("离开目标区域");
        }
    }

    // ====================== 协程 ======================
    private IEnumerator ResetToDefaultPositionAfterAnim(float delay)
    {
        yield return new WaitForSeconds(delay);

        // 无论G01是否触发，滋水的物体都要归位
        transform.position = defaultPosition;

        if (anim != null)
        {
            anim.SetBool(ANIM_PARAM_IS_IN_AREA, false);
            PlayAnimatorStateSafely(ANIM_STATE_NORMAL);
        }

        // 停止滋水持续音效
        StopSpraySound();

        Debug.Log("滋水的物体动画播放完毕，归位到默认位置");

        isCoroutineStarted = false;
        isInPandingfanwei = false;
    }

    // ====================== 触发G01动画函数 ======================
    private void TriggerG01Animation()
    {
        if (smallAnimator != null)
        {
            // 方法1：使用SetTrigger（推荐）
            smallAnimator.SetTrigger(smallAnimationTrigger);

            // 播放G01触发音效
            PlayG01TriggerSound();

            Debug.Log($"累计时间达到{requiredAccumulatedTime}秒，触发Small物体的{smallAnimationTrigger}动画！");

            // 立即验证动画是否真的切换了
            StartCoroutine(CheckAnimationState());
        }
        else
        {
            Debug.LogError("无法触发动画：Small物体的Animator未找到！");
        }
    }

    // 验证动画状态的协程
    private IEnumerator CheckAnimationState()
    {
        yield return null; // 等待一帧，让动画状态更新

        if (smallAnimator != null)
        {
            AnimatorStateInfo stateInfo = smallAnimator.GetCurrentAnimatorStateInfo(0);

            if (IsG01State(stateInfo))
            {
                Debug.Log("✓ G01动画已成功触发并播放");
            }
            else
            {
                Debug.LogWarning("✗ G01动画可能未正确触发，检查动画控制器设置");
            }
        }
    }

    // 检查是否在G01状态
    private bool IsG01State(AnimatorStateInfo stateInfo)
    {
        return stateInfo.IsName("G01") ||
               stateInfo.IsName("Base Layer.G01") ||
               stateInfo.IsName("G01 0");
    }

    // ====================== 重置函数 ======================
    private void ResetWaterSprayTimers()
    {
        // 重置滋水的物体动画
        if (anim != null)
        {
            anim.SetBool(ANIM_PARAM_IS_IN_AREA, false);
            PlayAnimatorStateSafely(ANIM_STATE_NORMAL);
        }
    }

    private void ResetSmallTimer()
    {
        currentAccumulatedTime = 0f;
        isCounting = false;
    }

    // 重置所有（包括G01状态）
    public void ResetAll()
    {
        ResetWaterSprayTimers();
        ResetSmallTimer();
        hasTriggeredG01 = false;
        isG01PlayingPermanently = false;
        isG02Playing = false;

        // 重置Small动画状态
        if (smallAnimator != null)
        {
            // 重置所有触发器
            smallAnimator.ResetTrigger("G01");
            smallAnimator.ResetTrigger("G02");
            // 播放默认状态Gn
            smallAnimator.Play("Gn");
        }

        // 停止所有音效
        StopSpraySound();

        Debug.Log("已重置所有状态");
    }

    // ====================== 公开方法供Penshui脚本调用 ======================
    // 检查G01是否在永久播放状态
    public bool IsG01PlayingPermanently()
    {
        return isG01PlayingPermanently;
    }

    // 检查Small是否在播放G01动画
    public bool IsSmallPlayingG01()
    {
        if (smallAnimator == null) return false;
        if (isG02Playing) return false; // G02已触发，不再处于G01状态

        AnimatorStateInfo stateInfo = smallAnimator.GetCurrentAnimatorStateInfo(0);
        return IsG01State(stateInfo);
    }

    // 检查Small是否在播放G02动画
    public bool IsSmallPlayingG02()
    {
        if (smallAnimator == null) return false;

        AnimatorStateInfo stateInfo = smallAnimator.GetCurrentAnimatorStateInfo(0);
        return stateInfo.IsName("G02") || stateInfo.IsName("Base Layer.G02");
    }

    // 设置G02已触发（由Penshui脚本调用）
    public void SetG02Triggered()
    {
        isG02Playing = true;
        Debug.Log("G02已触发并永久保持状态");
    }

    // 检查G02是否已触发
    public bool IsG02Triggered()
    {
        return isG02Playing;
    }

    // 强制播放G01动画（调试用）
    public void ForcePlayG01()
    {
        if (smallAnimator != null)
        {
            smallAnimator.SetTrigger("G01");
            // 播放G01触发音效
            PlayG01TriggerSound();
            Debug.Log("强制触发G01动画");
        }
    }

    // ====================== 动画播放安全函数 ======================
    private void PlayAnimatorStateSafely(string stateName)
    {
        if (anim == null) return;

        int stateHash = Animator.StringToHash(stateName);
        if (anim.HasState(0, stateHash))
        {
            anim.Play(stateHash, 0);
        }
        else
        {
            Debug.LogWarning("Animator中找不到状态：" + stateName);
        }
    }

    // ====================== 新增：音效播放函数 ======================
    /// <summary>
    /// 播放鼠标悬停选择音效（防止重复播放）
    /// </summary>
    private void PlaySelectSound()
    {
        if (selectSound == null || selectAudioSource == null) return;
        // 只有当音效未在播放时才播放
        if (!selectAudioSource.isPlaying)
        {
            selectAudioSource.Play();
            Debug.Log("播放鼠标悬停选择音效");
        }
    }

    /// <summary>
    /// 播放滋水持续音效（循环）
    /// </summary>
    private void PlaySpraySound()
    {
        if (sprayLoopSound == null || sprayAudioSource == null) return;
        // 只有当音效未在播放时才播放
        if (!sprayAudioSource.isPlaying)
        {
            sprayAudioSource.Play();
            Debug.Log("开始播放滋水持续音效");
        }
    }

    /// <summary>
    /// 停止滋水持续音效
    /// </summary>
    private void StopSpraySound()
    {
        if (sprayAudioSource == null) return;
        if (sprayAudioSource.isPlaying)
        {
            sprayAudioSource.Stop();
            Debug.Log("停止播放滋水持续音效");
        }
    }

    /// <summary>
    /// 播放G01触发音效（单次）
    /// </summary>
    private void PlayG01TriggerSound()
    {
        if (g01TriggerSound == null || g01AudioSource == null) return;
        // 播放单次音效（即使正在播放也重新播放，保证触发时必响）
        g01AudioSource.PlayOneShot(g01TriggerSound);
        Debug.Log("播放G01触发音效");
    }
}