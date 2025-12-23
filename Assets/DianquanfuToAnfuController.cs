using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 场景跳转控制器：点击名为Dianquanfu的Button跳转到Anfu场景
/// </summary>
public class DianquanfuToAnfuController : MonoBehaviour
{
    // 【可选】手动拖入Dianquanfu按钮（优先级高于代码自动查找）
    [Header("按钮配置")]
    public Button dianquanfuButton;

    // 目标场景名（需与Build Settings中的场景名完全一致）
    [Header("场景配置")]
    public string targetSceneName = "Anfu";

    private void Start()
    {
        // 初始化按钮并绑定点击事件
        InitDianquanfuButton();
    }

    /// <summary>
    /// 初始化Dianquanfu按钮，处理查找和事件绑定
    /// </summary>
    private void InitDianquanfuButton()
    {
        // 方式1：使用手动拖入的按钮
        if (dianquanfuButton != null)
        {
            BindJumpEvent();
            return;
        }

        // 方式2：自动查找场景中名为“Dianquanfu”的按钮（核心适配按钮名）
        dianquanfuButton = GameObject.Find("Dianquanfu")?.GetComponent<Button>();
        if (dianquanfuButton == null)
        {
            Debug.LogWarning("未找到名为“Dianquanfu”的Button，请检查按钮名称或手动拖入！");
            return;
        }

        // 绑定跳转事件
        BindJumpEvent();
    }

    /// <summary>
    /// 绑定按钮的点击跳转事件
    /// </summary>
    private void BindJumpEvent()
    {
        dianquanfuButton.onClick.AddListener(OnDianquanfuButtonClick);
        Debug.Log("成功绑定Dianquanfu按钮的跳转事件");
    }

    /// <summary>
    /// Dianquanfu按钮点击回调：跳转到Anfu场景
    /// </summary>
    private void OnDianquanfuButtonClick()
    {
        // 校验场景是否在Build Settings中注册（避免跳转失败）
        if (!IsSceneInBuildSettings(targetSceneName))
        {
            Debug.LogError($"场景{targetSceneName}未添加到Build Settings，请先注册！");
            return;
        }

        // 同步加载Anfu场景（场景较小时推荐，大场景可改用异步加载）
        SceneManager.LoadScene(targetSceneName);
        Debug.Log($"正在跳转到场景：{targetSceneName}");
    }

    /// <summary>
    /// 校验场景是否在Build Settings的Scenes In Build列表中
    /// </summary>
    /// <param name="sceneName">目标场景名</param>
    /// <returns>是否已注册</returns>
    private bool IsSceneInBuildSettings(string sceneName)
    {
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            // 兼容不同Unity版本的场景路径获取
            string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
            // 从路径中提取场景名（如“Assets/Scenes/Anfu.unity” → “Anfu”）
            string sceneNameInBuild = System.IO.Path.GetFileNameWithoutExtension(scenePath);
            
            if (sceneNameInBuild == sceneName)
            {
                return true;
            }
        }
        return false;
    }

    // 【可选】通过Unity事件手动绑定的方法（直接在Button面板调用）
    public void JumpToAnfuDirectly()
    {
        OnDianquanfuButtonClick();
    }
}