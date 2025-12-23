using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameProjectControl : MonoBehaviour
{
    private bool isshow;
    private GUIStyle style;
    private string text;

    // Start is called before the first frame update
    private  void Start()
    {
        isshow = false;
        style = new GUIStyle("box");
        style.fontSize = 36;
        style.alignment = TextAnchor.MiddleLeft;

    }

    private void OnMouseOver()
    {
        isshow = true;
    }
    private void OnMouseExit()
    {
        isshow = false;
    }
    private void OnGUI()
    {
        if (isshow)
        {
            var vt = style.CalcSize(new GUIContent(text));
            GUI.backgroundColor = new Color32(255, 255, 255, 200);
            GUI.Label(new Rect(Input.mousePosition.x, Screen.height - Input.mousePosition.y, vt.x, vt.y), text, style);
        }
    }
}
