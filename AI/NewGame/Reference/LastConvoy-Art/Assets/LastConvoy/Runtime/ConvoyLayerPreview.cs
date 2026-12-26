using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastConvoy
{
    /// Layered, in-place preview. The same 22 channels are reused by every look.
    /// Put this on its own empty visual object, below the actor's movement root.
    [RequireComponent(typeof(SortingGroup))]
    public sealed class ConvoyLayerPreview : MonoBehaviour
    {
        public enum Direction { E, SE, S, SW, W, NW, N, NE }
        public enum Motion { RunFire, TurnAim, TurnBoth }
        public enum Style { Courier, FireCrew, Ranger, WhiteWolf }
        public enum Accessory { Courier, FireCrew, Ranger, WhiteWolf, Hidden }
        public enum Gun { NailGun, DoubleBarrel, LongRifle, CoilGun, Sweeper, BaseballBat }
        [Header("Change any slot during playback")]
        public Style head, jacket, trousers;
        public Accessory pack, scarf;
        public Gun weapon = Gun.BaseballBat;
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

        public void Wear(int hat, int coat, int legs, int bag, int ribbon, int gun)
        {
            head = (Style)Mathf.Clamp(hat,0,3);
            jacket = (Style)Mathf.Clamp(coat,0,3);
            trousers = (Style)Mathf.Clamp(legs,0,3);
            pack = (Accessory)Mathf.Clamp(bag,0,4);
            scarf = (Accessory)Mathf.Clamp(ribbon,0,4);
            weapon = (Gun)Mathf.Clamp(gun,0,5);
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
        const int RecordSize = 452, Channels = 22;
        static readonly string[] names = {
            "scarf", "tail", "thigh", "shin", "knee", "shoe", "coat", "bag", "head",
            "arm", "cuff", "glove", "gun", "drum"
        };
        readonly Dictionary<int, Sprite> sprites = new Dictionary<int, Sprite>();
        readonly SpriteRenderer[] views = new SpriteRenderer[Channels+1];
        readonly int[] clothing = new int[6];
        BinaryReader reader;
        Atlas data;
        float seconds, cycle;
        public float CycleTime { get; private set; }
        public const float CycleLength = 1.20f;
        Motion previous;

        static int Key(int type, int id, int dir) => (type * 8 + id) * 16 + dir;
        static Vector2 ToLocal(Vector2 v) => new Vector2(v.x, -v.y) / Units;
        Vector2 ReadV() => new Vector2(reader.ReadSingle(), reader.ReadSingle());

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
            previous = motion;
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

        Vector2 BatPoint() => ToLocal(new Vector2(batReader.ReadSingle(),batReader.ReadSingle()));
        void PlayBat()
        {
            if (batReader==null && !LoadBat()) return;
            if (freeze) batSeconds=Mathf.Clamp(frame,0,BatFrames-1)/60f;
            Sample=Mathf.Clamp(Mathf.FloorToInt(batSeconds*60f+.0001f),0,BatFrames-1);
            if (!freeze) batSeconds=Mathf.Repeat(batSeconds+Time.deltaTime*speed,BatFrames/60f);
            batReader.BaseStream.Position = ((int)aim*BatFrames+Sample)*BatStride;
            int trail=batReader.ReadInt16(),contact=batReader.ReadInt16();
            MuzzleLocal=BatPoint();
            if (muzzleMarker && muzzleMarker.parent==transform)
                muzzleMarker.localPosition=MuzzleLocal;
            Vector2 mark=BatPoint();
            trailView.enabled=trail>=0;
            if (trail>=0)
            {
                trailView.sprite=batEffects[trail];
                trailView.transform.localPosition=ToLocal(new Vector2(0,-42));
            }
            contactView.enabled=contact>=0 && showBatContact;
            if (contactView.enabled)
            {
                contactView.sprite=batEffects[contact];
                contactView.transform.localPosition=mark;
            }
            for (int i=0;i<Channels;i++)
            {
                int type=batReader.ReadByte(),slot=batReader.ReadByte(),image=batReader.ReadByte();
                batReader.ReadByte();
                var pos=BatPoint();
                float angle=batReader.ReadSingle(),sx=batReader.ReadSingle(),sy=batReader.ReadSingle();
                var view=views[i];
                Sprite sprite;
                view.enabled=sprites.TryGetValue(Key(type,clothing[slot],image),out sprite);
                if (!view.enabled) continue;
                view.sprite=sprite;
                view.transform.localPosition=pos;
                view.transform.localRotation=Quaternion.Euler(0,0,-angle*Mathf.Rad2Deg);
                view.transform.localScale=new Vector3(sx,sy,1);
            }
        }

        void LateUpdate()
        {
            if (reader == null) return;
            if (motion != previous) { previous = motion; seconds = 0; }
            bool turn = motion != Motion.RunFire;
            bool launcher = weapon == Gun.Sweeper;
            var drum = views[Channels];
            drum.enabled = false;
            clothing[0]=(int)head; clothing[1]=(int)jacket; clothing[2]=(int)trousers;
            clothing[3]=(int)pack; clothing[4]=(int)scarf; clothing[5]=(int)weapon;
            if (weapon==Gun.BaseballBat) { PlayBat(); return; }
            if (trailView) trailView.enabled=false;
            if (contactView) contactView.enabled=false;
            batSeconds=0;
            int start = turn ? 1536 + ((motion == Motion.TurnBoth ? 8 : 0) + (int)run) * 48
                             : ((int)run * 8 + (int)aim) * 24;
            int count = turn ? 48 : 24;
            float duration = turn ? .8f : 55f/121f;
            if (freeze) seconds = Mathf.Min(frame, count-1) * duration / count;
            Sample = Mathf.Clamp(Mathf.FloorToInt(seconds * count / duration + .0001f), 0, count-1);
            CycleTime = freeze ? Sample * CycleLength / count : cycle;
            if (!freeze)
            {
                seconds = Mathf.Repeat(seconds + Time.deltaTime * speed, duration);
                cycle = Mathf.Repeat(cycle + Time.deltaTime * speed, CycleLength);
            }
            reader.BaseStream.Position = (start + Sample) * RecordSize;
            Vector2 receiver=ReadV(), dir=ReadV();
            float kick=reader.ReadSingle(), tug=reader.ReadSingle();
            Vector2 hips=ReadV(), facing=ReadV(), left=ReadV(), right=ReadV();
            float reload=reader.ReadSingle(), lookX=reader.ReadSingle();
            var gun = data.guns[(int)weapon];
            if (launcher)
            {
                // Additional lift and a slower return are confined to the gun sockets.
                float jolt = turn ? kick : Mathf.SmoothStep(0f, 1f, CycleTime / .049f) *
                    (1f - Mathf.SmoothStep(0f, 1f, (CycleTime - .049f) / .20f));
                float pitch = Mathf.Atan2(dir.y, dir.x) - dir.x * (.116f + .138f * jolt);
                receiver += new Vector2(-2.4f * jolt * dir.x, 2.6f - 2.4f * jolt);
                dir = new Vector2(Mathf.Cos(pitch), Mathf.Sin(pitch));
                kick = jolt;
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
            MuzzleLocal = ToLocal(root + dir*(gun.len*factor) + new Vector2(0,-.7f));
            if (muzzleMarker && muzzleMarker.parent == transform)
                muzzleMarker.localPosition = MuzzleLocal;

            for (int i=0;i<Channels;i++)
            {
                int type=reader.ReadByte(), slot=reader.ReadByte(), image=reader.ReadByte();
                int side=reader.ReadByte()-1;
                Vector2 pos;
                float rotation,sx=1,sy=1;
                Vector2 hand = side==1 ? grip : support;
                if (type < 9)
                {
                    pos=ReadV(); rotation=reader.ReadSingle(); sx=reader.ReadSingle(); sy=reader.ReadSingle();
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
                    if (launcher)
                    {
                        image = (Mathf.RoundToInt(snapped * 8f / Mathf.PI) + 16) % 16;
                        float twist = yaw - snapped;
                        Vector2 pivot = root + dir * (.306f * gun.len * factor) +
                            4f * new Vector2(-Mathf.Sin(twist), Mathf.Cos(twist));
                        float spin = Mathf.SmoothStep(0f, 60f, (CycleTime-.057f)/.209f);
                        drum.sortingOrder = i*2 + 1;
                        drum.sprite = sprites[Key(13,4,0)];
                        drum.transform.localPosition = ToLocal(pivot);
                        drum.transform.localRotation = Quaternion.Euler(0,0,-twist*Mathf.Rad2Deg - spin);
                        drum.enabled = true;
                    }
                    rotation=yaw-image*Mathf.PI/8f;
                }
                var view=views[i];
                Sprite sprite;
                if (!sprites.TryGetValue(Key(type,clothing[slot],image),out sprite))
                {
                    view.enabled=false;
                    continue;
                }
                view.enabled=true;
                view.sprite=sprite;
                view.transform.localPosition=ToLocal(pos);
                view.transform.localRotation=Quaternion.Euler(0,0,-rotation*Mathf.Rad2Deg);
                view.transform.localScale=new Vector3(sx,sy,1);
            }
        }

        void OnDestroy()
        {
            if (reader!=null) reader.Dispose();
            if (batReader!=null) batReader.Dispose();
            if (trailView) Destroy(trailView.gameObject);
            if (contactView) Destroy(contactView.gameObject);
            foreach (var sprite in batEffects) if (sprite) Destroy(sprite);
            foreach (SpriteRenderer sr in views) if (sr) Destroy(sr.gameObject);
            foreach (Sprite s in sprites.Values) if (s) Destroy(s);
        }
    }
}
