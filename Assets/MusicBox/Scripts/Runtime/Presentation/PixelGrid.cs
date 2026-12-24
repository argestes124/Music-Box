using UnityEngine;

namespace MusicBox
{
    public static class PixelGrid
    {
        public const int Width = 640, Height = 360, Cell = 36, Ppu = 32;
        public static Vector2Int Center(Vector2Int cell, Vector2Int size) =>
            new Vector2Int(320 + (2 * cell.x - 1 - size.x) * 18, 168 + (size.y + 1 - 2 * cell.y) * 18);
        public static Vector3 World(float x, float y) => new Vector3((x-320f)/Ppu, (180f-y)/Ppu, 0f);
        public static void Place(Transform t, Vector2 position) =>
            t.localPosition = World(Mathf.Round(position.x), Mathf.Round(position.y));
        public static void Snap(SpriteRenderer renderer, Vector2 center)
        {
            var size = renderer.sprite.rect.size * .5f;
            renderer.transform.localPosition = World(Mathf.Round(center.x-size.x)+size.x,
                                                     Mathf.Round(center.y-size.y)+size.y);
        }
        public static Rect Viewport(int width, int height)
        {
            float fit = Mathf.Min(width / 640f, height / 360f);
            float w = Mathf.Round(640f*fit), h = Mathf.Round(360f*fit);
            return new Rect(Mathf.Floor((width-w)*.5f), Mathf.Floor((height-h)*.5f),w,h);
        }
    }
}
