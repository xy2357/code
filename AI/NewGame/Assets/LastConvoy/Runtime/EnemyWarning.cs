using System;
using UnityEngine;

namespace LastConvoy
{
    /// Shared two-times-resolution ground art from the prototype's draw.js geometry.
    /// All layers stay outside the character renderer, so STOP is never mirrored.
    internal sealed class EnemyWarning
    {
        const float Px = 1f / 32f;
        // Reference dimensions of the painted cues. Gameplay radii come from
        // the current profile; rescale the existing shared art per actor.
        const float SlamArt = 65, RushArt = 21, ClawArt = 26;
        const int Hound = 2, Foreman = 3;
        static readonly Color32 Ink = new Color32(16, 21, 42, 255);
        static readonly Color32 Cream = new Color32(255, 246, 211, 255);
        static readonly Color32 Coral = new Color32(252, 67, 40, 255);
        static readonly Color32 Amber = new Color32(255, 207, 80, 255);
        static Sprite claw, path, distance, sign, fill, letters, wave;
        static int users;

        readonly int kind;
        readonly SpriteRenderer zone, timer, label;

        public EnemyWarning(Transform root, int kind)
        {
            this.kind = kind;
            ++users;
            if (kind == Foreman)
            {
                if (!sign)
                {
                    sign = Bake("Slam", 140, 140, (x, y) =>
                    {
                        float r = OctagonDistance(new Vector2(x, y));
                        if (r > 68) return default;
                        if (r > 67) return Ink;
                        if (r > 63) return Coral;
                        if (r > 62) return Ink;
                        if (r > 60) return Cream;
                        return new Color32(176, 12, 37, 170);
                    });
                    fill = Bake("Windup", 128, 128, (x, y) =>
                    {
                        float r = OctagonDistance(new Vector2(x, y));
                        if (r > 60) return default;
                        return r > 58 ? Cream : new Color32(255, 61, 41, 187);
                    });
                    letters = Bake("STOP", 100, 44, Lettering);
                    wave = Bake("Shock", 140, 140, (x, y) =>
                        Mathf.Abs(OctagonDistance(new Vector2(x, y)) - 65) < 2.5f ? Amber : default);
                }
                zone = Layer(root, sign, 0);
                timer = Layer(root, fill, 1);
                label = Layer(root, letters, 2);
                label.transform.localRotation = Quaternion.Euler(0, 0, 7);
            }
            else if (kind == Hound)
            {
                if (!path)
                {
                    path = Bake("Pounce", 140, 12, (x, y) => Mathf.Abs(y) < 1.5f
                        ? Coral : new Color32(148, 11, 32, 166));
                    distance = Bake("Charge", 140, 2, (x, y) => Amber);
                }
                zone = Layer(root, path, 0);
                timer = Layer(root, distance, 1);
            }
            else
            {
                if (!claw) claw = Bake("Claw", 32, 18, (x, y) =>
                {
                    float r = Mathf.Sqrt(x * x / 169 + y * y / 36);
                    if (r > 1.24f || r < .74f) return default;
                    return Mathf.Abs(r - 1) < .15f ? Coral : Ink;
                });
                zone = Layer(root, claw, 0);
            }
        }

        public static float OctagonDistance(Vector2 v)
        {
            float x = Mathf.Abs(v.x), y = Mathf.Abs(v.y);
            return Mathf.Max(Mathf.Max(x, y), (x + y) * .70710678f);
        }

        public void Charge(Vector2 from, Vector2 to, float k, float hitRadius)
        {
            zone.enabled = true;
            if (kind == Foreman)
            {
                zone.sprite = sign;
                zone.color = Color.white;
                float factor = hitRadius / SlamArt;
                zone.transform.localScale = label.transform.localScale = new Vector3(factor, factor, 1);
                timer.enabled = label.enabled = true;
                zone.transform.position = timer.transform.position = label.transform.position = to;
                timer.transform.localScale = new Vector3(k * factor, k * factor, 1);
            }
            else if (kind == Hound)
            {
                timer.enabled = true;
                Vector2 d = to - from;
                var rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                zone.transform.rotation = timer.transform.rotation = rotation;
                zone.transform.position = from + d * .5f;
                timer.transform.position = from + d * (.5f * k);
                float length = d.magnitude / (140 * Px);
                float width = hitRadius / RushArt;
                zone.transform.localScale = new Vector3(length, width, 1);
                timer.transform.localScale = new Vector3(length * k, width, 1);
            }
            else
            {
                float scale = (.85f + k * .25f) * (hitRadius / ClawArt);
                zone.transform.localScale = new Vector3(scale, scale, 1);
            }
        }

        public void Impact(Vector2 target, float t, float hitRadius)
        {
            zone.enabled = t < 1;
            if (!zone.enabled) return;
            zone.sprite = wave;
            zone.color = new Color(1, 1, 1, 1 - t);
            zone.transform.position = target;
            float scale = Mathf.Lerp(44, 82, t) / SlamArt * (hitRadius / SlamArt);
            zone.transform.localScale = new Vector3(scale, scale, 1);
        }

        public void Hide()
        {
            zone.enabled = false;
            if (timer) timer.enabled = false;
            if (label) label.enabled = false;
        }

        static SpriteRenderer Layer(Transform parent, Sprite sprite, int order)
        {
            var layer = new GameObject(sprite.name);
            layer.layer = parent.gameObject.layer;
            layer.transform.SetParent(parent, false);
            var r = layer.AddComponent<SpriteRenderer>();
            r.sortingOrder = -11900 + order;
            r.sprite = sprite;
            r.enabled = false;
            return r;
        }

        static Sprite Bake(string name, int w, int h, Func<float, float, Color32> sample)
        {
            int width = w * 2, height = h * 2;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var colors = new Color32[width * height];
            for (int y = 0; y < height; ++y)
                for (int x = 0; x < width; ++x)
                    colors[y * width + x] = sample((x + .5f - w) * .5f, (y + .5f - h) * .5f);
            tex.SetPixels32(colors);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, width, height), Vector2.one * .5f,
                64, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }

        // Condensed strokes echo the foreman's hand-lettered sign in motion.js.
        static Color32 Lettering(float x, float y)
        {
            x -= y * .22f;
            float o = Mathf.Sqrt((x - 10) * (x - 10) + .7f * y * y);
            float p = Mathf.Sqrt((x - 31) * (x - 31) + (y - 4) * (y - 4));
            float d = Mathf.Min(Mathf.Abs(o - 7), Mathf.Abs(p - 5));
            d = Mathf.Min(d, Box(x - 25, y, 0, 8));
            d = Mathf.Min(d, Box(x - 28, y - 9, 3, 0));
            d = Mathf.Min(d, Box(x + 10, y - 9, 7, 0));
            d = Mathf.Min(d, Box(x + 10, y, 0, 8));
            d = Mathf.Min(d, Box(x + 30, y, 5, 0));
            d = Mathf.Min(d, Box(x + 29, y - 9, 6, 0));
            d = Mathf.Min(d, Box(x + 31, y + 9, 6, 0));
            d = Mathf.Min(d, Box(x + 36, y - 4.5f, 0, 3.6f));
            d = Mathf.Min(d, Box(x + 24, y + 4.5f, 0, 3.6f));
            if (d < 2.9f) return Cream;
            return d < 5.3f ? new Color32(101, 26, 26, 255) : default;
        }

        static float Box(float x, float y, float a, float b) =>
            Mathf.Max(Mathf.Abs(x) - a, Mathf.Abs(y) - b);

        public void Release()
        {
            if (--users > 0) return;
            foreach (var s in new[] { claw, path, distance, sign, fill, letters, wave })
            {
                if (!s) continue;
                UnityEngine.Object.Destroy(s.texture);
                UnityEngine.Object.Destroy(s);
            }
            claw = path = distance = sign = fill = letters = wave = null;
        }
    }
}
