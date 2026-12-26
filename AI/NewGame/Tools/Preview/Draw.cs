using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using Rgba = System.Drawing.Color;
using SysFont = System.Drawing.Font;
using SysStyle = System.Drawing.FontStyle;
using UnityEngine;
using UColor = UnityEngine.Color;
namespace UnityEngine
{
    public enum CameraClearFlags { SolidColor }
    public enum RenderTextureFormat { ARGB32 }
    public class RenderTexture(int w, int h, int depth, RenderTextureFormat fmt) : Texture2D(w, h)
    {
        public void Release() { bitmap?.Dispose(); }
        public int Depth => depth;
        public RenderTextureFormat Format => fmt;
    }
    public partial class Camera
    {
        public RenderTexture targetTexture;
        public int cullingMask;
        public CameraClearFlags clearFlags;
        public Color backgroundColor;
        public bool orthographic, allowHDR;
        public float orthographicSize;
        public void Render()
        {
            targetTexture.bitmap ??= new Bitmap(targetTexture.width, targetTexture.height);
            using var g = Graphics.FromImage(targetTexture.bitmap);
            g.Clear(Canvas.Rgb(backgroundColor));
            Canvas.Draw(g, transform.position, targetTexture.width, targetTexture.height, orthographicSize, cullingMask);
        }
    }
    public class Font : Object { public static Font CreateDynamicFontFromOSFont(string[] names, int size) => new Font { name = names[0] }; }
    public enum FontStyle { Bold }
    public enum TextAnchor { MiddleLeft, MiddleCenter, MiddleRight }
    public class RectOffset { }
    public class GUIStyle
    {
        public Font font;
        public FontStyle fontStyle;
        public TextAnchor alignment;
        public RectOffset padding, margin;
        public bool richText, wordWrap;
        public int fontSize;
        public Color textColor;
        public GUIStyle normal => this;
        public GUIStyle(GUIStyle source = null) { }
    }
    public enum EventType { MouseDown, Repaint, Used }
    public class Event
    {
        public static Event current = new Event();
        public EventType type = EventType.Repaint;
        public int button;
        public Vector2 mousePosition;
        public void Use() { type = EventType.Used; }
    }
    public class Matrix4x4
    {
        public static Matrix TRS(Vector3 p, Quaternion rotation, Vector3 scale) => new Matrix(scale.x, 0, 0, scale.y, p.x, p.y);
    }
    public static class GUIUtility
    {
        public static void RotateAroundPivot(float angle, Vector2 pivot)
        {
            GUI.g.TranslateTransform(pivot.x, pivot.y);
            GUI.g.RotateTransform(angle);
            GUI.g.TranslateTransform(-pivot.x, -pivot.y);
        }
    }
    public static class GUI
    {
        public static Graphics g;
        public class Skin { public GUIStyle label = new GUIStyle(); }
        public static Skin skin = new Skin();
        public static Color color = Color.white;
        // FarmHud restores saved matrices once. GDI+ copies each assignment.
        public static Matrix matrix { get => g.Transform; set { using (value) g.Transform = value; } }
        public static void Label(Rect r, string s, GUIStyle style)
        {
            if (Event.current.type != EventType.Repaint) return;
            using var font = new SysFont(style.font.name, style.fontSize, SysStyle.Bold, GraphicsUnit.Pixel);
            using var brush = new SolidBrush(Canvas.Rgb(style.textColor));
            using var format = StringFormat.GenericTypographic;
            format.Alignment = (StringAlignment)style.alignment;
            format.LineAlignment = StringAlignment.Center;
            format.FormatFlags = StringFormatFlags.NoWrap;
            g.DrawString(s, font, brush, new RectangleF(r.x, r.y, r.width, r.height), format);
        }
        public static void DrawTexture(Rect r, Texture2D t)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (t == Texture2D.whiteTexture)
            {
                using var b = new SolidBrush(Canvas.Rgb(color));
                g.FillRectangle(b, r.x, r.y, r.width, r.height);
            }
            else DrawTextureWithTexCoords(r, t, new Rect(0, 0, 1, 1));
        }
        public static void DrawTextureWithTexCoords(Rect r, Texture2D t, Rect uv)
        {
            if (Event.current.type != EventType.Repaint) return;
            var src = new RectangleF(t.width * uv.x, t.height * (1 - uv.height - uv.y), t.width * uv.width, t.height * uv.height);
            g.DrawImage(Canvas.Pixels(t), new RectangleF(r.x, r.y, r.width, r.height), src, GraphicsUnit.Pixel);
        }
    }
}
public static class Canvas
{
    static readonly System.Collections.Generic.Dictionary<Sprite, Bitmap> cuts = new();
    static readonly System.Collections.Generic.Dictionary<(Sprite, int, int, UColor, bool), Bitmap> fixedSizes = new();
    // Only pool finite sets: common shadows, the parked vehicle and un-tinted
    // enemy cels at their native playfield size. FX can change scale every frame.
    static void Stamp(Graphics g, SpriteRenderer sr, float x, float y, float scale)
    {
        var s = sr.sprite;
        int w = (int)MathF.Round(s.rect.width * scale * sr.transform.localScale.x / s.ppu);
        int h = (int)MathF.Round(s.rect.height * scale * sr.transform.localScale.y / s.ppu);
        var key = (s, w, h, sr.color, sr.flipX);
        if (!fixedSizes.TryGetValue(key, out var tile))
        {
            tile = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (var context = Graphics.FromImage(tile))
            {
                context.PixelOffsetMode = PixelOffsetMode.HighQuality;
                context.InterpolationMode = InterpolationMode.HighQualityBicubic;
                using var attr = Tint(sr.color);
                context.DrawImage(Crop(s), new Rectangle(0, 0, w, h), 0, 0, s.rect.width, s.rect.height, GraphicsUnit.Pixel, attr);
            }
            if (sr.flipX) tile.RotateFlip(RotateFlipType.RotateNoneFlipX);
            fixedSizes.Add(key, tile);
        }
        g.DrawImageUnscaled(tile, (int)MathF.Round(x - w * s.pivot.x), (int)MathF.Round(y - h * (1 - s.pivot.y)));
    }
    static ImageAttributes Tint(UColor c)
    {
        var attr = new ImageAttributes();
        attr.SetWrapMode(WrapMode.TileFlipXY);
        if (c != UColor.white) attr.SetColorMatrix(new ColorMatrix { Matrix00 = c.r, Matrix11 = c.g, Matrix22 = c.b, Matrix33 = c.a });
        return attr;
    }
    static Bitmap Crop(Sprite sprite)
    {
        var t = sprite.texture;
        var r = sprite.rect;
        if (r.width == t.width && r.height == t.height) return Pixels(t);
        if (cuts.TryGetValue(sprite, out var bmp)) return bmp;
        var region = new Rectangle((int)r.x, (int)(t.height - r.y - r.height), (int)r.width, (int)r.height);
        return cuts[sprite] = Pixels(t).Clone(region, PixelFormat.Format32bppPArgb);
    }
    public static void Release()
    {
        foreach (var bmp in cuts.Values) bmp.Dispose();
        cuts.Clear();
        foreach (var bmp in fixedSizes.Values) bmp.Dispose();
        fixedSizes.Clear();
    }
    public static Rgba Rgb(UColor c)
    {
        Color32 q = c;
        return Rgba.FromArgb(q.a, q.r, q.g, q.b);
    }
    public static Bitmap Pixels(Texture2D t)
    {
        if (t.bitmap != null) return t.bitmap;
        if (t.source != null)
        {
            using var source = new Bitmap(t.source);
            return t.bitmap = source.Clone(new Rectangle(0, 0, source.Width, source.Height), PixelFormat.Format32bppPArgb);
        }
        var result = new Bitmap(t.width, t.height, PixelFormat.Format32bppArgb);
        var rect = new Rectangle(0, 0, t.width, t.height);
        var bmp = result.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        int[] data = new int[t.width * t.height];
        for (int y = 0; y < t.height; y++) for (int x = 0; x < t.width; x++)
        {
            var p = t.data == null ? new Color32(255, 255, 255, 255) : t.data[(t.height - 1 - y) * t.width + x];
            data[y * t.width + x] = (p.a << 24) | (p.r << 16) | (p.g << 8) | p.b;
        }
        Marshal.Copy(data, 0, bmp.Scan0, data.Length);
        result.UnlockBits(bmp);
        return t.bitmap = result;
    }
    static int Sort(SpriteRenderer view)
    {
        for (var t = view.transform; t != null; t = t.parent)
            if (t.gameObject.group) return t.gameObject.group.sortingOrder;
        return view.sortingOrder;
    }
    static bool Visible(SpriteRenderer sr, int mask)
    {
        if (!sr.enabled || !sr.sprite || !sr || (mask & (1 << sr.gameObject.layer)) == 0) return false;
        for (var tr = sr.transform; tr != null; tr = tr.parent)
            if (!tr.gameObject || !tr.gameObject.activeSelf) return false;
        return true;
    }
    public static void Draw(Graphics g, Vector3 center, int w, int h, float halfHeight, int mask = -1)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        float factor = .5f * h / halfHeight;
        foreach (var sr in GameObject.Views.Where(v => Visible(v, mask)).OrderBy(Sort).ThenBy(s => s.sortingOrder))
        {
            var tr = sr.transform; var p = tr.position - center;
            var s = sr.sprite; var r = s.rect; var t = s.texture; var scale = tr.localScale;
            if (scale.x == 0 || scale.y == 0) continue;
            if (mask == -1 && tr.rotation.z == 0 && (sr.sortingOrder is -11000 or -10999 || s.name == "Pickup07"
               || (s.ppu == 64 && t.source != null && sr.color == UColor.white)))
            {
                Stamp(g, sr, .5f * w + p.x * factor, .5f * h - p.y * factor, factor);
                continue;
            }
            var saved = g.Save();
            g.TranslateTransform(.5f * w + p.x * factor, .5f * h - p.y * factor);
            g.RotateTransform(-tr.rotation.z);
            g.ScaleTransform((sr.flipX ? -1 : 1) * scale.x * factor / s.ppu, scale.y * factor / s.ppu);
            float left = -s.pivot.x * r.width, top = -(1 - s.pivot.y) * r.height;
            if (t == Texture2D.whiteTexture)
            {
                using var brush = new SolidBrush(Rgb(sr.color));
                g.FillRectangle(brush, left, top, r.width, r.height);
            }
            else if (sr.color == UColor.white)
            {
                var src = new RectangleF(0, 0, r.width, r.height);
                g.DrawImage(Crop(s), new RectangleF(left, top, r.width, r.height), src, GraphicsUnit.Pixel);
            }
            else
            {
                var dst = new[] { new PointF(left, top), new PointF(left + r.width, top), new PointF(left, top + r.height) };
                var src = new RectangleF(0, 0, r.width, r.height);
                using var attr = Tint(sr.color);
                g.DrawImage(Crop(s), dst, src, GraphicsUnit.Pixel, attr);
            }
            g.Restore(saved);
        }
    }
}
