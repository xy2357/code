using System.Collections.Generic;
using UnityEngine;

namespace LastConvoy
{
    // One immutable collision map per expedition. Bodies sweep their footprint
    // against the same ground rectangles used for aim, projectiles and navigation.
    public sealed class FarmField
    {
        const float BinSize = 6f, Skin = .002f, PlayerRadius = 11f/32;
        readonly float halfW, halfH;
        readonly int columns, rows;
        readonly List<Rect>[] bins;
        readonly Rect[] solids;
        readonly Dictionary<float, Flow> flows = new Dictionary<float, Flow>();

        public FarmField(FarmLayout map)
        {
            halfW = map.Width * .5f;
            halfH = map.Height * .5f;
            columns = Mathf.CeilToInt(map.Width / BinSize);
            rows = Mathf.CeilToInt(map.Height / BinSize);
            bins = new List<Rect>[columns * rows];
            solids = map.Blocks.ToArray();
            foreach (var b in solids)
            {
                int right = Col(b.x + b.width), top = Row(b.y + b.height);
                for (int y = Row(b.y); y <= top; y++)
                    for (int x = Col(b.x); x <= right; x++)
                        (bins[x + columns*y] ??= new List<Rect>()).Add(b);
            }
        }

        int Col(float x) => Mathf.Clamp((int)((x + halfW) / BinSize), 0, columns - 1);
        int Row(float y) => Mathf.Clamp((int)((y + halfH) / BinSize), 0, rows - 1);
        public bool Contains(Vector2 p) => Mathf.Abs(p.x) <= halfW && Mathf.Abs(p.y) <= halfH;

        static bool Slab(float start, float delta, float min, float max, out float enter, out float leave)
        {
            if (delta == 0)
            {
                enter = float.NegativeInfinity;
                leave = float.PositiveInfinity;
                return start >= min && start <= max;
            }
            enter = ((delta > 0 ? min : max) - start) / delta;
            leave = ((delta > 0 ? max : min) - start) / delta;
            return true;
        }

        // Parameter along [a,b]. Values > 1 mean no hit. Test map edges first,
        // then only the bins covered by the swept bounds, enlarged by radius.
        float Sweep(Vector2 a, Vector2 b, float radius, out bool hitX)
        {
            float w = halfW - radius, h = halfH - radius;
            hitX = false;
            if (Mathf.Abs(a.x) > w || Mathf.Abs(a.y) > h) return 0;
            Vector2 d = b - a;
            float first = 2;
            if (Mathf.Abs(b.x) > w)
            {
                first = ((d.x > 0 ? w : -w) - a.x) / d.x;
                hitX = true;
            }
            if (Mathf.Abs(b.y) > h)
            {
                float t = ((d.y > 0 ? h : -h) - a.y) / d.y;
                if (t < first) { first = t; hitX = false; }
            }
            int left = Col(Mathf.Min(a.x, b.x) - radius), right = Col(Mathf.Max(a.x, b.x) + radius);
            int bottom = Row(Mathf.Min(a.y, b.y) - radius), top = Row(Mathf.Max(a.y, b.y) + radius);
            for (int y = bottom; y <= top; y++)
            for (int x = left; x <= right; x++)
            {
                var bin = bins[x + columns*y];
                if (bin == null) continue;
                foreach (var box in bin)
                {
                    if (!Slab(a.x, d.x, box.x - radius, box.x + box.width + radius, out float tx, out float ex) ||
                        !Slab(a.y, d.y, box.y - radius, box.y + box.height + radius, out float ty, out float ey)) continue;
                    float entry = Mathf.Max(tx, ty), leave = Mathf.Min(ex, ey);
                    if (entry > leave || leave <= 0 || entry >= first) continue;
                    hitX = tx >= ty;
                    first = Mathf.Max(0, entry);
                }
            }
            return first;
        }

        public bool Clear(Vector2 a, Vector2 b, float radius = 0) => Sweep(a, b, radius, out _) > 1;

        public Vector2 Clip(Vector2 a, Vector2 b, float radius = 0)
        {
            float t = Sweep(a, b, radius, out _);
            if (t > 1) return b;
            if (t <= 0) return a;
            var delta = b - a;
            return a + delta * Mathf.Max(0, t - Skin / delta.magnitude);
        }

        public Vector2 Move(Vector2 from, Vector2 delta, float radius)
        {
            var end = from + delta;
            float t = Sweep(from, end, radius, out bool hitX);
            if (t > 1) return end;
            // Slide the remaining travel along the struck wall. Sweep again so
            // a dash into a corner cannot tunnel through the adjoining wall.
            float normalTravel = Mathf.Abs(hitX ? delta.x : delta.y);
            var contact = from + delta * Mathf.Max(0, t - Skin / Mathf.Max(normalTravel, Skin));
            if (hitX) end.x = contact.x;
            else end.y = contact.y;
            return Clip(contact, end, radius);
        }

        Flow Navigation(float radius)
        {
            float clearance = Mathf.Max(.25f, radius);
            if (!flows.TryGetValue(clearance, out var flow))
                flows.Add(clearance, flow = new Flow(this, clearance));
            return flow;
        }

        public bool Connected(Vector2 a, Vector2 b)
        {
            if (Clear(a, b, PlayerRadius)) return true;
            var flow = Navigation(PlayerRadius);
            return flow.Route(flow.Snap(a, PlayerRadius), flow.Snap(b, PlayerRadius));
        }

        public Vector2 Steer(Vector2 from, Vector2 player, float radius)
        {
            if (Clear(from, player, radius)) return (player - from).normalized;
            var flow = Navigation(radius);
            int start = flow.Snap(from, radius);
            // A larger enemy may approach a player hugging a wall without
            // assuming the player's exact position can fit its own footprint.
            int goal = flow.Snap(player, Mathf.Min(radius, PlayerRadius));
            if (!flow.Route(goal, start)) return (player - from).normalized;
            return (flow.LookAhead(start, from, radius) - from).normalized;
        }

        // Shared reverse flood per footprint. At most the explored part of a
        // previous search is cleared, and only when the target changes cells.
        // Four-connected links cannot skip a solid: 0.5 <= 2 * clearance.
        sealed class Flow
        {
            const float Step = .5f;
            readonly FarmField field;
            readonly int width, height;
            readonly Vector2 origin;
            readonly int[] parent, queue; // -1 solid, 0 unvisited, >0 next step
            int goal, read, count;

            public Flow(FarmField field, float clearance)
            {
                this.field = field;
                width = 3 + Mathf.Max(0, Mathf.FloorToInt(2 * (field.halfW - clearance) / Step));
                height = 3 + Mathf.Max(0, Mathf.FloorToInt(2 * (field.halfH - clearance) / Step));
                origin = new Vector2(1 - width, 1 - height) * (.5f * Step);
                parent = new int[width * height];
                queue = new int[parent.Length];
                // Block the rim so the flood doesn't need row or column checks.
                for (int x = 0; x < width; x++) parent[x] = parent[x + (height-1)*width] = -1;
                for (int y = 0; y < height; y++) parent[y*width] = parent[(y+1)*width-1] = -1;
                foreach (var b in field.solids)
                {
                    int left = Mathf.Max(1, Mathf.CeilToInt((b.x - clearance - origin.x) / Step));
                    int right = Mathf.Min(width-2, Mathf.FloorToInt((b.x + b.width + clearance - origin.x) / Step));
                    int low = Mathf.Max(1, Mathf.CeilToInt((b.y - clearance - origin.y) / Step));
                    int high = Mathf.Min(height-2, Mathf.FloorToInt((b.y + b.height + clearance - origin.y) / Step));
                    for (int y = low; y <= high; y++)
                        for (int x = left; x <= right; x++) parent[y*width+x] = -1;
                }
            }

            Vector2 Center(int i) => origin + new Vector2(i % width, i / width) * Step;

            public int Snap(Vector2 p, float radius)
            {
                int x = Mathf.Clamp(Mathf.RoundToInt((p.x - origin.x) / Step), 1, width-2);
                int y = Mathf.Clamp(Mathf.RoundToInt((p.y - origin.y) / Step), 1, height-2);
                int nearest = y*width+x;
                if (parent[nearest] >= 0 && field.Clear(p, Center(nearest), radius)) return nearest;
                // At a corner, choose only visible neighbors on this side.
                int result = 0;
                float best = float.MaxValue;
                for (int v = Mathf.Max(1,y-2); v <= Mathf.Min(height-2,y+2); v++)
                for (int u = Mathf.Max(1,x-2); u <= Mathf.Min(width-2,x+2); u++)
                {
                    int index = v*width+u;
                    if (parent[index] < 0) continue;
                    var center = Center(index);
                    float d = (p - center).sqrMagnitude;
                    if (d >= best || !field.Clear(p, center, radius)) continue;
                    best = d;
                    result = index;
                }
                return result;
            }

            void Visit(int cell, int via)
            {
                if (parent[cell] != 0) return;
                queue[count++] = cell;
                parent[cell] = via;
            }

            public bool Route(int destination, int start)
            {
                if (destination == 0 || start == 0) return false;
                if (destination != goal)
                {
                    for (int i = 0; i < count; i++) parent[queue[i]] = 0;
                    count = read = 0;
                    goal = destination;
                    Visit(goal, goal);
                }
                while (parent[start] == 0 && read < count)
                {
                    int at = queue[read++];
                    Visit(at-1, at);
                    Visit(at+1, at);
                    Visit(at-width, at);
                    Visit(at+width, at);
                }
                return parent[start] > 0;
            }

            public Vector2 LookAhead(int start, Vector2 from, float radius)
            {
                Vector2 steer = Center(start);
                int at = start;
                for (int i = 0; i < 8 && at != goal; i++)
                {
                    at = parent[at];
                    var next = Center(at);
                    if (!field.Clear(from, next, radius)) break;
                    steer = next;
                }
                return steer;
            }
        }
    }
}
