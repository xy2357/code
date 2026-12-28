using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastConvoy
{
    /// Put this below the movement root. Pose() takes over from the in-place
    /// preview clock and resolves all 22 layers and the muzzle synchronously.
    [RequireComponent(typeof(SortingGroup))]
    public sealed partial class ConvoyLayerPreview : MonoBehaviour, IActorAnimator
    {
        public enum Direction { E, SE, S, SW, W, NW, N, NE }
        public enum Motion { RunFire, TurnAim, TurnBoth }
        public enum Style { Courier, FireCrew, Ranger, WhiteWolf }
        public enum Accessory { Courier, FireCrew, Ranger, WhiteWolf, Hidden }
        // An index only for the live selection. Persistent references use the catalogue ID.
        public WeaponSpec Equipped => ConvoyLibrary.Gear.weapons[ConvoyLibrary.Gear.Limit(5,weapon)];
        [Header("Change any slot during playback")]
        public Style head, jacket, trousers;
        public Accessory pack, scarf;
        public int weapon;
        [Tooltip("Baseball Bat uses Aim and a three-hit preview. Run and Motion apply to guns.")]
        public bool showBatContact = true;
        [Header("Motion")]
        public Motion motion = Motion.RunFire;
        public Direction run, aim;
        [Range(0, 2)] public float speed = 1f;
        public bool freeze;
        [Range(0, 126)] public int frame;
        [Tooltip("Optional child for a muzzle marker or particle system")]
        public Transform muzzleMarker;
        public Vector2 MuzzleLocal { get; private set; }
        public int Sample { get; private set; }
        public bool Turning { get; private set; }

        public void Wear(int hat, int coat, int legs, int bag, int ribbon, int gun)
        {
            var gear = ConvoyLibrary.Gear;
            head = (Style)gear.Limit(0,hat);
            jacket = (Style)gear.Limit(1,coat);
            trousers = (Style)gear.Limit(2,legs);
            pack = (Accessory)gear.Limit(3,bag);
            scarf = (Accessory)gear.Limit(4,ribbon);
            weapon = gear.Limit(5,gun);
        }

        [Serializable] sealed class Piece
        {
            public string name;
            public int x, y, w, h, px, py, id, i;
        }
        [Serializable] sealed class Grip
        {
            public float len, grip, hold, slide, kick;
        }
        [Serializable] sealed class Atlas
        {
            public int ratio, width, height;
            public Piece[] entries;
            public Grip[] guns;
        }

        const string Root = "ConvoyLayers/";
        const float Units = 80f;
        const int RecordSize = 452, Channels = 22, IdleFrames = 96, RunFrames = 24;
        const float Stride = 55f / 32f;
        static readonly string[] names = {
            "scarf", "tail", "thigh", "shin", "knee", "shoe", "coat", "bag", "head",
            "arm", "cuff", "glove", "gun", "drum"
        };
        readonly Dictionary<int, Sprite> sprites = new Dictionary<int, Sprite>();
        readonly SpriteRenderer[] views = new SpriteRenderer[Channels+1];
        readonly int[] clothing = new int[6];
        BinaryReader reader, idle;
        Atlas data;
        float seconds, cycle;
        public float CycleTime { get; private set; }
        public const float CycleLength = 1.20f;
        Motion previous;
        bool controlled, wasMoving;
        Direction lastAim, lastRun, turnFrom;
        float stridePhase, idleTime, turnTime;
        int RunFrame => Mathf.FloorToInt(stridePhase * RunFrames);
        int IdleFrame => Mathf.FloorToInt(idleTime * 25f) % IdleFrames;

        static int Key(int type, int id, int dir) => (type * 65536 + id) * 16 + dir;
        static Vector2 ToLocal(Vector2 v) => new Vector2(v.x, -v.y) / Units;
        static Vector2 ReadV(BinaryReader source) => new Vector2(source.ReadSingle(), source.ReadSingle());

        void Awake()
        {
            var atlas = Resources.Load<Texture2D>(Root + "Parts");
            var meta = Resources.Load<TextAsset>(Root + "Catalog");
            var pose = Resources.Load<TextAsset>(Root + "Skeleton");
            if (meta) data = JsonUtility.FromJson<Atlas>(meta.text);
            var bytes = pose ? pose.bytes : null;
            if (!atlas || data == null || data.entries == null || data.guns == null ||
                data.width != atlas.width || data.height != atlas.height ||
                bytes == null || bytes.Length != 2304 * RecordSize)
            {
                Debug.LogError("Check ConvoyLayers resources and unscaled texture dimensions.", this);
                enabled = false;
                return;
            }
            reader = new BinaryReader(new MemoryStream(bytes, false));
            var rest = Resources.Load<TextAsset>(Root + "Idle");
            var restBytes = rest ? rest.bytes : null;
            if (restBytes != null && restBytes.Length == 8 * IdleFrames * RecordSize)
                idle = new BinaryReader(new MemoryStream(restBytes, false));
            foreach (var p in data.entries)
            {
                var uv = new Rect(p.x, data.height - p.y - p.h, p.w, p.h);
                var origin = new Vector2((float)p.px / p.w, 1f - (float)p.py / p.h);
                var sprite = Sprite.Create(atlas, uv, origin, Units * data.ratio,
                    0, SpriteMeshType.FullRect);
                sprites.Add(Key(Array.IndexOf(names,p.name), p.id, p.i), sprite);
            }
            for (int i = 0; i < views.Length; ++i)
            {
                var child = new GameObject("Layer " + i);
                child.layer = gameObject.layer;
                child.transform.SetParent(transform, false);
                views[i] = child.AddComponent<SpriteRenderer>();
                views[i].sortingOrder = i * 2;
            }
            InitWeaponPoses();
            previous = motion;
        }

        public void ResetPose()
        {
            controlled = Turning = wasMoving = false;
            stridePhase = idleTime = turnTime = seconds = batSeconds = cycle = 0;
            motion = Motion.RunFire;
        }

        static int Difference(Direction a, Direction b) => ((int)a - (int)b + 8) % 8;

        /// distance is the actual displacement in world units since the last call.
        /// Pass -1 for batFrame when carrying the bat. A contact is only displayed
        /// when the combat simulation confirms a hit during the current stroke.
        public void Pose(Direction runDir, Direction aimDir, bool moving, float distance,
                         float deltaTime, float shotAge, int batFrame, bool batHit)
        {
            SampleFrame(new ActorFrame { run=runDir, aim=aimDir, moving=moving, distance=distance,
                dt=deltaTime, shotAge=shotAge, batFrame=batFrame, batHit=batHit,
                action=new ActionPose {weapon=Equipped,rightAge=shotAge,leftAge=shotAge} });
        }

        public void SampleFrame(ActorFrame frame)
        {
            if (reader == null || !enabled) return;
            if (idle == null)
            {
                Debug.LogError("Idle.bytes is missing or invalid. Run node Tools/export-idle.cjs.", this);
                enabled = false;
                return;
            }
            var runDir=frame.run;
            var aimDir=frame.aim;
            bool moving=frame.moving;
            float distance=frame.distance, deltaTime=frame.dt, shotAge=frame.shotAge;
            ClearWeaponPoses();
            SetSlots();
            if(frame.rolling)
            {
                controlled=true;
                wasMoving=Turning=false;
                lastAim=aim=aimDir;
                lastRun=run=frame.rollDirection;
                motion=Motion.RunFire;
                DrawRoll(frame.rollDirection,frame.rollPhase,frame.sliding);
                return;
            }
            int redirect = Difference(lastRun,runDir);
            bool reversing = wasMoving && moving && redirect >= 3 && redirect <= 5;
            // Courier.advance reverses stance travel at the end of foot support.
            if (reversing) stridePhase = Mathf.Repeat(.335f - stridePhase, 1);
            if (moving) stridePhase = Mathf.Repeat(stridePhase + distance / Stride, 1);
            idleTime = Mathf.Repeat(idleTime + deltaTime, IdleFrames / 25f);

            // The 48-frame studies include a lead-in and follow-through. The
            // target actually changes at frame 14, and frame 24 can fire again.
            var spec=Equipped;
            if (!spec.Melee && controlled && Difference(lastAim,aimDir) == 4 && !Turning)
            {
                Turning = true;
                turnTime = 0;
                turnFrom = lastAim;
                motion = reversing ? Motion.TurnBoth : Motion.TurnAim;
            }
            else if (Turning)
            {
                turnTime += deltaTime;
                if (spec.Melee || aimDir != lastAim || turnTime >= 10f/60f) Turning = false;
            }
            if (!Turning) motion = Motion.RunFire;
            controlled = true;
            wasMoving = moving;
            lastAim = aim = aimDir;
            lastRun = run = runDir;
            CycleTime = Mathf.Max(0, shotAge);
            if (spec.family==WeaponFamily.Bat)
            {
                Sample = Mathf.Clamp(frame.batFrame, 0, BatFrames-1);
                PlayBat(frame.batHit && frame.batFrame >= 0, frame.batFrame < 0);
            }
            else
            {
                Sample = Turning ? Mathf.Min(23, 14 + Mathf.FloorToInt(turnTime * 60f)) :
                         moving ? RunFrame : IdleFrame;
                var source=Turning || moving ? reader : idle;
                int record=Turning ? TurnStart(turnFrom)+Sample : MovementRecord(aim);
                if (spec.family==WeaponFamily.Dual || spec.family==WeaponFamily.Axe)
                {
                    frame.action.weapon=spec;
                    DrawWeaponPose(source,record,frame.action);
                }
                else DrawGun(source,record,frame.action.reloadProgress);
            }
        }

        int TurnStart(Direction from) => 1536 + ((motion == Motion.TurnBoth ? 8 : 0) + (int)from) * 48;
        int MovementRecord(Direction look) => wasMoving
            ? ((int)run * 8 + (int)look) * RunFrames + RunFrame
            : (int)look * IdleFrames + IdleFrame;

        void SetSlots()
        {
            views[Channels].enabled = false;
            var slots=ConvoyLibrary.Gear.slots;
            clothing[0]=slots[0].items[(int)head].art;
            clothing[1]=slots[1].items[(int)jacket].art;
            clothing[2]=slots[2].items[(int)trousers].art;
            clothing[3]=slots[3].items[(int)pack].art;
            clothing[4]=slots[4].items[(int)scarf].art;
            clothing[5]=Equipped.art;
        }

        void DrawLayer(int index, int type, int slot, int image, Vector2 pos, float angle, float sx, float sy)
        {
            var view = views[index];
            view.enabled = sprites.TryGetValue(Key(type,clothing[slot],image),out var sprite);
            if (!view.enabled) return;
            view.sprite = sprite;
            view.transform.localPosition = ToLocal(pos);
            view.transform.localRotation = Quaternion.Euler(0,0,-angle*Mathf.Rad2Deg);
            view.transform.localScale = new Vector3(sx,sy,1);
        }

        // Refit the sleeves to the selected grip at runtime. No outfit-specific
        // positions for these channels are present in Skeleton.bytes.
        static void Sleeve(int type, int side, Vector2 shoulder, Vector2 hand, Vector2 facing,
                           float reload, out Vector2 pos, out float rot, out float sx)
        {
            Vector2 across = new Vector2(-facing.y, facing.x);
            float bend = Mathf.Sqrt(Mathf.Max(1f, 16.8f*16.8f - (hand-shoulder).sqrMagnitude*.25f));
            Vector2 elbow = Vector2.Lerp(shoulder,hand,.48f) + new Vector2(
                Mathf.Clamp(-facing.x*.55f+side*across.x*.74f,-1,1)*bend+side*across.x*2,
                bend*(.83f+.34f*across.y*side)+2.1f*reload);
            pos = type == 9 ? shoulder : elbow;
            Vector2 span = (type == 9 ? elbow : hand) - pos;
            rot = Mathf.Atan2(span.y, span.x);
            sx = Mathf.Clamp(span.magnitude / (type == 9 ? 16f : 14f), .49f, 1.34f);
        }

        // The three melee strokes use a separate 127-sample, eight-direction stream.
        // It contains only transforms, painter's order, attachment points and FX indices.
        const int BatStride=548, BatFrames=127;
        BinaryReader batReader;
        readonly Sprite[] batEffects = new Sprite[300];
        SpriteRenderer trailView, contactView;
        float batSeconds;

        SpriteRenderer EffectLayer(string label,int order)
        {
            var go = new GameObject(label);
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            var view = go.AddComponent<SpriteRenderer>();
            view.sortingOrder = order;
            view.enabled = false;
            return view;
        }

        bool LoadBat()
        {
            var poses = Resources.Load<TextAsset>(Root+"Bat");
            var sheet = Resources.Load<Texture2D>(Root+"BatFX");
            byte[] bytes = poses ? poses.bytes : null;
            if (!sheet || sheet.width!=2016 || sheet.height!=1904 ||
                bytes==null || bytes.Length!=8*BatFrames*BatStride ||
                !sprites.ContainsKey(Key(12,5,0)))
            {
                Debug.LogError("Check Bat.bytes, BatFX texture size and the current Parts sheet.",this);
                enabled=false;
                return false;
            }
            batReader = new BinaryReader(new MemoryStream(bytes,false));
            for (int i=0;i<batEffects.Length;i++)
            {
                if (i>=264 && (i-264)%12==11) continue;
                var uv = new Rect(i%18*112,1904-112*(i/18+1),112,112);
                batEffects[i] = Sprite.Create(sheet,uv,new Vector2(.5f,.5f),
                    Units*(i < 264 ? .304f : .58f),0,SpriteMeshType.FullRect);
            }
            trailView=EffectLayer("Bat sweep",-1);
            contactView=EffectLayer("Bat contact",52);
            return true;
        }

        // The first 12 layers in Courier.plan are ribbons, coat tails and legs.
        // Keep the locomotion clock running independently of turns and swings.
        // Return the un-kicked chest position from the two shoulder sockets.
        Vector2 DrawLocomotion(Direction look, int count, out Vector2 hips)
        {
            var input = wasMoving ? reader : idle;
            input.BaseStream.Position = MovementRecord(look) * RecordSize + 16;
            float kick = input.ReadSingle();
            input.ReadSingle(); // support-hand tug
            hips = ReadV(input);
            Vector2 facing = ReadV(input);
            Vector2 chest = (ReadV(input) + ReadV(input)) * .5f
                + new Vector2(3 * facing.x * (1 + kick), -1.8f + 1.7f * kick);
            input.BaseStream.Position += 8; // reload and lookX
            for (int i=0; i<count; i++)
            {
                int type=input.ReadByte(), slot=input.ReadByte(), image=input.ReadByte();
                input.ReadByte();
                Vector2 pos=ReadV(input);
                float rotation=input.ReadSingle(), sx=input.ReadSingle(), sy=input.ReadSingle();
                if (type == 0) pos += new Vector2(3 * facing.x * kick, 1.7f * kick);
                DrawLayer(i,type,slot,image,pos,rotation,sx,sy);
            }
            return chest;
        }

        void PlayBat(bool hit, bool carrying)
        {
            if (batReader==null && !LoadBat()) return;
            int lower = controlled ? (wasMoving ? 12 : carrying ? 4 : 0) : 0;
            Vector2 offset = Vector2.zero, hipShift = Vector2.zero;
            if (lower > 0)
            {
                // Bat.bytes is authored at rest. Translate both grips, blade and
                // sweep by the difference between the two basePose chest anchors.
                float yaw = (int)aim * Mathf.PI / 4f;
                var axis = new Vector2(Mathf.Cos(yaw), Mathf.Sin(yaw));
                var restHip = new Vector2(-2.5f * axis.x,
                    -32 + 1.4f * Mathf.Sin(Sample * 4.9f / 60f) + 1.9f * axis.y);
                var restChest = restHip + new Vector2(4 * axis.x, -19.5f + 2.4f * axis.y);
                offset = DrawLocomotion(aim,lower,out var hips) - restChest;
                hipShift = hips - restHip;
            }
            batReader.BaseStream.Position = ((int)aim*BatFrames+Sample)*BatStride;
            int trail=batReader.ReadInt16(),contact=batReader.ReadInt16();
            MuzzleLocal=ToLocal(ReadV(batReader) + offset);
            if (muzzleMarker && muzzleMarker.parent==transform)
                muzzleMarker.localPosition=MuzzleLocal;
            Vector2 mark=ToLocal(ReadV(batReader) + offset);
            trailView.enabled=trail>=0;
            if (trail>=0)
            {
                trailView.sprite=batEffects[trail];
                trailView.transform.localPosition=ToLocal(new Vector2(0,-42) + offset);
            }
            contactView.enabled=contact>=0 && hit;
            if (contactView.enabled)
            {
                contactView.sprite=batEffects[contact];
                contactView.transform.localPosition=mark;
            }
            batReader.BaseStream.Position += lower * 24;
            for (int i=lower;i<Channels;i++)
            {
                int type=batReader.ReadByte(),slot=batReader.ReadByte(),image=batReader.ReadByte();
                batReader.ReadByte();
                var pos=ReadV(batReader);
                float angle=batReader.ReadSingle(),sx=batReader.ReadSingle(),sy=batReader.ReadSingle();
                if (i>=12)
                {
                    pos += offset;
                    if (type == 6 && lower > 0)
                    {
                        var span = new Vector2(Mathf.Tan(angle),-1) * (sy * 19.5f) + offset - hipShift;
                        angle = Mathf.Atan2(span.x,-span.y);
                        sy = Mathf.Clamp(-span.y / 19.5f,.85f,1.2f);
                    }
                }
                DrawLayer(i,type,slot,image,pos,angle,sx,sy);
            }
        }

        void LateUpdate()
        {
            if (controlled || reader == null) return;
            ClearWeaponPoses();
            if (Equipped.family==WeaponFamily.Dual || Equipped.family==WeaponFamily.Axe)
            {
                Pose(run,aim,false,0,freeze?0:Time.deltaTime*speed,10,-1,false);
                controlled=false;
                return;
            }
            if (motion != previous) { previous = motion; seconds = 0; }
            bool turn = motion != Motion.RunFire;
            SetSlots();
            if (Equipped.family==WeaponFamily.Bat)
            {
                if (freeze) batSeconds=Mathf.Clamp(frame,0,BatFrames-1)/60f;
                Sample=Mathf.Clamp(Mathf.FloorToInt(batSeconds*60f+.0001f),0,BatFrames-1);
                if (!freeze) batSeconds=Mathf.Repeat(batSeconds+Time.deltaTime*speed,BatFrames/60f);
                PlayBat(showBatContact,false);
                return;
            }
            int start = turn ? TurnStart(run) : ((int)run * 8 + (int)aim) * RunFrames;
            int count = turn ? 48 : RunFrames;
            float duration = turn ? .8f : 55f/121f;
            if (freeze) seconds = Mathf.Min(frame, count-1) * duration / count;
            Sample = Mathf.Clamp(Mathf.FloorToInt(seconds * count / duration + .0001f), 0, count-1);
            CycleTime = freeze ? Sample * CycleLength / count : cycle;
            if (!freeze)
            {
                seconds = Mathf.Repeat(seconds + Time.deltaTime * speed, duration);
                cycle = Mathf.Repeat(cycle + Time.deltaTime * speed, CycleLength);
            }
            DrawGun(reader, start + Sample);
        }

        // Smooth-keyed recoil curves from Courier.basePose and Courier.layout.
        static float Tween(float t,float a,float b,float x,float y) =>
            Mathf.SmoothStep(x,y,(t-a)/(b-a));

        static float Kick(float t) => t < .023f ? Tween(t,0,.023f,.06f,1)
            : t < .066f ? Tween(t,.023f,.066f,1,.32f) : Tween(t,.066f,.117f,.32f,0);
        static float Rebound(float t) => t < .092f ? Tween(t,.06f,.092f,0,1)
            : Tween(t,.092f,.16f,1,0);
        static float Lift(float t) => t < .049f ? Tween(t,0,.049f,.12f,1)
            : t < .123f ? Tween(t,.049f,.123f,1,.52f)
            : t < .23f ? Tween(t,.123f,.23f,.52f,-.1f) : Tween(t,.23f,.37f,-.1f,0);

        void DrawGun(BinaryReader input, int record, float reloadProgress=0)
        {
            if (trailView) trailView.enabled=false;
            if (contactView) contactView.enabled=false;
            batSeconds=0;
            bool launcher = Equipped.family == WeaponFamily.Launcher;
            var drum = views[Channels];
            input.BaseStream.Position = record * RecordSize;
            Vector2 receiver=ReadV(input), dir=ReadV(input);
            float kick=input.ReadSingle(), tug=input.ReadSingle();
            Vector2 hips=ReadV(input), facing=ReadV(input), left=ReadV(input), right=ReadV(input);
            float reload=input.ReadSingle(), lookX=input.ReadSingle();
            Vector2 offset=Vector2.zero;
            float kickDelta=0;
            if (controlled)
            {
                if (Turning)
                {
                    // Fit the recorded upper-body turn to the current stride.
                    // Facing and travel do not have to agree at the start.
                    int step = Mathf.RoundToInt(Mathf.Atan2(dir.y,dir.x) * 4 / Mathf.PI);
                    long resume = input.BaseStream.Position + 12 * 24;
                    DrawLocomotion((Direction)((step+8)%8),12,out var gaitHips);
                    input.BaseStream.Position = resume;
                    offset = gaitHips - hips;
                    hips = gaitHips;
                }
                // The running samples contain a shot every eight frames. Remove
                // its impulse and apply the real shot age, even while standing.
                float oldAge = Turning ? (Sample - 10) / 60f
                    : wasMoving ? (Sample%8) * 55f / 121f / RunFrames : 5f;
                kickDelta = Kick(CycleTime) - kick;
                kick += kickDelta;
                float rebound = Rebound(CycleTime) - Rebound(oldAge);
                offset += new Vector2(-3f * facing.x,-1.7f) * kickDelta;
                left += offset;
                right += offset;
                float z = Mathf.Atan2(dir.y,dir.x);
                var axis = new Vector2(lookX,Mathf.Sign(dir.y)*Mathf.Sqrt(Mathf.Max(0,1-lookX*lookX)));
                receiver += offset + axis * (-6f*kickDelta + 1.35f*rebound);
                z += lookX * (-.084f*kickDelta + .032f*rebound);
                dir = new Vector2(Mathf.Cos(z),Mathf.Sin(z));
            }
            var gun = data.guns[Equipped.art];
            if (launcher)
            {
                // Additional lift and a slower return are confined to the gun sockets.
                float jolt = controlled ? Lift(CycleTime) : motion != Motion.RunFire ? kick
                    : Mathf.SmoothStep(0f, 1f, CycleTime / .049f) *
                    (1f - Mathf.SmoothStep(0f, 1f, (CycleTime - .049f) / .20f));
                float pitch = Mathf.Atan2(dir.y, dir.x) - dir.x * (.116f + .138f * jolt);
                receiver += new Vector2(-2.4f * jolt * dir.x, 2.6f - 2.4f * jolt);
                dir = new Vector2(Mathf.Cos(pitch), Mathf.Sin(pitch));
                if (!controlled) kick = jolt;
            }
            var load = new ReloadMotion(reloadProgress);
            if (load.active)
            {
                var dip = new Vector2(0, 5f * load.lift);
                offset += dip;
                left += dip;
                right += dip;
                reload = load.lift;
                load.Raise(Equipped, hips, lookX, ref receiver, ref dir);
            }
            var across = new Vector2(-dir.y, dir.x);
            var root = receiver + dir * (gun.slide - gun.kick * kick);
            float yaw = Mathf.Atan2(dir.y,dir.x);
            float snapped = Mathf.Floor(yaw*8f/Mathf.PI+.5f) * Mathf.PI/8f;
            float y = Mathf.Sin(snapped);
            float factor = 1f - .365f*Mathf.Max(0,y) + .26f*Mathf.Max(0,-y);
            var grip = root + dir*gun.grip + across*3.7f + new Vector2(0,4.6f);
            var support = Vector2.Lerp(root + dir*(gun.hold*factor) - across*2.8f +
                new Vector2(0,5), hips + new Vector2(-6*facing.y,-2), tug);
            if (load.active)
            {
                support = load.TakeAmmo(hips,root,dir,gun.len*factor,support);
                // When reaching around the pack, roll the far shoulder forward
                // under the coat so the cuff can still meet the glove.
                var tucked = support + Vector2.ClampMagnitude(left-support,37);
                left = Vector2.Lerp(left,tucked,load.lift);
            }
            MuzzleLocal = ToLocal(root + dir*(gun.len*factor) + new Vector2(0,-.7f));
            if (muzzleMarker && muzzleMarker.parent == transform)
                muzzleMarker.localPosition = MuzzleLocal;

            for (int i=Turning?12:0;i<Channels;i++)
            {
                int type=input.ReadByte(), slot=input.ReadByte(), image=input.ReadByte();
                int side=input.ReadByte()-1;
                Vector2 pos;
                float rotation,sx=1,sy=1;
                Vector2 hand = side==1 ? grip : support;
                if (type < 9)
                {
                    pos=ReadV(input); rotation=input.ReadSingle(); sx=input.ReadSingle(); sy=input.ReadSingle();
                    if (controlled && (type == 0 || type >= 6))
                    {
                        pos += offset;
                        if (type == 6)
                        {
                            rotation = Mathf.Atan2(pos.x - hips.x,hips.y - pos.y);
                            sy = Mathf.Clamp((hips.y - pos.y) / 19.5f,.85f,1.2f);
                        }
                        if (type == 7) pos.y += 1.6f * kickDelta;
                        if (type == 8)
                        {
                            pos.x -= 2 * lookX * kickDelta;
                            rotation -= .081f * lookX * kickDelta;
                            pos.y += 2.7f * load.lift;
                            rotation += .23f * lookX * load.lift;
                        }
                    }
                }
                else if (type==9 || type==10)
                    Sleeve(type,side,side==1?right:left,hand,facing,reload,out pos,out rotation,out sx);
                else if (type==11)
                {
                    pos=hand; rotation=(side==1?-.24f:.21f)*lookX; sx=side;
                }
                else
                {
                    pos=root;
                    if (controlled || launcher)
                        image = (Mathf.RoundToInt(snapped * 8f / Mathf.PI) + 16) % 16;
                    if (launcher)
                    {
                        float twist = yaw - snapped;
                        Vector2 pivot = root + dir * (Equipped.reloadMount * gun.len * factor) +
                            4f * new Vector2(-Mathf.Sin(twist), Mathf.Cos(twist));
                        float spin = Mathf.SmoothStep(0f, 60f, (CycleTime-.057f)/.209f);
                        if (load.active)
                        {
                            pivot += load.drumOffset;
                            spin += 360f * Tween(reloadProgress,.18f,.72f,0,1);
                        }
                        drum.sortingOrder = i*2 + 1;
                        drum.sprite = sprites[Key(13,Equipped.art,0)];
                        drum.transform.localPosition = ToLocal(pivot);
                        drum.transform.localRotation = Quaternion.Euler(0,0,-twist*Mathf.Rad2Deg - spin);
                        drum.enabled = true;
                    }
                    if (load.active) DrawReload(load,i*2+1,support);
                    rotation=yaw-image*Mathf.PI/8f;
                }
                DrawLayer(i,type,slot,image,pos,rotation,sx,sy);
            }
        }

        void OnDestroy()
        {
            DisposeWeaponPoses();
            if (reader!=null) reader.Dispose();
            if (idle!=null) idle.Dispose();
            if (batReader!=null) batReader.Dispose();
            if (trailView) Destroy(trailView.gameObject);
            if (contactView) Destroy(contactView.gameObject);
            foreach (var sprite in batEffects) if (sprite) Destroy(sprite);
            foreach (SpriteRenderer sr in views) if (sr) Destroy(sr.gameObject);
            foreach (Sprite s in sprites.Values) if (s) Destroy(s);
        }
    }
}
