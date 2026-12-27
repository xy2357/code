using UnityEngine;
using Direction = LastConvoy.ConvoyLayerPreview.Direction;

namespace LastConvoy
{
    public static class FarmMap
    {
        public const float Px = 1f / 32f;
        public static Vector2 At(float x, float y) => new Vector2(x - 640, 360 - y) * Px;
        public static Vector2 ScreenPoint(Vector2 p) => new Vector2(640 + p.x / Px, 360 - p.y / Px);
        public static readonly Vector2 Exit = At(221, 418);
        // At 10 rows, +/-140 world units must still fit between ground warnings and airborne FX.
        public static int Order(Vector2 p) => Mathf.RoundToInt(-p.y * 60);
        public static Direction Octant(Vector2 d) =>
            (Direction)(Mathf.RoundToInt(Mathf.Atan2(-d.y, d.x) * 4f / Mathf.PI) & 7);

        // The road is a single painting. Use the prototype's walkable envelope
        // and tilted truck footprint, independent of sprite alpha or equipment.
        public static Vector2 Clamp(Vector2 p, bool enemy)
        {
            Vector2 q = ScreenPoint(p);
            float edge = enemy ? 0 : 6;
            float x = Mathf.Clamp(q.x, 33 + edge, 1244 - edge);
            float top = 185 + Mathf.Max(0, 175 - x) * .53f + Mathf.Max(0, x - 1010) * .47f;
            if (enemy && x > 552 && x < 680) top = 172;
            float bottom = 664 - Mathf.Max(0, 200 - x) * .63f - Mathf.Max(0, x - 1035) * .51f;
            float y = Mathf.Clamp(q.y, top + edge, bottom - edge);
            var offset = new Vector2(x - 134, y - 369);
            var along = new Vector2(.74f, .673f).normalized;
            var across = new Vector2(-along.y, along.x);
            var local = new Vector2(Vector2.Dot(offset, along) / 80, Vector2.Dot(offset, across) / 47);
            if (local.sqrMagnitude >= 1) return At(x,y);
            local = local.sqrMagnitude < .000001f ? Vector2.right : local.normalized;
            offset = along * (80 * local.x) + across * (47 * local.y);
            return At(134 + offset.x, 369 + offset.y);
        }

        public static Rect Viewport(int width, int height)
        {
            float ratio = (float)width / Mathf.Max(1, height) * 9 / 16;
            return ratio > 1 ? new Rect((1 - 1/ratio)/2, 0, 1/ratio, 1)
                             : new Rect(0, (1 - ratio)/2, 1, ratio);
        }
    }
}
