using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager1 : MonoBehaviour
{
    [System.Serializable]
    public class AnimationConfig
    {
        public string animationName;      // 动画名称
        public GameObject targetObject;   // 该动画完成后需要隐藏的物体
        public bool animationCompleted = false;
    }

    [System.Serializable]
    public class AnimationObject
    {
        public GameObject gameObject;
        public AnimationConfig[] animationConfigs; // 多个动画配置

        [HideInInspector]
        public Animator animator;
    }

    [Header("动画物体配置")]
    [SerializeField] private AnimationObject object1; // 需要检测动画的物体
    [SerializeField] private GameObject object2;      // 物体2
    [SerializeField] private GameObject object3;      // 物体3

    [Header("隐藏设置")]
    [SerializeField] private float hideDelay = 0.5f; // 隐藏延迟时间

    private Dictionary<string, AnimationConfig> animationMap = new Dictionary<string, AnimationConfig>();

    void Start()
    {
        InitializeObjects();
    }

    void InitializeObjects()
    {
        // 初始化物体1
        if (object1.gameObject != null)
        {
            object1.animator = object1.gameObject.GetComponent<Animator>();
            if (object1.animator == null)
            {
                Debug.LogWarning("物体1没有Animator组件: " + object1.gameObject.name);
            }
        }

        // 初始化动画配置映射
        if (object1.animationConfigs != null)
        {
            foreach (var config in object1.animationConfigs)
            {
                if (!string.IsNullOrEmpty(config.animationName))
                {
                    animationMap[config.animationName] = config;
                }
            }
        }

        // 重置状态
        ResetAllAnimations();
    }

    void Update()
    {
        CheckAnimationsCompletion();
    }

    void CheckAnimationsCompletion()
    {
        if (object1.animator == null || object1.animationConfigs == null)
            return;

        // 检查所有动画是否完成
        foreach (var config in object1.animationConfigs)
        {
            if (!config.animationCompleted && !string.IsNullOrEmpty(config.animationName))
            {
                if (IsAnimationComplete(object1.animator, config.animationName))
                {
                    config.animationCompleted = true;
                    OnAnimationCompleted(config.animationName);
                }
            }
        }
    }

    bool IsAnimationComplete(Animator animator, string animationName)
    {
        if (animator == null) return false;

        // 检查动画状态
        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);

        // 检查是否在播放指定动画，并且动画已经播放到末尾
        if (stateInfo.IsName(animationName) && stateInfo.normalizedTime >= 1.0f)
        {
            return true;
        }

        return false;
    }

    // 使用动画事件的方法（推荐）
    public void OnAnimationComplete(string animationName)
    {
        if (animationMap.TryGetValue(animationName, out AnimationConfig config))
        {
            if (!config.animationCompleted)
            {
                config.animationCompleted = true;
                OnAnimationCompleted(animationName);
            }
        }
        else
        {
            Debug.LogWarning($"未找到动画配置: {animationName}");
        }
    }

    void OnAnimationCompleted(string animationName)
    {
        Debug.Log($"动画播放完毕: {animationName}");

        if (animationMap.TryGetValue(animationName, out AnimationConfig config))
        {
            if (config.targetObject != null)
            {
                StartCoroutine(HideObjectWithDelay(config.targetObject, hideDelay));
            }
            else
            {
                Debug.LogWarning($"动画 {animationName} 没有设置目标物体");
            }
        }
    }

    IEnumerator HideObjectWithDelay(GameObject obj, float delay)
    {
        yield return new WaitForSeconds(delay);
        obj.SetActive(false);
        Debug.Log($"物体已被隐藏: {obj.name}");
    }

    // 公共方法用于外部控制
    public void PlayAnimation(string animationName)
    {
        if (object1.animator != null && !string.IsNullOrEmpty(animationName))
        {
            ResetAnimation(animationName);
            object1.animator.Play(animationName);
            Debug.Log($"开始播放动画: {animationName}");
        }
    }

    public void PlayAnimation1()
    {
        // 播放第一个动画（隐藏物体2）
        if (object1.animationConfigs != null && object1.animationConfigs.Length > 0)
        {
            PlayAnimation(object1.animationConfigs[0].animationName);
        }
    }

    public void PlayAnimation2()
    {
        // 播放第二个动画（隐藏物体3）
        if (object1.animationConfigs != null && object1.animationConfigs.Length > 1)
        {
            PlayAnimation(object1.animationConfigs[1].animationName);
        }
    }

    void ResetAnimation(string animationName)
    {
        if (animationMap.TryGetValue(animationName, out AnimationConfig config))
        {
            config.animationCompleted = false;
        }
    }

    public void ResetAllAnimations()
    {
        if (object1.animationConfigs != null)
        {
            foreach (var config in object1.animationConfigs)
            {
                config.animationCompleted = false;
            }
        }

        // 重新激活所有物体
        if (object2 != null)
        {
            object2.SetActive(true);
        }

        if (object3 != null)
        {
            object3.SetActive(true);
        }
    }

    public bool IsAnimationComplete(string animationName)
    {
        if (animationMap.TryGetValue(animationName, out AnimationConfig config))
        {
            return config.animationCompleted;
        }
        return false;
    }

    // 检查特定动画是否正在播放
    public bool IsAnimationPlaying(string animationName)
    {
        if (object1.animator == null) return false;

        AnimatorStateInfo stateInfo = object1.animator.GetCurrentAnimatorStateInfo(0);
        return stateInfo.IsName(animationName) && stateInfo.normalizedTime < 1.0f;
    }

    // 获取动画配置信息
    public AnimationConfig GetAnimationConfig(string animationName)
    {
        if (animationMap.TryGetValue(animationName, out AnimationConfig config))
        {
            return config;
        }
        return null;
    }

    // 获取所有动画名称
    public string[] GetAllAnimationNames()
    {
        if (object1.animationConfigs == null) return new string[0];

        List<string> names = new List<string>();
        foreach (var config in object1.animationConfigs)
        {
            if (!string.IsNullOrEmpty(config.animationName))
            {
                names.Add(config.animationName);
            }
        }
        return names.ToArray();
    }

    // 立即隐藏物体
    public void HideObjectImmediately(GameObject obj)
    {
        if (obj != null)
        {
            obj.SetActive(false);
            Debug.Log($"物体被立即隐藏: {obj.name}");
        }
    }

    // 显示物体
    public void ShowObject(GameObject obj)
    {
        if (obj != null)
        {
            obj.SetActive(true);
            Debug.Log($"物体被显示: {obj.name}");
        }
    }
}