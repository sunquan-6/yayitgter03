using UnityEngine;
using System.Collections;

public class ClickPulseEffect : MonoBehaviour
{
    private Vector3 originalScale;
    public float pulseScale = 1.3f; // 脉冲放大的倍数
    public float pulseDuration = 0.3f; // 整个脉冲效果的持续时间

    void Start()
    {
        originalScale = transform.localScale;
    }

    void OnMouseDown()
    {
        // 停止所有可能正在进行的协程
        StopAllCoroutines();
        // 开始脉冲效果
        StartCoroutine(PulseEffect());
    }

    IEnumerator PulseEffect()
    {
        // 前半段时间：放大
        float halfDuration = pulseDuration / 2f;
        float timeElapsed = 0;

        // 放大阶段
        while (timeElapsed < halfDuration)
        {
            float t = timeElapsed / halfDuration;
            transform.localScale = Vector3.Lerp(originalScale, originalScale * pulseScale, t);
            timeElapsed += Time.deltaTime;
            yield return null;
        }

        // 后半段时间：缩小
        timeElapsed = 0;
        while (timeElapsed < halfDuration)
        {
            float t = timeElapsed / halfDuration;
            transform.localScale = Vector3.Lerp(originalScale * pulseScale, originalScale, t);
            timeElapsed += Time.deltaTime;
            yield return null;
        }

        // 确保最终回到原始大小
        transform.localScale = originalScale;
    }
}