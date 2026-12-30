using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using static LastConvoy.FarmMap;
using Direction = LastConvoy.ConvoyLayerPreview.Direction;
using Mode = LastConvoy.FarmMission.Mode;
using Rig = LastConvoy.ConvoyLayerPreview;

namespace LastConvoy.Editor
{
    // Batch entry point: -executeMethod LastConvoy.Editor.FarmPlayCheck.Run (without -quit).
    // Wait for real Start/Update frames, then run the deterministic checks in one
    // editor tick so OS input and variable frame times cannot change the simulation.
    [InitializeOnLoad]
    public static class FarmPlayCheck
    {
        const string Key = "LastConvoy.PlayCheck.";
        const float Dt = 1f / 60;
        static int startupTicks;
        static int firstFrame = -1;
        static FarmMission game;

        static FarmPlayCheck()
        {
            if (SessionState.GetBool(Key + "active", false)) Listen();
        }

        static void Listen()
        {
            EditorApplication.update += Poll;
            Application.logMessageReceived += CaptureError;
        }

        static void CaptureError(string message, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            if (SessionState.GetString(Key + "error", "") == "")
                SessionState.SetString(Key + "error", message + "\n" + stack);
        }

        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch mode only");
            // Let the Editor finish its deferred Search initialization before the
            // play-mode domain reload. A fresh project has no index at launch.
            SessionState.SetFloat(Key + "deadline", (float)EditorApplication.timeSinceStartup + 120);
            EditorApplication.update += Prepare;
        }

        static void Prepare()
        {
            if (++startupTicks < 4) return;
            EditorApplication.update -= Prepare;
            try
            {
                FarmBuild.Validate();
                SessionState.SetString(Key + "error", "");
                SessionState.SetBool(Key + "done", false);
                SessionState.SetBool(Key + "active", true);
                Listen();
                Debug.Log("[PlayCheck] Entering Route 07 Play Mode");
                EditorApplication.EnterPlaymode();
            }
            catch (Exception e) { Finish(e.ToString()); }
        }

        static void Poll()
        {
            try
            {
                string error = SessionState.GetString(Key + "error", "");
                if (error.Length != 0) { Finish(error); return; }
                if (EditorApplication.timeSinceStartup > SessionState.GetFloat(Key + "deadline", 0))
                    throw new TimeoutException("Play Mode did not complete within 120 seconds");
                if (SessionState.GetBool(Key + "done", false))
                {
                    if (!EditorApplication.isPlayingOrWillChangePlaymode && !Application.isPlaying) Finish(null);
                    return;
                }
                if (!EditorApplication.isPlaying || !Application.isPlaying) return;
                if (firstFrame < 0) firstFrame = Time.frameCount;
                if (Time.frameCount - firstFrame < 3) return;
                game = UnityEngine.Object.FindFirstObjectByType<FarmMission>();
                Check(game && game.isActiveAndEnabled, "No active FarmMission");
                SceneAndRig();
                RigMatrix();
                EnemyActions();
                Combat();
                ReloadGauge();
                Mission();
                WeaponCheck.Verify(game);
                BulletCheck.Verify(game);
                RollCheck.Verify(game);
                ReloadPoseCheck.Verify(game);
                GearVariantCheck.Verify(game);
                EnemyConfigCheck.Verify(game);
                FarmExpeditionCheck.Verify(game);
                FarmAltarCheck.Verify(game);
                HighwayCheck.Verify(game);
                VehicleCheck.Verify(game);
                TacticalCheck.Verify(game);
                CircuitCheck.Verify(game);
                SessionState.SetBool(Key + "done", true);
                EditorApplication.ExitPlaymode();
            }
            catch (Exception e) { Finish(e.ToString()); }
        }

        static void Finish(string error)
        {
            EditorApplication.update -= Poll;
            Application.logMessageReceived -= CaptureError;
            SessionState.SetBool(Key + "active", false);
            if (error == null) Debug.Log("[PlayCheck] PASS | Route 07 Play Mode, 60 Hz simulation");
            else Debug.LogError("[PlayCheck] FAIL | " + error);
            EditorApplication.Exit(error == null ? 0 : 1);
        }

        static string Status => $"{game.State} t={game.Clock:F2} kills={game.Kills} hp={game.Health} enemies={game.Enemies.Count}";

        static void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException(label + (game ? " | " + Status : ""));
        }

        static void SceneAndRig()
        {
            var rig = game.rig;
            Check(game.State == Mode.Ready && game.Feet == At(534, 413) && game.Enemies.Count == 21 &&
                  game.Boss.Position == At(888, 423) && game.pickup.sprite.name == "Pickup07" &&
                  !game.autoAttack && game.waveKills == 40 && rig.Equipped.id == ConvoyLibrary.Gear.startWeapon && rig.enabled,
                  "Initial actors or mission defaults");
            Check(Mathf.Approximately(game.lens.aspect, 16f / 9) && game.lens.orthographicSize == 11.25f,
                  "Field camera");
            game.Wear(5,ConvoyLibrary.Gear.WeaponIndex("sweeper"));
            game.Begin(Mode.Hunt);
            for (int i=0;i<75;++i) game.Step(Dt,Vector2.zero,Vector2.right,false,false);
            Check(game.weapons.Ammo==game.weapons.Capacity && game.Kills==0, "Hunt fired without input");
            for (int i = 0; i < 8; i++)
            {
                game.Begin(Mode.Practice);
                float angle = -i * Mathf.PI / 4;
                var move = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var start = game.Feet;
                for (int j = 0; j < 60; j++) game.Step(Dt, move, Vector2.zero, false, false);
                Check(rig.run == (Direction)i && ((game.Feet - start) / Px - move * 121).magnitude < .03f,
                      "Movement " + i);
            }
            game.Begin(Mode.Practice);
            for (int i = 0; i < 8; i++)
            {
                float angle = -i * Mathf.PI / 4;
                var target = game.Feet + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 6 + Vector2.up * (17 * Px);
                game.Step(Dt, Vector2.right, target, true, false);
                Check(rig.run == Direction.E && rig.aim == (Direction)i && game.Manual &&
                      rig.MuzzleLocal.sqrMagnitude > 0, "Independent aim " + i);
            }
            game.Step(Dt, Vector2.right, game.Feet + Vector2.left * 6, true, false);
            game.Step(Dt, Vector2.right, game.Feet + Vector2.right * 6, true, false);
            Check(rig.Turning, "180 degree turn");

            var feet = game.Feet;
            float clock = game.Clock;
            game.SetDressing(true);
            for (int i = 0; i < 4; i++)
            {
                game.Wear(-1, i);
                Check((int)rig.head == i && (int)rig.jacket == i && (int)rig.trousers == i &&
                      (int)rig.pack == i && (int)rig.scarf == i && rig.Equipped.id == "sweeper", "Preset " + i);
            }
            int[] mixed = { 1, 2, 3, 4, 4, ConvoyLibrary.Gear.WeaponIndex("bat") };
            for (int i = 0; i < mixed.Length; i++) game.Wear(i, mixed[i]);
            game.Step(Dt, Vector2.left, Vector2.zero, true, true);
            Check(game.Dressing && game.Clock == clock && game.Feet == feet && rig.enabled &&
                  (int)rig.head == 1 && (int)rig.jacket == 2 && (int)rig.trousers == 3 &&
                  (int)rig.pack == 4 && (int)rig.scarf == 4 && rig.Equipped.family == WeaponFamily.Bat,
                  "Mixed wardrobe, optional layers and pause");
            game.Wear(-1, 0);
            game.SetDressing(false);
            Debug.Log("[PlayCheck] Ready, 8 movement and aim directions, turn, 4 outfits and 6 slots OK");
        }

        // Use the scene's actual rig and SpriteRenderers. SceneAndRig has already
        // loaded the bat channels, so the view list is stable across weapon swaps.
        static void RigMatrix()
        {
            var rig = game.rig;
            var parts = Resources.Load<Texture2D>("ConvoyLayers/Parts");
            var arsenal = Resources.Load<Texture2D>("ConvoyLayers/Arsenal");
            var gear = ConvoyLibrary.Gear;
            var slots = gear.slots;
            rig.Wear(0,0,0,0,0,gear.WeaponIndex("twins"));
            rig.Pose(Direction.E,Direction.NE,true,0,0,10,-1,false);
            var views = rig.GetComponentsInChildren<SpriteRenderer>(true);
            var previousMarker = rig.muzzleMarker;
            var marker = new GameObject("PlayCheck muzzle").transform;
            marker.SetParent(rig.transform, false);
            rig.muzzleMarker = marker;
            try
            {
                void CheckPose()
                {
                    int visible = 0, extras = 0;
                    foreach (var view in views)
                    {
                        if (!view.enabled || !view.gameObject.activeInHierarchy) continue;
                        var t = view.transform;
                        var p = t.localPosition;
                        var s = t.localScale;
                        float transformSum = p.x + p.y + t.localRotation.z + s.x + s.y;
                        if (!view.sprite || float.IsNaN(transformSum) || float.IsInfinity(transformSum))
                            throw new InvalidOperationException($"Invalid layer {view.name} on {rig.weapon}/{rig.Sample}");
                        if (view.sprite.texture == parts) visible++;
                        if (view.sprite.texture == arsenal) extras++;
                    }
                    int expected = 20 + (slots[1].items[(int)rig.jacket].art == 2 ? 2 : 0)
                                 + (rig.Equipped.family == WeaponFamily.Launcher ? 1 : 0)
                                 - (slots[3].items[(int)rig.pack].art < 0 ? 1 : 0)
                                 - (slots[4].items[(int)rig.scarf].art < 0 ? 2 : 0);
                    if (rig.Equipped.family == WeaponFamily.Dual || rig.Equipped.family == WeaponFamily.Axe)
                    {
                        expected--;
                        Check(extras == (rig.Equipped.family == WeaponFamily.Dual ? 2 : 1), "Incorrect Arsenal layer count");
                    }
                    if (visible != expected)
                        throw new InvalidOperationException($"Parts {visible}/{expected} on {rig.head}/{rig.jacket}/" +
                            $"{rig.trousers}/{rig.pack}/{rig.scarf}/{rig.weapon}, {rig.run}/{rig.aim}/{rig.Sample}");
                    Check(marker.localPosition == (Vector3)rig.MuzzleLocal, "Unsynchronized attachment marker");
                }

                string path = Path.Combine(Application.dataPath, "..", "Logs", "Check", "reference.bin");
                if (File.Exists(path)) CompareTips(rig, marker, path, CheckPose);
                else Debug.Log("[PlayCheck] SKIP tip comparison | Run node Tools/MissionTest/reference.cjs to generate Logs/Check/reference.bin");

                for (int d = 0; d < 8; d++)
                for (int turn = 0; turn < 3; turn++)
                {
                    rig.ResetPose();
                    rig.Wear(0, 0, 0, 0, 0, ConvoyLibrary.Gear.WeaponIndex("sweeper"));
                    var from = (Direction)d;
                    var opposite = (Direction)((d + 4) % 8);
                    bool moving = turn != 2;
                    var run = turn == 0 ? from : opposite;
                    var motion = turn == 1 ? Rig.Motion.TurnBoth : Rig.Motion.TurnAim;
                    rig.Pose(from, from, moving, .05f, Dt, 3, -1, false);
                    for (int i = 0; i < 27; i++)
                    {
                        rig.Pose(run, opposite, moving, .05f, Dt, 3, -1, false);
                        CheckPose();
                        Check(rig.Turning == (i < 10) && rig.motion == (i < 10 ? motion : Rig.Motion.RunFire),
                              $"Turn {from}/{motion} at step {i}");
                        if (i != 10) continue;
                        rig.Pose(run, opposite, moving, 0, 0, 0, -1, false);
                        Check(!rig.Turning, "Turn repeated at rest");
                    }
                }
                Debug.Log("[PlayCheck] All 8 directions, turn aim / reverse both / idle reverse, 10 steps each OK");

                rig.ResetPose();
                int count = 0;
                int expectedCount=gear.weapons.Length;
                foreach(var slot in slots) expectedCount=checked(expectedCount*slot.items.Length);
                for (int weapon = 0; weapon < gear.weapons.Length; weapon++)
                for (int head = 0; head < slots[0].items.Length; head++)
                for (int coat = 0; coat < slots[1].items.Length; coat++)
                for (int legs = 0; legs < slots[2].items.Length; legs++)
                for (int pack = 0; pack < slots[3].items.Length; pack++)
                for (int scarf = 0; scarf < slots[4].items.Length; scarf++)
                {
                    rig.Wear(head, coat, legs, pack, scarf, weapon);
                    rig.Pose(Direction.E, Direction.NE, true, 0, 0, 10, 90, true);
                    CheckPose();
                    Check(rig.Sample == (rig.Equipped.family == WeaponFamily.Bat ? 90 : 0), "Pose changed during wardrobe swap");
                    count++;
                }
                Check(count == expectedCount, "Incomplete loadout matrix");
                Debug.Log($"[PlayCheck] {count} loadouts, visible layer counts and transforms OK");
            }
            finally
            {
                rig.muzzleMarker = previousMarker;
                UnityEngine.Object.Destroy(marker.gameObject);
                rig.Wear(0, 0, 0, 0, 0, ConvoyLibrary.Gear.WeaponIndex("sweeper"));
            }
        }

        static void CompareTips(Rig rig, Transform marker, string path, Action checkPose)
        {
            const int muzzleCount = 5 * 8 * (8 * 24 + 96), batCount = 8 * 127;
            using var data = new BinaryReader(File.OpenRead(path));
            Check(data.BaseStream.Length == (muzzleCount + batCount) * 2 * sizeof(double),
                  "Wrong reference.bin size, rerun node Tools/MissionTest/reference.cjs");
            int samples = 0;
            double maxMuzzle = 0, maxBat = 0, sumSquares = 0;
            void Compare(int frame)
            {
                checkPose();
                Check(rig.Sample == frame, "Unexpected sampled frame");
                // The JS prototype uses 80 authoring units per world unit, positive Y down.
                Vector3 p = marker.localPosition;
                double dx = 80.0 * p.x - data.ReadDouble();
                double dy = -80.0 * p.y - data.ReadDouble();
                double error = Math.Sqrt(dx * dx + dy * dy) * .4;
                if (!(error < .005))
                    throw new InvalidOperationException($"Tip {samples} error {error:G6} px at {rig.weapon}/{rig.run}/{rig.aim}/{frame}");
                if (rig.Equipped.family == WeaponFamily.Bat) maxBat = Math.Max(error, maxBat);
                else maxMuzzle = Math.Max(error, maxMuzzle);
                sumSquares += error * error;
                samples++;
            }

            foreach (string id in new[]{"nailer","breaker","rifle","coil","sweeper"})
            for (int aim = 0; aim < 8; aim++)
            {
                rig.Wear(0, 0, 0, 0, 0, ConvoyLibrary.Gear.WeaponIndex(id));
                for (int run = 0; run < 8; run++)
                for (int i = 0; i < 24; i++)
                {
                    rig.ResetPose();
                    rig.Pose((Direction)run, (Direction)aim, true, (i + .25f) * 55 * Px / 24, .016f, (i % 9) * .027f, -1, false);
                    Compare(i);
                }
                for (int i = 0; i < 96; i++)
                {
                    rig.ResetPose();
                    rig.Pose(Direction.E, (Direction)aim, false, 0, (i + .25f) / 25, 10, -1, false);
                    Compare(i);
                }
            }
            Check(samples == muzzleCount, "Incomplete muzzle matrix");
            rig.Wear(0, 0, 0, 0, 0, ConvoyLibrary.Gear.WeaponIndex("bat"));
            for (int aim = 0; aim < 8; aim++)
            for (int i = 0; i < 127; i++)
            {
                rig.Pose(Direction.E, (Direction)aim, false, 0, Dt, 10, i, true);
                Compare(i);
            }
            Check(samples == muzzleCount + batCount, "Incomplete tip matrix");
            Debug.Log($"[PlayCheck] JS Courier.layout vs Unity, {samples} tips | {muzzleCount} muzzle max {maxMuzzle:G6} px | " +
                      $"{batCount} bat max {maxBat:G6} px | RMS {Math.Sqrt(sumSquares / samples):G6} logical px");
        }

        static void EnemyActions()
        {
            game.Begin(Mode.Practice);
            float[] contacts = { .34f, .34f, .63f, 1.02f };
            int kinds = 0;
            foreach (var enemy in game.Enemies)
            {
                int kind = enemy.kind;
                kinds |= 1 << kind;
                enemy.ResetActor(game.Feet + Vector2.right * ((kind == 3 ? 52 : kind == 2 ? 88 : 20) * Px), true, 101);
                var cel = enemy.visual;
                int hits = 0;
                void OnHit() => hits++;
                cel.Contact += OnHit;
                for (int i = 0; i < 180 && !enemy.Attacking; i++) enemy.Tick(Dt, game.Feet, null);
                var body = cel.GetComponent<SpriteRenderer>();
                Check(enemy.Attacking && cel.Manual && body.sprite && body.flipX == (kind != 3) &&
                      Mathf.Approximately(cel.ContactAt, contacts[kind]), "Attack clip " + kind);
                int damage = 0;
                for (int i = 0; i < 150 && enemy.Attacking; i++)
                    enemy.Tick(Dt, game.Feet, (n, p) => damage += n);
                cel.Contact -= OnHit;
                Check(!enemy.Attacking && hits == 1 && damage == enemy.Spec.damage,
                      "Contact and recovery " + kind);
            }
            Check(kinds == 15, "Enemy roster");
            game.Begin(Mode.Practice);
            for (int i = 0; i < 1200; i++) game.Step(Dt, Vector2.zero, Vector2.zero, false, false);
            Check(game.Health == 100 && game.Enemies.Count == 4, "Practice invulnerability");
            Debug.Log("[PlayCheck] All 4 attack clips, facing, contact timing, damage and recovery OK");
        }

        static void Combat()
        {
            var w = game.weapons;
            foreach(string i in new[]{"nailer","breaker","rifle","coil"})
            {
                game.Wear(5,ConvoyLibrary.Gear.WeaponIndex(i));
                game.Begin(Mode.Practice);
                game.Step(Dt, Vector2.zero, game.Boss.Position + Vector2.up * (30 * Px), true, false);
                bool flying = game.rig.Equipped.bullet != BulletKind.None;
                Check(game.Boss.Health == game.Boss.MaxHealth - (flying ? 0 : 23) && w.Ammo == 15, "Shot " + i);
                w.Reload();
                Check(w.ReloadProgress > 0, "Start reload");
                for (int j = 0; j < 56; j++) game.Step(Dt, Vector2.left, Vector2.zero, false, false);
                Check(w.ReloadProgress == 0 && w.Ammo == 16, "Finish reload " + i);
                Check(game.Boss.Health == game.Boss.MaxHealth - 23, "Impact damage " + i);
            }
            game.Wear(5, ConvoyLibrary.Gear.WeaponIndex("sweeper"));
            game.Begin(Mode.Practice);
            game.Step(Dt, Vector2.zero, game.Boss.Position, true, false);
            Check(w.Ammo == 5 && game.Boss.Health == game.Boss.MaxHealth, "Grenade launch");
            game.Wear(5,ConvoyLibrary.Gear.WeaponIndex("nailer"));
            int impacts = 0;
            for (int i = 0; i < 80; i++)
            {
                int hp = game.Boss.Health;
                game.Step(Dt, Vector2.left, Vector2.zero, false, false);
                if (hp == game.Boss.Health) continue;
                Check(i >= 15 && i < 42 && hp - game.Boss.Health >= 56, "Grenade flight");
                impacts++;
            }
            Check(impacts == 1 && w.Ammo == 16, "Grenade after weapon swap");

            game.Wear(5, ConvoyLibrary.Gear.WeaponIndex("bat"));
            game.Begin(Mode.Practice);
            game.Boss.ResetActor(game.Feet + Vector2.right * 1.5f, true, 17);
            int[] frames = { 11, 45, 90 }, damage = { 26, 32, 89 };
            int contacts = 0, holds = 0;
            for (int i = 0; i < 127; i++)
            {
                int hp = game.Boss.Health;
                game.Step(Dt, Vector2.zero, game.Feet + Vector2.right * 5, true, false);
                if (w.HitStop) holds++;
                if (hp == game.Boss.Health) continue;
                Check(contacts < 3 && w.BatHit && w.HitStop && i == frames[contacts] &&
                      game.rig.Sample == i && hp - game.Boss.Health == damage[contacts], "Bat contact " + i);
                contacts++;
            }
            Check(contacts == 3 && holds == 12, "Three-hit combo");
            game.Begin(Mode.Practice);
            for (int i = 0; i < 31; i++)
                game.Step(Dt, Vector2.zero, game.Feet + Vector2.left * 5, true, false);
            Check(!w.BatHit && w.BatFrame == 33, "Miss skips hit stop");
            game.Step(Dt, Vector2.right, game.Feet, false, true);
            Check(w.BatFrame < 0 && game.Cooldown > 1, "Dodge cancels swing");
            Debug.Log("[PlayCheck] Four guns, reload, grenade, bat frames 11/45/90, miss and dodge OK");
        }

        static void ReloadGauge()
        {
            var w=game.weapons;
            var fill=game.player.Find("Reload fill").GetComponent<SpriteRenderer>();
            var track=game.player.Find("Reload track").GetComponent<SpriteRenderer>();
            var border=game.player.Find("Reload border").GetComponent<SpriteRenderer>();
            void CheckMotion(int rounds)
            {
                float progress=w.ReloadProgress;
                Check(progress>.46f && progress<.54f && w.Pose.reloadProgress==progress,
                      "Reload action and gauge diverged");
                Check(w.Ammo==rounds,"Reload changed ammo before completion");
                if(game.rig.Equipped.family!=WeaponFamily.Dual)
                    Check(game.rig.transform.Find("Reload prop 1").GetComponent<SpriteRenderer>().enabled,
                          "No ammo in hand during reload");
            }
            void CheckBar(bool visible)
            {
                Check(fill.enabled==visible && track.enabled==visible && border.enabled==visible,
                      "Reload gauge visibility");
                if(!visible) return;
                float span=track.transform.localScale.x;
                Check(Mathf.Abs(fill.transform.localScale.x/span-w.ReloadProgress)<.0001f &&
                      Mathf.Abs(fill.bounds.min.x-track.bounds.min.x)<.0001f &&
                      Mathf.Abs(track.transform.position.x-game.Feet.x)<.0001f &&
                      track.transform.position.y>game.Feet.y+50*Px,"Reload fill alignment or timing");
            }
            void Tick(bool shoot=false) =>
                game.Step(Dt,Vector2.right,game.Feet+Vector2.right*7,shoot,false);
            var guns=ConvoyLibrary.Gear.weapons;
            int tested=0;
            for(int i=0;i<guns.Length;i++)
            {
                if(guns[i].Melee) continue;
                game.Wear(5,i);
                game.Begin(Mode.Practice);
                w.Reload();
                Tick();
                CheckBar(false);
                Tick(true);
                Check(w.Ammo==w.Capacity-1,"Single shot "+guns[i].id);
                w.Reload();
                int duration=Mathf.CeilToInt(guns[i].reload/Dt);
                for(int j=0;j<duration/2;j++) Tick();
                CheckBar(true);
                float progress=w.ReloadProgress;
                CheckMotion(w.Capacity-1);
                game.SetDressing(true);
                Tick();
                Check(w.ReloadProgress==progress,"Paused reload advanced");
                game.SetDressing(false);
                for(int j=0;j<=duration/2+1;j++) Tick();
                Check(w.Ammo==w.Capacity && w.ReloadProgress==0,"Manual reload completion");
                CheckBar(false);
                for(int j=0;j<600 && w.Ammo>0;j++) Tick(true);
                Check(w.Ammo==0 && w.ReloadProgress>0,"Empty magazine did not reload");
                CheckBar(true);
                for(int j=0;j<duration/2;j++) Tick(true);
                CheckBar(true);
                CheckMotion(0);
                if (guns[i].family==WeaponFamily.Dual)
                {
                    for(int j=0;j<=duration/2+1;++j) Tick();
                    Check(w.Ammo==w.Capacity && w.ReloadProgress==0,"Empty reload completion");
                    CheckBar(false);
                    Tick(true);
                    w.Reload();
                    Tick();
                    CheckBar(true);
                }
                game.Wear(5,ConvoyLibrary.Gear.WeaponIndex("fire-axe"));
                CheckBar(false);
                tested++;
            }
            Debug.Log($"[PlayCheck] {tested} guns | Manual and empty reload poses, bars, ammo, movement, pause, completion and switch OK");
        }

        static Vector2 WalkTo(Vector2 point)
        {
            var d = point - game.Feet;
            if (d.magnitude < 4 * Px) return Vector2.zero;
            float angle = -(int)Octant(d) * Mathf.PI / 4;
            return new Vector2(Mathf.Round(Mathf.Cos(angle)), Mathf.Round(Mathf.Sin(angle)));
        }

        static void Mission()
        {
            game.Wear(5, ConvoyLibrary.Gear.WeaponIndex("sweeper"));
            game.Begin(Mode.Hunt);
            for (int i = 0; i < 6000 && !game.Finished; i++)
                game.Step(Dt, Vector2.zero, Vector2.zero, false, false);
            Check(game.State == Mode.Lost && game.Health == 0, "Defeat");
            Debug.Log("[PlayCheck] " + Status);
            game.autoAttack = true;
            game.Begin(Mode.Hunt);
            Check(game.Health == 100 && game.Kills == 0 && game.Enemies.Count == 12 && !game.Boss &&
                  !game.weapons.Chain && game.weapons.Ammo == 6, "Reset after defeat");
            Vector2 chip = Vector2.zero;
            Mode[] route = { Mode.Boss, Mode.Collect, Mode.Exit, Mode.Won };
            int stage = 0;
            float dropTime = 0;
            for (int i = 0; i < 12000 && !game.Finished; i++)
            {
                var before = game.State;
                var move = before == Mode.Exit ? WalkTo(Exit) : before == Mode.Collect ? WalkTo(chip) : Vector2.zero;
                game.Step(Dt, move, Vector2.zero, false, false);
                if (game.State == before) continue;
                Debug.Log("[PlayCheck] " + Status);
                Check(stage < route.Length && route[stage++] == game.State, "Mission stage order");
                if (game.State == Mode.Boss)
                    Check(game.Kills >= 40 && game.Boss.Alive && game.Boss.kind == 3, "Foreman spawn");
                if (game.State == Mode.Collect)
                {
                    Check(!game.Boss.Alive, "Foreman defeat");
                    chip = game.Boss.Position;
                    dropTime = game.Clock;
                }
                if (game.State == Mode.Exit) Check(game.Clock - dropTime >= .63f, "Chip pickup delay");
            }
            Check(stage == route.Length && game.State == Mode.Won && Vector2.Distance(game.Feet, Exit) < 45 * Px,
                  "Extraction");
            var finish = game.Feet;
            game.Step(Dt, Vector2.left, Vector2.zero, true, true);
            Check(game.Feet == finish, "Movement after extraction");
            game.Begin(Mode.Ready);
            Check(game.Kills == 0 && game.Health == 100 && game.Enemies.Count == 21, "Reset after victory");
            Debug.Log("[PlayCheck] Defeat, restart, 40-kill hunt, foreman, chip, extraction and reset OK");
        }
    }
}
