using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastConvoy.Editor
{
    // Exercise the normal F3 path, including the rig sample between Tick and Fire.
    internal static class WeaponCheck
    {
        const float Dt = 1f / 60;

        static void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("[Actions] " + label);
        }

        internal static void Verify(FarmMission game)
        {
            var w = game.weapons;
            var rig = game.rig;
            var initial = (int)rig.weapon;
            var auto = game.autoAttack;
            var cues = new List<ActionCue>();
            int dual = ConvoyLibrary.Gear.WeaponIndex("twins");
            int axe = ConvoyLibrary.Gear.WeaponIndex("fire-axe");

            void Reset(int index)
            {
                game.Wear(5, index);
                game.StartTrial();
                Check(game.InTrial && !game.autoAttack && game.Boss.Alive, "F3 setup");
                cues.Clear();
            }
            void Tick(bool held = false, bool roll = false, bool away = false)
            {
                var aim = away ? Vector2.left : Vector2.right;
                game.Step(Dt, Vector2.zero, game.Feet + aim * 6, held, roll);
            }
            int Count(CueType type) => cues.FindAll(c => c.type == type).Count;
            void WaitForBullets()
            {
                game.autoAttack = false;
                for (int i=0; i<150 && w.BulletsInFlight > 0; i++) Tick();
                Check(w.BulletsInFlight == 0, "Rounds did not leave the field");
            }
            bool VisibleEffects()
            {
                var root = GameObject.Find("Weapon FX");
                Check(root != null, "Missing weapon FX pool");
                return Array.Exists(root.GetComponentsInChildren<SpriteRenderer>(), view => view.enabled);
            }

            void Chop(bool heavy)
            {
                Reset(axe);
                var boss = game.Boss;
                int hp = boss.Health;
                int index = heavy ? 1 : 0;
                var action = rig.Equipped.Action;
                var strike = action.strikes[index];
                int holdFrames = heavy ? Mathf.CeilToInt(action.chargeTime / Dt) + 22 : 2;
                for (int i = 0; i < holdFrames; i++) Tick(true);
                Check(w.Pose.charging && (w.Pose.charge == 1) == heavy && boss.Health == hp &&
                      Count(CueType.Charge) == 1 && Count(CueType.Contact) == 0, "Hold without release");
                int stops = 0;
                for (int frame = 0; frame < strike.length; frame++)
                {
                    // The first released frame starts the swing at sample zero.
                    Tick(false, false, true);
                    Check(w.Pose.strike == strike && w.Aim.x > .99f, "Release aim or strike changed");
                    Check(hp - boss.Health == (frame < strike.contact ? 0 : strike.damage),
                          "Damage at frame " + frame + " on " + strike.label);
                    if (w.HitStop) stops++;
                    Check(w.HitStop == (frame >= strike.contact && frame < strike.contact + strike.hold),
                          "Contact hold at frame " + frame);
                }
                Tick();
                Check(stops == strike.hold && !w.Pose.swinging && Count(CueType.Contact) == 1 &&
                      Count(CueType.Miss) == 0 && cues.Count == 2 && cues[1].source == "fire-axe" &&
                      cues[1].index == index, "Single axe hit event");
                Debug.Log($"[Actions] Axe {(heavy ? "charged" : "tap")} | contact {strike.contact}, HP -{hp-boss.Health}, hold {stops}");
            }

            game.ActionTriggered += cues.Add;
            try
            {
                Reset(dual);
                var right = game.Boss;
                var left = game.Enemies[1];
                left.ResetActor(game.Feet + Vector2.left * 3, false, 42);
                int hpR = right.Health, hpL = left.Health;
                int damage = rig.Equipped.damage;
                game.autoAttack = true;
                for (int i = 0; i < 30 && Count(CueType.Fire) < 2; i++) Tick();
                var shots = cues.FindAll(c => c.type == CueType.Fire);
                Check(shots.Count == 2 && shots[0].index == 0 && shots[1].index == 1 && w.LastHand == 1 &&
                      w.BulletsInFlight > 0 && hpL == left.Health, "Alternating fire / delayed off-hand hit");
                Check(Vector2.Dot(w.Pose.leftAim,w.Pose.rightAim) < -.7f && w.Pose.leftAge == 0 &&
                      w.Pose.rightAge > 0, "Independent pistol aim or recoil");
                WaitForBullets();
                Check(Count(CueType.Contact) == 2 && hpR - right.Health == damage && hpL - left.Health == damage,
                      "Automatic pistol targets");
                Reset(dual);
                var gun = rig.Equipped;
                hpR = game.Boss.Health;
                for (int i = 0; i < 50 && Count(CueType.Fire) < 4; i++)
                {
                    int before = w.Ammo;
                    game.Step(Dt, Vector2.zero, game.Boss.Position + Vector2.up * (30 * FarmMap.Px), true, false);
                    if (w.Ammo == before) continue;
                    if (before == gun.capacity)
                        Check(w.BulletsInFlight == 1 && hpR == game.Boss.Health && Count(CueType.Contact) == 0,
                              "First pistol round hit on its launch frame");
                    int hand = (gun.capacity - before) & 1;
                    var fired = cues.FindLast(c => c.type == CueType.Fire);
                    var socket = hand == 0 ? rig.MuzzleLocal : rig.OffMuzzleLocal;
                    Check(fired.source == "twins" && fired.index == hand && w.LastHand == hand &&
                          Vector2.Distance(fired.position, rig.transform.TransformPoint(socket)) < .0001f &&
                          Vector2.Distance(rig.MuzzleLocal,rig.OffMuzzleLocal) > .01f &&
                          Vector2.Dot(w.Pose.leftAim,w.Pose.rightAim) > .999f, "Manual pistol sockets");
                }
                Check(Count(CueType.Fire) == 4 && w.BulletsInFlight > 0 && w.Ammo == gun.capacity - 4,
                      "Manual pistol firing cadence");
                game.Wear(5, 0);
                Check(w.Ammo == w.Capacity, "Shared ammo with light gun");
                WaitForBullets();
                Check(Count(CueType.Contact) == 4 && hpR - game.Boss.Health == 4 * damage &&
                      cues.FindLast(c => c.type == CueType.Contact).source == "twins",
                      "Manual pistol focus fire or lost round on weapon change");
                game.Wear(5, dual);
                Check(w.Ammo == gun.capacity - 4, "Pistol ammo lost on swap");
                w.Reload();
                w.Reload();
                Check(w.ReloadProgress > 0 && Count(CueType.Reload) == 1, "Duplicate reload");
                for (int i = 0; i < Mathf.CeilToInt(gun.reload / Dt) + 1; i++) Tick();
                Check(w.Ammo == gun.capacity && w.ReloadProgress == 0, "Pistol reload");
                Debug.Log("[Actions] Split auto targets, manual focus, two live sockets, alternating hands, separate pool and reload OK");

                Chop(false);
                Chop(true);
                Reset(axe);
                Tick(true,false,true);
                for (int i = 0; i < 35; i++)
                {
                    Tick();
                    Check(!w.HitStop && !w.Pose.impact, "Whiff should not freeze");
                }
                Check(Count(CueType.Miss) == 1 && Count(CueType.Contact) == 0 && cues.Count == 2, "Single miss event");
                foreach (bool duringCharge in new[] {true,false})
                {
                    Reset(axe);
                    int hp = game.Boss.Health;
                    for (int i=0;i<15;i++) Tick(true);
                    if (!duringCharge) Tick();
                    Tick(duringCharge,true);
                    Check(game.Rolling && !w.Pose.charging && !w.Pose.swinging, "Roll did not cancel");
                    for (int i=0;i<45;i++) Tick();
                    Check(game.Boss.Health == hp && Count(CueType.Charge) == 1 && Count(CueType.Contact) == 0 &&
                          Count(CueType.Miss) == 0 && Count(CueType.Roll) == 1 && Count(CueType.Recover) == 1,
                          "Cancelled strike leaked an event");
                }
                Debug.Log("[Actions] Axe miss, roll during charge and roll before impact OK");

                Reset(axe);
                for (int i=0; i<Mathf.CeilToInt(rig.Equipped.Action.chargeTime / Dt); i++) Tick(true);
                Check(w.Pose.charge == 1 && VisibleEffects(), "Missing charged axe telegraph");
                w.CancelManualCharge();
                Check(!w.Pose.charging && !VisibleEffects(), "Cancelled windup still visible without a tick");
                for (int i=0; i<50; i++) Tick();
                Check(!w.Pose.swinging && cues.Count == 1 && Count(CueType.Charge) == 1,
                      "Cancelled manual charge produced a swing");
                Tick(true);
                Check(VisibleEffects(), "Missing axe telegraph after cancellation");
                game.Wear(5,dual);
                Check(!w.Pose.charging && !VisibleEffects(), "Switch left the axe telegraph visible at dt=0");

                int launcher = ConvoyLibrary.Gear.WeaponIndex("sweeper");
                game.Wear(5,launcher);
                cues.Clear();
                for (int i=0; i<30 && Count(CueType.Fire)==0; i++) Tick(true);
                Check(Count(CueType.Fire)==1, "Launcher failed to fire");
                int wait = Mathf.CeilToInt(rig.Equipped.interval / Dt);
                game.Wear(5,axe);
                Tick(true);
                game.Wear(5,dual);
                Check(VisibleEffects(), "Switch removed an in-flight shell");
                game.Wear(5,launcher);
                for (int i=2; i<wait; i++) Tick(true);
                Check(Count(CueType.Fire)==1 && Count(CueType.Contact)+Count(CueType.Miss)==1,
                      "Launcher cooldown bypass or lost shell on switch");
                Tick(true);
                Check(Count(CueType.Fire)==2, "Holstered launcher cooldown did not elapse");
                Debug.Log("[Actions] Charge cancellation, paused weapon swap, live shell and firing interval OK");
            }
            finally
            {
                game.ActionTriggered -= cues.Add;
                game.Wear(5,initial);
                game.Begin(FarmMission.Mode.Ready);
                game.autoAttack = auto;
            }
        }
    }
}
