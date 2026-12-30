using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static LastConvoy.FarmMap;
using Direction = LastConvoy.ConvoyLayerPreview.Direction;

namespace LastConvoy
{
    // Simulation is explicitly ordered: choose target, advance weapon, move feet,
    // resolve pose, emit from the current socket, then tick the surviving enemies.
    public sealed partial class FarmMission : MonoBehaviour
    {
        [Header("Route 07")]
        public Camera lens;
        public SpriteRenderer pickup;
        public Texture2D crew, drops;
        public TextAsset atlasRects;
        public Transform player;
        public ConvoyLayerPreview rig;
        public FarmWeapons weapons;
        public FarmEnemy[] prefabs;
        [Header("Playtest")]
        [Range(1,100)] public int waveKills = 40;
        // Keep the startup option separate from the runtime Tab toggle. Old scenes
        // serialized the toggle itself as enabled, including unsaved editor scenes.
        [Tooltip("进入游戏时开启自动攻击。游戏中按 Tab 切换。")]
        public bool startWithAutoAttack = false;
        public bool autoAttack { get; set; }
        [Min(1)] public float speed = 121;
        public enum Mode { Ready, Hunt, Boss, Collect, Exit, Won, Lost, Practice, Highway }
        public Mode State { get; private set; }
        public int Kills { get; private set; }
        public int Health { get; private set; }
        public FarmEnemy Boss { get; private set; }
        public bool Frozen { get; private set; }
        public bool Dressing { get; private set; }
        public bool Slow { get; private set; }
        public bool HideHud { get; private set; }
        public bool Finished => State == Mode.Won || State == Mode.Lost;
        public float Clock { get; private set; }
        public float Cooldown => roll.Cooldown;
        public bool Rolling => roll.Active;
        public float RollPhase => roll.Phase;
        public bool Protected => roll.Protected || invincible>0;
        public bool Inspecting { get; private set; }
        public bool InTrial { get; private set; }
        public bool InRange { get; private set; }
        public static string[] RangeWeapons => ConvoyLibrary.Gear.rangeWeapons;
        static readonly Vector2[] stands = { At(886,404), At(985,297), At(926,471), At(1059,388) };
        public event Action<ActionCue> ActionTriggered;
        public float Hurt => Mathf.Clamp01((invincible - .45f) / .21f);
        public string Notice => noticeEnds > Clock ? message : "";
        public Vector2 Feet => player.position;
        public Vector2 CursorPoint { get; private set; }
        public bool Manual { get; private set; }
        public IReadOnlyList<FarmEnemy> Enemies => enemies;

        readonly List<FarmEnemy> enemies = new List<FarmEnemy>();
        readonly List<FarmEnemy> pool = new List<FarmEnemy>();
        readonly HashSet<FarmEnemy> fallen = new HashSet<FarmEnemy>();
        readonly List<Loot> loot = new List<Loot>();
        sealed class Loot { public Vector2 position; public SpriteRenderer view; public int type; public float available; }
        System.Random random;
        FarmArt art;
        FarmHud hud;
        SortingGroup layers;
        IActorAnimator animator;
        TacticalRoll roll;
        Vector2 aim;
        bool savedAuto;
        Direction run;
        bool moving, hudOwnsPress;
#if CONVOY_REVIEW
        internal bool Reviewing { get; set; }
#endif
        float invincible, spawnIn, noticeEnds;
        int serial, frameWidth, frameHeight;
        string message;
        Action<int,Vector2> harm;

        void Start()
        {
            Application.targetFrameRate = 120;
            autoAttack=startWithAutoAttack;
            animator=rig;
            roll=new TacticalRoll(ConvoyLibrary.Gear.roll);
            weapons.Cue+=ForwardCue;
            layers = rig.GetComponent<SortingGroup>();
            harm = Hit;
            art = new FarmArt(this);
            var gear=ConvoyLibrary.Gear;
            rig.weapon=gear.WeaponIndex(gear.startWeapon);
            hud = new FarmHud(this, art);
            Fit();
            Begin(Mode.Ready);
        }

        void Fit()
        {
            frameWidth = Screen.width;
            frameHeight = Screen.height;
            lens.rect = Viewport(frameWidth, frameHeight);
            lens.aspect = 16f/9;
        }

        public void Begin(Mode mode)
        {
            if(mode==Mode.Highway) PlayHighway();
            else ResetRun(mode,false);
        }

        void ResetRun(Mode mode,bool expedition)
        {
            ResetCircuit(expedition && mode==Mode.Hunt);
            ResetTactics();
            LeaveHighway();
            LeaveField();
            if(InTrial || InRange) autoAttack=savedAuto;
            InRange=InTrial=Inspecting=false;
            State = mode;
            Kills = serial = 0;
            Health = 100;
            Boss = null;
            Manual = moving = Slow = Frozen = Dressing = HideHud = false;
            roll.Reset();
            Clock = invincible = noticeEnds = 0;
            spawnIn = .25f;
            random = new System.Random(232);
            foreach (var enemy in pool)
            {
                enemy.Field=null;
                enemy.gameObject.SetActive(false);
            }
            enemies.Clear();
            fallen.Clear();
            foreach (var drop in loot)
            {
                drop.view.gameObject.SetActive(false);
                Destroy(drop.view.gameObject);
            }
            loot.Clear();
            player.position = mode == Mode.Ready ? At(534,413) : At(551,421);
            run = Direction.E;
            aim = new Vector2(1,.81f).normalized;
            rig.ResetPose();
            if (expedition) return;
            weapons.ResetWeapons();
            if (mode == Mode.Ready)
            {
                int[,] positions = {
                    {288,257},{392,309},{489,222},{570,272},{600,202},{661,232},{720,323},
                    {805,278},{912,242},{997,245},{1058,325},{1141,365},{1043,429},{952,514},
                    {816,543},{1047,568},{188,562},{349,541},{440,605},{733,597}
                };
                for (int i=0; i<positions.GetLength(0); ++i)
                    Spawn(i==9 || i==14 || i==16 ? 2 : i%4==2 ? 1 : 0, At(positions[i,0],positions[i,1]));
                Boss = Spawn(3,At(888,423));
                Drop(At(388,429),1);
                Drop(At(428,444),2);
            }
            else if (mode == Mode.Practice)
            {
                // Short path to all four enemy clips, with repeatable starting positions.
                Boss = Spawn(3,At(695,421));
                Spawn(0,At(340,301));
                Spawn(1,At(822,254));
                Spawn(2,At(408,548));
                Tell("动作训练    /    免伤    ·    V 查看属性    ·    F2 重置");
            }
            else
            {
                int[,] positions = {{346,251},{576,193},{709,245},{806,329},{961,370},{901,542},
                                   {1156,485},{1063,245},{335,548},{610,601},{724,525},{789,631}};
                for (int i=0; i<positions.GetLength(0); ++i)
                    Spawn(i==4 ? 2 : i%4==2 ? 1 : 0, At(positions[i,0],positions[i,1]));
            }
            SyncLook();
            UpdateLoot(0);
        }

        public void StartTrial()
        {
            Begin(Mode.Practice);
            savedAuto=autoAttack;
            InTrial=true;
            autoAttack=false;
            var gear=ConvoyLibrary.Gear;
            if(!rig.Equipped.keepForTrial) Wear(5,gear.WeaponIndex(gear.trialWeapon));
            // Put a sturdy target in range for the first swing.
            Boss.ResetActor(Feet+Vector2.right*(56*Px),true,17);
            Inspect(true);
            Tell("武器训练    /    免伤    ·    F3 重置    ·    回车进入农场");
        }

        // The same weapons, hurt volumes and camera as the mission. Keep targets
        // available at a distance so players can compare travel and spread.
        public void StartRange()
        {
            int index=InRange ? Array.IndexOf(RangeWeapons,rig.Equipped.id) : 0;
            Begin(Mode.Practice);
            savedAuto=autoAttack;
            InRange=true;
            autoAttack=false;
            player.position=At(314,391);
            aim=Vector2.right;
            for(int i=0;i<enemies.Count;i++) enemies[i].ResetActor(stands[i],true,340+i);
            noticeEnds=0;
            if(TacticalActive) SyncLook();
            else RangeGun(Mathf.Max(0,index));
        }
        public void RangeGun(int index) => Wear(5,ConvoyLibrary.Gear.WeaponIndex(RangeWeapons[index]));
        public void Inspect(bool show)
        {
            Inspecting=show;
            if(show) hud.PrepareCloseup();
        }
        void ForwardCue(ActionCue cue) => ActionTriggered?.Invoke(cue);

        FarmEnemy Spawn(int kind,Vector2 point)
        {
            FarmEnemy actor = null;
            foreach (var saved in pool)
                if (saved.kind == kind && !saved.gameObject.activeSelf) { actor = saved; break; }
            if (!actor)
            {
                actor = Instantiate(prefabs[kind], transform);
                actor.Shadow = new GameObject("Ground shadow").transform;
                actor.Shadow.SetParent(actor.transform,false);
                art.Shadow(actor.Shadow, kind==3 ? 38 : kind==2 ? 14 : 13);
                pool.Add(actor);
            }
            var catalog = EnemyCatalog.Current;
            var spec = State==Mode.Practice ? catalog.Training(kind) : catalog.Active(kind);
            actor.Field=weapons.Field;
            actor.ResetActor(point, point.x >= Feet.x, 232 + ++serial * 271, spec,State==Mode.Highway);
            enemies.Add(actor);
            return actor;
        }

        void Wave()
        {
            int count = State == Mode.Hunt ? 3 : State == Mode.Boss ? 2 : 1;
            spawnIn = State == Mode.Hunt ? .78f : State == Mode.Boss ? 1.04f : 1.48f;
            while (count-- > 0 && enemies.Count < 38)
            {
                int r = random.Next(100);
                Vector2 pos = r < 42 ? At(random.Next(566,616),172) :
                              r < 66 ? At(1230,random.Next(332,469)) :
                              r < 91 ? At(random.Next(522,751),664) : At(45,random.Next(318,466));
                if ((pos-Feet).sqrMagnitude < 9.6f) pos = At(Feet.x < 0 ? 1198 : 90,495);
                Spawn(random.Next(100) < 19 ? 2 : random.Next(4)==0 ? 1 : 0,pos);
            }
        }

        void Drop(Vector2 feet,int type)
        {
            loot.Add(new Loot { position=feet, view=art.MakeDrop(transform,type), type=type,
                                available=Clock+(type==2 ? .65f : 0) });
        }

        void UpdateLoot(float dt)
        {
            for (int i = loot.Count-1; i>=0; --i)
            {
                var item = loot[i];
                float range = Vector2.Distance(Feet,item.position);
                if (State != Mode.Ready && Clock >= item.available &&
                    !(weapons.Field!=null && item.type==0 && Health==100))
                {
                    if (range <= 25*Px && (weapons.Field==null || weapons.Field.Clear(Feet,item.position)))
                    {
                        if (item.type == 0) { Health = Mathf.Min(100,Health+22); Tell("急救箱    /    恢复生命"); }
                        if (item.type == 1) { weapons.Chain = true; Tell("已拾取连锁放电    /    最多跃迁 3 次"); }
                        if (item.type == 2) { State = Mode.Exit; Tell(weapons.Field==null ? "取得中继芯片    /    前往左侧皮卡" : "取得中继芯片    /    返回皮卡撤离    ·    M 地图"); }
                        loot.RemoveAt(i);
                        item.view.gameObject.SetActive(false);
                        Destroy(item.view.gameObject);
                        continue;
                    }
                    if (range < (item.type == 1 ? 135 : 65)*Px && (weapons.Field==null || weapons.Field.Clear(item.position,Feet)))
                        item.position = Vector2.MoveTowards(item.position,Feet,210*Px*dt);
                }
                item.view.transform.position = item.position + Vector2.up * ((15+2*Mathf.Sin(Clock*4+i))*Px);
                item.view.sortingOrder = Order(item.position);
            }
            if (State == Mode.Exit && Vector2.Distance(Feet,ExitPoint) < 45*Px) State = Mode.Won;
        }

        void Hit(int damage, Vector2 source)
        {
            if (damage<=0 || State == Mode.Practice || Protected || Finished) return;
            if(Circuit!=null)
            {
                Circuit.Incoming(damage,source);
                invincible=.66f;
                return;
            }
            Health = Mathf.Max(0,Health-Mathf.Max(1,damage-TacticalArmor));
            invincible = .66f;
            if (Health==0) State = Mode.Lost;
        }

        void TickEnemies(float dt)
        {
            if (weapons.Field!=null) TickField(dt);
            for (int i=enemies.Count-1; i>=0; --i)
            {
                var e = enemies[i];
                if (!e.Alive && fallen.Add(e))
                {
                    Kills++;
                    Circuit?.Killed();
                    TacticalKill();
                    if (State != Mode.Practice)
                    {
                        if (e==Boss) { State = Mode.Collect; Drop(e.Position,2); Tell(e.Spec.label+"倒下    /    去拾取金色芯片"); }
                        else if (Kills==4) Drop(e.Position,1);
                        else if (Kills%18==0) Drop(e.Position,0);
                    }
                }
                if (weapons.Field!=null && e.Alive && !e.Attacking &&
                    (e.Position-Feet).sqrMagnitude > (e.Health<e.MaxHealth ? 625 : 256)) continue;
                e.Tick(dt,Feet,harm,InRange);
                if (!e.gameObject.activeSelf)
                {
                    fallen.Remove(e);
                    if(InRange) e.ResetActor(RangeStands[i],true,340+i,e.Spec);
                    else enemies.RemoveAt(i);
                }
                if (Finished) return;
            }
            for (int i=0; i<enemies.Count; ++i)
            {
                var a = enemies[i];
                if (!a.Alive || (weapons.Field!=null && (a.Position-Feet).sqrMagnitude>625)) continue;
                for (int j=0; j<i; ++j)
                {
                    var b = enemies[j];
                    if (!b.Alive) continue;
                    Vector2 d = a.Position-b.Position;
                    float r = a.Radius+b.Radius+1.6f*Px;
                    if (d.sqrMagnitude >= r*r) continue;
                    var n = d.sqrMagnitude < .000001f ? Vector2.right : d.normalized;
                    Vector2 push = n * ((r-d.magnitude)*.27f);
                    a.Nudge(push);
                    b.Nudge(-push);
                }
            }
            if (weapons.Field!=null) return;
            if (State == Mode.Hunt && Kills >= waveKills)
            {
                State = Mode.Boss;
                Boss = Spawn(3,At(592,177));
                Tell(Boss.Spec.label+"    /    躲开红色八角区");
            }
            if (State != Mode.Practice && (spawnIn -= dt) <= 0) Wave();
        }

        FarmEnemy Nearest()
        {
            float best = float.MaxValue;
            FarmEnemy closest = null;
            foreach (var enemy in enemies)
            {
                if (!enemy.Alive) continue;
                float d = (enemy.Position - Feet).sqrMagnitude;
                if (d>=best || (weapons.Field!=null && (d>490*490*Px*Px || !weapons.Field.Clear(Feet,enemy.Position)))) continue;
                closest = enemy;
                best = d;
            }
            return closest;
        }

        public void SyncLook()
        {
            weapons.Tick(0,rig,Feet,aim,false,false,false,Feet,enemies);
            Pose(0,0);
            Marks();
        }

        void Pose(float distance,float dt)
        {
            layers.sortingOrder = Order(Feet);
            animator.SampleFrame(new ActorFrame {
                run=run, aim=Octant(weapons.Aim), moving=moving, distance=distance, dt=dt,
                shotAge=weapons.ShotAge, batFrame=weapons.BatFrame, batHit=weapons.BatHit,
                action=weapons.Pose, rolling=Rolling, sliding=EvadeCooldown>0, rollDirection=Octant(roll.Heading), rollPhase=RollPhase
            });
        }

        void Marks() => art.Mark(Clock,Cooldown,Protected?1:0,Rolling ? roll.Heading : Vector2.zero,
                                 rig.Equipped.Melee, State==Mode.Exit,
                                 HideHud || Finished ? 0 : weapons.ReloadProgress);

        public void Step(float dt, Vector2 move, Vector2 cursor, bool manual, bool evade)
        {
            if (State==Mode.Ready || Finished || Frozen || Dressing || MapOpen || InGarage || InTactics || dt<=0) return;
            if(InHighway)
            {
                Drive(dt,move,cursor,manual);
                return;
            }
            PrepareTactics(ref manual);
            Circuit?.Before(dt,ref manual);
            Manual = manual;
            CursorPoint = cursor;
            var target = manual || !autoAttack ? null : Nearest();
            var destination = manual ? cursor : target ? target.Position : cursor;
            var look = destination - Feet;
            if (!rig.Equipped.Melee)
                look.y += ((target ? target.Spec.aimHeight : 0)-17)*Px;
            if (look.sqrMagnitude > .0001f) aim = look.normalized;
            move = Vector2.ClampMagnitude(move,1);
            if (evade && roll.Start(move==Vector2.zero ? aim : move,EvadeCooldown))
            {
                Circuit?.Evade();
                ForwardCue(new ActionCue(CueType.Roll,ConvoyLibrary.Gear.roll.id,Feet));
            }
            bool dodging = Rolling;
            weapons.Tick(dt,rig,Feet,aim,manual || (autoAttack && target),dodging,manual,destination,enemies);
            var before = Feet;
            var travel=roll.Advance(weapons.HitStop?0:dt);
            var step = dodging ? travel : move*(speed*TacticalSpeed*weapons.MoveFactor*Px*dt);
            player.position = weapons.Field==null ? Clamp(before+step+weapons.Step,false) :
                              weapons.Field.Move(before,step+weapons.Step,11*Px);
            if (weapons.Field!=null) FollowField();
            if (dodging && !Rolling) ForwardCue(new ActionCue(CueType.Recover,ConvoyLibrary.Gear.roll.id,Feet));
            var delta = Feet-before;
            moving = delta.sqrMagnitude > .0000001f;
            if (moving) run = Octant(delta);
            Pose(delta.magnitude,dt);
            int beforeShot=weapons.ShotsFired;
            weapons.Fire(rig,rig.transform.TransformPoint(animator.MuzzleLocal));
            if(!weapons.HitStop) Circuit?.Tick(dt,dodging);
            if(TacticalActive && !weapons.HitStop) TickTactics(dt,dodging,weapons.ShotsFired!=beforeShot);
            if (weapons.HitStop) invincible = Mathf.Max(invincible,weapons.Combo==3 ? .25f : .14f);
            else
            {
                Clock += dt;
                invincible -= dt;
                TickEnemies(dt);
                if (!Finished) UpdateLoot(dt);
            }
            Marks();
        }

        public void Tell(string msg) { message=msg; noticeEnds=Clock+2.3f; }
        public void SetDressing(bool show)
        {
            Dressing = show;
            if (show) hud.PrepareCloseup();
        }
        public void Wear(int slot, int value)
        {
            if(slot==5 && Circuit!=null && Field!=null) return;
            if (slot<0)
            {
                var preset=ConvoyLibrary.Gear.presets[value].pieces;
                rig.Wear(preset[0],preset[1],preset[2],preset[3],preset[4],(int)rig.weapon);
            }
            else rig.Wear(slot==0?value:(int)rig.head,slot==1?value:(int)rig.jacket,
                          slot==2?value:(int)rig.trousers,slot==3?value:(int)rig.pack,
                          slot==4?value:(int)rig.scarf,slot==5?value:(int)rig.weapon);
            if(slot==5) SyncTacticalGun();
            if(slot==5 && Circuit!=null) Circuit.Rebuild(new CircuitBuild(Circuit.Build.kit,rig.Equipped));
            SyncLook();
        }

        // IMGUI consumes only the event. The legacy input API still reports the
        // held button after the menu has closed, including after Begin().
        internal bool GarageWasOpen { get; private set; }
        internal void ConsumeHudPress() => hudOwnsPress = true;
        internal bool AttackButton(bool held)
        {
            if (!held) hudOwnsPress = false;
            return held && !hudOwnsPress;
        }
        static bool Key(KeyCode key) => Input.GetKeyDown(key);
        static int Held(KeyCode key, KeyCode alt) => Input.GetKey(key) || Input.GetKey(alt) ? 1 : 0;
        void OnApplicationFocus(bool focused)
        {
            if (focused || !weapons) return;
            CancelSkillInput();
            hudOwnsPress=true;
            weapons.CancelManualCharge();
        }
        void Update()
        {
            // A garage button can close the overlay in Update before the same
            // mouse-down reaches the underlying IMGUI menu.
            GarageWasOpen=InGarage || InTactics;
            if (Screen.width!=frameWidth || Screen.height!=frameHeight) Fit();
#if CONVOY_REVIEW
            if (Reviewing) return;
#endif
            // A press and release can both arrive on the same render frame.
            // Leaving the viewport or releasing over a menu must not commit a chop.
            bool held = Input.GetMouseButton(0) || Input.GetMouseButtonDown(0);
            bool inside = lens.pixelRect.Contains(Input.mousePosition);
            if (held && (!inside || ((Dressing || Frozen ||
                (InRange && !HideHud && hud.RangeBar(lens.ScreenToWorldPoint(Input.mousePosition)))) && Input.GetMouseButtonDown(0))))
                hudOwnsPress=true;
            bool pressed = AttackButton(held);
            if (!inside || hudOwnsPress || (!pressed && (Dressing || Frozen)))
                weapons.CancelManualCharge();
            if(TacticalMenuInput()) return;
            if(Key(KeyCode.F8) && !InHighway && !InGarage && !MapOpen && !Dressing && (State==Mode.Ready || InRange))
            { SelectCircuit(CircuitKit.Lab); return; }
            if(Key(KeyCode.N) && CircuitRange && !Dressing)
            { SelectCircuit(NextExample(Circuit.Build.kit.preset)); return; }
            if (Key(KeyCode.F3)) StartTrial();
            if (Key(KeyCode.F4))
            {
                if(Input.GetKey(KeyCode.LeftShift)) StartRange();
                else OpenRange();
                return;
            }
            if (Key(KeyCode.F2)) Begin(Mode.Practice);
            if (Key(KeyCode.F1)) Begin(Mode.Ready);
            if (HighwayInput(pressed,inside) || HandleMapKeys()) return;
            if (Key(KeyCode.Return) || Key(KeyCode.KeypadEnter))
            {
                if (Dressing) SetDressing(false);
                else if (Finished || State==Mode.Ready || State==Mode.Practice) PlayFarm();
                else Frozen = false;
            }
            if (Finished) return;
            if (Key(KeyCode.Escape))
            {
                if (Dressing) SetDressing(false);
                else Frozen=!Frozen;
            }
            if (Key(KeyCode.C)) SetDressing(!Dressing);
            if (Key(KeyCode.H)) { HideHud=!HideHud; Marks(); }
            var gear=ConvoyLibrary.Gear;
            if(CircuitRange && !Dressing)
            {
                for(int i=0;i<4;i++)
                    if(Key(KeyCode.Alpha1+i)) { SelectCircuit(i); return; }
            }
            else for (int i=0;i<Mathf.Min(4,gear.presets.Length);i++) if (Key(KeyCode.Alpha1+i)) Wear(-1,i);
            for(int key=5;key<=9;key++)
            {
                int index=gear.WeaponForKey(key);
                if(index>=0 && Key(KeyCode.Alpha1+(key-1))) Wear(5,index);
            }
            if(Circuit!=null) { if(Key(KeyCode.X)) TrialSwap(); }
            else if (Key(TacticalActive?KeyCode.X:KeyCode.E)) Wear(5,((int)rig.weapon+1)%gear.weapons.Length);
            if (InRange && !TacticalActive && Circuit==null && Key(KeyCode.Q))
                RangeGun((Array.IndexOf(RangeWeapons,rig.Equipped.id)+1)%RangeWeapons.Length);
            if (Dressing) return;
            if (Key(KeyCode.V)) Inspect(!Inspecting);
            if (Key(KeyCode.F)) Frozen=!Frozen;
            if (Key(KeyCode.T)) Slow=!Slow;
            if (Key(KeyCode.Tab)) autoAttack=!autoAttack;
            if (Frozen) return;
            var move = new Vector2(Held(KeyCode.D,KeyCode.RightArrow)-Held(KeyCode.A,KeyCode.LeftArrow),
                                   Held(KeyCode.W,KeyCode.UpArrow)-Held(KeyCode.S,KeyCode.DownArrow));
            if (State==Mode.Ready)
            {
                if (move == Vector2.zero)
                {
                    Clock+=Time.deltaTime;
                    Pose(0,Time.deltaTime);
                    UpdateLoot(0);
                    Marks();
                    return;
                }
                PlayFarm();
            }
            if (Key(KeyCode.R)) weapons.Reload();
            bool manual = pressed && inside;
            Vector2 mouse = lens.ScreenToWorldPoint(Input.mousePosition);
            float elapsed = Mathf.Min(Time.deltaTime,.1f) * (Slow ? .25f : 1);
            bool evade = Key(KeyCode.Space);
            TacticalInputs(inside,ref manual,ref evade);
            CircuitControls(inside);
            // Subdivide long frames so short windows and high-speed dodges stay deterministic.
            int steps = Mathf.Max(1, Mathf.CeilToInt(elapsed*60f));
            for (int i=0;i<steps;++i)
            {
                // Keep the pointer on the same screen pixel while the camera scrolls.
                var origin=lens.transform.position;
                Step(elapsed/steps,move,mouse,manual,evade && i==0);
                if(weapons.Field!=null) mouse+=(Vector2)(lens.transform.position-origin);
            }
            if(weapons.Field!=null) CursorPoint=mouse;
        }

        void OnGUI() => hud?.Draw();
        void OnDestroy()
        {
            DisposeTactics();
            DisposeHighway();
            DisposeField();
            if (weapons) weapons.Cue-=ForwardCue;
            hud?.Dispose();
            art?.Dispose();
        }
    }
}
