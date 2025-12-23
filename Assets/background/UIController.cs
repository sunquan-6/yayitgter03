using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class UIController : MonoBehaviour
{
    [Header("UI对象设置")]
    [Tooltip("拖拽名为'Image'的UI游戏物体到这里")]
    public GameObject imageObject;

    [Tooltip("拖拽名为'Canvas'的UI游戏物体到这里")]
    public GameObject canvasObject;

    [Tooltip("拖拽要显示文字的TextMeshPro组件到这里")]
    public TMPro.TextMeshProUGUI textComponent;

    [Header("弹窗设置")]
    [Tooltip("拖拽名为'Window'的弹窗游戏物体到这里")]
    public GameObject windowObject;

    [Tooltip("拖拽确认按钮到这里")]
    public Button confirmButton;

    [Tooltip("拖拽不是按钮到这里")]
    public Button notButton;

    [Header("显示设置")]
    [Tooltip("文字完全显示后持续的时间（秒）")]
    public float textDisplayDuration = 2f;

    [Tooltip("是否启用淡入淡出效果")]
    public bool enableFadeEffect = true;

    [Tooltip("淡入淡出持续时间（秒）")]
    public float fadeTime = 0.5f;

    [Header("多段文字设置")]
    [Tooltip("多段文字内容（最多5段）")]
    public string[] messageTexts = new string[5];

    [Tooltip("每段文字显示的间隔时间（秒）")]
    public float textSpeed = 0.05f;

    [Tooltip("是否启用打字机效果")]
    public bool enableTextAnimation = true;

    [Header("独立UI设置")]
    [Tooltip("是否为每个物体使用独立UI（默认开启）")]
    public bool useIndependentUI = true;

    [Header("场景跳转设置")]
    [Tooltip("确认后是否触发场景跳转检查")]
    public bool triggerSceneChangeOnConfirm = true;

    // 协程引用
    private Coroutine hideTimerCoroutine;
    private Coroutine activeFadeCoroutine;
    private Coroutine activeTypingCoroutine;
    private Coroutine windowFadeCoroutine;

    // UI组件引用
    private CanvasGroup imageGroup;
    private CanvasGroup canvasGroup;
    private CanvasGroup windowGroup;

    // 状态变量
    private bool isHovered = false;
    private bool isTypingComplete = false;
    private int currentSegmentIndex = 0; // 当前显示的文字段索引
    private bool isWaitingForClick = false; // 是否等待点击显示下一段
    private bool canClickToNext = true; // 是否可以点击切换到下一段
    private bool hasShownAllSegments = false; // 是否已经显示完所有段落
    private bool confirmSelected = false; // 是否选择了确认按钮
    private bool isWindowActive = false; // 弹窗是否激活

    // 添加：跟踪UI是否属于这个物体
    private bool isThisObjectUI = false;

    void Start()
    {
        // 验证必要组件
        if (imageObject == null || canvasObject == null)
        {
            Debug.LogError("请将名为'Image'和'Canvas'的游戏物体拖拽到对应字段！", this);
            enabled = false;
            return;
        }

        // 初始化UI
        SetupUI();
    }

    void SetupUI()
    {
        // 开始隐藏UI
        imageObject.SetActive(false);
        canvasObject.SetActive(false);

        // 隐藏弹窗
        if (windowObject != null)
        {
            windowObject.SetActive(false);
            isWindowActive = false;
        }

        // 准备淡入淡出效果
        if (enableFadeEffect)
        {
            SetupCanvasGroups();
        }

        // 初始化文字
        if (textComponent != null && enableTextAnimation)
        {
            textComponent.text = "";
        }

        // 设置按钮点击事件
        if (confirmButton != null)
        {
            confirmButton.onClick.AddListener(OnConfirmClicked);
        }

        if (notButton != null)
        {
            notButton.onClick.AddListener(OnNotClicked);
        }
    }

    void SetupCanvasGroups()
    {
        // Image的CanvasGroup
        imageGroup = imageObject.GetComponent<CanvasGroup>();
        if (imageGroup == null)
        {
            imageGroup = imageObject.AddComponent<CanvasGroup>();
        }
        imageGroup.alpha = 0f;
        imageGroup.interactable = false;
        imageGroup.blocksRaycasts = false;

        // Canvas的CanvasGroup
        canvasGroup = canvasObject.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = canvasObject.AddComponent<CanvasGroup>();
        }
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        // Window的CanvasGroup
        if (windowObject != null)
        {
            windowGroup = windowObject.GetComponent<CanvasGroup>();
            if (windowGroup == null)
            {
                windowGroup = windowObject.AddComponent<CanvasGroup>();
            }
            windowGroup.alpha = 0f;
            windowGroup.interactable = false;
            windowGroup.blocksRaycasts = false;
        }
    }

    void Update()
    {
        // 如果已经选择了确认，不再响应任何交互
        if (confirmSelected) return;

        // 检测鼠标点击（任何位置）- 但只在没有弹窗时响应文字切换
        if (Input.GetMouseButtonDown(0))
        {
            // 只在UI显示时且不在弹窗状态时响应点击
            if (imageObject.activeSelf && canClickToNext && !isWindowActive)
            {
                ProcessClick();
            }
        }
    }

    void OnMouseOver()
    {
        // 如果已经选择了确认，不再响应悬停
        if (confirmSelected) return;

        // 如果弹窗正在显示，不响应悬停
        if (isWindowActive) return;

        // 如果已经悬停，不再重复处理
        if (isHovered) return;

        // 如果是独立UI，先隐藏其他物体的UI
        if (useIndependentUI)
        {
            HideAllOtherObjectsUI();
        }

        isHovered = true;
        isThisObjectUI = true; // 标记这个UI属于当前物体

        // 取消隐藏计时器
        if (hideTimerCoroutine != null)
        {
            StopCoroutine(hideTimerCoroutine);
            hideTimerCoroutine = null;
        }

        // 显示UI并开始第一段文字
        ShowUIElements();
    }

    void OnMouseExit()
    {
        // 如果已经选择了确认，不再响应鼠标离开
        if (confirmSelected) return;

        // 只有当所有文字都显示完毕并且不在等待点击时，才隐藏UI
        if (currentSegmentIndex >= messageTexts.Length - 1 && isTypingComplete)
        {
            // 如果弹窗已显示，不隐藏UI
            if (!isWindowActive)
            {
                // 启动隐藏计时器
                StartHideTimer();
            }
        }
        else if (isTypingComplete && !isWaitingForClick && !isWindowActive)
        {
            // 如果当前段显示完成但不在等待点击状态，启动隐藏计时器
            StartHideTimer();
        }

        // 如果鼠标离开且UI属于这个物体，标记为不属于
        if (isThisObjectUI && !isWindowActive)
        {
            isThisObjectUI = false;
        }
    }

    // 隐藏其他物体的UI
    void HideAllOtherObjectsUI()
    {
        // 找到场景中所有的UIController组件
        UIController[] allUIControllers = FindObjectsOfType<UIController>();

        foreach (UIController controller in allUIControllers)
        {
            // 跳过自己
            if (controller == this) continue;

            // 如果其他物体已经确认了，不隐藏它们的UI（因为它们已经没有UI了）
            if (!controller.confirmSelected)
            {
                // 隐藏其他物体的UI
                controller.ForceHideUI();
            }
        }
    }

    // 强制隐藏UI（供其他物体调用）
    public void ForceHideUI()
    {
        // 如果已经选择了确认，不执行任何操作
        if (confirmSelected) return;

        // 重置状态
        isHovered = false;
        isThisObjectUI = false;

        // 停止所有协程
        if (hideTimerCoroutine != null)
        {
            StopCoroutine(hideTimerCoroutine);
            hideTimerCoroutine = null;
        }

        StopFadeEffect();
        StopTextAnimation();

        // 隐藏UI
        HideUIElements();

        // 重置状态变量（但不重置确认状态）
        ResetForNewInteraction();
    }

    void ProcessClick()
    {
        // 如果有正在进行的打字效果，立即完成当前段
        if (activeTypingCoroutine != null && !isTypingComplete)
        {
            StopTextAnimation();
            isTypingComplete = true;

            // 直接显示完整当前段文字
            if (currentSegmentIndex < messageTexts.Length)
            {
                textComponent.text = messageTexts[currentSegmentIndex];
            }

            // 标记为等待点击下一段
            isWaitingForClick = true;
            canClickToNext = true;
            return;
        }

        // 如果当前段已显示完成，并且还有下一段
        if (isTypingComplete && currentSegmentIndex < messageTexts.Length - 1 && isWaitingForClick)
        {
            currentSegmentIndex++; // 切换到下一段
            isTypingComplete = false;
            isWaitingForClick = false;
            canClickToNext = true;

            // 显示下一段文字
            StartTextAnimation();
        }
        // 如果是最后一段显示完成，显示弹窗
        else if (isTypingComplete && currentSegmentIndex >= messageTexts.Length - 1)
        {
            hasShownAllSegments = true; // 标记已经显示完所有段落
            canClickToNext = false; // 禁止继续点击
            ShowWindow(); // 显示弹窗
        }
    }

    void ShowUIElements()
    {
        if (imageObject == null || canvasObject == null) return;

        // 停止淡入淡出效果
        StopFadeEffect();

        // 立即激活UI对象
        imageObject.SetActive(true);
        canvasObject.SetActive(true);

        // 开始第一段文字动画
        StartTextAnimation();

        if (enableFadeEffect && imageGroup != null && canvasGroup != null)
        {
            // 淡入显示（文字已经在显示了）
            activeFadeCoroutine = StartCoroutine(PerformFade(true));
        }
        else
        {
            // 如果没有淡入效果，直接设置透明度
            if (imageGroup != null) imageGroup.alpha = 1f;
            if (canvasGroup != null) canvasGroup.alpha = 1f;
        }
    }

    void StartHideTimer()
    {
        // 启动隐藏计时器
        if (hideTimerCoroutine == null)
        {
            hideTimerCoroutine = StartCoroutine(DelayedHide());
        }
    }

    IEnumerator DelayedHide()
    {
        // 等待文字完全显示后的持续时间
        yield return new WaitForSeconds(textDisplayDuration);

        // 隐藏UI
        HideUIElements();

        hideTimerCoroutine = null;
    }

    void HideUIElements()
    {
        if (imageObject == null || canvasObject == null) return;

        // 停止文字动画
        StopTextAnimation();

        if (enableFadeEffect && imageGroup != null && canvasGroup != null)
        {
            // 停止淡入淡出
            StopFadeEffect();

            // 淡出隐藏
            activeFadeCoroutine = StartCoroutine(PerformFade(false));
        }
        else
        {
            // 直接隐藏
            imageObject.SetActive(false);
            canvasObject.SetActive(false);
        }
    }

    IEnumerator PerformFade(bool isShowing)
    {
        if (imageGroup == null || canvasGroup == null) yield break;

        float startAlpha = imageGroup.alpha;
        float targetAlpha = isShowing ? 1f : 0f;

        // 如果是隐藏，淡出后停用对象
        if (!isShowing)
        {
            float timer = 0f;

            while (timer < fadeTime)
            {
                timer += Time.deltaTime;
                float progress = Mathf.Clamp01(timer / fadeTime);
                float currentAlpha = Mathf.Lerp(startAlpha, targetAlpha, progress);

                imageGroup.alpha = currentAlpha;
                canvasGroup.alpha = currentAlpha;

                yield return null;
            }

            // 设置最终透明度
            imageGroup.alpha = targetAlpha;
            canvasGroup.alpha = targetAlpha;

            // 隐藏后停用对象
            if (imageObject != null && canvasObject != null)
            {
                imageObject.SetActive(false);
                canvasObject.SetActive(false);
            }
        }
        else
        {
            // 显示时的淡入效果
            float timer = 0f;

            while (timer < fadeTime)
            {
                timer += Time.deltaTime;
                float progress = Mathf.Clamp01(timer / fadeTime);
                float currentAlpha = Mathf.Lerp(startAlpha, targetAlpha, progress);

                imageGroup.alpha = currentAlpha;
                canvasGroup.alpha = currentAlpha;

                yield return null;
            }

            // 设置最终透明度
            imageGroup.alpha = targetAlpha;
            canvasGroup.alpha = targetAlpha;
        }

        activeFadeCoroutine = null;
    }

    void ShowWindow()
    {
        if (windowObject == null) return;

        // 激活弹窗
        windowObject.SetActive(true);
        isWindowActive = true;

        // 重置弹窗交互状态
        confirmSelected = false;

        // 弹窗淡入效果
        if (enableFadeEffect && windowGroup != null)
        {
            // 停止之前的淡入淡出
            if (windowFadeCoroutine != null)
            {
                StopCoroutine(windowFadeCoroutine);
            }
            windowFadeCoroutine = StartCoroutine(PerformWindowFade(true));
        }
        else if (windowGroup != null)
        {
            windowGroup.alpha = 1f;
            windowGroup.interactable = true;
            windowGroup.blocksRaycasts = true;
        }
    }

    void HideWindow()
    {
        if (windowObject == null) return;

        if (enableFadeEffect && windowGroup != null)
        {
            if (windowFadeCoroutine != null)
            {
                StopCoroutine(windowFadeCoroutine);
            }
            windowFadeCoroutine = StartCoroutine(PerformWindowFade(false));
        }
        else
        {
            windowObject.SetActive(false);
            isWindowActive = false;
        }
    }

    IEnumerator PerformWindowFade(bool isShowing)
    {
        if (windowGroup == null) yield break;

        float startAlpha = windowGroup.alpha;
        float targetAlpha = isShowing ? 1f : 0f;

        // 如果是显示，先激活对象
        if (isShowing && !windowObject.activeSelf)
        {
            windowObject.SetActive(true);
            isWindowActive = true;
            windowGroup.alpha = 0f;
            startAlpha = 0f;
        }

        float timer = 0f;

        while (timer < fadeTime)
        {
            timer += Time.deltaTime;
            float progress = Mathf.Clamp01(timer / fadeTime);
            float currentAlpha = Mathf.Lerp(startAlpha, targetAlpha, progress);

            windowGroup.alpha = currentAlpha;

            // 在淡入快结束时启用交互
            if (isShowing && currentAlpha > 0.8f)
            {
                windowGroup.interactable = true;
                windowGroup.blocksRaycasts = true;
            }

            yield return null;
        }

        windowGroup.alpha = targetAlpha;

        if (!isShowing)
        {
            windowGroup.interactable = false;
            windowGroup.blocksRaycasts = false;
            windowObject.SetActive(false);
            isWindowActive = false;
        }

        windowFadeCoroutine = null;
    }

    void StopFadeEffect()
    {
        if (activeFadeCoroutine != null)
        {
            StopCoroutine(activeFadeCoroutine);
            activeFadeCoroutine = null;
        }
    }

    void StartTextAnimation()
    {
        if (textComponent != null && enableTextAnimation && currentSegmentIndex < messageTexts.Length)
        {
            // 停止当前动画
            StopTextAnimation();

            // 清空文字
            textComponent.text = "";

            // 开始新动画
            activeTypingCoroutine = StartCoroutine(TypewriterEffect());
        }
        else if (textComponent != null && !enableTextAnimation && currentSegmentIndex < messageTexts.Length)
        {
            // 直接显示完整文字
            textComponent.text = messageTexts[currentSegmentIndex];
            isTypingComplete = true;
            isWaitingForClick = true;
            canClickToNext = true;
        }
    }

    void StopTextAnimation()
    {
        if (activeTypingCoroutine != null)
        {
            StopCoroutine(activeTypingCoroutine);
            activeTypingCoroutine = null;
        }

        // 如果动画被中断，确保显示完整文字
        if (textComponent != null && !enableTextAnimation && currentSegmentIndex < messageTexts.Length)
        {
            textComponent.text = messageTexts[currentSegmentIndex];
        }
    }

    IEnumerator TypewriterEffect()
    {
        if (textComponent == null || currentSegmentIndex >= messageTexts.Length) yield break;

        textComponent.text = "";

        string currentText = messageTexts[currentSegmentIndex];

        for (int i = 0; i < currentText.Length; i++)
        {
            // 检查是否还在悬停状态
            if (!isHovered && !isWindowActive) // 弹窗显示时即使鼠标离开也不停止
            {
                // 如果鼠标已经离开，停止打字
                textComponent.text = "";
                activeTypingCoroutine = null;
                yield break;
            }

            // 逐字显示
            textComponent.text += currentText[i];

            // 等待
            yield return new WaitForSeconds(textSpeed);
        }

        // 打字完成
        isTypingComplete = true;
        activeTypingCoroutine = null;

        // 允许点击切换到下一段
        canClickToNext = true;

        // 如果是最后一段，显示弹窗（不再启动隐藏计时器）
        if (currentSegmentIndex >= messageTexts.Length - 1)
        {
            hasShownAllSegments = true; // 标记已经显示完所有段落
            canClickToNext = false; // 禁止继续点击
            ShowWindow(); // 直接显示弹窗，不隐藏UI
        }
        else
        {
            // 如果不是最后一段，等待点击
            isWaitingForClick = true;
        }
    }

    // 确认按钮点击事件
    void OnConfirmClicked()
    {
        confirmSelected = true;
        HideWindow();

        // 隐藏UI
        HideUIElements();

        // 重置鼠标悬停状态，确保下次不会再次触发
        isHovered = false;

        // 通知游戏管理器物体已被确认（如果启用）
        if (triggerSceneChangeOnConfirm && GameManager.Instance != null)
        {
            GameManager.Instance.CheckAllConfirmed();
        }
    }

    // 不是按钮点击事件
    void OnNotClicked()
    {
        HideWindow();

        // 重置所有状态
        ResetForNewInteraction();

        // 立即重新开始显示（不需要重新悬停）
        isHovered = true; // 模拟悬停状态
        ShowUIElements();
    }

    void OnDisable()
    {
        // 停止所有协程
        if (hideTimerCoroutine != null)
        {
            StopCoroutine(hideTimerCoroutine);
            hideTimerCoroutine = null;
        }

        StopFadeEffect();

        if (activeTypingCoroutine != null)
        {
            StopCoroutine(activeTypingCoroutine);
            activeTypingCoroutine = null;
        }

        if (windowFadeCoroutine != null)
        {
            StopCoroutine(windowFadeCoroutine);
            windowFadeCoroutine = null;
        }
    }

    // 重置状态，准备新的交互
    private void ResetForNewInteraction()
    {
        currentSegmentIndex = 0; // 重置为第一段
        isTypingComplete = false;
        isWaitingForClick = false;
        canClickToNext = true;
        hasShownAllSegments = false;
        // confirmSelected 不被重置，因为它在确认后应该保持为true

        // 清空文字
        if (textComponent != null)
        {
            textComponent.text = "";
        }
    }

    // 外部调用：更新显示文字
    public void UpdateMessage(string[] newMessages)
    {
        if (newMessages.Length <= 5)
        {
            messageTexts = newMessages;

            // 如果UI正在显示，立即更新文字
            if (isHovered && textComponent != null)
            {
                isTypingComplete = false;
                isWaitingForClick = false;
                StopTextAnimation();
                if (enableTextAnimation)
                {
                    activeTypingCoroutine = StartCoroutine(TypewriterEffect());
                }
                else
                {
                    textComponent.text = messageTexts[currentSegmentIndex];
                    isTypingComplete = true;
                }
            }
        }
        else
        {
            Debug.LogError("最多只能设置5段文字！");
        }
    }

    // 外部调用：获取当前文字段
    public int GetCurrentSegment()
    {
        return currentSegmentIndex;
    }

    // 外部调用：检查是否已确认
    public bool IsConfirmed()
    {
        return confirmSelected;
    }
}