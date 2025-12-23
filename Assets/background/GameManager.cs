using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("场景设置")]
    [Tooltip("下一个场景的名称")]
    public string nextSceneName = "Scene2";

    [Tooltip("所有需要确认的物体（自动或手动设置）")]
    public List<UIController> objectsToConfirm = new List<UIController>();

    private int totalObjects;
    private int confirmedObjectsCount;

    void Awake()
    {
        // 单例模式
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // 如果列表为空，自动查找场景中所有的UIController
        if (objectsToConfirm.Count == 0)
        {
            UIController[] allUIControllers = FindObjectsOfType<UIController>();
            objectsToConfirm.AddRange(allUIControllers);
        }

        totalObjects = objectsToConfirm.Count;
        confirmedObjectsCount = 0;

        Debug.Log($"游戏管理器初始化：共{totalObjects}个物体需要确认");
    }

    void OnEnable()
    {
        // 订阅所有物体的确认事件
        foreach (UIController obj in objectsToConfirm)
        {
            if (obj != null)
            {
                // 如果UIController有事件系统，我们可以添加回调
                // 否则，我们使用轮询方式检查
            }
        }
    }

    // 外部调用：检查是否所有物体都已确认
    public void CheckAllConfirmed()
    {
        confirmedObjectsCount = 0;

        foreach (UIController obj in objectsToConfirm)
        {
            if (obj != null && obj.IsConfirmed())
            {
                confirmedObjectsCount++;
            }
        }

        Debug.Log($"已确认物体：{confirmedObjectsCount}/{totalObjects}");

        if (confirmedObjectsCount >= totalObjects)
        {
            AllObjectsConfirmed();
        }
    }

    // 所有物体确认后的处理
    private void AllObjectsConfirmed()
    {
        Debug.Log("所有物体都已确认！即将跳转到下一个场景...");

        // 可以添加一些效果，比如延迟跳转、淡出效果等
        Invoke("LoadNextScene", 2f); // 延迟2秒跳转
    }

    private void LoadNextScene()
    {
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
        else
        {
            Debug.LogError("下一个场景名称未设置！");
        }
    }

    // 手动跳转到下一个场景
    public void GoToNextScene()
    {
        LoadNextScene();
    }

    // 获取确认进度
    public float GetConfirmationProgress()
    {
        return totalObjects > 0 ? (float)confirmedObjectsCount / totalObjects : 0f;
    }
}