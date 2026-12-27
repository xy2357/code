using System;
using System.Collections.Generic;
using UnityEngine;
using static LastConvoy.FarmMap;

namespace LastConvoy.Editor
{
    // Use the scene's real sockets, enemy hurt volumes and combat tick. No input
    // polling or rendering waits, including the deliberately long 100 ms ticks.
    internal static class BulletCheck
    {
        const float Dt = 1f / 60;

        static void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("[Bullets] " + label);
        }

        internal static void Verify(FarmMission game)
        {
            var gear = ConvoyLibrary.Gear;
            var w = game.weapons;
            int initial = (int)game.rig.weapon;
            bool auto = game.autoAttack;
            var cues = new List<ActionCue>();
            var effects = GameObject.Find("Weapon FX");
            Check(effects != null, "Weapon FX pool missing");
            bool Drawing() => Array.Exists(effects.GetComponentsInChildren<SpriteRenderer>(), v => v.enabled);
            int Count(CueType type) => cues.FindAll(c => c.type == type).Count;
            Vector2 Point(float x, float y = 0) => game.Feet + new Vector2(x, 17 + y) * Px;
            void Place(FarmEnemy foe, float x, float y = 0)
            {
                float chest = foe.Spec.aimHeight;
                foe.ResetActor(Point(x, y - chest), x > 0, 17);
            }

            WeaponSpec Setup(string id, float range)
            {
                game.Wear(5, gear.WeaponIndex(id));
                game.Begin(FarmMission.Mode.Practice);
                game.autoAttack = false;
                Place(game.Boss, range);
                for (int i = 1; i < game.Enemies.Count; i++)
                    Place(game.Enemies[i], -350, 56 * (i - 2));
                cues.Clear();
                return game.rig.Equipped;
            }

            Vector2 Fire(float range)
            {
                var gun = game.rig.Equipped;
                for (int i = 0; i < 16 && cues.Count == 0; ++i)
                    game.Step(Dt, Vector2.zero, Point(range), true, false);
                Check(cues.Count == 1 && cues[0].type == CueType.Fire && cues[0].source == gun.id &&
                      w.Ammo == gun.capacity - 1 && w.BulletsInFlight == gun.pellets &&
                      game.Boss.Health == game.Boss.MaxHealth, gun.id + " must launch before damage");
                return cues[0].position;
            }

            void Tick(float dt) => game.Step(dt, Vector2.zero, Point(-200), false, false);
            void Drain(WeaponSpec gun, float dt = Dt)
            {
                for (float t = 0; w.BulletsInFlight > 0 && t < 3; t += dt) Tick(dt);
                Tick(dt);
                Check(w.BulletsInFlight == 0 && Count(CueType.Fire) == 1 &&
                      Count(CueType.Contact) + Count(CueType.Miss) == gun.pellets &&
                      cues.TrueForAll(c => c.source == gun.id), gun.id + " orphan or duplicate projectile event");
            }

            void Flight(string id, BulletKind kind, int pellets, float speed)
            {
                const float range = 510;
                var gun = Setup(id, range);
                Check(gun.bullet == kind && gun.pellets == pellets && gun.bulletSpeed == speed,
                      id + " projectile data");
                var muzzle = Fire(range);
                game.Wear(5, gear.WeaponIndex("fire-axe"));
                game.SyncLook();
                Check(w.BulletsInFlight == pellets && cues.Count == 1 && Drawing(), id + " lost in flight on swap");
                float t = 0;
                while (game.Boss.Health == game.Boss.MaxHealth && t < 1)
                {
                    Tick(Dt);
                    t += Dt;
                }
                // The boss approaches during flight. Allow for its collision
                // radius, forward movement and the quantization of the last tick.
                float distance = Vector2.Distance(muzzle, Point(range)) / Px;
                Check(Count(CueType.Contact) > 0 && t * speed >= distance - 80 && t * speed <= distance + 45,
                      $"{id} travel {distance:F1}px at {speed}px/s took {t:F3}s");
                Drain(gun);
                int damage = game.Boss.MaxHealth - game.Boss.Health;
                Check(pellets == 1 ? damage == gun.damage : damage > 0 && damage < gun.damage,
                      id + " damage after switching");
                Debug.Log($"[Bullets] {id} first contact {t:F3}s, {damage} HP after swap");
            }

            game.ActionTriggered += cues.Add;
            try
            {
                Flight("twins", BulletKind.Pistol, 1, 820);
                Flight("rifle", BulletKind.Rifle, 1, 1260);
                Flight("breaker", BulletKind.Buckshot, 5, 730);

                // Insert both targets AFTER launch, far one first in the enemy
                // list. At 10 Hz one sweep can cross both centers in one update.
                foreach (float dt in new[] { 1f / 144, 1f / 30, .1f })
                {
                    var rifle = Setup("rifle", 510);
                    Fire(510);
                    var front = game.Enemies[1];
                    Place(game.Boss, 119);
                    Place(front, 79);
                    Drain(rifle, dt);
                    Check(Count(CueType.Contact) == 1 && front.MaxHealth - front.Health == rifle.damage &&
                          game.Boss.Health == game.Boss.MaxHealth, "First obstacle at dt=" + dt);
                }

                // A ray stack or a purely cosmetic fan cannot hit both flanks.
                var shotgun = Setup("breaker", 510);
                Check(shotgun.damage == 23 && shotgun.spread == 16, "Buckshot tuning");
                var muzzle = Fire(510);
                float offset = (Point(510).x - muzzle.x) / Px * Mathf.Tan(8 * Mathf.Deg2Rad);
                var upper = game.Enemies[1];
                var lower = game.Enemies[2];
                Place(upper, 510, offset);
                Place(lower, 510, -offset);
                Drain(shotgun);
                Check(upper.Health < upper.MaxHealth && lower.Health < lower.MaxHealth &&
                      game.Boss.Health < game.Boss.MaxHealth && Count(CueType.Contact) >= 3,
                      "Buckshot missed independent targets");

                // All five pellets hit at close range. The off-axis neighbor
                // is close enough for every impact to arc if deduplication fails.
                Setup("breaker", 84);
                var neighbor = game.Enemies[1];
                Place(neighbor, 84, 62);
                w.Chain = true;
                Fire(84);
                Drain(shotgun);
                Check(Count(CueType.Contact) == 5 && game.Boss.MaxHealth - game.Boss.Health == 23 &&
                      neighbor.MaxHealth - neighbor.Health == 18, "Close damage or repeated chain");
                for (int i = 0; i < 36; ++i) Tick(Dt);
                Check(!Drawing(), "Impact, arc or muzzle sprites left enabled");

                Setup("breaker", -180);
                Fire(510);
                Drain(shotgun);
                Check(Count(CueType.Miss) == 5, "Empty lane should retire every pellet");

                Setup("breaker", 510);
                Fire(510);
                Tick(Dt);
                Check(w.BulletsInFlight == 5, "No live pellets before reset");
                game.Begin(FarmMission.Mode.Practice);
                Check(w.BulletsInFlight == 0 && !Drawing(), "Reset kept active pellets or effects");
                for (int i = 0; i < 60; ++i) Tick(Dt);
                Check(cues.Count == 1 && game.Boss.Health == game.Boss.MaxHealth,
                      "Projectile survived practice reset");
                Debug.Log("[Bullets] Live interception at 144/30/10 Hz, fan, close damage, single chain, expiry and reset OK");
                game.StartRange();
                Check(game.InRange && !game.autoAttack && game.rig.Equipped.id=="twins", "Range setup");
                for(int i=0;i<90;i++) Tick(Dt);
                Check(w.Ammo==w.Capacity && w.BulletsInFlight==0 && game.Kills==0,"Idle range fired");
                game.autoAttack=true;
                var stand=game.Boss.Position;
                for(int i=0;i<900;i++) Tick(Dt);
                Check(game.Boss.Position==stand && game.Kills>0 && game.Enemies.Count==4 &&
                    game.Health==100,"Range target lifecycle");
                game.RangeGun(2);
                game.StartRange();
                Check(!game.autoAttack && game.rig.Equipped.id=="breaker" && w.BulletsInFlight==0, "Range reset");
                game.Begin(FarmMission.Mode.Hunt);
                Check(!game.InRange && !game.autoAttack && game.Enemies.Count==12, "Range leaked into hunt");
                Debug.Log("[Bullets] Range restart, target respawn and return to mission OK");
            }
            finally
            {
                game.ActionTriggered -= cues.Add;
                game.Wear(5, initial);
                game.Begin(FarmMission.Mode.Ready);
                game.autoAttack = auto;
            }
        }
    }
}
