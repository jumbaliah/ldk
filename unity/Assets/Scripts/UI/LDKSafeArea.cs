using UnityEngine;

namespace LDK
{
    public sealed class LDKSafeArea : MonoBehaviour
    {
        private RectTransform rect;
        private Rect last;
        private Vector2 lastScreen;
        private void Awake() { rect=GetComponent<RectTransform>(); Refresh(); }
        private void Update()
        {
            if(last!=Screen.safeArea || lastScreen.x!=Screen.width || lastScreen.y!=Screen.height)Refresh();
        }
        private void Refresh()
        {
            last=Screen.safeArea;
            lastScreen=new Vector2(Screen.width,Screen.height);
            if(rect==null||Screen.width<1||Screen.height<1)return;
            rect.anchorMin=new Vector2(last.xMin/Screen.width,last.yMin/Screen.height);
            rect.anchorMax=new Vector2(last.xMax/Screen.width,last.yMax/Screen.height);
            rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;
        }
    }
}
