using UnityEngine;

// 挂载到物体“111”上的脚本
public class Object111AnimController : MonoBehaviour
{
    // 动画控制器组件（自动获取自身的）
    private Animator anim;

    // 【已适配你的配置】可直接在Inspector微调
    [Header("动画参数配置（已匹配你的Ac111控制器）")]
    public string animBoolParamName = "Dong"; // 你的Bool参数名
    public string normalStateName = "Normal111"; // 常态动画状态名
    public string triggerStateName = "Donghua111"; // 触发动画状态名

    [Header("碰撞判定配置")]
    public string detectObjectName = "MagnifyingGlass"; // 判定物体名称

    // ====================== 新增：音效相关配置 ======================
    [Header("Donghua111音效配置")]
    public AudioClip donghua111Sound; // Donghua111动画专属音效（建议循环音效）
    private AudioSource animAudioSource; // 动画音效的AudioSource组件
    private bool isSoundPlaying = false; // 标记音效是否正在播放

    // 标记是否检测到碰撞
    private bool isDetected = false;

    private void Start()
    {
        // 自动获取当前物体的Animator组件
        anim = GetComponent<Animator>();
        if (anim == null)
        {
            Debug.LogError("【物体111】未找到Animator组件，请检查挂载！");
            return;
        }

        // 初始化音效组件（核心新增）
        InitAudioSource();

        // 初始化为常态（Dong参数设为false）
        anim.SetBool(animBoolParamName, false);
        Debug.Log("【物体111】初始化为常态动画：" + normalStateName);
    }

    private void Update()
    {
        if (anim == null) return;

        // 同步碰撞状态与动画参数
        if (isDetected != anim.GetBool(animBoolParamName))
        {
            anim.SetBool(animBoolParamName, isDetected);
        }

        // ====================== 新增：音效与动画状态同步 ======================
        // 检测当前是否在播放Donghua111动画
        bool isPlayingDonghua111 = IsPlayingTargetAnim(triggerStateName);

        // 动画播放 → 播放音效
        if (isPlayingDonghua111 && !isSoundPlaying)
        {
            PlayDonghua111Sound();
        }
        // 动画停止 → 停止音效
        else if (!isPlayingDonghua111 && isSoundPlaying)
        {
            StopDonghua111Sound();
        }
    }

    // 放大镜进入111的碰撞范围时触发
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.name == detectObjectName)
        {
            isDetected = true;
            anim.SetBool(animBoolParamName, true); // Dong设为true，触发动画
            Debug.Log("【物体111】检测到放大镜进入，播放Donghua111动画");
        }
    }

    // 放大镜离开111的碰撞范围时触发
    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.gameObject.name == detectObjectName)
        {
            isDetected = false;
            anim.SetBool(animBoolParamName, false); // Dong设为false，切回常态
            Debug.Log("【物体111】检测到放大镜离开，切回Normal111动画");
        }
    }

    // ====================== 新增：音效管理核心函数 ======================
    /// <summary>
    /// 初始化音效组件（自动添加AudioSource）
    /// </summary>
    private void InitAudioSource()
    {
        // 为物体添加AudioSource组件（专属管理动画音效）
        animAudioSource = gameObject.AddComponent<AudioSource>();
        animAudioSource.clip = donghua111Sound;
        animAudioSource.loop = true; // 设为循环（适配持续播放的动画）
        animAudioSource.volume = 1f; // 音量可在Inspector调整
        animAudioSource.spatialBlend = 0; // 2D音效，不受位置影响

        // 校验音效资源
        if (donghua111Sound == null)
        {
            Debug.LogWarning("【物体111】Donghua111音效未赋值！请在Inspector拖入音效文件");
        }
    }

    /// <summary>
    /// 播放Donghua111动画音效
    /// </summary>
    private void PlayDonghua111Sound()
    {
        if (donghua111Sound == null || animAudioSource == null) return;

        animAudioSource.Play();
        isSoundPlaying = true;
        Debug.Log("【物体111】开始播放Donghua111音效");
    }

    /// <summary>
    /// 停止Donghua111动画音效
    /// </summary>
    private void StopDonghua111Sound()
    {
        if (animAudioSource == null) return;

        animAudioSource.Stop();
        isSoundPlaying = false;
        Debug.Log("【物体111】停止播放Donghua111音效");
    }

    /// <summary>
    /// 检测当前是否正在播放目标动画状态
    /// </summary>
    /// <param name="stateName">目标动画状态名</param>
    /// <returns>是否在播放</returns>
    private bool IsPlayingTargetAnim(string stateName)
    {
        if (anim == null) return false;

        // 获取当前动画状态（Base Layer为默认层）
        AnimatorStateInfo stateInfo = anim.GetCurrentAnimatorStateInfo(0);

        // 匹配动画状态名（兼容带层级的命名，如Base Layer.Donghua111）
        return stateInfo.IsName(stateName) || stateInfo.IsName($"Base Layer.{stateName}");
    }
}