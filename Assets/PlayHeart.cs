using UnityEngine;

public class PlayHeart : MonoBehaviour
{
    void Start()
    {
        // 游戏开始时隐藏爱心
        gameObject.SetActive(false);
    }

    public void ShowHeart()
    {
        // 显示爱心并播放动画
        gameObject.SetActive(true);

        // 获取Animator组件
        Animator anim = GetComponent<Animator>();
        if (anim != null)
        {
            // 播放动画 - 注意名字是 HeartAnimation
            anim.Play("HeartAnimation", 0, 0f);
        }

        // 根据动画长度设置隐藏时间
        // 如果你的动画是1.2秒，设置为1.5秒
        Invoke("HideHeart", 1.5f);
    }

    void HideHeart()
    {
        gameObject.SetActive(false);
    }
}