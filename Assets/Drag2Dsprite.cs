using UnityEngine;

public class Drag2DSprite : MonoBehaviour
{
    [SerializeField] private bool isSelected;
    private void Update()
    {
        if (isSelected)
        //MARKER SCREEN POS -> WORLD SPACE
        {
            Vector2 cursorPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            transform.position = new Vector2(cursorPos.x, cursorPos.y);

        }
    }

    private void OnMouseover()
    {
        if (Input.GetMouseButtonDown(0))
            isSelected = true;
        if (Input.GetMouseButtonUp(0))
            isSelected = false;
    }
}
