using UnityEngine;
using System.Collections;

// 核心修改：将类名从Drag2DSprite改为Drag2DSprite01（与脚本文件名一致）
public class Drag2DSprite01 : MonoBehaviour
{
    public GameObject pandingfanwei;
    public GameObject animTarget;
    // 新增：动画载体物体名称（填写你的载体物体名，比如“喷水的动画载体”）
    public string animTargetName = "喷水的动画载体";
    // 新增：动画载体物体标签（可选）
    public string animTargetTag = "AnimCarrier";

    private Vector3 defaultPosition;
    private Vector3 dragStartPosition;
    private bool isInPandingfanwei = false;
    private bool isCoroutineStarted = false;
    private Animator anim;
    public float animDuration = 5f;
    private Coroutine resetCoroutine;

    private const string ANIM_PARAM_IS_IN_AREA = "IsInWaterArea";
    private const string ANIM_STATE_NORMAL = "喷水的normal";

    private void Start()
    {
        defaultPosition = transform.position;

        if (pandingfanwei == null)
        {
            Debug.LogError("【喷水的物体】请拖入pandingfanwei物体！");
        }

        // ========== 核心修改：增强animTarget的获取逻辑 ==========
        GetAnimTargetSafely();

        // 获取Animator组件（支持子物体+禁用物体）
        if (animTarget != null)
        {
            anim = animTarget.GetComponent<Animator>();
            if (anim == null)
            {
                // 从子物体获取（包括禁用的子物体）
                anim = animTarget.GetComponentInChildren<Animator>(true);
            }

            if (anim == null)
            {
                Debug.LogError("【喷水的物体】动画载体" + animTarget.name + "及其子物体无Animator组件！");
            }
            else
            {
                Debug.Log("【喷水的物体】成功获取Animator组件：" + anim.gameObject.name);
            }
        }
        else
        {
            Debug.LogError("【喷水的物体】animTarget为null，无法获取Animator！");
        }
        // =======================================================
    }

    // 新增：多重方式获取animTarget，兜底防止null
    private void GetAnimTargetSafely()
    {
        // 方式1：使用手动赋值的animTarget
        if (animTarget != null)
        {
            Debug.Log($"【喷水的物体】使用手动赋值的animTarget：{animTarget.name}");
            return;
        }

        // 方式2：通过名称查找（填写在inspector的animTargetName中）
        if (!string.IsNullOrEmpty(animTargetName))
        {
            GameObject findObj = GameObject.Find(animTargetName);
            if (findObj != null)
            {
                animTarget = findObj;
                Debug.Log($"【喷水的物体】通过名称{animTargetName}找到animTarget：{animTarget.name}");
                return;
            }
            else
            {
                Debug.LogWarning($"【喷水的物体】未找到名称为{animTargetName}的物体！");
            }
        }

        // 方式3：通过标签查找
        if (!string.IsNullOrEmpty(animTargetTag))
        {
            GameObject[] tagObjs = GameObject.FindGameObjectsWithTag(animTargetTag);
            if (tagObjs.Length > 0)
            {
                animTarget = tagObjs[0];
                Debug.Log($"【喷水的物体】通过标签{animTargetTag}找到animTarget：{animTarget.name}");
                return;
            }
            else
            {
                Debug.LogWarning($"【喷水的物体】未找到标签为{animTargetTag}的物体！");
            }
        }

        // 方式4：使用自身作为载体（最后兜底）
        animTarget = gameObject;
        Debug.Log($"【喷水的物体】未找到其他载体，使用自身作为animTarget：{animTarget.name}");
    }

    // 以下是你原有逻辑，无需修改
    private void OnMouseDown()
    {
        dragStartPosition = transform.position;
        isInPandingfanwei = false;
        isCoroutineStarted = false;
        resetCoroutine = null;

        if (anim != null)
        {
            anim.SetBool(ANIM_PARAM_IS_IN_AREA, false);
        }

        Debug.Log("【喷水的物体】开始拖拽，拖拽前位置：" + dragStartPosition);
    }

    private void OnMouseDrag()
    {
        if (Camera.main == null)
        {
            Debug.LogError("【喷水的物体】场景中没有Tag为MainCamera的相机！");
            return;
        }

        Vector2 cursorPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        transform.position = new Vector3(cursorPos.x, cursorPos.y, transform.position.z);
    }

    private void OnMouseUp()
    {
        if (resetCoroutine != null)
        {
            StopCoroutine(resetCoroutine);
        }

        if (anim != null)
        {
            anim.SetBool(ANIM_PARAM_IS_IN_AREA, false);
            // 新增：检查常态动画是否存在，避免Play报错
            int normalHash = Animator.StringToHash(ANIM_STATE_NORMAL);
            if (anim.HasState(0, normalHash))
            {
                anim.Play(normalHash);
            }
            else
            {
                Debug.LogWarning($"【喷水的物体】Animator中找不到常态动画：{ANIM_STATE_NORMAL}");
            }
        }

        if (isCoroutineStarted)
        {
            transform.position = defaultPosition;
            Debug.Log("【喷水的物体】播放动画时松开鼠标，切回常态动画并归位到默认位置！");
        }
        else
        {
            transform.position = dragStartPosition;
            Debug.Log("【喷水的物体】未触发动画，松开鼠标归位到拖拽前位置！");
        }

        isInPandingfanwei = false;
        isCoroutineStarted = false;
    }

    private void OnMouseEnter()
    {
        transform.localScale += Vector3.one * 0.07f;
    }

    private void OnMouseExit()
    {
        transform.localScale -= Vector3.one * 0.07f;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.gameObject == pandingfanwei && anim != null)
        {
            isInPandingfanwei = true;
            anim.SetBool(ANIM_PARAM_IS_IN_AREA, true);

            if (!isCoroutineStarted)
            {
                isCoroutineStarted = true;
                Debug.Log("【喷水的物体】持续在目标区域，播放喷水动画，启动5秒后归位协程！");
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

            // 新增：检查常态动画是否存在
            int normalHash = Animator.StringToHash(ANIM_STATE_NORMAL);
            if (anim.HasState(0, normalHash))
            {
                anim.Play(normalHash);
            }
        }

        Debug.Log("【喷水的物体】离开目标区域，切回常态动画！");
    }

    private IEnumerator ResetToDefaultPositionAfterAnim(float delay)
    {
        yield return new WaitForSeconds(delay);
        transform.position = defaultPosition;

        if (anim != null)
        {
            anim.SetBool(ANIM_PARAM_IS_IN_AREA, false);
            int normalHash = Animator.StringToHash(ANIM_STATE_NORMAL);
            if (anim.HasState(0, normalHash))
            {
                anim.Play(normalHash);
            }
        }

        Debug.Log("【喷水的物体】动画播放完毕，归位到默认初始位置：" + defaultPosition);

        isCoroutineStarted = false;
        isInPandingfanwei = false;
    }
}