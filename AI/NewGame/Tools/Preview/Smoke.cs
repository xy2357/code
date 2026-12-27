using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using LastConvoy;
using UnityEngine;
using Input = UnityEngine.Input;

internal static class Smoke
{
    public static void Run(Preview p)
    {
        string path = Path.Combine(Resources.Root, "Logs", "Preview");
        Directory.CreateDirectory(path);
        var m = p.Game;
        void Expect(bool ok, string why) { if (!ok) throw new InvalidOperationException(why); }
        void Save(string label) { p.Render(); p.Frame.Save(Path.Combine(path, label + ".png"), ImageFormat.Png); }
        void Press(Keys k) { Preview.Key(k, true); p.Tick(1f / 60); Preview.Key(k, false); }
        void Click(int x, int y) { p.Pointer(new Point(x, y), p.Frame.Size); p.Click(); Input.click = false; }
        bool Yellow(int x, int y) { var c = p.Frame.GetPixel(x, y); return c.R > 220 && c.G > 160 && c.B < 65; }
        Expect(m.Enemies.Count == 21 && m.State == FarmMission.Mode.Ready && !m.autoAttack && Yellow(505, 620), "opening frame");
        Save("Ready");
        var wide = new Size(1920, 1080);
        using (var target = new Bitmap(wide.Width, wide.Height))
        using (var g = Graphics.FromImage(target))
        {
            p.Paint(g, wide);
            Expect(target.GetPixel(780, 930).R > 220, "1080p output");
        }
        var box = Preview.View(new Size(1600, 1000));
        Expect(box == new Rectangle(0, 50, 1600, 900), "letterbox correction");
        p.Pointer(new Point(765, 945), wide); p.Click(); Input.click = false;
        Expect(m.State == FarmMission.Mode.Hunt && !m.autoAttack, "manual hunt via mouse");
        Press(Keys.C);
        Click(1009, 155);
        Save("Wardrobe");
        Expect(m.Dressing && (int)m.rig.head == 3 && Yellow(982, 126), "mouse clothing swap");
        Click(1145, 74);
        Expect(!m.Dressing, "return via GUI");
        Press(Keys.F2);
        Expect(!m.autoAttack, "F2 manual by default");
        m.Inspect(true);
        Save("EnemyStats");
        Expect(m.Enemies.Count==4 && Yellow(934,425) && m.Enemies[0].Health == m.Enemies[0].Spec.health,
               "F2 enemy profile panel");
        m.Inspect(false);
        p.Pointer(new Point(150, 505), new Size(1600, 1000)); p.Click();
        Preview.Key(Keys.D, true);
        var x = m.Feet.x;
        var t = Stopwatch.StartNew();
        for (int i = 0; i < 60; i++)
        {
            p.Tick(1f / 60); p.Render();
            if (i == 35) Save("Practice");
        }
        t.Stop();
        Expect(m.Manual && m.Feet.x > x && m.rig.aim == ConvoyLayerPreview.Direction.W, "right run left aim");
        p.ClearInput();
        Press(Keys.D6);
        Expect(m.rig.Equipped.family == WeaponFamily.Bat, "equipment swap");
        Press(Keys.F);
        var before = m.Feet;
        Press(Keys.Left);
        Expect(m.Frozen && m.Feet == before, "freeze");
        Press(Keys.F1);
        int count = GameObject.Views.Count;
        for (int i = 0; i < 15; i++) Press(Keys.F1);
        Expect(m.State == FarmMission.Mode.Ready && GameObject.Views.Count == count, "reset lifetime");
        Save("Restart");
        Press(Keys.F4);
        var weapon = m.weapons;
        // Aim first so the preceding left-facing test's 180-degree turn has
        // completed before we check one isolated trigger press.
        p.Pointer(new Point(886,374),p.Frame.Size);
        for (int i = 0; i < 15; i++) p.Tick(1f / 60);
        Expect(m.InRange && !m.autoAttack && weapon.Ammo == weapon.Capacity, "range idle");
        Click(886, 374);
        p.Tick(1f / 60);
        Expect(m.Manual && weapon.Ammo == weapon.Capacity - 1, "manual range shot");
        for (int i = 0; i < 15; i++) p.Tick(1f / 60);
        Expect(!m.Manual && weapon.Ammo == weapon.Capacity - 1, "trigger release");
        Press(Keys.R);
        int reloadFrames = (int)Math.Ceiling(m.rig.Equipped.reload * 60);
        for (int i = 1; i < reloadFrames / 2; i++) p.Tick(1f / 60);
        Expect(weapon.ReloadProgress > .45f && weapon.ReloadProgress < .55f, "reload midpoint");
        Save("Reload");
        for (int i = reloadFrames / 2; i <= reloadFrames; i++) p.Tick(1f / 60);
        Expect(weapon.ReloadProgress == 0 && weapon.Ammo == weapon.Capacity, "manual reload complete");
        Press(Keys.F1);
        Press(Keys.D5);
        Press(Keys.Enter);
        Press(Keys.Tab);
        Expect(m.autoAttack, "Tab enables automatic hunt");
        bool charged = false;
        for (int i = 0; i < 60 * 45 && !m.Finished; ++i)
        {
            p.Tick(1f / 60);
            if (i % 60 == 0) p.Render();
            if (!charged && m.State == FarmMission.Mode.Boss && m.Boss.Attacking && m.Boss.visual.Seconds > .62f)
            {
                Save("Foreman");
                charged = true;
            }
            if (m.State == FarmMission.Mode.Collect || m.State == FarmMission.Mode.Exit) break;
        }
        Expect(charged && m.Kills >= 40 && !m.Boss.Alive, "foreman attack and defeat");
        Press(Keys.F1);
        int renderers = GameObject.Views.Count, textures = Texture2D.All.Count;
        for (int i = 0; i < 20; ++i) { Press(Keys.F2); Press(Keys.F1); }
        Expect(renderers == GameObject.Views.Count && textures == Texture2D.All.Count, "pool lifetime");
        File.WriteAllText(Path.Combine(path, "check.txt"),
            $"PASS | .NET offline preview | menu, 1080p, letterbox, wardrobe, F2, independent aim, weapon swap, freeze, reset, F4 single shot, release, manual reload, Tab, foreman attack and defeat, 20 pool resets | 60 offscreen frames in {t.ElapsedMilliseconds} ms");
    }
}
