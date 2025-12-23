using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Drag2DSpriteP : MonoBehaviour
{
    // ====================== 第一部分：拖拽功能相关 ======================
    [Header("拖拽设置")]
    public GameObject pandingfanwei;
    public GameObject animTarget;

    private Vector3 defaultPosition;
    private Vector3 dragStartPosition;
    private bool isInPandingfanwei = false;
    private bool isCoroutineStarted = false;
    private Animator anim;
    public float animDuration = 5f;
    private Coroutine resetCoroutine;

    // ====================== 第二部分：Penshui物体动画相关 ======================
    private const string ANIM_PARAM_IS_IN_AREA = "IsInWaterArea";
    private const string ANIM_STATE_NORMAL = "PenshuiNormal";
    private const string ANIM_STATE_TRIGGER = "PenshuiIng"; // 修正为PenshuiIng（对应持续音效触发）

    // ====================== 第三部分：新增G02触发功能 ======================
    [Header("G02触发设置")]
    public GameObject smallObject;          // Small物体
    public float requiredTimeForG02 = 4f;   // 需要累计的时间（4秒）

    private float currentAccumulatedTime = 0f; // 当前累计时间
    private bool isCountingForG02 = false;     // 是否正在计时
    private bool hasTriggeredG02 = false;      // 防止重复触发G02
    private Animator smallAnimator;            // Small物体的动画控制器
    private bool isPenshuiDragging = false;    // Penshui是否正在被拖拽
    private Zsd waterSprayScript;              // 滋水的物体脚本引用

    // ====================== 新增：音效相关配置 ======================
    [Header("Penshui音效设置")]
    public AudioClip penshuiSelectSound;    // 1.鼠标悬停选择音效（单次）
    public AudioClip penshuiLoopSound;      // 2.PenshuiIng持续音效（循环）
    public AudioClip g02TriggerSound;       // 3.G02触发音效（单次）

    private AudioSource selectAudioSource;  // 选择音效的AudioSource
    private AudioSource loopAudioSource;    // 持续音效的AudioSource
    private AudioSource g02AudioSource;     // G02触发音效的AudioSource

    // 游戏启动时初始化
    private void Start()
    {
        // 记录默认初始位置
        defaultPosition = transform.position;

        // 检查目标判定物体是否赋值
        if (pandingfanwei == null)
        {
            pandingfanwei = GameObject.Find("Pandingfanwei");
            if (pandingfanwei == null)
                Debug.LogError("【Penshui物体】未找到Pandingfanwei物体！");
        }

        // 获取动画载体的Animator组件
        if (animTarget != null)
        {
            anim = animTarget.GetComponent<Animator>();
            if (anim == null)
                Debug.LogError("【Penshui物体】动画载体" + animTarget.name + "上没有挂载Animator组件！");
        }
        else
        {
            animTarget = gameObject;
            anim = GetComponent<Animator>();
            if (anim == null)
                Debug.LogError("【Penshui物体】Penshui物体上没有挂载Animator组件！");
        }

        // 初始化Small物体相关
        InitializeSmallObject();

        // 获取滋水的物体脚本引用
        InitializeWaterSprayScript();

        // 初始化音效组件（核心新增）
        InitAudioSources();
    }

    void Update()
    {
        // 如果G02已经触发，不再进行任何计时
        if (waterSprayScript != null && waterSprayScript.IsG02Triggered()) return;

        // 只有在拖拽状态下才进行G02计时
        if (isPenshuiDragging && isInPandingfanwei && !hasTriggeredG02)
        {
            // 检查G01是否已触发并永久播放
            if (IsG01Playing())
            {
                if (!isCountingForG02)
                {
                    isCountingForG02 = true;
                    currentAccumulatedTime = 0f;
                    Debug.Log("【Penshui物体】开始G02累计计时...");
                }

                // 累计时间
                currentAccumulatedTime += Time.deltaTime;

                // 检查是否达到要求时间
                if (currentAccumulatedTime >= requiredTimeForG02)
                {
                    TriggerSmallAnimation("G02");
                    hasTriggeredG02 = true;

                    // 通知Zsd脚本G02已触发
                    if (waterSprayScript != null)
                    {
                        waterSprayScript.SetG02Triggered();
                    }
                }
            }
            else
            {
                // 如果G01不在播放，重置计时
                if (isCountingForG02)
                {
                    ResetG02Timer();
                    Debug.Log("【Penshui物体】G01不在播放，重置G02计时器");
                }
            }
        }
        else if (isCountingForG02)
        {
            // 如果不在拖拽状态或不在范围内，重置计时
            ResetG02Timer();
        }
    }

    // ====================== 鼠标事件函数 ======================
    private void OnMouseDown()
    {
        // 如果G02已经触发，不再响应拖拽
        if (waterSprayScript != null && waterSprayScript.IsG02Triggered())
        {
            Debug.Log("G02已永久保持，Penshui不再响应拖拽");
            return;
        }

        isPenshuiDragging = true;
        dragStartPosition = transform.position;
        isInPandingfanwei = false;
        isCoroutineStarted = false;
        resetCoroutine = null;

        // 重置G02计时器
        ResetG02Timer();

        // 停止持续音效（核心新增）
        StopPenshuiLoopSound();

        // 初始时强制切回常态动画
        if (anim != null)
        {
            anim.SetBool(ANIM_PARAM_IS_IN_AREA, false);
        }

        Debug.Log("【Penshui物体】开始拖拽，拖拽前位置：" + dragStartPosition);
    }

    private void OnMouseDrag()
    {
        if (Camera.main == null)
        {
            Debug.LogError("【Penshui物体】场景中没有Tag为MainCamera的相机！");
            return;
        }

        Vector2 cursorPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        transform.position = new Vector3(cursorPos.x, cursorPos.y, transform.position.z);
    }

    private void OnMouseUp()
    {
        isPenshuiDragging = false;

        if (resetCoroutine != null)
        {
            StopCoroutine(resetCoroutine);
        }

        if (anim != null)
        {
            anim.SetBool(ANIM_PARAM_IS_IN_AREA, false);
            PlayAnimatorStateSafely(ANIM_STATE_NORMAL);
        }

        // 停止持续音效（核心新增）
        StopPenshuiLoopSound();

        // 归位逻辑
        if (isCoroutineStarted)
        {
            transform.position = defaultPosition;
            Debug.Log("【Penshui物体】播放动画时松开鼠标，切回常态动画并归位到默认位置！");
        }
        else
        {
            transform.position = dragStartPosition;
            Debug.Log("【Penshui物体】未触发动画，松开鼠标归位到拖拽前位置！");
        }

        isInPandingfanwei = false;
        isCoroutineStarted = false;

        // 重置G02计时器
        ResetG02Timer();
    }

    private void OnMouseEnter()
    {
        // 播放鼠标悬停选择音效（核心新增）
        PlayPenshuiSelectSound();
        transform.localScale += Vector3.one * 0.07f;
    }

    private void OnMouseExit()
    {
        transform.localScale -= Vector3.one * 0.07f;
    }

    // ====================== 碰撞检测函数 ======================
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject == pandingfanwei && anim != null)
        {
            Debug.Log("【Penshui物体】进入Pandingfanwei范围");
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.gameObject == pandingfanwei && anim != null)
        {
            isInPandingfanwei = true;

            // 设置Bool参数为true，触发动画
            anim.SetBool(ANIM_PARAM_IS_IN_AREA, true);
            // 播放触发动画：PenshuiIng
            PlayAnimatorStateSafely(ANIM_STATE_TRIGGER);

            // 播放PenshuiIng持续音效（核心新增）
            PlayPenshuiLoopSound();

            if (!isCoroutineStarted)
            {
                isCoroutineStarted = true;
                Debug.Log("【Penshui物体】持续在目标区域，播放PenshuiIng动画，启动" + animDuration + "秒后归位协程！");
                resetCoroutine = StartCoroutine(ResetToDefaultPositionAfterAnim(animDuration));
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.gameObject == pandingfanwei && anim != null)
        {
            isInPandingfanwei = false;
            anim.SetBool(ANIM_PARAM_IS_IN_AREA, false);
            // 播放常态动画：PenshuiNormal
            PlayAnimatorStateSafely(ANIM_STATE_NORMAL);

            // 停止PenshuiIng持续音效（核心新增）
            StopPenshuiLoopSound();

            Debug.Log("【Penshui物体】离开目标区域，切回PenshuiNormal动画！");

            // 离开范围时重置G02计时器
            ResetG02Timer();
        }
    }

    // ====================== 协程函数 ======================
    private IEnumerator ResetToDefaultPositionAfterAnim(float delay)
    {
        yield return new WaitForSeconds(delay);
        transform.position = defaultPosition;

        if (anim != null)
        {
            anim.SetBool(ANIM_PARAM_IS_IN_AREA, false);
            PlayAnimatorStateSafely(ANIM_STATE_NORMAL);
        }

        // 停止持续音效（核心新增）
        StopPenshuiLoopSound();

        Debug.Log("【Penshui物体】动画播放完毕，归位到默认初始位置：" + defaultPosition);

        isCoroutineStarted = false;
        isInPandingfanwei = false;
    }

    // ====================== 原有功能函数 ======================
    private void InitializeSmallObject()
    {
        if (smallObject == null)
        {
            smallObject = GameObject.Find("Small");
            if (smallObject == null)
            {
                Debug.LogError("【Penshui物体】未找到Small物体！请在Inspector面板中手动指定");
                return;
            }
        }

        smallAnimator = smallObject.GetComponent<Animator>();
        if (smallAnimator == null)
        {
            Debug.LogError("【Penshui物体】Small物体上没有Animator组件！");
        }
    }

    private void InitializeWaterSprayScript()
    {
        // 查找滋水的物体
        GameObject waterSpray = GameObject.Find("滋水的");
        if (waterSpray != null)
        {
            waterSprayScript = waterSpray.GetComponent<Zsd>();
            if (waterSprayScript == null)
            {
                Debug.LogError("【Penshui物体】滋水的物体上没有Zsd脚本！");
            }
        }
        else
        {
            Debug.LogError("【Penshui物体】未找到滋水的物体！");
        }
    }

    private bool IsG01Playing()
    {
        if (waterSprayScript != null)
        {
            return waterSprayScript.IsG01PlayingPermanently() && waterSprayScript.IsSmallPlayingG01();
        }
        return false;
    }

    private void TriggerSmallAnimation(string triggerName)
    {
        if (smallAnimator != null)
        {
            smallAnimator.SetTrigger(triggerName);
            // 播放G02触发音效（核心新增）
            PlayG02TriggerSound();
            Debug.Log($"【Penshui物体】累计时间达到{requiredTimeForG02}秒，触发Small物体的{triggerName}动画！");
        }
        else
        {
            Debug.LogError("【Penshui物体】无法触发动画：Small物体的Animator未找到！");
        }
    }

    private void ResetG02Timer()
    {
        currentAccumulatedTime = 0f;
        isCountingForG02 = false;
        hasTriggeredG02 = false;
    }

    private void PlayAnimatorStateSafely(string stateName)
    {
        if (anim == null) return;

        int stateHash = Animator.StringToHash(stateName);
        if (anim.HasState(0, stateHash))
        {
            anim.Play(stateHash);
        }
        else
        {
            Debug.LogWarning("【Penshui物体】Animator中找不到状态：" + stateName);
        }
    }

    // ====================== 新增：音效管理核心函数 ======================
    /// <summary>
    /// 初始化音效组件（自动添加3个AudioSource，分离管理不同音效）
    /// </summary>
    private void InitAudioSources()
    {
        // 1. 鼠标悬停选择音效（单次播放，不循环）
        selectAudioSource = gameObject.AddComponent<AudioSource>();
        selectAudioSource.clip = penshuiSelectSound;
        selectAudioSource.loop = false;
        selectAudioSource.volume = 1f;
        selectAudioSource.spatialBlend = 0; // 2D音效，不受位置影响

        // 2. PenshuiIng持续音效（循环播放）
        loopAudioSource = gameObject.AddComponent<AudioSource>();
        loopAudioSource.clip = penshuiLoopSound;
        loopAudioSource.loop = true;
        loopAudioSource.volume = 1f;
        loopAudioSource.spatialBlend = 0;

        // 3. G02触发音效（单次播放，不循环）
        g02AudioSource = gameObject.AddComponent<AudioSource>();
        g02AudioSource.clip = g02TriggerSound;
        g02AudioSource.loop = false;
        g02AudioSource.volume = 1f;
        g02AudioSource.spatialBlend = 0;

        // 校验音效资源赋值
        if (penshuiSelectSound == null) Debug.LogWarning("【Penshui】鼠标悬停音效未赋值！");
        if (penshuiLoopSound == null) Debug.LogWarning("【Penshui】PenshuiIng持续音效未赋值！");
        if (g02TriggerSound == null) Debug.LogWarning("【Penshui】G02触发音效未赋值！");
    }

    /// <summary>
    /// 播放鼠标悬停选择音效（防止重复播放）
    /// </summary>
    private void PlayPenshuiSelectSound()
    {
        if (penshuiSelectSound == null || selectAudioSource == null) return;
        if (!selectAudioSource.isPlaying)
        {
            selectAudioSource.Play();
            Debug.Log("【Penshui】播放鼠标悬停选择音效");
        }
    }

    /// <summary>
    /// 播放PenshuiIng持续音效（循环）
    /// </summary>
    private void PlayPenshuiLoopSound()
    {
        if (penshuiLoopSound == null || loopAudioSource == null) return;
        if (!loopAudioSource.isPlaying)
        {
            loopAudioSource.Play();
            Debug.Log("【Penshui】开始播放PenshuiIng持续音效");
        }
    }

    /// <summary>
    /// 停止PenshuiIng持续音效
    /// </summary>
    private void StopPenshuiLoopSound()
    {
        if (loopAudioSource == null) return;
        if (loopAudioSource.isPlaying)
        {
            loopAudioSource.Stop();
            Debug.Log("【Penshui】停止播放PenshuiIng持续音效");
        }
    }

    /// <summary>
    /// 播放G02触发音效（单次，保证触发必响）
    /// </summary>
    private void PlayG02TriggerSound()
    {
        if (g02TriggerSound == null || g02AudioSource == null) return;
        g02AudioSource.PlayOneShot(g02TriggerSound); // 即使正在播放也重新触发
        Debug.Log("【Penshui】播放G02触发音效");
    }
}