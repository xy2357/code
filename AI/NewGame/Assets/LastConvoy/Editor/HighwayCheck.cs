using System;
using UnityEngine;
using Mode = LastConvoy.FarmMission.Mode;

namespace LastConvoy.Editor
{
    public static class HighwayCheck
    {
        const float Dt = 1f / 60;

        static void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("[Highway] " + label);
        }

        static void Tick(FarmMission game, int frames, Vector2 movement, bool fire = false)
        {
            for (int i = 0; i < frames; ++i)
                game.Step(Dt, movement, game.Highway.Pivot + Vector2.down * 5, fire, false);
        }

        // These tests supply exact magazine, damage and speed values. Keep
        // them independent of which kit the designer makes the default.
        static void StartBaseline(FarmMission game,HighwaySettings setup)
        {
            var data=VehicleCatalog.Load();
            var kit=data.presets[0];
            foreach(var id in kit.parts) data.Part(id).stats=new VehicleMods();
            var gun=data.Part(kit.parts[(int)VehicleSlot.Gun]);
            gun.spacing=0;
            gun.barrel=Mathf.Min(gun.barrel,61);
            game.PreviewVehicle(data,kit,setup);
        }

        static void CheckPiercing(FarmMission game, int pierceKills, int damage, int expected)
        {
            var setup = new HighwaySettings {
                distance = 0, pack = 2, enemyCap = 4, impactDamage = 0,
                minSpeed = 1, cruiseSpeed = 1, enemySpeed = .1f,
                pierceKills = pierceKills, bulletSpeed = 120, spread = 0, damage = damage
            };
            StartBaseline(game,setup);
            var run = game.Highway;
            // Reverse list order to check that distance, not pool order, determines hits.
            for (int i = 0; i < 4; i++)
            {
                var enemy = game.Enemies[i];
                enemy.transform.position = run.Pivot + new Vector2(7.5f - 1.5f*i, -enemy.Spec.aimHeight/32f);
            }
            int nearestHP = game.Enemies[3].Health;
            game.Step(Dt, Vector2.zero, run.Pivot + Vector2.right * 10, true, false);
            Tick(game, 5, Vector2.zero);
            Check(run.Shots == 1 && run.Kills == expected && run.BulletsInFlight == 0, "piercing limit or surviving target");
            for (int i = 0; i < 4; i++)
                Check(game.Enemies[i].Alive == (i < 4 - expected), "penetration order");
            if (expected == 0)
                Check(game.Enemies[3].Health == nearestHP - damage, "same shot hit a survivor twice");
        }

        public static void Verify(FarmMission game)
        {
            HighwaySettings.Load().Validate();
            foreach (string layer in new[] { "treads0", "treads1", "pickup", "brakes", "turret" })
            {
                var sprite = Resources.Load<Sprite>("Highway/" + layer);
                Check(sprite && sprite.pixelsPerUnit == 64 &&
                      (sprite.pivot - sprite.rect.size * .5f).sqrMagnitude < .01f, "vehicle art " + layer);
            }
            var setup = new HighwaySettings {
                distance = 0, impactDamage = 0, seed = 707,
                pack = 2, enemyCap = 24, spawnInterval = .5f,
                minSpeed = 3, cruiseSpeed = 6, maxSpeed = 10, steerSpeed = 8,
                shotsPerSecond = 10, spread = 0, magazine = 3, reloadSeconds = .5f,
                bulletSpeed = 40, damage = 10000
            };
            bool prior = game.autoAttack;
            try
            {
                game.autoAttack = true;
                StartBaseline(game,setup);
                var run = game.Highway;
                Check(game.InHighway && game.State == Mode.Highway && !game.autoAttack &&
                      !game.player.gameObject.activeSelf && !game.pickup.gameObject.activeSelf &&
                      !game.Boss && game.Field == null, "start or manual default");
                Check(run.LeftSpawns == setup.pack && run.RightSpawns == setup.pack &&
                      game.Enemies[0].Position.x < run.Car.x && game.Enemies[1].Position.x > run.Car.x,
                      "initial spawns on both sides");
                float x = run.Car.x;
                Tick(game, 22, Vector2.one);
                Check(run.Speed > setup.cruiseSpeed && run.Car.x > x + 1 &&
                      game.Feet == run.Car && run.Shots == 0 && run.Ammo == setup.magazine,
                      "acceleration, steering or unsolicited fire");
                float rightX = run.Car.x;
                Tick(game, 35, -Vector2.one);
                Check(run.Speed < setup.cruiseSpeed && run.Car.x < rightX - 1 &&
                      run.LeftSpawns > setup.pack && run.RightSpawns > setup.pack, "brake, turn or reinforcements");

                // Fire down the empty lane to test ballistics without a target under the muzzle.
                Tick(game, 1, Vector2.zero, true);
                Check(run.Shots == 1 && run.Ammo == 2 && run.BulletsInFlight == 1 &&
                      Vector2.Dot(run.Aim, Vector2.down) > .99f, "manual aim or projectile launch");
                run.Reload();
                Tick(game, 15, Vector2.zero);
                Check(run.Reloading && Mathf.Abs(run.ReloadProgress - .5f) < .03f &&
                      run.BulletsInFlight == 0, "reload or expired projectile");
                Tick(game, 17, Vector2.zero);
                Check(!run.Reloading && run.Ammo == setup.magazine, "manual reload completion");
                // Put a target behind the truck and verify a hand-aimed shot actually travels to it.
                // Faster packs can leave a falling body in the first pool slot.
                FarmEnemy target = null;
                foreach (var actor in game.Enemies)
                    if (actor.Alive) { target = actor; break; }
                Check(target != null, "no living target for manual shot");
                int before = target.Health;
                target.transform.position = run.Pivot - Vector2.up * (4 + target.Spec.aimHeight / 32f);
                Tick(game, 1, Vector2.zero, true);
                Check(target.Health == before, "manual round hit before reaching target");
                Tick(game, 15, Vector2.zero, true);
                Check(target.Health < before, "manual rear shot did not hit");
                Check(run.Ammo == 0 && run.Reloading, "empty magazine did not reload");
                int manualShots = run.Shots, manualKills = run.Kills;
                game.autoAttack = true;
                Tick(game, 300, Vector2.zero);
                Check(run.Shots > manualShots && run.Kills > manualKills && run.Kills == game.Kills &&
                      !run.Arrived && !game.Finished && run.Distance > 25 &&
                      game.Enemies.Count <= setup.enemyCap, "automatic fire, kills, endless route or pool limit");
                game.autoAttack = false;
                Tick(game, 30, Vector2.zero);
                int stopped = run.Shots;
                Tick(game, 20, Vector2.zero);
                Check(stopped == run.Shots, "automatic fire persisted after disabling");

                // Move two live actors into the vehicle in separate damage windows.
                setup.health = 12;
                setup.impactDamage = 7;
                setup.spawnInterval = 5;
                StartBaseline(game,setup);
                run = game.Highway;
                Check(run.Health == 12 && run.Shots == 0 && run.Distance == 0 && run.Kills == 0,
                      "highway restart retained state");
                game.Enemies[0].transform.position = run.Car;
                Tick(game, 1, Vector2.zero);
                Check(run.Impacts == 1 && game.Health == 5 && !game.Finished, "impact damage");
                game.Enemies[1].transform.position = run.Car;
                Tick(game, 1, Vector2.zero);
                Check(run.Impacts == 2 && game.Health == 5, "successive impacts bypassed protection");
                Tick(game, Mathf.CeilToInt(setup.impactGuard / Dt), Vector2.zero);
                for (int i = 0; i < game.Enemies.Count; ++i)
                    if (game.Enemies[i].Alive) { game.Enemies[i].transform.position = run.Car; break; }
                Tick(game, 1, Vector2.zero);
                Check(game.State == Mode.Lost && game.Health == 0, "vehicle destruction");
                float lostAt = run.Distance;
                Tick(game, 10, Vector2.up, true);
                Check(run.Distance == lostAt && run.Shots == 0, "continued after defeat");

                game.Begin(Mode.Practice);
                Check(!game.InHighway && game.autoAttack && game.Enemies.Count == 4 && game.Boss &&
                      game.player.gameObject.activeSelf && game.pickup.gameObject.activeSelf,
                      "training reset or farm auto preference");
                setup.distance = 4;
                setup.impactDamage = 0;
                StartBaseline(game,setup);
                run = game.Highway;
                setup.distance = 0; // Live editor changes must not affect an existing run.
                Tick(game, 65, Vector2.zero);
                Check(run.Arrived && run.Distance == 4 && game.State == Mode.Won && run.Shots == 0,
                      "finite route or draft isolation");
                CheckPiercing(game, 2, 10000, 3);
                CheckPiercing(game, 0, 10000, 1);
                CheckPiercing(game, 2, 1, 0);
                var farm = FarmSettings.Load();
                farm.size = 0;
                game.StartFarm(farm, 707);
                Check(!game.InHighway && game.Field != null && game.Layout != null && game.Boss &&
                      game.Feet == game.Layout.Start && game.player.gameObject.activeSelf &&
                      game.pickup.gameObject.activeSelf, "farm transition");
                Debug.Log("[PlayCheck] Highway | steering, both shoulders, manual rounds, piercing, reload, auto hits, " +
                          "endless, damage, loss, arrival, restart, training and farm reset OK");
            }
            finally
            {
                game.Begin(Mode.Ready);
                game.autoAttack = prior;
            }
        }
    }
}
