using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 场景跳转控制器：点击名为Tos3的Button跳转到Scene3
/// </summary>
public class ToScene3ButtonController : MonoBehaviour
{
    // 【可选】手动拖入Tos3按钮（优先级高于代码查找）
    [Header("按钮配置")]
    public Button tos3Button;

    // 目标场景名（与Build Settings中的名称一致）
    [Header("场景配置")]
    public string targetSceneName = "Scene3";

    private void Start()
    {
        // 初始化按钮：先尝试手动赋值，再自动查找
        InitTos3Button();
    }

    /// <summary>
    /// 初始化Tos3按钮，绑定点击事件
    /// </summary>
    private void InitTos3Button()
    {
        // 方式1：使用手动拖入的按钮
        if (tos3Button != null)
        {
            BindButtonEvent();
            return;
        }

        // 方式2：自动查找场景中名为“Tos3”的按钮（核心适配按钮名）
        tos3Button = GameObject.Find("Tos3")?.GetComponent<Button>();
        if (tos3Button == null)
        {
            Debug.LogWarning("未找到名为“Tos3”的Button，请检查按钮名称或手动拖入！");
            return;
        }

        // 绑定点击事件
        BindButtonEvent();
    }

    /// <summary>
    /// 绑定按钮的点击跳转事件
    /// </summary>
    private void BindButtonEvent()
    {
        tos3Button.onClick.AddListener(OnTos3ButtonClick);
        Debug.Log("成功绑定Tos3按钮的跳转事件");
    }

    /// <summary>
    /// Tos3按钮点击回调：跳转到Scene3
    /// </summary>
    private void OnTos3ButtonClick()
    {
        // 校验场景是否在Build Settings中注册（避免跳转失败）
        if (!IsSceneInBuildSettings(targetSceneName))
        {
            Debug.LogError($"场景{targetSceneName}未添加到Build Settings，请先注册！");
            return;
        }

        // 同步加载Scene3（场景较小时推荐）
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
            string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
            string sceneNameInBuild = System.IO.Path.GetFileNameWithoutExtension(scenePath);
            if (sceneNameInBuild == sceneName)
            {
                return true;
            }
        }
        return false;
    }

    // 【可选】通过Unity事件手动绑定的方法（直接在Button面板调用）
    public void JumpToScene3Directly()
    {
        OnTos3ButtonClick();
    }
}