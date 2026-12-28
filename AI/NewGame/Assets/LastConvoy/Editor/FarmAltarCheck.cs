using System;
using System.Linq;
using UnityEngine;
using Mode = LastConvoy.FarmMission.Mode;

namespace LastConvoy.Editor
{
    public static class FarmAltarCheck
    {
        const int Seed = 707;
        const float Dt = 1f / 60;
        static Vector2 Stand(Vector2 center) => center + Vector2.down * 1.55f;

        static void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("[Altar] " + label);
        }

        static void CheckWaveLimits()
        {
            var rules = new AltarSettings();
            Check(rules.waves == 4, "default wave count");
            foreach (int value in new[] { 0, 1, 99, 100 })
            {
                rules.waves = value;
                bool valid = true;
                try { rules.Validate(); }
                catch (System.IO.InvalidDataException) { valid = false; }
                Check(valid == (value == 1 || value == 99), "wave count validation " + value);
            }
        }

        static void CheckLayout(FarmSettings settings)
        {
            foreach (var scale in settings.scales)
            {
                var map = FarmLayout.Generate(scale, Seed);
                Check(map.Altars.Count == scale.altars &&
                      map.Altars.SequenceEqual(FarmLayout.Generate(scale, Seed).Altars), "placement or seed replay");
                var field = new FarmField(map);
                foreach (var center in map.Altars)
                {
                    var stand = Stand(center);
                    Check(!field.Clear(center, center) && field.Clear(stand, stand, 11 * FarmMap.Px) &&
                          field.Connected(map.Start, stand), "missing footprint or unreachable ring at " + center);
                    Check(Vector2.Distance(map.Start, center) > scale.altar.radius &&
                          Vector2.Distance(map.Exit, center) > scale.altar.radius, "altar at spawn or extraction");
                }
            }
            var empty = new FarmScale { columns = 3, rows = 3, groups = 1, caches = 1, minPack = 2, maxPack = 2 };
            Check(FarmLayout.Generate(empty, Seed).Altars.Count == 0, "zero altar count ignored");
        }

        public static void Verify(FarmMission game)
        {
            CheckWaveLimits();
            var settings = FarmSettings.Load();
            CheckLayout(settings);
            // A small in-memory fixture keeps the timing checks independent of designer tuning.
            settings.size = 0;
            var scale = settings.scales[0] = new FarmScale {
                columns = 5, rows = 4, groups = 1, minPack = 2, maxPack = 2, caches = 1, altars = 1,
                altar = new AltarSettings { radius = 3, holdSeconds = 1, interval = .8f, batch = 2,
                                           aliveCap = 3, waves = 3, resetOnLeave = true }
            };
            void Tick(int frames)
            {
                for (int i = 0; i < frames; i++)
                    game.Step(Dt, Vector2.zero, game.Feet + Vector2.right, false, false);
            }
            bool auto = game.autoAttack;
            try
            {
                game.autoAttack = false;
                game.StartFarm(settings, Seed);
                Check(game.Altars.Count == 1, "missing runtime altar");
                var altar = game.Altars[0];
                Check(altar.Center == game.Layout.Altars[0] && !altar.Active && altar.Spawned == 0, "initial state");
                Check(altar.WaveLimit == 3 && altar.WavesSpawned == 0 &&
                      !altar.SpawningFinished && !altar.Completed, "initial wave state");
                game.player.position = Stand(altar.Center);
                Tick(30);
                Check(!altar.Active && Mathf.Abs(altar.Progress - .5f) < .02f, "half hold");
                game.SetDressing(true);
                float paused = altar.Progress;
                Tick(60);
                Check(altar.Progress == paused && !altar.Active, "hold advanced while paused");
                game.SetDressing(false);
                game.player.position = game.Layout.Start;
                Tick(1);
                Check(altar.Progress == 0 && !altar.Active, "leaving did not reset the hold");
                game.player.position = Stand(altar.Center);
                Tick(57);
                Check(!altar.Active && altar.Spawned == 0, "activated early");
                Tick(5);
                Check(altar.Active && altar.Spawned == 0 && altar.WavesSpawned == 0, "activation or initial warning");
                Tick(25);
                Check(altar.Spawned == 2 && altar.AliveCount == 2 && altar.WavesSpawned == 1, "first wave");
                foreach (var enemy in altar.Members)
                    Check(enemy.Alive && enemy != game.Boss && game.Enemies.Contains(enemy) &&
                          game.Field.Clear(enemy.Position, enemy.Position, enemy.Radius), "invalid enemy spawn");

                game.player.position = game.Layout.Start;
                Tick(49);
                Check(altar.Active && altar.Spawned == 3 && altar.AliveCount == 3 &&
                      altar.WavesSpawned == 2, "outside ring or partial wave");
                game.player.position = Stand(altar.Center);
                Tick(100);
                Check(altar.Active && altar.Spawned == 3 && altar.AliveCount == 3 &&
                      altar.WavesSpawned == 2 && !altar.SpawningFinished, "retrigger or cap consumed a wave");
                var victim = altar.Members.First(e => e.Alive);
                victim.Damage(victim.Health, Vector2.zero);
                game.player.position = game.Layout.Start;
                Tick(100);
                Check(altar.Spawned == 4 && altar.AliveCount == 3 && game.Kills == 1, "no replenishment after kill");
                Check(altar.WavesSpawned == 3 && altar.SpawningFinished &&
                      altar.Active && !altar.Completed, "last spawn ended the fight too early");

                // Leave a single survivor for two intervals. Free slots must stay empty
                // after the last wave, even while the encounter is still in progress.
                foreach (var enemy in altar.Members.Take(2).ToArray())
                    enemy.Damage(enemy.Health, Vector2.zero);
                Tick(100);
                Check(altar.Active && !altar.Completed && altar.AliveCount == 1 &&
                      altar.Spawned == 4 && altar.WavesSpawned == 3, "resupply after last wave");
                var last = altar.Members.Single();
                last.Damage(last.Health, Vector2.zero);
                Tick(2);
                Check(altar.Completed && !altar.Active && altar.SpawningFinished && altar.AliveCount == 0 &&
                      game.Kills == 4 && game.Boss.Alive && game.State == Mode.Hunt, "independent altar completion");
                game.player.position = Stand(altar.Center);
                Tick(165);
                Check(altar.Completed && !altar.Active && altar.Spawned == 4 &&
                      altar.WavesSpawned == 3 && altar.AliveCount == 0, "completed altar reactivated");

                // Re-enter with the other leave policy and check that neither the timer nor the
                // previous wave survives starting a new expedition with the same seed.
                scale.altar.resetOnLeave = false;
                game.StartFarm(settings, Seed);
                var resumed = game.Altars.Single();
                Check(resumed.Center == altar.Center && !resumed.Active && resumed.Progress == 0 &&
                      resumed.Spawned == 0 && resumed.AliveCount == 0 && resumed.WavesSpawned == 0 &&
                      !resumed.SpawningFinished && !resumed.Completed, "state leaked between runs");
                game.player.position = Stand(resumed.Center);
                Tick(30);
                game.player.position = game.Layout.Start;
                Tick(65);
                Check(!resumed.Active && Mathf.Abs(resumed.Progress - .5f) < .02f, "hold did not pause outside");
                game.player.position = Stand(resumed.Center);
                Tick(32);
                Check(resumed.Active, "hold did not resume");
                game.player.position = game.Boss.Position;
                game.Boss.Damage(game.Boss.Health, Vector2.zero);
                Tick(50);
                game.player.position = game.Layout.Exit;
                Tick(1);
                Check(game.State == Mode.Won && resumed.Spawned == 2, "altar interrupted extraction");
                Tick(100);
                Check(resumed.Spawned == 2, "waves continued after extraction");

                // The first successful wave can itself be the last.
                scale.altar.waves = 1;
                game.StartFarm(settings, Seed);
                var single = game.Altars.Single();
                game.player.position = Stand(single.Center);
                Tick(61);
                Check(single.Active && single.WaveLimit == 1 && !single.SpawningFinished &&
                      single.WavesSpawned == 0 && !single.Completed, "single wave consumed during warning");
                Tick(90);
                Check(single.SpawningFinished && single.Active && !single.Completed &&
                      single.WavesSpawned == 1 && single.Spawned == 2, "single-wave limit ignored");
                foreach (var enemy in single.Members)
                    enemy.Damage(enemy.Health, Vector2.zero);
                Tick(100);
                Check(single.Completed && !single.Active && single.AliveCount == 0 &&
                      single.Spawned == 2 && single.WavesSpawned == 1, "single-wave cleanup or retrigger");
                game.Begin(Mode.Practice);
                Tick(60);
                Check(game.Altars.Count == 0 && game.Enemies.Count == 4, "altar leaked into practice");
                Debug.Log("[PlayCheck] Altar | replay, reachability, hold, pause, leave policies, warning, " +
                          "wave limits, cap, partial waves, replenishment, final clear, no retrigger, " +
                          "single wave, restart, extraction and practice reset OK");
            }
            finally
            {
                game.Begin(Mode.Ready);
                game.autoAttack = auto;
            }
        }
    }
}
