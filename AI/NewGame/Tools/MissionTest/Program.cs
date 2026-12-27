using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.Reflection;
using System.Linq;
using LastConvoy;
using Mode = LastConvoy.FarmMission.Mode;
using Dir = LastConvoy.ConvoyLayerPreview.Direction;
using static LastConvoy.FarmMap;
using K = UnityEngine.KeyCode;

// Send simulated keys through the real Update method. Mission runs also call
// Step directly so tests can exercise the same route at different time steps.
public static class MissionTest
{
    static FarmMission m;
    static ConvoyLayerPreview rig;
    static FarmWeapons w;
    const BindingFlags priv = BindingFlags.NonPublic | BindingFlags.Instance;
    static readonly MethodInfo update = typeof(FarmMission).GetMethod("Update", priv);
    static void Call(object o, string fn) => o.GetType().GetMethod(fn, priv).Invoke(o, null);
    static void Assert(bool pass, string why)
    {
        if (!pass)
            throw new InvalidOperationException(why + " | " + State());
    }
    static void Key(params K[] keys)
    {
        foreach (K k in keys)
            Input.pressed.Add(k);
        update.Invoke(m, null);
        Input.pressed.Clear();
    }
    static Vector2 V(float x, float y) => new Vector2(x, y);
    static string Pos(Vector2 p) => $"({ScreenPoint(p).x:f1},{ScreenPoint(p).y:f1})";
    static string State() => $"{m.Clock,6:f2}s {m.State,-8} kills={m.Kills} hp={m.Health} feet={Pos(m.Feet)} active={m.Enemies.Count} chain={w.Chain}";
    static void Init()
    {
        m = new GameObject().AddComponent<FarmMission>();
        m.lens = new GameObject().AddComponent<Camera>();
        m.player = new GameObject().transform;
        m.pickup = new GameObject().AddComponent<SpriteRenderer>();
        var visual = new GameObject("Visual");
        visual.transform.SetParent(m.player, false);
        m.rig = rig = visual.AddComponent<ConvoyLayerPreview>();
        m.weapons = w = m.player.gameObject.AddComponent<FarmWeapons>();
        visual.AddComponent<SortingGroup>();
        m.crew = Resources.Load<Texture2D>("../World/RoadCrew");
        m.drops = Resources.Load<Texture2D>("../World/RoadDrops");
        m.atlasRects = Resources.Load<TextAsset>("../World/AtlasRects");
        m.prefabs = Enumerable.Range(0, 4).Select(i => new FarmEnemy { kind = i }).ToArray();
        Call(rig, "Awake");
        Call(w, "Awake");
        Call(m, "Start");
        Assert(m.State == Mode.Ready && !m.autoAttack && m.Feet == At(534, 413) && m.Enemies.Count == 21 && m.Boss.Position == At(888, 423), "Ready state");
        Assert(m.lens.aspect == 16f / 9 && m.lens.rect == new Rect(0, 0, 1, 1), "16:9 camera");
        Assert(m.Enemies.Select(f => f.kind).Distinct().Count() == 4 && m.pickup.sprite.name == "Pickup07", "Actor placement");
        Console.WriteLine("Scene data and Ready " + State());
    }
    static void Controls()
    {
        Key(K.Return, K.Alpha5);
        Assert(m.State == Mode.Hunt && m.Feet == At(551, 421) && m.Enemies.Count == 12 && m.Boss == null && !m.autoAttack && w.Capacity == 6, "Enter hunt and equip");
        for (int i = 0; i < 8; i++)
        {
            m.Begin(Mode.Hunt);
            var before = m.Feet;
            float theta = -i * Mathf.PI / 4;
            var dir = V(Mathf.Cos(theta), Mathf.Sin(theta));
            Input.held.Clear();
            if (Mathf.Abs(dir.x) > .01f)
                Input.held.Add(dir.x > 0 ? K.D : K.A);
            if (Mathf.Abs(dir.y) > .01f)
                Input.held.Add(dir.y > 0 ? K.W : K.S);
            for (int k = 0; k < 60; k++)
                Key();
            var delta = (m.Feet - before) * 32;
            Assert((delta - dir * 121).magnitude < .02f && rig.run == (Dir)i, $"speed {dir.x} {dir.y} {delta.x} {delta.y}");
        }
        Input.held.Clear();
        Console.WriteLine("Eight WASD directions = 121 px/s within .02 px");
        m.Begin(Mode.Practice);
        Input.click = true;
        Input.held.Add(K.D);
        for (int j = 0; j < 8; j++)
        {
            float angle = -j * Mathf.PI / 4;
            var cursor = ScreenPoint(m.Feet + V(Mathf.Cos(angle), Mathf.Sin(angle)) * 6 + Vector2.up * (17 * Px));
            Input.mousePosition = new Vector3(cursor.x, 720 - cursor.y, 0);
            Key();
            Assert(rig.run == Dir.E && rig.aim == (Dir)j && m.Manual && float.IsFinite(rig.MuzzleLocal.x), "Independent aim");
        }
        Input.mousePosition = new Vector3(180, 720 - ScreenPoint(m.Feet).y + 17, 0);
        Key();
        Input.mousePosition = new Vector3(1100, 720 - ScreenPoint(m.Feet).y + 17, 0);
        Key();
        Assert(rig.Turning, "turn");
        Input.click = false;
        Input.held.Clear();
        Console.WriteLine("Eight manual aims while running east, 180 turn");
        Key(K.F);
        var feet = m.Feet;
        float clock = m.Clock;
        Key(K.C);
        for (int i = 0; i < 4; i++)
        {
            Key(K.Alpha1 + i);
            Assert((int)rig.head == i && (int)rig.jacket == i && (int)rig.trousers == i && (int)rig.pack == i && (int)rig.scarf == i && rig.Equipped.id == ConvoyLibrary.Gear.startWeapon, "preset swap");
        }
        m.Wear(0, 1);
        m.Wear(1, 2);
        m.Wear(2, 3);
        m.Wear(3, 4);
        m.Wear(4, 4);
        m.Wear(5, 5);
        Assert((int)rig.head == 1 && (int)rig.jacket == 2 && (int)rig.trousers == 3 && (int)rig.pack == 4 && (int)rig.scarf == 4 && rig.Equipped.family == WeaponFamily.Bat, "part swap");
        for (int i = 0; i < ConvoyLibrary.Gear.weapons.Length; i++)
        {
            Key(K.E);
            Assert((int)rig.weapon == (6+i)%ConvoyLibrary.Gear.weapons.Length, "gun cycle");
        }
        Key(K.C);
        Key(K.D);
        Assert(m.Frozen && m.Clock == clock && m.Feet == feet, "freeze feet");
        Console.WriteLine("Dressing paused, 4 presets, 6 individual slots, optional hides, weapon cycle, foot anchor OK");
        Key(K.F1);
        Assert(!m.Frozen && m.State == Mode.Ready, "Ready reset");
        Key(K.D, K.Space);
        for (int i = 0; i < Mathf.CeilToInt(60*ConvoyLibrary.Gear.roll.duration)-1; i++)
            Key(K.D);
        Assert(Math.Abs((m.Feet - At(551, 421)).magnitude * 32 - ConvoyLibrary.Gear.roll.distance) < .02f && m.Cooldown > 0 && !m.Rolling, "roll");
        Console.WriteLine("Movement start and tactical roll OK");
        Key(K.F3);
        Assert(m.InTrial && !m.autoAttack, "F3 manual by default");
        Key(K.F4);
        Assert(m.InRange && !m.autoAttack, "F4 manual by default");
        Input.mousePosition = new Vector3(886, 346, 0);
        for (int i = 0; i < 15; i++) Key();
        Assert(w.Ammo == w.Capacity, "Unexpected idle fire");
        Input.click = true;
        Key();
        Input.click = false;
        Assert(m.Manual && w.Ammo == w.Capacity - 1, "Manual single shot");
        for (int i = 0; i < 15; i++) Key();
        Assert(!m.Manual && w.Ammo == w.Capacity - 1, "Fire continued after release");
        Key(K.Tab);
        for (int i = 0; i < 15; i++) Key();
        Assert(m.autoAttack && w.Ammo < w.Capacity - 1, "Tab enables automatic fire");
        Key(K.Tab);
        int remaining = w.Ammo;
        for (int i = 0; i < 15; i++) Key();
        Assert(!m.autoAttack && w.Ammo == remaining, "Tab disables automatic fire");
        Console.WriteLine("F3/F4 manual defaults, single shot, release and Tab toggle OK");
        Key(K.F2);
        Assert(!m.InRange && !m.InTrial && !m.autoAttack, "F2 manual by default");
        for (int i = 0; i < 1200; i++)
            Key();
        Assert(m.Health == 100 && m.Enemies.Count == 4 && m.State == Mode.Practice, "Practice invincible");
        Key(K.Return);
        for (int i = 0; i < 6000 && !m.Finished; i++)
            Key();
        Assert(m.State == Mode.Lost && m.Health == 0, "dead state");
        Console.WriteLine("Practice invincible for 20s, Hunt failure " + State());
        Key(K.Return, K.Tab, K.Alpha5);
        Assert(m.State == Mode.Hunt && m.Health == 100 && m.autoAttack && m.Enemies.Count == 12 && m.Kills == 0 && !w.Chain, "Restart");
        Console.WriteLine("Reset after loss " + State());
    }
    static Vector2 Direction(Vector2 goal)
    {
        Vector2 d = goal - m.Feet;
        if (d.magnitude < 4 * Px)
            return Vector2.zero;
        var dir = Octant(d);
        float angle = -(int)dir * Mathf.PI / 4;
        return V(MathF.Round(Mathf.Cos(angle)), MathF.Round(Mathf.Sin(angle)));
    }

    static void Weapons()
    {
        // Keep only the practice foreman in range. The weapon, animation,
        // damage and hit-stop clocks all run through the regular mission step.
        m.Wear(5, 5);
        m.Begin(Mode.Practice);
        m.Boss.ResetActor(m.Feet + Vector2.right * 1.5f, true, 17);
        int[] frames = { 11, 45, 90 }, damage = { 26, 32, 89 };
        int contacts = 0, holds = 0;
        for (int i = 0; i < 127; i++)
        {
            int hp = m.Boss.Health;
            m.Step(1f / 60, Vector2.zero, m.Feet + Vector2.right * 5, true, false);
            if (w.HitStop) holds++;
            if (hp == m.Boss.Health) continue;
            Assert(contacts < 3 && w.BatHit && w.HitStop, "Unexpected contact");
            Assert(i == frames[contacts] && rig.Sample == i && hp - m.Boss.Health == damage[contacts], "Bat impact timing");
            contacts++;
        }
        Assert(contacts == 3 && holds == 12, "Three bat contacts and 3/3/6 impact holds");
        m.Begin(Mode.Practice);
        for (int i = 0; i < 31; i++)
        {
            m.Step(1f / 60, Vector2.zero, m.Feet + Vector2.left * 5, true, false);
            Assert(!w.BatHit && !w.HitStop, "Whiff applied contact effects");
        }
        Assert(w.BatFrame == 33, "Whiff must skip the three impact frames");
        m.Step(1f / 60, Vector2.right, m.Feet, false, true);
        Assert(w.BatFrame < 0, "Dodge did not cancel swing");
        Console.WriteLine("Bat contacts 11/45/90, impact holds 3/3/6, miss and dodge OK");

        bool wasAutomatic = m.autoAttack;
        m.autoAttack = false;
        for (int gun = 0; gun < 4; gun++)
        {
            m.Wear(5, gun);
            m.Begin(Mode.Practice);
            int hp = m.Boss.Health;
            m.Step(1f / 60, Vector2.zero, m.Boss.Position + Vector2.up * (30 * Px), true, false);
            bool flying = m.rig.Equipped.bullet != BulletKind.None;
            Assert(m.Boss.Health == hp - (flying ? 0 : 23) && w.Ammo == 15, "Live round");
            w.Reload();
            Assert(w.ReloadProgress > 0, "Reload must start");
            for (int i = 0; i < 56; i++)
                m.Step(1f / 60, Vector2.left, Vector2.zero, false, false);
            Assert(w.ReloadProgress == 0 && w.Ammo == 16, "Reload must finish");
            Assert(m.Boss.Health == hp - 23, "Projectile arrival");
        }
        Console.WriteLine("Four light firearms with first hit and magazine reload OK");

        m.Wear(5, 4);
        m.Begin(Mode.Practice);
        m.Step(1f / 60, Vector2.zero, m.Boss.Position, true, false);
        Assert(w.Ammo == 5 && m.Boss.Health == m.Boss.MaxHealth, "Grenade launch");
        m.Wear(5, 0);
        int impacts = 0;
        for (int i = 0; i < 80; ++i)
        {
            int hp = m.Boss.Health;
            m.Step(1f / 60, Vector2.left, Vector2.zero, false, false);
            if (m.Boss.Health == hp) continue;
            Assert(i >= 15 && i < 42 && hp - m.Boss.Health >= 56, "Grenade flight and impact");
            impacts++;
        }
        Assert(impacts == 1 && w.Ammo == 16, "Grenade persists after a weapon swap");
        m.autoAttack = wasAutomatic;
        Console.WriteLine("Grenade landed once after changing weapon and moving away");
    }

    // Start with the default 40-kill goal. Do not alter enemy health, drops or
    // timers. Walk to the observed drop and extraction point only after combat.
    static void Mission(int fps)
    {
        m.Wear(5, 4);
        m.Begin(Mode.Hunt);
        m.autoAttack = true;
        Mode previous = m.State;
        Vector2 chip = Vector2.zero;
        bool gotBoss = false, gotChip = false, gotExit = false;
        float timeOfKill = 0, dt = 1f / fps;

        for (int i = 0; i < fps * 200 && !m.Finished; i++)
        {
            var step = Vector2.zero;
            if (m.State == Mode.Exit)
                step = Direction(Exit);
            else if (m.State == Mode.Collect)
                step = Direction(chip);
            int count = Math.Max(1, (int)MathF.Ceiling(dt * 60));
            for (int j = 0; j < count; ++j)
                m.Step(dt / count, step, Vector2.zero, false, false);
            if (m.State != previous)
            {
                Console.WriteLine(State());
                if (m.State == Mode.Boss)
                {
                    Assert(m.Kills >= m.waveKills && !gotBoss && m.Boss.Alive && m.Boss.kind == 3 && m.Boss.Health == 805, "Boss setup");
                    gotBoss = true;
                }
                if (m.State == Mode.Collect)
                {
                    timeOfKill = m.Clock;
                    chip = m.Boss.Position;
                    Assert(gotBoss && !m.Boss.Alive, "Boss not dead");
                    gotChip = true;
                }
                if (m.State == Mode.Exit)
                {
                    Assert(gotChip && m.Clock - timeOfKill >= .63f, "Chip collected too early");
                    gotExit = true;
                }
                previous = m.State;
            }
            Assert(m.Enemies.Count <= 39 && m.Enemies.Distinct().Count() == m.Enemies.Count, "pool duplicate");
        }
        Assert(m.State == Mode.Won, $"Mission failed at {fps} Hz: {State()}");
        Assert(gotExit && Vector2.Distance(m.Feet, Exit) < 45 * Px, "winning without chip");
        var finish = m.Feet;
        float finishTime = m.Clock;
        m.Step(1f / 60, Vector2.right, Vector2.zero, true, true);
        Assert(finish == m.Feet && m.Clock == finishTime, "Frozen after win");
        Key(K.Return, K.Alpha6);
        Assert(m.State == Mode.Hunt && m.Health == 100 && m.Kills == 0 && m.Boss == null && !w.Chain && m.Feet == At(551, 421) && w.Capacity == 0, "Restart after win");
        Console.WriteLine($"Won, reset at {fps} Hz");
    }
    // Use the spawned drop transforms to navigate, leaving UpdateLoot to handle
    // attraction, pickup distance, effects and despawning.
    static void Pickups()
    {
        m.Wear(5, 4);
        m.Begin(Mode.Hunt);
        m.autoAttack = true;
        bool heal = false, hadChain = false;
        int firstHit = 0;
        for (int i = 0; i < 2400 && !m.Finished; i++)
        {
            var drop = m.transform.children.FirstOrDefault(t => t.gameObject && t.gameObject.name == (!w.Chain ? "Discharge" : "Medkit"));
            Vector2 motion = Vector2.zero;
            if (drop && (!w.Chain || m.Health < 100))
                motion = Direction((Vector2)drop.position - Vector2.up * (15 * Px));
            int hp = m.Health;
            m.Step(1f / 60, motion, Vector2.zero, false, false);
            if (w.Chain && !hadChain)
            {
                Console.WriteLine("Discharge collected " + State());
                hadChain = true;
            }
            if (m.Health < hp)
                firstHit++;
            if (m.Health > hp)
            {
                Assert(firstHit > 0 && m.Health == Math.Min(hp + 22, 100), "invalid medkit value");
                Console.WriteLine("Medkit collected " + State() + " before=" + hp);
                heal = true;
                break;
            }
        }
        Assert(hadChain, "No Discharge");
        Assert(heal, "No Medkit");
    }
    public static void Main(string[] args)
    {
        if (args.Contains("--rig")) RigTest.Run();
        EnemyTest.Run();
        Init();
        Controls();
        Weapons();
        Pickups();
        foreach (int fps in new[] { 60, 30, 120, 144 })
        {
            Mission(fps);
        }
        Console.WriteLine("PASS | .NET shim lifecycle and input, actual FarmMission, FarmWeapons, FarmEnemy, ConvoyCelPlayer, ConvoyLayerPreview, FarmArt and JSON/bytes, no Unity rendering");
    }
}
