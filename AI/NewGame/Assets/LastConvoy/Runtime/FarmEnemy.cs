using System;
using UnityEngine;

namespace LastConvoy
{
    /// The actor root is the ground contact. The atlas already includes the hound's jump.
    public sealed class FarmEnemy : MonoBehaviour
    {
        public ConvoyCelPlayer visual;
        [Tooltip("0 Trucker, 1 Scarecrow, 2 Hound, 3 Foreman")]
        [Range(0, 3)] public int kind;

        const float Px = 1f / 32f;
        const float RushDuration = .275f;
        const int Hound = 2, Foreman = 3;
        enum State { Approach, Attack, Stagger, Fall, Inactive }

        public Vector2 Position => transform.position;
        public bool Alive => Health > 0;
        public int Health { get; private set; }
        public int MaxHealth => kind == Foreman ? 805 : kind == Hound ? 39 : 32;
        public bool Attacking => state == State.Attack;
        public float Radius => (kind == Foreman ? 18 : kind == Hound ? 10 : 8) * Px;
        float Speed => (kind == Foreman ? 42 : kind == Hound ? 61 : 22.5f) * Px;
        float Reach => (kind == Foreman ? 74 : kind == Hound ? 132 : 23) * Px;

        SpriteRenderer body;
        EnemyWarning warning;
        State state = State.Inactive;
        float phase, pace, cooldown, flash, staggerGuard;
        bool facingLeft, contact, finished, lunged;
        Vector2 attackStart, target, velocity;
        Vector2 fallTravel;
        float fallLift, fallRoll;

        public void ResetActor(Vector2 position, bool left, int seed)
        {
            gameObject.SetActive(true);
            if (!body)
            {
                visual.Prepare();
                visual.Manual = true;
                visual.Contact += OnContact;
                visual.Finished += OnFinish;
                body = visual.GetComponent<SpriteRenderer>();
                warning = new EnemyWarning(transform, kind);
            }
            var rng = new System.Random(seed);
            phase = (float)rng.NextDouble() * 2 * Mathf.PI;
            pace = Mathf.Lerp(.87f, 1.15f, (float)rng.NextDouble());
            cooldown = Mathf.Lerp(.45f, 1.58f, (float)rng.NextDouble());
            flash = staggerGuard = 0;
            velocity = Vector2.zero;
            state = State.Approach;
            facingLeft = left;
            Health = MaxHealth;
            body.color = Color.white;
            visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            warning.Hide();
            Place(position);
            visual.Play("idle", left);
            visual.Tick((float)rng.NextDouble() * visual.Duration);
        }

        void OnContact() => contact = true;
        void OnFinish() => finished = true;

        void Place(Vector2 p)
        {
            transform.position = FarmMap.Clamp(p, true);
            body.sortingOrder = FarmMap.Order(Position);
        }

        public void Nudge(Vector2 delta)
        {
            if (state == State.Approach) Place(Position + delta);
        }

        public void Damage(int amount, Vector2 impulse)
        {
            if (!Alive || amount <= 0) return;
            Health = Mathf.Max(0, Health - amount);
            flash = .087f;
            if (!Alive)
            {
                warning.Hide();
                state = State.Fall;
                velocity = Vector2.zero;
                attackStart = Position;
                float force = impulse.magnitude / Px;
                bool homeRun = force > 400, blast = force > 180;
                float distance = kind == Foreman ? 6 : homeRun ? 121 : blast ? 57 : 13;
                fallTravel = impulse.normalized * (distance * Px);
                fallLift = (homeRun ? 52 : blast ? 29 : 4) * Px;
                fallRoll = homeRun ? -100 * impulse.normalized.x : 0;
                visual.Play("fall", facingLeft);
                return;
            }

            // A light hit must not displace a committed warning or stun-lock the boss.
            if (Attacking && kind == Foreman) return;
            velocity += impulse;
            if (kind == Foreman && staggerGuard > 0) return;
            staggerGuard = 1.5f;
            warning.Hide();
            state = State.Stagger;
            visual.Play("hit", facingLeft);
        }

        public void Tick(float dt, Vector2 player, Action<int, Vector2> harm, bool stationary=false)
        {
            if (state == State.Inactive || dt <= 0) return;
            cooldown -= dt;
            staggerGuard -= dt;
            flash -= dt;
            phase += 1.5f * dt;
            contact = finished = false;
            body.color = Color.Lerp(Color.white, new Color(1, .55f, .38f), flash / .087f);
            if(stationary) velocity=Vector2.zero;
            if (velocity.sqrMagnitude > .0001f)
            {
                // Damping in the original prototype is 0.84 per 60 Hz tick.
                const float drag = 10.46f;
                float damping = Mathf.Exp(-drag * dt);
                Place(Position + velocity * ((1 - damping) / drag));
                velocity *= damping;
            }
            if (state == State.Approach)
            {
                if(stationary) { visual.Tick(dt); return; }
                Approach(dt, player);
                if (!Attacking) return;
            }

            float previous = visual.Seconds;
            visual.Tick(dt);
            if (Attacking) Attack(previous, player, harm);
            if (state == State.Fall)
            {
                float t = Mathf.Clamp01(visual.Seconds / visual.Duration);
                float arc = Mathf.Sin(t * Mathf.PI);
                Place(attackStart + fallTravel * (1 - Mathf.Pow(1 - t, 3)));
                visual.transform.SetLocalPositionAndRotation(Vector3.up * (arc * fallLift),
                    Quaternion.Euler(0, 0, arc * fallRoll));
                body.color = new Color(1, 1, 1, Mathf.Clamp01((1 - t) * 2.5f));
                if (finished)
                {
                    state = State.Inactive;
                    gameObject.SetActive(false);
                }
            }
            else if (finished)
            {
                warning.Hide();
                state = State.Approach;
                visual.Play("idle", facingLeft);
            }
        }

        void Approach(float dt, Vector2 player)
        {
            Vector2 from = Position;
            Vector2 delta = player - from;
            float d = delta.magnitude;
            if (Mathf.Abs(delta.x) > Px) facingLeft = delta.x < 0;
            Vector2 dir = d > .0001f ? delta / d : facingLeft ? Vector2.left : Vector2.right;
            if (cooldown <= 0 && d < Reach)
            {
                state = State.Attack;
                velocity = Vector2.zero;
                attackStart = from;
                target = kind == Foreman ? from + dir * (27 * Px)
                    : kind == Hound ? RushEndpoint(from, dir) : from;
                lunged = false;
                visual.Play("attack", facingLeft);
                return;
            }

            float gap = d - Radius - 10 * Px;
            if (gap > 0)
            {
                var drift = Vector2.Perpendicular(dir) * (.21f * Mathf.Sin(phase));
                Place(from + (dir + drift) * Mathf.Min(gap, Speed * pace * dt));
            }
            else if (gap < -Px) Place(from + dir * gap * Mathf.Min(1, 22 * dt));

            float distance = (Position - from).magnitude;
            bool walking = distance > .00001f;
            visual.Play(walking ? "walk" : "idle", facingLeft, false);
            // Exported walk durations encode the different strides of the two walkers.
            visual.Tick(walking ? distance / Speed : dt);
        }

        static Vector2 RushEndpoint(Vector2 from, Vector2 dir)
        {
            // Clip the warning and the actual dash together at the truck or yard edge.
            Vector2 end = from;
            for (int i = 1; i <= 35; ++i)
            {
                var p = from + dir * (4 * i * Px);
                if ((FarmMap.Clamp(p, true) - p).sqrMagnitude > .000001f) break;
                end = p;
            }
            return end;
        }

        void Attack(float previous, Vector2 player, Action<int, Vector2> harm)
        {
            float age = visual.Seconds - visual.ContactAt;
            if (age < 0)
            {
                warning.Charge(attackStart, target, visual.Seconds / visual.ContactAt);
                return;
            }
            if (contact)
            {
                warning.Hide();
                cooldown = kind == Foreman ? 2.16f : kind == Hound ? 2.4f : 1.15f;
                if (kind == Foreman)
                {
                    if (EnemyWarning.OctagonDistance(player - target) <= EnemyWarning.SlamRadius)
                        harm?.Invoke(27, target);
                }
                else if (kind != Hound && (Position - player).magnitude <= 26 * Px)
                    harm?.Invoke(8, Position);
            }
            if (kind == Foreman) warning.Impact(target, age / .33f);
            if (kind != Hound || previous >= visual.ContactAt + RushDuration) return;

            // Sweep along the traversed segment so even a long frame cannot skip a bite.
            var start = Position;
            Place(Vector2.Lerp(attackStart, target, age / RushDuration));
            var segment = Position - start;
            float t = Vector2.Dot(player - start, segment) / Mathf.Max(.000001f, segment.sqrMagnitude);
            var closest = start + segment * Mathf.Clamp01(t);
            if (!lunged && (player - closest).magnitude <= 21 * Px)
            {
                lunged = true;
                harm?.Invoke(14, closest);
            }
        }

        void OnDestroy()
        {
            if (visual)
            {
                visual.Contact -= OnContact;
                visual.Finished -= OnFinish;
            }
            warning?.Release();
        }
    }
}
