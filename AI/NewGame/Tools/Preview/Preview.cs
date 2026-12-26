using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using LastConvoy;
using UnityEngine;
using UnityEngine.Rendering;
using static LastConvoy.FarmMap;
using Input = UnityEngine.Input;

internal sealed class Preview : IDisposable
{
    public readonly FarmMission Game;
    public readonly Bitmap Frame = new(1280, 720, PixelFormat.Format32bppPArgb);
    readonly Bitmap ground = new(1280, 720, PixelFormat.Format32bppPArgb);
    readonly Graphics graphics;
    readonly Action update, gui;
    bool tap;
    static Action Method(object obj, string method) =>
        obj.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).CreateDelegate<Action>(obj);

    public Preview()
    {
        // Recreate the scene bindings. The gameplay, animation, UI and FX
        // are the actual C# files in Assets/LastConvoy/Runtime.
        using (var background = Graphics.FromImage(ground))
        using (var map = new Bitmap(System.IO.Path.Combine(Resources.Root, "Assets/LastConvoy/World/Route07.png")))
        {
            background.InterpolationMode = InterpolationMode.HighQualityBicubic;
            background.PixelOffsetMode = PixelOffsetMode.HighQuality;
            background.DrawImage(map, new Rectangle(0, 0, 1280, 720));
        }
        Game = new GameObject("Farm").AddComponent<FarmMission>();
        Game.lens = new GameObject("Lens").AddComponent<Camera>();
        Game.player = new GameObject("Player").transform;
        Game.pickup = new GameObject("Pickup07").AddComponent<SpriteRenderer>();
        Game.pickup.transform.position = At(134, 408);
        var visual = new GameObject("Visual") { layer = 8 };
        visual.transform.SetParent(Game.player, false);
        Game.rig = visual.AddComponent<ConvoyLayerPreview>();
        Game.weapons = Game.player.gameObject.AddComponent<FarmWeapons>();
        visual.AddComponent<SortingGroup>();
        Game.rig.weapon = ConvoyLayerPreview.Gun.Sweeper;
        Game.crew = Resources.Load<Texture2D>("../World/RoadCrew");
        Game.drops = Resources.Load<Texture2D>("../World/RoadDrops");
        Game.atlasRects = Resources.Load<TextAsset>("../World/AtlasRects");
        Game.prefabs = Enumerable.Range(0, 4).Select(i => new FarmEnemy { kind = i }).ToArray();
        Method(Game.rig, "Awake")();
        Method(Game.weapons, "Awake")();
        Method(Game, "Start")();
        update = Method(Game, "Update");
        gui = Method(Game, "OnGUI");
        graphics = GUI.g = Graphics.FromImage(Frame);
        Render();
    }

    // Physical client coordinates are mapped into the fixed logical canvas.
    public static Rectangle View(Size size)
    {
        int h = Math.Max(1, Math.Min(size.Height, size.Width * 9 / 16)), w = h * 16 / 9;
        return new Rectangle((size.Width - w) / 2, (size.Height - h) / 2, w, h);
    }
    public void Pointer(Point point, Size size)
    {
        var view = View(size);
        float x = 1280f * (point.X - view.X) / view.Width, y = 720f * (point.Y - view.Y) / view.Height;
        Event.current.mousePosition = new Vector2(x, y);
        Input.mousePosition = new Vector3(x, 720 - y, 0);
    }
    public void Click()
    {
        Event.current.type = EventType.MouseDown;
        gui();
        if (Event.current.type != EventType.Used && !Game.Dressing && !Game.Finished && Game.State != FarmMission.Mode.Ready)
            tap = Input.click = true;
        Event.current.type = EventType.Repaint;
    }
    public void ClearInput()
    {
        Input.click = tap = false;
        Input.held.Clear();
        Input.pressed.Clear();
    }
    public static bool Key(Keys key, bool down)
    {
        KeyCode? code = key switch
        {
            Keys.D1 or Keys.NumPad1 => KeyCode.Alpha1,
            Keys.D2 or Keys.NumPad2 => KeyCode.Alpha2,
            Keys.D3 or Keys.NumPad3 => KeyCode.Alpha3,
            Keys.D4 or Keys.NumPad4 => KeyCode.Alpha4,
            Keys.D5 or Keys.NumPad5 => KeyCode.Alpha5,
            Keys.D6 or Keys.NumPad6 => KeyCode.Alpha6,
            Keys.D7 or Keys.NumPad7 => KeyCode.Alpha7,
            Keys.D8 or Keys.NumPad8 => KeyCode.Alpha8,
            Keys.D9 or Keys.NumPad9 => KeyCode.Alpha9,
            Keys.Left => KeyCode.LeftArrow,
            Keys.Right => KeyCode.RightArrow,
            Keys.Up => KeyCode.UpArrow,
            Keys.Down => KeyCode.DownArrow,
            Keys.Enter => KeyCode.Return,
            _ => Enum.TryParse<KeyCode>(key.ToString(), out var match) ? match : null
        };
        if (code == null) return false;
        if (!down) Input.held.Remove(code.Value);
        else if (Input.held.Add(code.Value)) Input.pressed.Add(code.Value);
        return true;
    }
    public void Tick(float elapsed)
    {
        Time.deltaTime = elapsed;
        bool held = Input.click;
        Input.click = held || tap;
        update();
        Input.click = held;
        tap = false;
        Input.pressed.Clear();
    }
    public void Render()
    {
        graphics.DrawImageUnscaled(ground, 0, 0);
        Canvas.Draw(graphics, Vector3.zero, 1280, 720, 11.25f);
        gui();
        graphics.Flush();
    }
    public void Paint(Graphics window, Size size)
    {
        var view = View(size);
        window.Clear(System.Drawing.Color.FromArgb(16, 21, 42));
        if (view.Size == Frame.Size) window.DrawImageUnscaled(Frame, view.Location);
        else
        {
            window.InterpolationMode = InterpolationMode.Bilinear;
            window.PixelOffsetMode = PixelOffsetMode.Half;
            window.DrawImage(Frame, view);
        }
    }
    public void Dispose()
    {
        graphics.Dispose();
        ground.Dispose(); Frame.Dispose();
        Canvas.Release();
        Method(Game, "OnDestroy")();
        Method(Game.weapons, "OnDestroy")();
        Method(Game.rig, "OnDestroy")();
        foreach (var t in Texture2D.All) t.bitmap?.Dispose();
        Texture2D.All.Clear();
        GameObject.Views.Clear();
    }
}
