using UnityEngine;

public class FixedCameraSize : MonoBehaviour
{
    [Header("基础设置")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private float targetWidth = 1920f;   // 你的设计宽度
    [SerializeField] private float targetHeight = 1080f;  // 你的设计高度
    [SerializeField] private float pixelsPerUnit = 100f;  // 通常为100

    [Header("固定模式")]
    [SerializeField] private FixedMode fixedMode = FixedMode.FixedHeight;

    private float targetAspect;
    private float orthographicSize;

    public enum FixedMode
    {
        FixedWidth,     // 固定宽度
        FixedHeight,    // 固定高度（推荐）
        FixedBoth       // 固定两者（会有黑边）
    }

    void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
            mainCamera = GetComponent<Camera>();

        if (mainCamera == null)
        {
            Debug.LogError("没有找到摄像机！");
            return;
        }

        // 确保摄像机是正交的
        mainCamera.orthographic = true;

        // 计算目标宽高比
        targetAspect = targetWidth / targetHeight;

        // 初始设置
        UpdateCameraSize();

        Debug.Log($"摄像机固定设置：模式={fixedMode}, 目标分辨率={targetWidth}x{targetHeight}");
    }

    void Update()
    {
        // 检查屏幕尺寸是否改变
        float currentAspect = (float)Screen.width / Screen.height;

        // 如果宽高比改变超过一定阈值，重新计算
        if (Mathf.Abs(currentAspect - targetAspect) > 0.01f)
        {
            UpdateCameraSize();
        }
    }

    void UpdateCameraSize()
    {
        if (mainCamera == null) return;

        float currentAspect = (float)Screen.width / Screen.height;

        switch (fixedMode)
        {
            case FixedMode.FixedHeight:
                // 固定高度 - UI位置最稳定（推荐！）
                // orthographicSize = targetHeight / 2 / pixelsPerUnit;
                // 简化版本：直接设置orthographicSize
                mainCamera.orthographicSize = 5f; // 根据你的需要调整这个值
                break;

            case FixedMode.FixedWidth:
                // 固定宽度
                mainCamera.orthographicSize = (targetWidth / currentAspect) / (2f * pixelsPerUnit);
                break;

            case FixedMode.FixedBoth:
                // 固定两者（会有黑边）
                float scaleHeight = currentAspect / targetAspect;

                if (scaleHeight < 1.0f)
                {
                    // 屏幕更宽，上下黑边
                    mainCamera.orthographicSize = targetHeight / 2f / pixelsPerUnit;
                }
                else
                {
                    // 屏幕更高，左右黑边
                    mainCamera.orthographicSize = (targetHeight * scaleHeight) / 2f / pixelsPerUnit;
                }
                break;
        }

        Debug.Log($"摄像机更新：orthographicSize={mainCamera.orthographicSize}, 屏幕={Screen.width}x{Screen.height}");
    }

    // 获取推荐的正交大小（根据背景精灵）
    public float GetRecommendedSize()
    {
        // 如果有一个背景精灵，计算合适的大小
        SpriteRenderer background = FindObjectOfType<SpriteRenderer>();
        if (background != null)
        {
            float bgHeight = background.bounds.size.y;
            return bgHeight / 2f; // 正交大小是高度的一半
        }

        // 默认返回5，你可以调整这个值
        return 5f;
    }

    // 手动设置摄像机大小
    public void SetCameraSize(float newSize)
    {
        if (mainCamera != null)
        {
            mainCamera.orthographicSize = newSize;
            Debug.Log($"摄像机大小已设置为: {newSize}");
        }
    }

#if UNITY_EDITOR
    void OnGUI()
    {
        // 显示调试信息
        GUI.Label(new Rect(10, 10, 300, 20), $"摄像机模式: {fixedMode}");
        GUI.Label(new Rect(10, 30, 300, 20), $"正交大小: {mainCamera.orthographicSize:F2}");
        GUI.Label(new Rect(10, 50, 300, 20), $"屏幕: {Screen.width}x{Screen.height}");
        GUI.Label(new Rect(10, 70, 300, 20), $"目标: {targetWidth}x{targetHeight}");

        // 测试按钮
        if (GUI.Button(new Rect(10, 100, 120, 30), "固定高度模式"))
        {
            fixedMode = FixedMode.FixedHeight;
            UpdateCameraSize();
        }

        if (GUI.Button(new Rect(10, 140, 120, 30), "固定宽度模式"))
        {
            fixedMode = FixedMode.FixedWidth;
            UpdateCameraSize();
        }

        if (GUI.Button(new Rect(10, 180, 120, 30), "增加大小"))
        {
            SetCameraSize(mainCamera.orthographicSize + 0.5f);
        }

        if (GUI.Button(new Rect(10, 220, 120, 30), "减小大小"))
        {
            SetCameraSize(mainCamera.orthographicSize - 0.5f);
        }
    }
#endif
}