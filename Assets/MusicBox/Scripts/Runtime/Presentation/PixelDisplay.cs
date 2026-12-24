using UnityEngine;
using UnityEngine.UI;

namespace MusicBox
{
    // A single point-sampled 640 x 360 view keeps the board and HUD on the same pixel grid.
    [ExecuteAlways]
    public sealed class PixelDisplay : MonoBehaviour
    {
        public RectTransform output;
        public Camera sceneCamera;
        Rect viewport;
        void OnEnable() => Fit();
        void Update()
        {
            if (viewport != PixelGrid.Viewport(Screen.width,Screen.height)) Fit();
        }
        void Fit()
        {
            if (!output) return;
            viewport = PixelGrid.Viewport(Screen.width,Screen.height);
            output.sizeDelta = viewport.size;
            output.anchoredPosition = viewport.position;
        }
        public Vector2 ToGame(Vector2 screen)
        {
            if (viewport.width < 1 || !viewport.Contains(screen)) return new Vector2(-1,-1);
            Vector2 p = Rect.PointToNormalized(viewport,screen);
            return new Vector2(p.x*640,(1f-p.y)*360);
        }
    }
}
