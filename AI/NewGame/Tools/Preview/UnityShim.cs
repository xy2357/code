// Only used by the standalone preview. Match the subset of Unity APIs used
// by the farm, and load the project assets instead of a second copy.
using System;
using System.Collections.Generic;
using System.Text.Json;

using System.IO;
using System.Reflection;
using System.Buffers.Binary;
using LastConvoy;
namespace UnityEngine.Rendering
{
    public class SortingGroup : Component { public int sortingOrder; }
}
namespace UnityEngine
{
    public class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } }
    public static class Application { public static int targetFrameRate; }
    public static class Screen { public static int width = 1280, height = 720; }
    public enum KeyCode { Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9, F1, F2, F3, F4, Q, V, Return, KeypadEnter, Escape, C, H, E, F, T, Tab, D, RightArrow, A, LeftArrow, W, UpArrow, S, DownArrow, R, Space, X }
    public static class Input { public static HashSet<KeyCode> pressed = new(), held = new(); public static bool GetKey(KeyCode k) => held.Contains(k) || pressed.Contains(k); public static bool GetKeyDown(KeyCode k) => pressed.Contains(k); public static Vector3 mousePosition; public static bool click; public static bool GetMouseButton(int b) => click; public static bool GetMouseButtonDown(int b) => click; }
    public partial class Camera : Component { public Rect rect, pixelRect = new Rect(0, 0, 1280, 720); public float aspect; public Vector2 ScreenToWorldPoint(Vector3 p) => FarmMap.At(p.x, 720 - p.y); }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    public class RangeAttribute : Attribute { public RangeAttribute(int a, int b) { } }
    public class SerializeField : Attribute { }
    public class MinAttribute : Attribute { public MinAttribute(int a) { } }
    public class RequireComponentAttribute : Attribute { public RequireComponentAttribute(Type t) { } }
    public static class Time { public static float deltaTime = 1f / 60; }
    public static class Debug { public static void LogError(string s, object o) => throw new Exception(s); }
    public static class JsonUtility
    {
        public static T FromJson<T>(string text) => JsonSerializer.Deserialize<T>(text,
            new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = false });
    }
    public class Object
    {
        public string name = "";
        public static FarmEnemy Instantiate(FarmEnemy source, Transform parent)
        {
            var actor = new GameObject().AddComponent<FarmEnemy>(); actor.kind = source.kind;
            actor.transform.SetParent(parent, false);
            var visual = new GameObject(); visual.transform.SetParent(actor.transform, false);
            actor.visual = visual.AddComponent<ConvoyCelPlayer>(); visual.AddComponent<SpriteRenderer>();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            string key = new[] { "Trucker", "Scarecrow", "Hound", "Foreman" }[source.kind];
            typeof(ConvoyCelPlayer).GetField("sheet", flags).SetValue(actor.visual, Resources.Load<Texture2D>("../Enemies/" + key));
            typeof(ConvoyCelPlayer).GetField("timing", flags).SetValue(actor.visual, Resources.Load<TextAsset>("../Enemies/" + key));
            return actor;
        }
        bool destroyed;
        public static implicit operator bool(Object o) => o != null && !o.destroyed;
        public static void Destroy(Object o)
        {
            if (!o) return;
            o.destroyed = true;
            if (o is GameObject go)
            {
                go.transform.parent?.children.Remove(go.transform);
                foreach (var child in go.transform.children.ToArray()) Destroy(child.gameObject);
                if (go.GetComponent<SpriteRenderer>() is { } sr) GameObject.Views.Remove(sr);
            }
        }
    }
    public class GameObject : Object
    {
        public int layer;
        public bool activeSelf = true;
        public Transform transform;
        public GameObject(string s = "Actor") { name = s; transform = new Transform(this); }
        readonly Dictionary<Type, Component> components = new();
        public T AddComponent<T>() where T : Component, new()
        {
            var c = new T { gameObject = this }; components.Add(typeof(T), c);
            if (c is SpriteRenderer sr) Views.Add(sr); if (c is Rendering.SortingGroup sort) group = sort; return c;
        }
        public static readonly List<SpriteRenderer> Views = new();
        public Rendering.SortingGroup group;
        public T GetComponent<T>() where T : Component => (T)components.GetValueOrDefault(typeof(T));
        public T Child<T>() where T : Component
        {
            var self = GetComponent<T>();
            if (self) return self;
            foreach (var t in transform.children)
            {
                var x = t.gameObject.Child<T>();
                if (x) return x;
            }
            return null;
        }
        public void SetActive(bool active) => activeSelf = active;
    }
    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public bool enabled = true;
        public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>();
    }
    public class MonoBehaviour : Component { public T GetComponentInChildren<T>() where T : Component => gameObject.Child<T>(); }
    public class Transform : Object
    {
        readonly GameObject obj;
        public Transform(GameObject o) => obj = o;
        public GameObject gameObject => obj;
        public Transform parent;
        public List<Transform> children = new();
        public void SetParent(Transform root, bool keep) { parent = root; root.children.Add(this); }
        public Vector3 localPosition, localScale = Vector3.one;
        public Quaternion localRotation;
        public Quaternion rotation { get => localRotation; set => localRotation = value; }
        public Vector3 position
        {
            get => parent == null ? localPosition : localPosition + parent.position;
            set => localPosition = parent == null ? value : value - parent.position;
        }
        public Vector3 TransformPoint(Vector3 local) => position + local; public void SetPositionAndRotation(Vector3 p, Quaternion q) { position = p; rotation = q; }
        public void SetLocalPositionAndRotation(Vector3 p, Quaternion q) { localPosition = p; localRotation = q; }
    }
    public class SpriteRenderer : Component
    {
        public int sortingOrder;
        public bool flipX;
        public Sprite sprite;
        public Color color = Color.white;
    }
    public struct Vector2
    {
        public float x, y;
        public static Vector2 up => new(0, 1);
        public static Vector2 down => new(0, -1);
        public static Vector2 ClampMagnitude(Vector2 v, float m) => v.magnitude > m ? v.normalized * m : v;
        public static Vector2 MoveTowards(Vector2 pos, Vector2 target, float speed) => pos + ClampMagnitude(target - pos, speed);
        public static Vector2 operator -(Vector2 v) => v * (-1);
        public static Vector2 operator *(float x, Vector2 v) => v * x;
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static bool operator ==(Vector2 a, Vector2 b) => (a - b).magnitude < 1e-5;
        public override bool Equals(object obj) => obj is Vector2 v && x == v.x && y == v.y;
        public override int GetHashCode() => HashCode.Combine(x, y);
        public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new(0, 0);
        public static Vector2 one => new(1, 1);
        public static Vector2 right => new(1, 0);
        public static Vector2 left => new(-1, 0);
        public float sqrMagnitude => x * x + y * y;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector2 normalized => magnitude > 1e-5f ? this / magnitude : zero;
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static Vector2 Perpendicular(Vector2 a) => new(-a.y, a.x);
        public static Vector2 Lerp(Vector2 a, Vector2 b, float k) => a + (b - a) * Mathf.Clamp01(k);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float k) => new(a.x * k, a.y * k);
        public static Vector2 operator /(Vector2 a, float k) => new(a.x / k, a.y / k);
        public static implicit operator Vector3(Vector2 a) => new(a.x, a.y, 0);
        public static implicit operator Vector2(Vector3 a) => new(a.x, a.y);
    }
    public record struct Vector3(float x, float y, float z)
    {
        public static Vector3 up => new(0, 1, 0);
        public static Vector3 one => new(1, 1, 1);
        public static Vector3 zero => default;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float k) => new(a.x * k, a.y * k, a.z * k);
    }
    public record struct Quaternion(float z)
    {
        public static Quaternion identity => new(0);
        public static Quaternion Euler(float x, float y, float z) => new(z);
    }
    public record struct Color(float r, float g, float b, float a = 1)
    {
        public static Color black => new(0, 0, 0);
        public static implicit operator Color32(Color c) => new Color32((byte)(255 * c.r), (byte)(255 * c.g), (byte)(255 * c.b), (byte)(255 * c.a)); public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f); public static Color clear => new Color(0, 0, 0, 0); public static Color white => new(1, 1, 1);
        public static Color Lerp(Color a, Color b, float k) =>
            new(Mathf.Lerp(a.r, b.r, k), Mathf.Lerp(a.g, b.g, k), Mathf.Lerp(a.b, b.b, k), Mathf.Lerp(a.a, b.a, k));
    }
    public record struct Color32(byte r, byte g, byte b, byte a);
    public record struct Rect(float x, float y, float width, float height)
    {
        public float yMax => y+height;
        public bool Contains(Vector3 p) => p.x >= x && p.x < x + width && p.y >= y && p.y < y + height;
        public Vector2 center { get => new(x + width * .5f, y + height * .5f); set { x = value.x - width * .5f; y = value.y - height * .5f; } }
    }
    public enum TextureFormat { RGBA32 }
    public enum TextureWrapMode { Clamp }
    public enum FilterMode { Bilinear }
    public enum SpriteMeshType { FullRect }
    public class Texture2D : Object
    {
        public static readonly List<Texture2D> All = new();
        public string source;
        public System.Drawing.Bitmap bitmap;
        public static Texture2D whiteTexture = new Texture2D(2, 2); public int width, height;
        public TextureWrapMode wrapMode;
        public FilterMode filterMode;
        public Color32[] data;
        public Texture2D(int w, int h, TextureFormat f = TextureFormat.RGBA32, bool mip = false)
        { width = w; height = h; All.Add(this); }
        public void SetPixels32(Color32[] pixels) { if (pixels.Length != width * height) throw new Exception(); data = pixels; }
        public void Apply(bool mip, bool release) { }
    }
    public class TextAsset : Object { public string text; public byte[] bytes; }
    public class Sprite : Object
    {
        public Texture2D texture;
        public Rect rect;
        public Vector2 pivot;
        public float ppu;
        public static Sprite Create(Texture2D t, Rect r, Vector2 origin, float ppu, uint border, SpriteMeshType type)
        {
            if (r.x < 0 || r.y < 0 || r.x + r.width > t.width || r.y + r.height > t.height || ppu <= 0)
                throw new Exception("Atlas index out of bounds");
            return new Sprite { texture = t, rect = r, pivot = origin, ppu = ppu };
        }
    }
    public static class Resources
    {
        static Dictionary<string, Object> cache = new();
        public static string Root { get; } = ProjectRoot();
        static string ProjectRoot()
        {
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            {
                if (Directory.Exists(Path.Combine(dir.FullName, "Assets", "LastConvoy", "Resources"))) return dir.FullName;
            }
            throw new DirectoryNotFoundException("请保留预览程序在工程的 Builds/Preview 内。缺少 Assets/LastConvoy 资源。");
        }
        public static T Load<T>(string name) where T : Object
        {
            string path = Path.Combine(Root, "Assets/LastConvoy/Resources", name);
            string file = typeof(T) == typeof(TextAsset) ? (File.Exists(path + ".json") ? path + ".json" : path + ".bytes") : path + ".png";
            if (!cache.ContainsKey(file))
            {
                byte[] bytes = File.ReadAllBytes(file);
                if (typeof(T) == typeof(TextAsset)) cache[file] = new TextAsset { bytes = bytes, text = file.EndsWith(".json") ? File.ReadAllText(file) : null };
                else cache[file] = new Texture2D(BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16)), BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20))) { source = file };
            }
            return (T)cache[file];
        }
    }
    public static class Mathf
    {
        public const float Deg2Rad = MathF.PI / 180; public static float Cos(float x) => MathF.Cos(x); public static int CeilToInt(float x) => (int)MathF.Ceiling(x); public const float PI = MathF.PI, Rad2Deg = 180 / PI;
        public static float Tan(float x) => MathF.Tan(x);
        public static int Clamp(int x, int a, int b) => Math.Clamp(x, a, b);
        public static float Floor(float x) => MathF.Floor(x);
        public static float Sign(float x) => x < 0 ? -1 : 1;
        public static float Repeat(float v, float length) => Clamp(v - Floor(v / length) * length, 0, length);
        public static float SmoothStep(float x, float y, float t) { t = Math.Clamp(t, 0, 1); t = t * t * (3 - 2 * t); return y * t + x * (1 - t); }
        public static float Abs(float a) => MathF.Abs(a);
        public static float Max(float a, float b) => MathF.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Min(float a, float b) => MathF.Min(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static float Clamp(float v, float a, float b) => Math.Clamp(v, a, b);
        public static float Clamp01(float v) => Clamp(v, 0, 1);
        public static float Lerp(float a, float b, float k) => a + (b - a) * Clamp01(k);
        public static int FloorToInt(float a) => (int)MathF.Floor(a);
        public static int RoundToInt(float a) => (int)MathF.Round(a);
        public static float Exp(float a) => MathF.Exp(a);
        public static float Sin(float a) => MathF.Sin(a);
        public static float Sqrt(float a) => MathF.Sqrt(a);
        public static float Pow(float a, float b) => MathF.Pow(a, b);
        public static float Atan2(float y, float x) => MathF.Atan2(y, x);
    }
}


