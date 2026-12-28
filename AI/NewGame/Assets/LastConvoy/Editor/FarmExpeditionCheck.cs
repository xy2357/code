using System;
using System.Linq;
using UnityEngine;
using Mode = LastConvoy.FarmMission.Mode;

namespace LastConvoy.Editor
{
    // FarmPlayCheck runs all checks in one editor tick. Generate seed samples as
    // data only, so only one farm's worth of scene objects await deferred Destroy.
    public static class FarmExpeditionCheck
    {
        const float Dt = 1f / 60;
        const int Seed = 707;

        static void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("[Farm] " + label);
        }

        static bool SameTerrain(FarmLayout a, FarmLayout b)
        {
            if (a.Width != b.Width || a.Height != b.Height || !a.Blocks.SequenceEqual(b.Blocks) ||
                a.Roads.Count != b.Roads.Count) return false;
            for (int i = 0; i < a.Roads.Count; i++)
                if (!a.Roads[i].SequenceEqual(b.Roads[i])) return false;
            return true;
        }

        static void CheckLayout(FarmScale scale, FarmLayout map)
        {
            string id = $"{scale.columns}x{scale.rows}, seed {map.Seed}";
            Check(map.Width == scale.columns * 36 && map.Height == scale.rows * 28, "dimensions / " + id);
            Check(map.Roads.Count > 0 && map.Blocks.Count > 0 && map.Groups.Count == scale.groups &&
                  map.Caches.Count == scale.caches, "missing road, obstacle, pack or cache / " + id);
            var field = new FarmField(map);
            void Reachable(Vector2 point, string kind)
            {
                Check(field.Contains(point) && field.Clear(point, point, 11 * FarmMap.Px) &&
                      field.Connected(map.Start, point), $"blocked {kind} at {point} / {id}");
            }
            Reachable(map.Start, "spawn");
            Reachable(map.Exit, "extraction");
            Reachable(map.Boss, "boss");
            foreach (var p in map.Caches) Reachable(p, "cache");
            foreach (var p in map.Groups)
            {
                Check((p - map.Start).sqrMagnitude >= 14 * 14, "unsafe pack at spawn / " + id);
                Reachable(p, "pack");
            }
        }

        static void CheckSeeds(FarmSettings settings)
        {
            foreach (var scale in settings.scales)
            {
                var map = FarmLayout.Generate(scale, Seed);
                var replay = FarmLayout.Generate(scale, Seed);
                var next = FarmLayout.Generate(scale, Seed + 1);
                Check(SameTerrain(map, replay) && map.Start == replay.Start && map.Boss == replay.Boss &&
                      map.Groups.SequenceEqual(replay.Groups) && map.Caches.SequenceEqual(replay.Caches),
                      "seed replay changed");
                Check(!SameTerrain(map, next), "new seed kept the same terrain");
                CheckLayout(scale, map);
                CheckLayout(scale, next);
            }
        }

        static void CheckTruck(FarmMission game)
        {
            var field = game.Field;
            var truck = game.Layout.Truck;
            var origin = truck + Vector2.up * 2.5f;
            var goal = truck - Vector2.up * 2.5f;
            var impact = field.Clip(origin, goal);
            Check(!field.Clear(origin, goal) && impact.y > truck.y && impact.y < origin.y,
                  "shot missed the truck footprint");
            game.player.position = origin;
            for (int i = 0; i < 45; ++i)
                game.Step(Dt, Vector2.down, goal, false, i == 0);
            Check(game.Feet.y < origin.y && game.Feet.y >= impact.y + 10 * FarmMap.Px,
                  "roll or walk crossed the truck");

            // Exercise the same steering and radius used for a pursuing walker.
            const float radius = 8 * FarmMap.Px;
            var p = origin;
            for (int i = 0; i < 200 && !field.Clear(p, goal, radius); i++)
            {
                Vector2 step = field.Steer(p, goal, radius) * .08f;
                var next = field.Move(p, step, radius);
                Check(field.Clear(p, next), "steering cut through cover");
                p = next;
            }
            Check(field.Clear(p, goal, radius), "pursuit could not round the truck");
        }

        public static void Verify(FarmMission game)
        {
            var settings = FarmSettings.Load();
            CheckSeeds(settings);
            settings.size = 1;
            settings.lockSeed = true;
            settings.seed = Seed;
            var camera = game.lens;
            var original = camera.transform.position;
            bool auto = game.autoAttack;
            void Tick() => game.Step(Dt, Vector2.zero, game.Feet + Vector2.right, false, false);
            void Visit(Vector2 point)
            {
                game.player.position = point;
                Tick();
                var view = camera.WorldToViewportPoint(game.Feet);
                Check(view.x > 0 && view.x < 1 && view.y > 0 && view.y < 1 &&
                      camera.orthographic && camera.orthographicSize == 11.25f, "follow camera / " + point);
            }

            try
            {
                game.autoAttack = false;
                game.StartFarm(settings, settings.RollSeed());
                var map = game.Layout;
                Check(map != null && map.Seed == Seed && game.Field != null && game.Field == game.weapons.Field &&
                      game.State == Mode.Hunt && game.Feet == map.Start && game.Boss && game.Boss.Alive &&
                      game.Boss.Field == game.Field && game.Boss.Position == map.Boss, "initial mission");
                Visit(map.Exit);
                Check(game.State == Mode.Hunt && game.OpenedCaches == 0, "early extraction");
                var startView = camera.transform.position;
                CheckTruck(game);
                Visit(map.Caches[0]);
                Tick();
                Check(game.OpenedCaches == 1, "cache unopened or counted twice");
                Visit(game.Boss.Position);
                Check(game.State == Mode.Boss && game.Kills == 0 &&
                      Vector3.Distance(camera.transform.position, startView) > 20, "boss discovery or camera");
                // Isolate mission progression from weapon balance. Damage still
                // goes through the actor's normal fall, loot and pickup handlers.
                game.player.position = game.Boss.Position;
                game.Boss.Damage(game.Boss.Health, Vector2.zero);
                Tick();
                Check(game.State == Mode.Collect && game.Kills == 1, "chip missing or auto-consumed");
                for (int i = 0; i < 60 && game.State == Mode.Collect; i++) Tick();
                Check(game.State == Mode.Exit, "chip not collected");
                Visit(map.Exit);
                Check(game.State == Mode.Won, "extraction failed");
                game.Begin(Mode.Practice);
                Check(game.Layout == null && game.Field == null && game.weapons.Field == null &&
                      game.Enemies.Count == 4 && game.Enemies.All(e => e.Field == null) &&
                      game.Feet == FarmMap.At(551, 421) && camera.transform.position == original,
                      "farm state leaked into training");
                Debug.Log("[PlayCheck] Farm | 3 sizes, seeds 707/708, replay, objectives, truck collision, " +
                          "steering, camera, cache, boss, chip, extraction and training reset OK");
            }
            finally
            {
                game.Begin(Mode.Ready);
                game.autoAttack = auto;
            }
        }
    }
}
