using UnityEngine;

public class DragMagnifyingGlass : MonoBehaviour
{
    // 存储放大镜拖动前的初始位置
    private Vector3 originalPosition;
    // 存储放大镜的原始缩放尺寸（拖动时放大一倍，松开恢复）
    private Vector3 originalScale;
    // 拖动时的放大倍数（设为2即放大一倍，可自定义）
    public float dragScaleMultiplier = 2f;

    // 鼠标按下时：记录初始位置和原始缩放
    private void OnMouseDown()
    {
        // 记录初始位置（用于松开回位）
        originalPosition = transform.position;
        // 记录原始缩放（用于松开恢复大小）
        originalScale = transform.localScale;
    }

    // 鼠标拖动时：移动放大镜 + 放大一倍
    private void OnMouseDrag()
    {
        // 防止主相机为空导致报错
        if (Camera.main == null)
        {
            Debug.LogError("场景中没有Tag为MainCamera的相机！");
            return;
        }

        // 屏幕坐标转世界坐标，固定Z轴避免遮挡
        Vector2 cursorPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        transform.position = new Vector3(cursorPos.x, cursorPos.y, transform.position.z);

        // 拖动过程中，放大镜放大一倍
        transform.localScale = originalScale * dragScaleMultiplier;
    }

    // 鼠标松开时：同时恢复初始位置和原始大小
    private void OnMouseUp()
    {
        // 恢复位置
        transform.position = originalPosition;
        // 恢复原始缩放尺寸
        transform.localScale = originalScale;
    }

    // 可选：如果鼠标按住但移出放大镜区域后松开，也恢复状态
    private void OnMouseUpAsButton()
    {
        transform.position = originalPosition;
        transform.localScale = originalScale;
    }
}