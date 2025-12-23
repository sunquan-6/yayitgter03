using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 场景跳转控制器：点击Button跳转到Scene1
/// </summary>
public class SceneJumpController : MonoBehaviour
{
    // 【可选】在Inspector面板拖入跳转按钮（也可通过代码动态绑定）
    [Header("跳转按钮配置")]
    public Button jumpToScene1Button;

    // 目标场景名（需与Build Settings中的场景名一致，默认改为Scene1）
    [Header("场景配置")]
    public string targetSceneName = "Scene1";

    private void Start()
    {
        // 方式1：通过代码绑定按钮点击事件（若未在Inspector赋值，可自行查找按钮）
        if (jumpToScene1Button == null)
        {
            // 查找场景中名称为“JumpToScene1Button”的按钮（可根据你的按钮名修改）
            jumpToScene1Button = GameObject.Find("JumpToScene1Button")?.GetComponent<Button>();
            
            if (jumpToScene1Button == null)
            {
                Debug.LogWarning("未找到跳转按钮，请在Inspector面板手动赋值或检查按钮名称！");
                return;
            }
        }

        // 绑定按钮点击事件：点击时执行跳转方法
        jumpToScene1Button.onClick.AddListener(OnJumpToScene1Click);
    }

    /// <summary>
    /// 按钮点击回调：跳转到Scene1
    /// </summary>
    public void OnJumpToScene1Click()
    {
        // 校验场景是否在Build Settings中注册
        if (!IsSceneInBuildSettings(targetSceneName))
        {
            Debug.LogError($"场景{targetSceneName}未在Build Settings中添加，请先注册！");
            return;
        }

        // 同步加载场景（也可使用异步加载SceneManager.LoadSceneAsync）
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
        // 遍历Build Settings中的所有场景
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            // 使用 SceneUtility 获取场景路径（兼容不同Unity版本）
            string scenePath = UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(i);
            // 从场景路径中提取场景名（如“Assets/Scenes/Scene1.unity” → “Scene1”）
            string sceneNameInBuild = System.IO.Path.GetFileNameWithoutExtension(scenePath);
            
            if (sceneNameInBuild == sceneName)
            {
                return true;
            }
        }
        return false;
    }

    // 【可选】通过Unity事件绑定的方法（可直接在Inspector的Button事件中选择此方法）
    public void JumpToScene1Directly()
    {
        OnJumpToScene1Click();
    }
}