using System.Collections.Generic;
using UnityEngine;

namespace LastConvoy
{
    // Independent world-space pool. In-flight shells and scorch marks must not
    // move when the courier runs, dodges, or equips another weapon.
    internal sealed partial class FarmWeaponFx
    {
        const float Pixel = 1f / 32f;
        const int Ground = -10000, Air = 10000;
        readonly Transform root;
        readonly List<SpriteRenderer> pool = new List<SpriteRenderer>(64);
        readonly List<TraceFx> traces = new List<TraceFx>(8);
        readonly Sprite[] frames = new Sprite[36];
        // Many actions reuse the same strike index with different apertures.
        readonly Dictionary<float,Sprite> cones = new Dictionary<float,Sprite>();
        readonly Sprite line, burst;
        int used, windupStart, windupEnd;

        static readonly Color Ink = new Color32(16, 21, 42, 255);
        static readonly Color Paper = new Color32(255, 246, 211, 255);
        static readonly Color Flame = new Color32(255, 88, 17, 255);
        static readonly Color Cyan = new Color32(22, 244, 255, 255);
        static readonly Color[] shotColors = {
            new Color32(255, 207, 14, 255), new Color32(255, 96, 43, 255),
            new Color32(255, 189, 80, 255), new Color32(59, 235, 255, 255)
        };

        struct TraceFx
        {
            public Vector2 from, to;
            public int gun;
            public bool landed, rigFlash;
            public float age;
        }

        static Sprite Cut(Texture2D texture, Rect rect, float ppu, float px = .5f, float py = .5f) =>
            Sprite.Create(texture, rect, new Vector2(px, py), ppu, 0, SpriteMeshType.FullRect);

        public FarmWeaponFx(int layer)
        {
            root = new GameObject("Weapon FX").transform;
            root.gameObject.layer = layer;
            PrepareRounds();
            var sheet = Resources.Load<Texture2D>("ConvoyLayers/SweeperFX");
            var bat = Resources.Load<Texture2D>("ConvoyLayers/BatFX");
            var white = Texture2D.whiteTexture;
            line = Cut(white, new Rect(0, 0, white.width, white.height), white.width);
            // First impact cel, used at reduced size for the small bullet spark.
            burst = Cut(bat, new Rect(12 * 112, 2 * 112, 112, 112), 80 * .58f);
            // Cell pivots and drawing scales from Authoring/Source/make-effects.cjs.
            for (int i = 0; i < frames.Length; i++)
            {
                Rect cell = new Rect(i % 8 * 256, (4 - i / 8) * 256, 256, 256);
                if (i < 24) frames[i] = Cut(sheet, cell, 65, .5f, 101f / 256);
                else if (i < 32) frames[i] = Cut(sheet, cell, 128, 58f / 256);
                else frames[i] = Cut(sheet, cell, i == 32 ? 448 : i == 33 ? 109 : i == 34 ? 104 : 218);
            }
        }

        void Draw(Sprite sprite, Vector2 at, float angle, float width, float height, int order,
                  Color color, float alpha = 1)
        {
            if (used == pool.Count)
            {
                var go = new GameObject("FX " + used);
                go.layer = root.gameObject.layer;
                go.transform.SetParent(root, false);
                pool.Add(go.AddComponent<SpriteRenderer>());
            }
            var view = pool[used++];
            view.sprite = sprite;
            color.a *= Mathf.Clamp01(alpha);
            view.color = color;
            view.sortingOrder = order;
            view.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg));
            view.transform.localScale = new Vector3(width, height, 1);
            view.enabled = true;
        }

        static float Angle(Vector2 direction) => Mathf.Atan2(direction.y, direction.x);
        static Vector2 Unit(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

        void Line(Vector2 a, Vector2 b, float thickness, int order, Color color, float alpha = 1)
        {
            Vector2 delta = b - a;
            Draw(line, (a + b) * .5f, Angle(delta), delta.magnitude + Pixel * .5f,
                 thickness * Pixel, order, color, alpha);
        }

        public void BeginFrame(float dt)
        {
            used = windupStart = windupEnd = 0;
            AdvanceBursts(dt);
            for (int i = traces.Count - 1; i >= 0; i--)
            {
                var e = traces[i];
                e.age += dt;
                if (e.age >= (e.gun < 0 ? .17f : .094f)) traces.RemoveAt(i);
                else
                {
                    traces[i] = e;
                    DrawTrace(e);
                }
            }
        }

        public void EndFrame()
        {
            // On scene unload the independent FX root can be destroyed
            // before FarmWeapons.OnDisable runs on the player.
            if (!root) return;
            for (int i = used; i < pool.Count; i++)
                if (pool[i] && pool[i].enabled) pool[i].enabled = false;
        }

        public void Trace(Vector2 from, Vector2 to, int gun, bool landed, bool rigFlash = false)
        {
            var shot = new TraceFx { from = from, to = to, gun = gun, landed = landed, rigFlash = rigFlash };
            traces.Add(shot);
            DrawTrace(shot);
        }

        static readonly float[] arcT = { .29f, .38f, .44f, .70f, .78f, 1f };
        static readonly float[] arcOffset = { 2, -5, 5, -2, 2, 0 };

        void DrawTrace(TraceFx shot)
        {
            Vector2 from = shot.from, to = shot.to;
            Vector2 normal = Vector2.Perpendicular((to - from).normalized) * Pixel;
            bool arc = shot.gun < 0;
            float alpha = Mathf.Clamp01((1 - shot.age / (arc ? .17f : .094f)) * 1.8f);
            if (arc)
            {
                var a = from;
                for (int i = 0; i < arcT.Length; i++)
                {
                    var b = Vector2.Lerp(from, to, arcT[i]) + normal * arcOffset[i];
                    Line(a, b, 8f, Air, Ink, alpha * .75f);
                    Line(a, b, 5.6f, Air + 1, Cyan, alpha);
                    Line(a, b, 2.1f, Air + 2, Color.white, alpha);
                    a = b;
                }
            }
            else
            {
                Line(from, to, 5, Air, Ink, alpha);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var offset = normal * sign;
                    Line(from + offset, to + offset, 1.7f, Air + 1, shotColors[shot.gun % shotColors.Length], alpha);
                    Line(from + offset, to + offset, .6f, Air + 2, Paper, alpha);
                }
                if (!shot.rigFlash)
                    Draw(burst, from, Angle(to - from), .65f, .65f, Air + 3, Color.white, alpha);
            }
            if (shot.landed) Draw(burst, to, .65f, 1, 1, Air + 4, arc ? Cyan : Color.white, alpha);
        }

        public void Flight(Vector2 start, Vector2 end, Vector2 direction, float height,
                           float age, float t, float radius)
        {
            float ring = radius * Mathf.Lerp(.86f, 1f, t) / .9832f;
            Draw(frames[33], end, -.28f * t, ring, ring, Ground, Color.white);
            if (age < .208f)
                Draw(frames[24 + Mathf.Min(7, (int)(age / .026f))], start, Angle(direction),
                     1, 1, Air + 12, Color.white);
            Vector2 Point(float u) =>
                Vector2.Lerp(start, end, u) + Vector2.up * (4 * height * u * (1 - u));
            for (int i = 0; i < 9; i++)
            {
                float u = t - i * .027f;
                if (u <= 0) break;
                var a = Point(u);
                var b = Point(Mathf.Max(0, u - .029f));
                float z = 1 - i / 12f;
                Line(a, b, 1.3f + 3.4f * z, Air + 9, Flame, z);
                Draw(frames[35], (a + b) * .5f, Angle(b - a),
                     (a - b).magnitude, z, Air + 10, Color.white, z);
            }
            Vector2 tangent = end - start + Vector2.up * (4 * height * (1 - 2 * t));
            Draw(frames[32], Point(t), Angle(tangent), 1, 1, Air + 11, Color.white);
        }

        public void Explosion(Vector2 at, float age, float radius)
        {
            Draw(frames[34], at, 0, radius, radius, Ground - 1, Color.white, 2 - age);
            int index = (int)(age / .029f);
            if (index < 24) Draw(frames[index], at, 0, radius, radius, Air + 7, Color.white);
        }

        // Build each fixed sector once. Its visual arc uses the same reach and
        // half-angle as the combat test, including the wider third swing.
        static Sprite Cone(float halfAngle)
        {
            const int size = 256, radius = size / 2;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + .5f - radius, y + .5f - radius);
                float r = p.magnitude;
                float angle = Mathf.Abs(Angle(p));
                if (r >= radius || angle > halfAngle) continue;
                bool rim = r > radius - 3 || (halfAngle - angle) * r < 2;
                bool dash = (int)((r > radius - 3 ? angle * radius : r) / 10) % 2 == 0;
                pixels[y * size + x] = new Color32(255, 255, 255, rim && dash ? (byte)170 : (byte)50);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Cut(texture, new Rect(0, 0, size, size), radius);
        }

        public void Windup(Vector2 center, Vector2 aim, float reach, float halfAngle,
                           float progress, bool finisher, bool charge = false)
        {
            if (!cones.TryGetValue(halfAngle, out var cone))
                cones.Add(halfAngle, cone = Cone(halfAngle));
            var color = finisher ? Flame : shotColors[0];
            if (charge) color = Color.Lerp(shotColors[0], Flame, progress);
            float angle = Angle(aim);
            windupStart = used;
            Draw(cone, center, angle, reach, reach, Ground + 1, color);
            var last = center + Unit(angle + halfAngle) * reach;
            int steps = Mathf.CeilToInt(22 * progress);
            for (int i = 1; i <= steps; i++)
            {
                var next = center + Unit(angle + halfAngle * (1 - 2 * Mathf.Min(i / 22f, progress))) * reach;
                if (charge) Line(last, next, 5.5f, Ground + 2, Ink);
                Line(last, next, charge ? 3.8f : 2.8f, Ground + 3, color);
                if (charge && progress >= 1) Line(last, next, 1.5f, Ground + 4, Paper);
                last = next;
            }
            if (charge)
            {
                // A moving notch rides the outer edge and locks at full charge.
                var axis = (last - center).normalized;
                Line(last - axis * (6 * Pixel), last + axis * (5 * Pixel), 5, Ground + 5, Ink);
                Line(last - axis * (5 * Pixel), last + axis * (4 * Pixel), 2.5f, Ground + 6, Paper);
            }
            windupEnd = used;
        }

        // A paused equipment change has no render tick. Invalidate just the
        // telegraph, preserving any projectiles or traces in the same pool.
        public void HideWindup()
        {
            for (int i = windupStart; i < windupEnd; i++)
                if (pool[i]) pool[i].enabled = false;
            windupStart = windupEnd = 0;
        }

        public void Clear()
        {
            used = windupStart = windupEnd = 0;
            traces.Clear();
            bursts.Clear();
            dischargeSerial=0;
            EndFrame();
        }

        public void Dispose()
        {
            if (root) Object.Destroy(root.gameObject);
            foreach (var sprite in frames) if (sprite) Object.Destroy(sprite);
            foreach (var sprite in cones.Values)
                if (sprite)
                {
                    Object.Destroy(sprite.texture);
                    Object.Destroy(sprite);
                }
            Object.Destroy(line);
            Object.Destroy(burst);
            foreach (var sprite in ammoSprites) if (sprite) Object.Destroy(sprite);
        }
    }
}
