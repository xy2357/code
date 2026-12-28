using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LastConvoy
{
    // The catalogue order is the selection order. Stable string IDs identify
    // content in tools and events. Art indices remain local to an atlas.
    public enum WeaponFamily { Direct, Launcher, Bat, Dual, Axe }
    public enum BulletKind { None, Pistol, Rifle, Buckshot }
    public enum ReloadStyle { Nails, Shells, Rifle, Cell, Drum, Dual }
    public enum CueType { Fire, Charge, Contact, Miss, Reload, Roll, Recover }
    public readonly struct ActionCue
    {
        public readonly CueType type;
        public readonly string source;
        public readonly Vector2 position;
        public readonly int index;
        public ActionCue(CueType type, string source, Vector2 position, int index=0)
        {
            this.type=type; this.source=source; this.position=position; this.index=index;
        }
    }

    // Sample positions are 60 Hz. Distances are in the original 1280x720
    // coordinate space, angles in degrees, other durations in seconds.
    [Serializable] public sealed class StrikeSpec
    {
        public string label;
        public int start, length, contact, hold, damage, knock;
        public float reach, halfAngle, step;
    }
    [Serializable] public sealed class ActionSpec
    {
        public string id;
        public WeaponFamily family;
        public float comboWindow, chargeTime;
        public StrikeSpec[] strikes;
    }
    [Serializable] public sealed class WeaponSpec
    {
        public string id, label, action, hint;
        public int art, capacity, pool, damage, fx, hotkey;
        public float reload, interval, blastRadius;
        public bool keepForTrial;
        public ReloadStyle reloadStyle;
        public float reloadMount, reloadTilt, handDelay;
        public float knock, bossKnock;
        public float blastFalloff, flightTimeScale, arcHeightScale;
        // World travel in logical pixels/second. Spread is the whole fan in degrees.
        public BulletKind bullet;
        public float bulletSpeed, spread;
        public int pellets;
        public ActionSpec Action { get; internal set; }
        public WeaponFamily family => Action.family;
        public bool Melee => family==WeaponFamily.Bat || family==WeaponFamily.Axe;
    }
    [Serializable] public sealed class ItemSpec
    {
        public string id, label;
        public int art;
    }
    [Serializable] public sealed class WeaponLook
    {
        public string label;
        public WeaponFamily family;
        public int art;
    }
    [Serializable] public sealed class SlotSpec
    {
        public string label;
        public ItemSpec[] items;
    }
    [Serializable] public sealed class OutfitSpec
    {
        public string label;
        public int[] pieces;
    }
    [Serializable] public sealed class RollSpec
    {
        public string id;
        public float duration, distance, invulnerable, cooldown;
    }

    // Transient inputs shared between simulation and presentation. The rig
    // can be re-sampled while frozen without repeating any gameplay events.
    public struct ActionPose
    {
        public WeaponSpec weapon;
        public Vector2 rightAim, leftAim;
        public float rightAge, leftAge, charge, swing, reloadProgress;
        public bool charging, swinging, impact;
        public StrikeSpec strike;
    }
    public struct ActorFrame
    {
        public ConvoyLayerPreview.Direction run, aim, rollDirection;
        public bool moving, rolling, sliding, batHit;
        public float distance, dt, shotAge, rollPhase;
        public int batFrame;
        public ActionPose action;
    }
    public interface IActorAnimator
    {
        void SampleFrame(ActorFrame frame);
        Vector2 MuzzleLocal { get; }
        Vector2 OffMuzzleLocal { get; }
        bool Turning { get; }
    }

    [Serializable] public sealed class ConvoyLibrary
    {
        public const string ResourcePath="ConvoyLayers/Gear";
        public SlotSpec[] slots;
        public OutfitSpec[] presets;
        public WeaponSpec[] weapons;
        public WeaponLook[] weaponLooks;
        public string startWeapon, trialWeapon;
        public string[] rangeWeapons;
        public ActionSpec[] actions;
        public RollSpec roll;
        // Rebuilt on validation. The authoring draft can still be edited and
        // reordered between validations, so verify the cached ID on lookup.
        Dictionary<string,int> indices;
        int[] hotkeys;
        static ConvoyLibrary cached;
        public static ConvoyLibrary Gear
        {
            get
            {
                if (cached!=null) return cached;
                var asset=Resources.Load<TextAsset>(ResourcePath);
                if (!asset) throw new InvalidDataException("Missing "+ResourcePath);
                return cached=Parse(asset.text);
            }
        }
#if UNITY_6000_3_OR_NEWER
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
#endif
        public static void ResetCache() => cached=null;

        public static ConvoyLibrary Parse(string json)
        {
            var result=JsonUtility.FromJson<ConvoyLibrary>(json);
            if (result==null) throw new InvalidDataException("Missing equipment data");
            result.Validate();
            return result;
        }
        public int Limit(int slot,int index) =>
            Mathf.Clamp(index,0,(slot==5?weapons.Length:slots[slot].items.Length)-1);
        public int WeaponIndex(string id)
        {
            if(id!=null && indices!=null && indices.TryGetValue(id,out int index) &&
               index<weapons.Length && weapons[index].id==id) return index;
            for (int i=0;i<weapons.Length;i++) if (weapons[i].id==id) return i;
            throw new InvalidDataException("武器 ID 不存在 / "+id);
        }
        public int WeaponForKey(int number) => number>=5 && number<=9 ? hotkeys[number]-1 : -1;

        static void Require(bool test, string message)
        {
            if (!test) throw new InvalidDataException("Gear / "+message);
        }
        public void Validate()
        {
            Require(slots!=null && slots.Length==5,"Expected 5 clothing slots");
            var ids=new HashSet<string>();
            foreach (var slot in slots)
            {
                Require(slot!=null && slot.items!=null && slot.items.Length>0,"Empty clothing slot");
                foreach (var item in slot.items)
                    Require(item!=null && !string.IsNullOrEmpty(item.id) && ids.Add(item.id) &&
                        item.art>=-1 && item.art<65535 && !string.IsNullOrEmpty(item.label),"Invalid clothing item / "+slot.label);
            }
            Require(presets!=null && presets.Length>0,"No outfits");
            foreach (var preset in presets)
            {
                Require(preset!=null && preset.pieces!=null && preset.pieces.Length==slots.Length,"Incomplete outfit");
                for(int i=0;i<slots.Length;i++)
                    Require(Limit(i,preset.pieces[i])==preset.pieces[i],"Invalid reference in "+preset.label);
            }
            var drivers=new Dictionary<string,ActionSpec>();
            Require(actions!=null,"Missing actions");
            foreach (var a in actions)
            {
                Require(a!=null && !string.IsNullOrWhiteSpace(a.id) && !drivers.ContainsKey(a.id) &&
                        Enum.IsDefined(typeof(WeaponFamily),a.family),"Invalid action");
                drivers.Add(a.id,a);
                if (a.family!=WeaponFamily.Bat && a.family!=WeaponFamily.Axe) continue;
                Require(a.strikes!=null && a.strikes.Length>0,"No contact windows / "+a.id);
                if(a.family==WeaponFamily.Axe) Require(a.chargeTime>0 && a.strikes.Length==2,"Axe needs tap + charge");
                if(a.family==WeaponFamily.Bat) Require(a.comboWindow>=0 && a.strikes.Length<=3,"Invalid bat chain");
                foreach (var s in a.strikes)
                    Require(s!=null && s.start>=0 && s.contact>=0 && s.hold>=0 && s.contact+s.hold<s.length &&
                        s.reach>0 && s.step>=0 && s.halfAngle>0 && s.halfAngle<=180 && s.damage>0 &&
                        (a.family!=WeaponFamily.Bat || s.start+s.length<=127),"Invalid strike / "+a.id);
            }
            Require(weaponLooks!=null && weaponLooks.Length>0,"请配置武器外观");
            var looks=new HashSet<(WeaponFamily,int)>();
            foreach(var look in weaponLooks)
                Require(look!=null && !string.IsNullOrWhiteSpace(look.label) && look.art>=0 && look.art<65535 &&
                    Enum.IsDefined(typeof(WeaponFamily),look.family) && looks.Add((look.family,look.art)),
                    "武器外观重复或无效 / "+look?.label);
            var capacities=new Dictionary<int,int>();
            Require(weapons!=null && weapons.Length>0,"No weapons");
            indices=new Dictionary<string,int>(weapons.Length);
            hotkeys=new int[10];
            for(int i=0;i<weapons.Length;i++)
            {
                var w=weapons[i];
                Require(w!=null && !string.IsNullOrWhiteSpace(w.id) && ids.Add(w.id) &&
                        w.id==w.id.Trim() && !string.IsNullOrWhiteSpace(w.label),"武器名称缺失或 ID 重复、无效 / "+w?.id);
                Require(!string.IsNullOrEmpty(w.action) && drivers.ContainsKey(w.action),"找不到动作 / "+w.id);
                w.Action=drivers[w.action];
                Require(looks.Contains((w.family,w.art)),"外观与动作类型不匹配 / "+w.id);
                if (w.bullet!=BulletKind.None)
                {
                    Require(Enum.IsDefined(typeof(BulletKind),w.bullet) &&
                        (w.family==WeaponFamily.Direct || w.family==WeaponFamily.Dual) &&
                        w.bulletSpeed>0 && !float.IsInfinity(w.bulletSpeed) &&
                        w.pellets>=1 && w.pellets<=w.damage && w.pellets<=32 &&
                        w.spread>=0 && w.spread<=180 &&
                        (w.pellets==1 ? w.spread==0 : w.spread>0),"请检查弹速、弹丸数、总伤害和散布角 / "+w.id);
                }
                indices.Add(w.id,i);
                Require(w.hotkey==0 || (w.hotkey>=5 && w.hotkey<=9 && hotkeys[w.hotkey]==0),"快捷键重复或超出 5–9 / "+w.id);
                if(w.hotkey!=0) hotkeys[w.hotkey]=i+1;
                if (w.Melee) { Require(w.capacity==0,"Melee capacity / "+w.id); continue; }
                Require(w.pool>=0 && w.capacity>0 && w.reload>0 && w.interval>0 && w.damage>0 &&
                    w.fx>=0 && w.fx<4 && w.knock>=0 && w.bossKnock>=0 &&
                    !float.IsInfinity(w.reload+w.interval+w.knock+w.bossKnock),"请检查弹匣、伤害、射击间隔、换弹时间和击退 / "+w.id);
                if(w.family==WeaponFamily.Launcher)
                    Require(w.blastRadius>0 && w.blastFalloff>=0 && w.blastFalloff<=1 &&
                        w.flightTimeScale>0 && w.arcHeightScale>=0 &&
                        !float.IsInfinity(w.blastRadius+w.flightTimeScale+w.arcHeightScale),"榴弹参数无效 / "+w.id);
                bool styleOk=w.family==WeaponFamily.Dual ? w.reloadStyle==ReloadStyle.Dual :
                    w.family==WeaponFamily.Launcher ? w.reloadStyle==ReloadStyle.Drum :
                    w.reloadStyle>=ReloadStyle.Nails && w.reloadStyle<=ReloadStyle.Cell;
                Require(styleOk && w.handDelay>=0 && w.handDelay<=.4f &&
                    w.reloadMount>=0 && w.reloadMount<=1 && w.reloadTilt>=0 && w.reloadTilt<=80,
                    "换弹配件、插入点、角度或左右手间隔无效 / "+w.id);
                Require(!capacities.TryGetValue(w.pool,out int previous) || previous==w.capacity,
                        w.label+" 与共用弹匣 "+w.pool+" 的容量不一致，可改为独立弹匣");
                capacities[w.pool]=w.capacity;
            }
            WeaponIndex(startWeapon);
            WeaponIndex(trialWeapon);
            Require(rangeWeapons!=null && rangeWeapons.Length>0,"F4 靶场至少需要一把远程武器");
            var range=new HashSet<string>();
            foreach(string id in rangeWeapons)
                Require(range.Add(id) && !weapons[WeaponIndex(id)].Melee,"F4 靶场不支持重复项或近战武器 / "+id);
            Require(roll!=null && !string.IsNullOrWhiteSpace(roll.id) && roll.duration>0 && roll.distance>0 &&
                roll.invulnerable>=0 && roll.invulnerable<=roll.duration && roll.cooldown>=roll.duration,"Roll timing");
        }
    }
}
