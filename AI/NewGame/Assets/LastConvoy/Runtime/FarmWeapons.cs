using System.Collections.Generic;
using UnityEngine;

namespace LastConvoy
{
    // Tick chooses the pose. Fire runs after the rig has sampled that pose, so
    // every trail starts at the actual socket, including the first shot after a turn.
    public sealed partial class FarmWeapons : MonoBehaviour
    {
        public FarmField Field { get; set; }
        public Vector2 Aim { get; private set; } = Vector2.right;
        public float ShotAge { get; private set; } = 10f;
        public int LastHand { get; private set; } = -1;
        public int BatFrame => strike != null && equipped.family == WeaponFamily.Bat ? strike.start + sample : -1;
        public bool BatHit => BatFrame >= 0 && hit;
        public bool HitStop { get; private set; }
        public Vector2 Step { get; private set; }
        public float MoveFactor { get; private set; } = 1f;
        public int Combo => strike == null ? 0 : stroke + 1;
        public int Capacity => equipped?.capacity ?? 0;
        public int Ammo => Capacity == 0 ? 0 : magazines[equipped.pool];
        public int BulletsInFlight => bullets.Count;
        public float ReloadProgress => reload > 0 ? Mathf.Max(.001f, 1f - reload / equipped.reload) : 0f;
        public bool Chain { get; set; }
        public event System.Action<ActionCue> Cue;

        // The rig may sample this state any number of times while changing
        // clothing. Only the combat clock below commits shots or contacts.
        public ActionPose Pose => new ActionPose {
            weapon = equipped, rightAim = Aim, leftAim = offAim,
            rightAge = rightAge, leftAge = leftAge, reloadProgress = ReloadProgress,
            charging = charging, charge = charge,
            swinging = strike != null, impact = hit, strike = strike,
            swing = strike == null ? 0 : sample / (float)Mathf.Max(1, strike.length - 1)
        };

        const float Pixel = 1f / 32f;
        // Terrain colliders live at foot level. Project the visual flight
        // segment down by the shooter's shoulder height for each sweep.
        static readonly Vector2 Lift = Vector2.up * (17 * Pixel);
        readonly Dictionary<int,int> magazines = new Dictionary<int,int>();
        // Keep the firing interval with its ammo pool, even while holstered.
        readonly Dictionary<int,double> nextShot = new Dictionary<int,double>();
        readonly List<FarmEnemy> struck = new List<FarmEnemy>(32);
        readonly List<Shell> shells = new List<Shell>(4);
        readonly List<Bullet> bullets = new List<Bullet>(64);
        List<FarmEnemy> foes;
        FarmWeaponFx fx;
        internal FarmWeaponFx Effects => fx;
        WeaponSpec equipped;
        StrikeSpec strike;
        Vector2 destination, offDestination, offAim;
        double weaponTime, readyAt;
        float reload, frames, comboWindow, charge, rightAge, leftAge;
        int stroke, sample, volley;
        bool pending, manualAim, tested, hit, charging, manualCharge, waitForRelease;

        struct Shell
        {
            public WeaponSpec source;
            public Vector2 start, end, direction;
            public float age, duration, height;
            public bool charged;
        }

        internal struct ShotPattern
        {
            public int extra,pierce;
            public float spread,rate,damage;
            public CircuitCombat circuit;
            public CircuitNode skill;
        }
        internal ShotPattern pattern;
        CircuitAttack chop;
        CircuitNode chargingSkill;
        public int ShotsFired { get; private set; }

        struct Bullet
        {
            public CircuitAttack attack;
            public MachineVolley volley;
            public CircuitCombat machine;
            public int pierce;
            public List<FarmEnemy> passed;
            public WeaponSpec source;
            public Vector2 shoulder, nearEnd, muzzle, direction;
            public float traveled, speed, age;
            public int damage, hand, chainId;
        }

        static readonly float[] weightTransfer = { .13f, .24f, .38f, .25f };

        void Awake()
        {
            fx = new FarmWeaponFx(gameObject.layer);
            ResetWeapons();
        }

        public void ResetWeapons()
        {
            var rig = GetComponentInChildren<ConvoyLayerPreview>();
            fx?.Clear();
            shells.Clear();
            bullets.Clear();
            volley = ShotsFired = 0;
            pattern = default;
            struck.Clear();
            magazines.Clear();
            nextShot.Clear();
            weaponTime = 0;
            var entries = ConvoyLibrary.Gear.weapons;
            foreach (var item in entries)
                if (!item.Melee) magazines[item.pool] = item.capacity;
            Chain = false;
            Aim = Vector2.right;
            Equip(rig ? rig.Equipped : null);
        }

        void Equip(WeaponSpec next, float delay = 0)
        {
            equipped = next;
            readyAt = weaponTime + delay;
            if (next != null && !next.Melee && nextShot.TryGetValue(next.pool, out var due) && due > readyAt)
                readyAt = due;
            pending = waitForRelease = false;
            reload = 0;
            LastHand = -1;
            ShotAge = rightAge = leftAge = 10f;
            offAim = Aim;
            CancelSwing();
        }

        void CancelSwing()
        {
            chop=null;
            chargingSkill=null;
            fx?.HideWindup();
            stroke = sample = 0;
            frames = comboWindow = charge = 0;
            strike = null;
            charging = manualCharge = hit = HitStop = tested = false;
            MoveFactor = 1;
            Step = Vector2.zero;
        }

        // Losing gameplay input is not a release. A swing already committed
        // or an automatic windup should survive a pause unchanged.
        public void CancelManualCharge()
        {
            if (manualCharge && charging) CancelSwing();
        }

        public void Reload()
        {
            if (Ammo >= Capacity || reload > 0) return;
            reload = equipped.reload;
            Cue?.Invoke(new ActionCue(CueType.Reload, equipped.id, transform.position));
        }

        public void Tick(float dt, ConvoyLayerPreview rig, Vector2 player, Vector2 aim,
                         bool trigger, bool dodge, bool manual, Vector2 target, List<FarmEnemy> enemies)
        {
            foes = enemies;
            pending = false;
            Step = Vector2.zero;
            var next = rig.Equipped;
            if (next != equipped) Equip(next, equipped == null ? 0 : .09f);
            // On button release the mission may immediately select an auto
            // target. Lock a manual chop to the last direction actually held.
            if (strike == null && !(manualCharge && !manual) && aim.sqrMagnitude > .0001f)
                Aim = aim.normalized;
            if (dt <= 0 && LastHand < 0) offAim = Aim;
            if (dt <= 0) return;

            fx.BeginFrame(dt);
            AdvanceShells(dt);
            AdvanceBullets(dt);
            ShotAge += dt;
            leftAge += dt;
            rightAge += dt;
            weaponTime += dt;
            if (equipped.Melee)
            {
                if (!manual) waitForRelease = false;
                if (dodge)
                {
                    waitForRelease = manual && equipped.family == WeaponFamily.Axe;
                    CancelSwing();
                }
                else if (!waitForRelease) SwingTick(dt, player, aim, trigger, manual, target);
            }
            else
            {
                if (reload > 0)
                {
                    reload -= dt;
                    if (reload <= 0) magazines[equipped.pool] = Capacity;
                }
                if (Ammo == 0) Reload();
                destination = offDestination = target;
                offAim = Aim;
                manualAim = manual;
                if (equipped.family == WeaponFamily.Dual && trigger && !manual)
                    AcquireOffHand(player);
                pending = trigger && !dodge && weaponTime >= readyAt && reload <= 0 && Ammo > 0;
            }
            fx.EndFrame();
        }

        // Right hand follows the mission's primary target. The other hand can
        // track a threat behind the player, falling back to the same target.
        void AcquireOffHand(Vector2 player)
        {
            float best = Field == null ? float.MaxValue : 490 * 490 * Pixel * Pixel;
            foreach (var enemy in foes)
            {
                if (!enemy.Alive || (enemy.Position - destination).sqrMagnitude < Pixel * Pixel) continue;
                float d = (enemy.Position - player).sqrMagnitude;
                if (d >= best || (Field != null && !Field.Clear(player, enemy.Position))) continue;
                best = d;
                offDestination = enemy.Position;
                Vector2 ray = Chest(enemy) - player - Lift;
                offAim = ray.sqrMagnitude > .0001f ? ray.normalized : Aim;
            }
        }

        public void Fire(ConvoyLayerPreview rig, Vector2 muzzleWorld)
        {
            if (!pending || rig.Turning || rig.Equipped != equipped) return;
            pending = false;
            int hand = equipped.family == WeaponFamily.Dual && LastHand == 0 ? 1 : 0;
            if (hand == 1) muzzleWorld = rig.transform.TransformPoint(rig.OffMuzzleLocal);
            Vector2 feet = transform.position;
            // An octant-snapped barrel can protrude through a wall. Retract
            // the shot start instead of creating a projectile on its far side.
            if (Field != null && !Field.Clear(feet, muzzleWorld - Lift)) muzzleWorld = feet + Lift;
            if (equipped.family == WeaponFamily.Launcher)
            {
                var landing = Field == null ? destination : Field.Clip(feet, destination);
                float distance = Vector2.Distance(muzzleWorld, landing);
                var shell = new Shell {
                    source = equipped, start = muzzleWorld, end = landing, direction = Aim, charged = Chain,
                    duration = equipped.flightTimeScale * Mathf.Clamp(.24f + distance * 32f * .00085f, .27f, .69f),
                    height = equipped.arcHeightScale * Mathf.Min(115 * Pixel, 20 * Pixel + .26f * distance)
                };
                shells.Add(shell);
                DrawShell(shell);
                CommitShot(muzzleWorld, hand);
            }
            else if (equipped.bullet != BulletKind.None || pattern.circuit?.ProjectileSource!=null)
                LaunchBullets(muzzleWorld, hand);
            else Shoot(muzzleWorld, hand);
        }

        void CommitShot(Vector2 muzzle, int hand)
        {
            LastHand = hand;
            ShotsFired++;
            double delay=equipped.interval/(pattern.rate>0?pattern.rate:1);
            // Carry sub-step remainder while the trigger is held.
            double carry=pattern.circuit!=null && pattern.circuit.Continuous ? System.Math.Min(weaponTime-readyAt,pattern.circuit.StepTime) : 0;
            nextShot[equipped.pool] = readyAt = weaponTime + delay - System.Math.Max(0,carry);
            ShotAge = 0;
            if (hand == 1) leftAge = 0;
            else rightAge = 0;
            magazines[equipped.pool]--;
            Cue?.Invoke(new ActionCue(CueType.Fire, equipped.id, muzzle, hand));
            if (Ammo == 0) Reload();
        }

        static Vector2 Chest(FarmEnemy foe) =>
            foe.Position + Vector2.up * (foe.Spec.aimHeight * Pixel);

        void LaunchBullets(Vector2 muzzle, int hand)
        {
            Vector2 target = hand == 0 ? destination : offDestination;
            if (!manualAim)
            {
                // An earlier round may have killed the selected enemy in Tick.
                // Wait for a fresh aim sample instead of firing at its corpse.
                FarmEnemy live = null;
                foreach (var foe in foes)
                    if (foe.Alive && (foe.Position - target).sqrMagnitude < Pixel * Pixel)
                    {
                        live = foe;
                        break;
                    }
                if (!live) return;
                target = Chest(live);
            }
            Vector2 shoulder = (Vector2)transform.position + Lift;
            Vector2 forward = (target - shoulder).normalized;
            if (forward == Vector2.zero) forward = hand == 0 ? Aim : offAim;
            Vector2 aim = target - muzzle;
            // A target inside the length of the barrel must never reverse a shot.
            Vector2 axis = Vector2.Dot(aim, forward) > 8 * Pixel ? aim.normalized : forward;
            // The drawn barrel snaps to octants and can sit to either side of the
            // aim line. Test its projected length on the exact input ray.
            Vector2 nearEnd = shoulder + forward * Mathf.Max(0, Vector2.Dot(muzzle - shoulder, forward));
            var source = pattern.circuit?.ProjectileSource ?? equipped;
            var attack = pattern.circuit?.Shot(pattern.skill,source.pellets);
            int count = source.pellets + pattern.extra;
            float fan = Mathf.Max(source.spread,pattern.spread);
            // Extra projectiles are independent shots. Preserve the original
            // division of a shotgun's total damage across its native pellets.
            int total = pattern.damage>0 ? Mathf.Max(count,Mathf.RoundToInt(
                source.damage*pattern.damage*count/source.pellets)) : source.damage;
            int extra = total % count;
            int firstExtra = (count - extra) / 2;
            int chainId = Chain ? ++volley : 0;
            fx.Discharge(muzzle, axis, source.bullet, hand);
            for (int i = 0; i < count; i++)
            {
                float angle = count == 1 ? 0 : (i / (float)(count - 1) - .5f) * fan * Mathf.Deg2Rad;
                Vector2 ray = axis * Mathf.Cos(angle) + Vector2.Perpendicular(axis) * Mathf.Sin(angle);
                // A small, repeatable velocity spread keeps a fan of shot from
                // travelling as a single rigid row. Leave the centre pellet true.
                float speed=source.bulletSpeed;
                if (source.bullet==BulletKind.Buckshot && 2*i!=count-1)
                    speed*=1+(((i*5+Ammo*3)%11)-5)*.008f;
                // Assign any leftover points to the central pellets, conserving
                // full damage at close range (23 splits into 4,5,5,5,4).
                bullets.Add(new Bullet {
                    source = source, shoulder = shoulder, nearEnd = nearEnd, muzzle = muzzle, direction = ray,
                    pierce = pattern.pierce, attack=attack,
                    damage = total / count + (i >= firstExtra && i < firstExtra + extra ? 1 : 0),
                    hand = hand, chainId = chainId, speed = speed
                });
                fx.Round(muzzle, ray, source.bullet, 0);
            }
            CommitShot(muzzle, hand);
            attack?.Fired(destination);
        }

        // Nearest circle entry, including a segment which begins inside a foe.
        // Comparing entry points instead of centers keeps a large blocker solid.
        FarmEnemy FirstHit(Vector2 start, Vector2 end, out Vector2 point, List<FarmEnemy> skip)
        {
            Vector2 path = end - start;
            float length = path.magnitude;
            point = end;
            if (length <= .000001f) return null;
            Vector2 ray = path / length;
            float best = float.MaxValue;
            FarmEnemy victim = null;
            foreach (var foe in foes)
            {
                if (!foe.Alive || (skip!=null && skip.Contains(foe))) continue;
                Vector2 delta = Chest(foe) - start;
                float radius = foe.Radius + 6 * Pixel;
                float along = Vector2.Dot(delta, ray);
                if (along < -radius || along > length + radius) continue;
                float side = delta.x * ray.y - delta.y * ray.x;
                float chordSq = radius * radius - side * side;
                if (chordSq < 0) continue;
                float half = Mathf.Sqrt(chordSq);
                if (along + half < 0) continue;
                float entry = Mathf.Max(0, along - half);
                if (entry > length || entry >= best) continue;
                // The enlarged hit circle can overlap the near side of cover.
                if (Field != null && !Field.Clear(start - Lift, foe.Position)) continue;
                best = entry;
                victim = foe;
                point = start + ray * entry;
            }
            return victim;
        }

        void AdvanceBullets(float dt)
        {
            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                var b = bullets[i];
                // Check the part between shoulder and muzzle only on the first
                // simulation step. Even a point-blank hit follows the Fire cue.
                Vector2 point = b.muzzle;
                FarmEnemy victim = null;
                bool first=b.traveled==0;
                if (first)
                {
                    var near = Field == null ? b.nearEnd : Field.Clip(b.shoulder - Lift, b.nearEnd - Lift) + Lift;
                    victim = FirstHit(b.shoulder, near, out point,b.passed);
                }
                bool blocked = false;
                if (!victim)
                {
                    Vector2 start = b.muzzle + b.direction * (b.traveled * Pixel);
                    b.traveled += dt * b.speed;
                    b.age += dt;
                    if (Field != null) b.traveled = Mathf.Min(1280, b.traveled);
                    Vector2 end = b.muzzle + b.direction * (b.traveled * Pixel);
                    if (Field != null)
                    {
                        var stop = Field.Clip(start - Lift, end - Lift);
                        blocked = stop != end - Lift;
                        if (blocked) end = stop + Lift;
                    }
                    victim = FirstHit(start, end, out point,b.passed);
                }
                bool flying = Field == null
                    ? Mathf.Abs(point.x) <= 640 * Pixel && Mathf.Abs(point.y) <= 360 * Pixel
                    : !blocked && b.traveled < 1280 && b.age < 3;
                if (!victim && flying)
                {
                    bullets[i] = b;
                    fx.Round(point, b.direction, b.source.bullet, b.traveled);
                    continue;
                }
                if (victim)
                {
                    float impulse = (victim.kind == 3 ? b.source.bossKnock : b.source.knock) * Pixel * b.damage / b.source.damage;
                    if(b.attack!=null) b.attack.Contact(victim,b.direction*impulse,b.direction);
                    else if(b.machine!=null)
                    {
                        var at=victim.Position;
                        b.machine.Damage(victim,b.damage,b.direction*impulse);
                        if(b.volley!=null && !b.volley.fired)
                        {
                            b.volley.fired=true;
                            b.machine.Deliver(b.volley.source,ModuleId.OnHit,at,b.direction);
                        }
                    }
                    else victim.Damage(b.damage, b.direction * impulse);
                    fx.HitRound(point, b.direction, b.source.bullet);
                    if (b.chainId != 0)
                    {
                        // The first pellet to connect consumes the whole volley's arc.
                        for (int j = 0; j < bullets.Count; j++)
                        {
                            var sibling = bullets[j];
                            if (sibling.chainId != b.chainId) continue;
                            sibling.chainId = 0;
                            bullets[j] = sibling;
                        }
                        struck.Clear();
                        struck.Add(victim);
                        Arc(Chest(victim), victim.Position, 103, 18);
                    }
                }
                else if (blocked) fx.HitRound(point, b.direction, b.source.bullet);
                Cue?.Invoke(new ActionCue(victim ? CueType.Contact : CueType.Miss, b.source.id, point, b.hand));
                if(victim && b.pierce>0)
                {
                    b.passed ??= new List<FarmEnemy>(b.pierce);
                    b.passed.Add(victim);
                    b.pierce--;
                    b.chainId=0;
                    // Re-sweep this same frame for close targets before advancing
                    // to the next step. Never advance through a clipped wall.
                    if(!first || b.traveled>0) { b.age-=dt; b.traveled=Mathf.Max(0,b.traveled-dt*b.speed); }
                    bullets[i]=b;
                    i++;
                }
                else bullets.RemoveAt(i);
            }
        }

        void Shoot(Vector2 muzzle, int hand)
        {
            // For point-blank shots an enemy may stand between the shooter and
            // the end of the barrel. Start the hit test at the shoulder.
            Vector2 feet = transform.position;
            Vector2 origin = feet + Lift;
            Vector2 target = hand == 0 ? destination : offDestination;
            Vector2 ray = manualAim ? (target - origin).normalized : hand == 0 ? Aim : offAim;
            if (ray == Vector2.zero) ray = Aim;
            FarmEnemy victim = null;
            // Auto aim receives the selected foot position before shells advance.
            // If a shell just killed that enemy, reacquire on the next tick.
            float best = manualAim ? 1580 * Pixel : Pixel * Pixel;
            foreach (var foe in foes)
            {
                if (!foe.Alive) continue;
                float metric;
                if (manualAim)
                {
                    Vector2 delta = Chest(foe) - origin;
                    metric = Vector2.Dot(delta, ray);
                    if (metric < 0 || Mathf.Abs(delta.x * ray.y - delta.y * ray.x) > foe.Radius + 6 * Pixel)
                        continue;
                }
                else metric = (foe.Position - target).sqrMagnitude;
                if (metric >= best || (Field != null && !Field.Clear(feet, foe.Position))) continue;
                best = metric;
                victim = foe;
            }
            if (!manualAim && !victim) return;
            CommitShot(muzzle, hand);
            Vector2 end = victim ? Chest(victim) : origin + ray * best;
            if (!victim && Field != null) end = Field.Clip(feet, end - Lift) + Lift;
            fx.Trace(muzzle, end, equipped.fx, victim != null, equipped.family == WeaponFamily.Dual);
            if (victim)
            {
                struck.Clear();
                struck.Add(victim);
                victim.Damage(equipped.damage, ray * ((victim.kind == 3 ? equipped.bossKnock : equipped.knock) * Pixel));
                if (Chain) Arc(end, victim.Position, 103, 18);
            }
            Cue?.Invoke(new ActionCue(victim ? CueType.Contact : CueType.Miss, equipped.id, end, hand));
        }

        void AdvanceShells(float dt)
        {
            for (int i = shells.Count - 1; i >= 0; --i)
            {
                var shell = shells[i];
                float before = shell.age;
                shell.age += dt;
                if (before < shell.duration && shell.age >= shell.duration)
                    Detonate(shell);
                if (shell.age >= shell.duration + 1.8f)
                {
                    shells.RemoveAt(i);
                    continue;
                }
                shells[i] = shell;
                DrawShell(shell);
            }
        }

        void DrawShell(Shell shell)
        {
            float radius = shell.source.blastRadius * Pixel;
            if (shell.age < shell.duration)
                fx.Flight(shell.start, shell.end, shell.direction, shell.height, shell.age,
                          shell.age / shell.duration, radius);
            else
                fx.Explosion(shell.end, shell.age - shell.duration, radius);
        }

        void Detonate(Shell shell)
        {
            struck.Clear();
            float radius = shell.source.blastRadius * Pixel;
            foreach (var foe in foes)
            {
                if (!foe.Alive) continue;
                Vector2 delta = foe.Position - shell.end;
                float d = delta.magnitude;
                if (d > radius || (Field != null && !Field.Clear(shell.end, foe.Position))) continue;
                struck.Add(foe);
                Vector2 push = d > .001f ? delta / d : shell.direction;
                foe.Damage(Mathf.RoundToInt(shell.source.damage * (1f - shell.source.blastFalloff * d / radius)),
                           push * ((foe.kind == 3 ? shell.source.bossKnock : shell.source.knock) * Pixel));
            }
            if (shell.charged && struck.Count > 0) Arc(shell.end + Vector2.up * (12 * Pixel), shell.end, 122, 20);
            Cue?.Invoke(new ActionCue(struck.Count > 0 ? CueType.Contact : CueType.Miss,
                                      shell.source.id, shell.end));
        }

        // Tapping releases a quick chop. Holding keeps the axe raised until
        // mouse-up even when the automatic targeting system remains enabled.
        bool ReleaseAxe(float dt, Vector2 player, bool trigger, bool manual, Vector2 target)
        {
            var action = equipped.Action;
            var heavy = action.strikes[1];
            if (manual)
            {
                manualCharge = true;
            }
            else if (!manualCharge && (!trigger || (target - player).magnitude > (heavy.reach + 3) * Pixel))
            {
                charge = 0;
                charging = false;
                return false;
            }
            if (!charging)
            {
                chargingSkill=pattern.skill;
                charging = true;
                Cue?.Invoke(new ActionCue(CueType.Charge, equipped.id, player));
            }
            if (manual || !manualCharge)
            {
                charge = Mathf.Clamp01(charge + dt / action.chargeTime);
                if (manual || charge < 1)
                {
                    MoveFactor = .55f;
                    fx.Windup(player, Aim, heavy.reach * Pixel, heavy.halfAngle * Mathf.Deg2Rad,
                              charge, true, true);
                    return false;
                }
            }
            stroke = charge >= 1 ? 1 : 0;
            manualCharge = charging = false;
            return true;
        }

        void SwingTick(float dt, Vector2 player, Vector2 aim, bool trigger, bool manual, Vector2 target)
        {
            HitStop = false;
            MoveFactor = 1;
            bool axe = equipped.family == WeaponFamily.Axe;
            var action = equipped.Action;
            float before = frames;
            if (strike != null)
            {
                frames += dt * 60f * (chop?.Speed??1);
                if (frames >= strike.length)
                {
                    strike = null;
                    charge = 0;
                    hit = false;
                    stroke = axe ? 0 : (stroke + 1) % action.strikes.Length;
                    comboWindow = action.comboWindow;
                    if (aim.sqrMagnitude > .0001f) Aim = aim.normalized;
                }
            }
            if (strike == null)
            {
                if (axe)
                {
                    if (!ReleaseAxe(dt, player, trigger, manual, target)) return;
                }
                else
                {
                    comboWindow -= dt;
                    if (comboWindow <= 0) stroke = 0;
                    if (!trigger || weaponTime < readyAt ||
                        (!manual && (target - player).magnitude > (action.strikes[stroke].reach + 3) * Pixel)) return;
                }
                strike = action.strikes[stroke];
                chop=axe ? pattern.circuit?.Chop(chargingSkill,stroke==1,player) : null;
                frames = 0;
                before = -1;
                hit = tested = false;
            }

            // Account for every crossed frame of the four-frame lunge at any render rate.
            for (int i = 0; i < weightTransfer.Length; i++)
            {
                int f = strike.contact - weightTransfer.Length + i;
                if (before < f && frames >= f) Step += Aim * (strike.step * Pixel * weightTransfer[i]);
            }
            if (Step.sqrMagnitude > 0)
            {
                // Avoid lunging through a nearby enemy, including during manual aim.
                float gap = float.MaxValue;
                foreach (var foe in foes)
                {
                    if (!foe.Alive) continue;
                    Vector2 offset = foe.Position - player;
                    if (Vector2.Dot(offset, Aim) > 0) gap = Mathf.Min(gap, offset.magnitude);
                }
                Step = Vector2.ClampMagnitude(Step, Mathf.Max(0, gap - 30 * Pixel));
                if (Field != null) Step = Field.Move(player, Step, 11 * Pixel) - player;
            }
            bool impact = !tested && frames >= strike.contact;
            if (impact)
            {
                tested = true;
                hit = Strike(player + Step, strike);
                var point = hit ? struck[0].Position : player + Step + Aim * (strike.reach * Pixel);
                if (!hit) frames += strike.hold;
                Cue?.Invoke(new ActionCue(hit ? CueType.Contact : CueType.Miss, equipped.id, point, stroke));
            }
            HitStop = hit && frames < strike.contact + strike.hold;
            MoveFactor = HitStop ? 0 : (frames <= strike.contact + 4 ? 49f : 87f) / 121f;
            sample = impact ? strike.contact : Mathf.Min(strike.length - 1, Mathf.FloorToInt(frames));
            if (frames < strike.contact)
                fx.Windup(player + Step, Aim, strike.reach * Pixel, strike.halfAngle * Mathf.Deg2Rad,
                          frames / strike.contact, stroke == action.strikes.Length - 1);
        }

        bool Strike(Vector2 player, StrikeSpec swing)
        {
            struck.Clear();
            float edge = Mathf.Cos(swing.halfAngle * Mathf.Deg2Rad);
            foreach (var foe in foes)
            {
                if (!foe.Alive) continue;
                Vector2 delta = foe.Position - player;
                float d = delta.magnitude;
                if (d > swing.reach * Pixel * (chop?.Reach??1) || Vector2.Dot(delta, Aim) < d * edge - .00001f) continue;
                if (Field != null && !Field.Clear(player, foe.Position)) continue;
                struck.Add(foe);
                Vector2 push = d > .001f ? delta / d : Aim;
                var impulse=push * ((foe.kind == 3 ? 7 : swing.knock) * Pixel);
                if(chop!=null) chop.Contact(foe,impulse,Aim);
                else foe.Damage(swing.damage,impulse);
            }
            if (Chain && struck.Count > 0) Arc(Chest(struck[0]), struck[0].Position, 94, 18);
            return struck.Count > 0;
        }

        // Optional pickup effect. Each jump can only visit a fresh enemy.
        void Arc(Vector2 from, Vector2 ground, int range, int damage)
        {
            for (int jump = 0; jump < 3; jump++)
            {
                FarmEnemy next = null;
                float best = range * range * Pixel * Pixel;
                foreach (var foe in foes)
                {
                    if (!foe.Alive || struck.Contains(foe)) continue;
                    float distance = (Chest(foe) - from).sqrMagnitude;
                    if (distance >= best || (Field != null && !Field.Clear(ground, foe.Position))) continue;
                    best = distance;
                    next = foe;
                }
                if (!next) break;
                struck.Add(next);
                Vector2 to = Chest(next);
                fx.Trace(from, to, -1, true);
                next.Damage(damage, (to - from).normalized * ((next.kind == 3 ? 7 : 45) * Pixel));
                from = to;
                ground = next.Position;
            }
        }

        void OnDisable() => fx?.Clear();
        void OnDestroy() => fx?.Dispose();
    }
}
