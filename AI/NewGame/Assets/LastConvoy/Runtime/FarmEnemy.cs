using System;
using UnityEngine;

namespace LastConvoy
{
    /// The actor root is the ground contact. The atlas already includes the hound's jump.
    public sealed partial class FarmEnemy : MonoBehaviour
    {
        public ConvoyCelPlayer visual;
        [Tooltip("0 Trucker, 1 Scarecrow, 2 Hound, 3 Foreman")]
        [Range(0, 3)] public int kind;

        const float Px = 1f / 32f;
        const int Hound = 2, Foreman = 3;
        enum State { Approach, Attack, Stagger, Fall, Inactive }
        // Logical pixels per authored walk cycle, in prefab order. Gameplay
        // speed stays in the enemy profile and can change per variant.
        static readonly float[] StridePixels = { 25, 22, 33, 52 };

        public Vector2 Position => transform.position;
        public FarmField Field { get; set; }
        public bool Alive => Health > 0;
        public int Health { get; private set; }
        EnemySpec profile;
        public EnemySpec Spec => profile ??= EnemyCatalog.Current.Active(kind);
        public int MaxHealth => Spec.health;
        public bool Attacking => state == State.Attack;
        public float Radius => Spec.radius * Px;
        float Speed => Spec.speed * Px;
        float Reach => Spec.reach * Px;

        SpriteRenderer body;
        internal Transform Shadow { get; set; }
        EnemyWarning warning;
        State state = State.Inactive;
        float phase, pace, cooldown, flash, staggerGuard, attackTime;
        bool onRoad;
        bool facingLeft, contact, finished, lunged;
        Vector2 attackStart, target, velocity;
        Vector2 fallTravel;
        float fallLift, fallRoll;

        public void ResetActor(Vector2 position, bool left, int seed, EnemySpec spec=null, bool highway=false)
        {
            // Fresh spawns can select another profile on the same prefab.
            // Resetting a practice target in place keeps its assigned profile.
            var selected = spec ?? Spec;
            if (selected.kind != kind)
                throw new ArgumentException("Enemy profile does not match prefab: " + selected.id);
            profile = selected;
            onRoad = highway;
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
            pace = Mathf.Lerp(Spec.paceMin, Spec.paceMax, (float)rng.NextDouble());
            cooldown = Mathf.Lerp(Spec.firstDelayMin, Spec.firstDelayMax, (float)rng.NextDouble());
            flash = staggerGuard = attackTime = 0;
            contact = finished = lunged = false;
            velocity = Vector2.zero;
            state = State.Approach;
            facingLeft = left;
            Health = MaxHealth;
            body.color = Color.white;
            if (Shadow) Shadow.localScale = Vector3.one;
            visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            warning.Hide();
            Place(position, true);
            visual.Play("idle", left);
            visual.Tick((float)rng.NextDouble() * visual.Duration);
        }

        void OnContact() => contact = true;
        void OnFinish() => finished = true;

        void Place(Vector2 p, bool spawning = false)
        {
            // A pooled actor starts at a validated spawn, not at its previous
            // location. All subsequent displacement (including knockback) sweeps.
            if (!onRoad && Field == null) p = FarmMap.Clamp(p, true);
            else if (Field != null && !spawning)
            {
                Vector2 from = Position;
                p = Field.Move(from, p - from, Radius);
            }
            transform.position = p;
            body.sortingOrder = FarmMap.Order(Position);
        }

        public void Nudge(Vector2 delta)
        {
            if (state == State.Approach && Speed > 0) Place(Position + delta);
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
                fallTravel = impulse.normalized * (distance * Px * Spec.knockbackScale);
                fallLift = (homeRun ? 52 : blast ? 29 : 4) * Px;
                fallRoll = homeRun ? -100 * impulse.normalized.x : 0;
                visual.Play("fall", facingLeft);
                return;
            }

            // Attack armor protects the locked warning. A stagger guard only
            // prevents another hit reaction and still lets the actor take damage.
            if (Attacking && Spec.armoredAttack) return;
            velocity += impulse * Spec.knockbackScale;
            if (staggerGuard > 0) return;
            staggerGuard = Spec.staggerGuard;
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

            if (Attacking) Attack(dt, player, harm);
            else visual.Tick(dt);
            if (state == State.Fall)
            {
                float t = Mathf.Clamp01(visual.Seconds / visual.Duration);
                float arc = Mathf.Sin(t * Mathf.PI);
                Place(attackStart + fallTravel * (1 - Mathf.Pow(1 - t, 3)));
                visual.transform.SetLocalPositionAndRotation(Vector3.up * (arc * fallLift),
                    Quaternion.Euler(0, 0, arc * fallRoll));
                body.color = new Color(1, 1, 1, Mathf.Clamp01((1 - t) * 2.5f));
                if (Shadow) Shadow.localScale = Vector3.one * body.color.a;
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
            if (cooldown <= 0 && d < Reach &&
                (Field == null || Field.Clear(from, player, kind == Hound ? Radius : 0)))
            {
                state = State.Attack;
                velocity = Vector2.zero;
                attackStart = from;
                target = kind == Foreman ? from + dir * (Spec.slamOffset * Px)
                    : kind == Hound ? RushEndpoint(from, dir, Spec.rushDistance) : from;
                if (kind == Foreman && Field != null) target = Field.Clip(from, target);
                attackTime = 0;
                lunged = false;
                visual.Play("attack", facingLeft);
                return;
            }

            // A short-reach variant must still get inside its attack trigger.
            float range = Spec.hitRadius + (kind == Hound ? Spec.rushDistance : kind == Foreman ? Spec.slamOffset : 0);
            float stop = Mathf.Min(Radius + 10 * Px, Mathf.Min(Reach, range * Px) * .99f);
            float gap = d - stop;
            if (Field != null && Speed > 0 && !Field.Clear(from, player, Radius))
            {
                // A target can be in claw range on the other side of a fence.
                // Follow the detour without the open-ground lateral drift.
                var steering = Field.Steer(from, player, Radius);
                if (Mathf.Abs(steering.x) > .05f) facingLeft = steering.x < 0;
                Place(from + steering * (Speed * pace * dt));
            }
            else if (gap > 0 && Speed > 0)
            {
                var drift = Vector2.Perpendicular(dir) * (Spec.drift * Mathf.Sin(phase));
                Place(from + (dir + drift) * Mathf.Min(gap, Speed * pace * dt));
            }
            else if (gap < -Px && Speed > 0) Place(from + dir * gap * Mathf.Min(1, 22 * dt));

            float distance = (Position - from).magnitude;
            bool walking = distance > .00001f;
            visual.Play(walking ? "walk" : "idle", facingLeft, false);
            // Drive footfalls from actual travel, including detours and slowing to a stop.
            visual.Tick(walking ? Mathf.Min(dt * 2.8f, visual.Duration * distance / (StridePixels[kind] * Px)) : dt);
        }

        Vector2 RushEndpoint(Vector2 from, Vector2 dir, float distance)
        {
            if (Field != null) return Field.Clip(from, from + dir * (distance * Px), Radius);
            // Clip the warning and the actual dash together at the truck or yard edge.
            Vector2 end = from;
            int steps = Mathf.CeilToInt(distance / 4);
            for (int i = 1; i <= steps; ++i)
            {
                var p = from + dir * (Mathf.Min(distance, 4f * i) * Px);
                if ((FarmMap.Clamp(p, true) - p).sqrMagnitude > .000001f) break;
                end = p;
            }
            return end;
        }

        void Attack(float dt, Vector2 player, Action<int, Vector2> harm)
        {
            // Retime each side of the authored contact independently. A long
            // frame crossing both events is still sampled exactly once.
            float previous = attackTime;
            attackTime += dt;
            float age = attackTime - Spec.windup;
            if (Spec.windup == visual.ContactAt && Spec.windup + Spec.recovery == visual.Duration)
                visual.Tick(dt);
            else
            {
                float sample = age < 0
                    ? visual.ContactAt * (attackTime / Spec.windup)
                    : Mathf.Lerp(visual.ContactAt, visual.Duration, age / Spec.recovery);
                visual.Tick(sample - visual.Seconds);
            }
            if (age < 0 && !contact)
            {
                warning.Charge(attackStart, target, attackTime / Spec.windup, Spec.hitRadius);
                return;
            }
            if (contact)
            {
                warning.Hide();
                cooldown = Spec.cooldown;
                if (kind == Foreman)
                {
                    if (Spec.damage > 0 && EnemyWarning.OctagonDistance(player - target) <= Spec.hitRadius * Px &&
                        (Field == null || (Field.Clear(Position, player) && Field.Clear(target, player))))
                        harm?.Invoke(Spec.damage, target);
                }
                else if (kind != Hound && Spec.damage > 0 && (Position - player).magnitude <= Spec.hitRadius * Px &&
                         (Field == null || Field.Clear(Position, player)))
                    harm?.Invoke(Spec.damage, Position);
            }
            if (kind == Foreman) warning.Impact(target, age / .33f, Spec.hitRadius);
            if (kind != Hound || previous >= Spec.windup + Spec.rushDuration) return;

            // Sweep along the traversed segment so even a long frame cannot skip a bite.
            var start = Position;
            Place(Vector2.Lerp(attackStart, target, age / Spec.rushDuration));
            var segment = Position - start;
            float t = Vector2.Dot(player - start, segment) / Mathf.Max(.000001f, segment.sqrMagnitude);
            var closest = start + segment * Mathf.Clamp01(t);
            if (!lunged && Spec.damage > 0 && (player - closest).magnitude <= Spec.hitRadius * Px &&
                (Field == null || Field.Clear(closest, player)))
            {
                lunged = true;
                harm?.Invoke(Spec.damage, closest);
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
