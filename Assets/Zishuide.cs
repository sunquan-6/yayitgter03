using UnityEngine;
using System.Collections;
#if UNITY_EDITOR
using UnityEditor.Animations;
#endif

// 类名与文件名一致：Zishuide
public class Zishuide : MonoBehaviour
{
    // 【手动赋值】场景中的判定区域物体（目标范围）
    public GameObject pandingfanwei;
    // 【手动赋值】动画载体物体
    public GameObject animTarget;
    // 可选：动画载体物体名称（用于动态查找兜底）
    public string animTargetName = "ZishuideAnim";
    // 可选：动画载体物体标签（用于动态查找兜底）
    public string animTargetTag = "AnimCarrier";

    // 位置变量
    private Vector3 defaultPosition;
    private Vector3 dragStartPosition;
    // 状态标记
    private bool isCoroutineStarted = false;
    // 组件引用
    private Animator anim;
    private Coroutine resetCoroutine;

    // ====================== 【动画名称/参数配置区】 ======================
    // 1. 动画Bool参数名（和你的Animator一致：IsInWaterArea）
    private const string ANIM_PARAM_IS_IN_AREA = "IsInWaterArea";
    // 2. 常态动画名（你的实际名称：Zishuidenormal）
    private const string ANIM_STATE_NORMAL = "Zishuidenormal";
    // 3. 目标动画名（你的实际名称：Zishuideing）
    private const string ANIM_STATE_TARGET = "Zishuideing";
    // 4. 动画层索引（默认0，基础层；若在其他层请修改）
    private const int ANIM_LAYER_INDEX = 0;
    // ====================================================================

    private void Awake()
    {
        // 1. 记录默认初始位置
        defaultPosition = transform.position;

        // 2. 多重方式获取animTarget，防止null
        GetAnimTargetSafely();

        // 3. 获取Animator组件（自身+子物体）
        if (animTarget != null)
        {
            anim = animTarget.GetComponent<Animator>();
            if (anim == null)
            {
                anim = animTarget.GetComponentInChildren<Animator>(true);
            }

            if (anim == null)
            {
                Debug.LogError($"【Zishuide】动画载体{animTarget.name}及其子物体无Animator组件！");
            }
            else
            {
                Debug.Log($"【Zishuide】成功获取Animator组件：{anim.gameObject.name}");
                // 调试：启动时打印所有Animator状态，方便排查
#if UNITY_EDITOR
                PrintAllAnimatorStates();
#endif
            }
        }
        else
        {
            Debug.LogError("【Zishuide】animTarget为null，无法获取Animator！");
        }
    }

    private void Start()
    {
        // 检查pandingfanwei赋值
        if (pandingfanwei == null)
        {
            Debug.LogError("【Zishuide】请在Inspector面板拖入pandingfanwei物体！");
        }
        else
        {
            Debug.Log($"【Zishuide】pandingfanwei赋值成功：{pandingfanwei.name}");
        }
    }

    // 兜底获取animTarget的方法
    private void GetAnimTargetSafely()
    {
        // 方式1：使用手动赋值的animTarget
        if (animTarget != null)
        {
            Debug.Log($"【Zishuide】使用手动赋值的animTarget：{animTarget.name}");
            return;
        }

        // 方式2：通过名称查找
        if (!string.IsNullOrEmpty(animTargetName))
        {
            GameObject findObj = GameObject.Find(animTargetName);
            if (findObj != null)
            {
                animTarget = findObj;
                Debug.Log($"【Zishuide】通过名称{animTargetName}找到animTarget：{animTarget.name}");
                return;
            }
            else
            {
                Debug.LogWarning($"【Zishuide】未找到名称为{animTargetName}的物体！");
            }
        }

        // 方式3：通过标签查找
        if (!string.IsNullOrEmpty(animTargetTag))
        {
            GameObject[] tagObjs = GameObject.FindGameObjectsWithTag(animTargetTag);
            if (tagObjs.Length > 0)
            {
                animTarget = tagObjs[0];
                Debug.Log($"【Zishuide】通过标签{animTargetTag}找到animTarget：{animTarget.name}");
                return;
            }
            else
            {
                Debug.LogWarning($"【Zishuide】未找到标签为{animTargetTag}的物体！");
            }
        }

        // 方式4：使用自身作为载体
        animTarget = gameObject;
        Debug.Log($"【Zishuide】未找到其他载体，使用自身作为animTarget：{animTarget.name}");
    }

    // 鼠标按下逻辑
    private void OnMouseDown()
    {
        dragStartPosition = transform.position;
        isCoroutineStarted = false;
        resetCoroutine = null;

        if (anim != null)
        {
            anim.SetBool(ANIM_PARAM_IS_IN_AREA, false);
            Debug.Log($"【Zishuide】鼠标按下，重置Bool参数{ANIM_PARAM_IS_IN_AREA}为false");
        }
    }

    // 鼠标拖动逻辑
    private void OnMouseDrag()
    {
        if (Camera.main == null)
        {
            Debug.LogError("【Zishuide】场景中无MainCamera！");
            return;
        }

        Vector2 cursorPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        transform.position = new Vector3(cursorPos.x, cursorPos.y, transform.position.z);
    }

    // 鼠标松开逻辑
    private void OnMouseUp()
    {
        // 终止协程
        if (resetCoroutine != null)
        {
            StopCoroutine(resetCoroutine);
            Debug.Log($"【Zishuide】终止动画归位协程");
        }

        // 强制切回常态动画
        if (anim != null)
        {
            anim.SetBool(ANIM_PARAM_IS_IN_AREA, false);
            Debug.Log($"【Zishuide】鼠标松开，设置Bool参数{ANIM_PARAM_IS_IN_AREA}为false");

            // 检查常态动画是否存在
            int normalStateHash = Animator.StringToHash(ANIM_STATE_NORMAL);
            bool hasNormalState = anim.HasState(ANIM_LAYER_INDEX, normalStateHash);

            if (hasNormalState)
            {
                anim.Play(normalStateHash, ANIM_LAYER_INDEX);
                Debug.Log($"【Zishuide】成功播放常态动画：{ANIM_STATE_NORMAL}（层索引：{ANIM_LAYER_INDEX}）");
            }
            else
            {
                Debug.LogError($"【Zishuide】Animator中找不到常态动画：{ANIM_STATE_NORMAL}（层索引：{ANIM_LAYER_INDEX}）");
            }
        }

        // 归位判断
        if (isCoroutineStarted)
        {
            transform.position = defaultPosition;
            Debug.Log("【Zishuide】播放动画时松开鼠标，归位到默认位置！");
        }
        else
        {
            transform.position = dragStartPosition;
            Debug.Log("【Zishuide】未触发动画，归位到拖拽前位置！");
        }

        isCoroutineStarted = false;
    }

    // 触发区域停留逻辑
    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.gameObject == pandingfanwei && anim != null)
        {
            anim.SetBool(ANIM_PARAM_IS_IN_AREA, true);
            Debug.Log($"【Zishuide】进入目标区域，设置Bool参数{ANIM_PARAM_IS_IN_AREA}为true");

            // 检查目标动画是否存在
            int targetStateHash = Animator.StringToHash(ANIM_STATE_TARGET);
            bool hasTargetState = anim.HasState(ANIM_LAYER_INDEX, targetStateHash);

            if (hasTargetState)
            {
                Debug.Log($"【Zishuide】Animator中存在目标动画：{ANIM_STATE_TARGET}");
            }
            else
            {
                Debug.LogError($"【Zishuide】Animator中找不到目标动画：{ANIM_STATE_TARGET}（层索引：{ANIM_LAYER_INDEX}）");
            }

            // 只启动一次归位协程
            if (!isCoroutineStarted)
            {
                isCoroutineStarted = true;
                resetCoroutine = StartCoroutine(ResetToDefaultPositionAfterAnim());
                Debug.Log("【Zishuide】启动动画归位协程");
            }
        }
    }

    // 离开触发区域逻辑
    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.gameObject == pandingfanwei && anim != null)
        {
            anim.SetBool(ANIM_PARAM_IS_IN_AREA, false);
            Debug.Log($"【Zishuide】离开目标区域，设置Bool参数{ANIM_PARAM_IS_IN_AREA}为false");

            // 检查常态动画是否存在
            int normalStateHash = Animator.StringToHash(ANIM_STATE_NORMAL);
            bool hasNormalState = anim.HasState(ANIM_LAYER_INDEX, normalStateHash);

            if (hasNormalState)
            {
                anim.Play(normalStateHash, ANIM_LAYER_INDEX);
                Debug.Log($"【Zishuide】成功切回常态动画：{ANIM_STATE_NORMAL}");
            }
            else
            {
                Debug.LogError($"【Zishuide】Animator中找不到常态动画：{ANIM_STATE_NORMAL}");
            }
        }
    }

    // 动画播放后归位协程
    private IEnumerator ResetToDefaultPositionAfterAnim()
    {
        // 等待一帧，确保动画状态切换完成
        yield return null;

        // 获取当前播放的动画状态信息
        AnimatorStateInfo animStateInfo = anim.GetCurrentAnimatorStateInfo(ANIM_LAYER_INDEX);
        float animRealDuration = animStateInfo.length;
        string animName = $"hash:{animStateInfo.shortNameHash}";

        // 尝试通过当前播放的动画片段获取可读名称与更准确的时长（如果可用）
        AnimatorClipInfo[] clipInfos = anim.GetCurrentAnimatorClipInfo(ANIM_LAYER_INDEX);
        if (clipInfos != null && clipInfos.Length > 0 && clipInfos[0].clip != null)
        {
            animName = clipInfos[0].clip.name;
            animRealDuration = clipInfos[0].clip.length;
        }

        Debug.Log($"【Zishuide】当前播放动画：{animName}，时长：{animRealDuration}秒");

        // 等待动画播放完毕
        yield return new WaitForSeconds(animRealDuration);

        // 归位到默认初始位置
        transform.position = defaultPosition;
        anim.SetBool(ANIM_PARAM_IS_IN_AREA, false);
        Debug.Log($"【Zishuide】动画播放完毕，归位到默认位置：{defaultPosition}");

        // 切回常态动画
        int normalStateHash = Animator.StringToHash(ANIM_STATE_NORMAL);
        bool hasNormalState = anim.HasState(ANIM_LAYER_INDEX, normalStateHash);

        if (hasNormalState)
        {
            anim.Play(normalStateHash, ANIM_LAYER_INDEX);
            Debug.Log($"【Zishuide】成功切回常态动画：{ANIM_STATE_NORMAL}");
        }
        else
        {
            Debug.LogError($"【Zishuide】Animator中找不到常态动画：{ANIM_STATE_NORMAL}");
        }

        isCoroutineStarted = false;
    }

    // 鼠标视觉反馈
    private void OnMouseEnter()
    {
        transform.localScale += Vector3.one * 0.07f;
    }

    private void OnMouseExit()
    {
        transform.localScale -= Vector3.one * 0.07f;
    }

    // ====================== 【调试核心方法】 ======================
#if UNITY_EDITOR
    // 打印Animator中所有可用的状态名，方便排查（仅编辑器）
    private void PrintAllAnimatorStates()
    {
        if (anim == null || anim.runtimeAnimatorController == null)
        {
            Debug.LogError("【Zishuide】Animator无动画控制器，无法打印状态！");
            return;
        }

        AnimatorController animController = anim.runtimeAnimatorController as AnimatorController;
        if (animController == null)
        {
            Debug.LogError("【Zishuide】动画控制器不是AnimatorController类型！");
            return;
        }

        Debug.Log("=====================================");
        Debug.Log("【Zishuide】Animator中所有可用状态：");
        int layerIndex = 0;
        foreach (var layer in animController.layers)
        {
            Debug.Log($"  层{layerIndex}（{layer.name}）的状态：");
            foreach (var child in layer.stateMachine.states)
            {
                Debug.Log($"    - 状态名：{child.state.name} | 哈希值：{child.state.nameHash}");
            }
            layerIndex++;
        }
        Debug.Log("=====================================");
    }
#endif
    // ====================================================================
}