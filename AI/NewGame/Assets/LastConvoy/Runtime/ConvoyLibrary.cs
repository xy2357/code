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
        public float rightAge, leftAge, charge, swing;
        public bool charging, swinging, impact;
        public StrikeSpec strike;
    }
    public struct ActorFrame
    {
        public ConvoyLayerPreview.Direction run, aim, rollDirection;
        public bool moving, rolling, batHit;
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
        public ActionSpec[] actions;
        public RollSpec roll;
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
            for (int i=0;i<weapons.Length;i++) if (weapons[i].id==id) return i;
            throw new InvalidDataException("Unknown weapon "+id);
        }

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
            var capacities=new Dictionary<int,int>();
            var keys=new HashSet<int>();
            Require(weapons!=null && weapons.Length>0,"No weapons");
            foreach (var w in weapons)
            {
                Require(w!=null && !string.IsNullOrWhiteSpace(w.id) && ids.Add(w.id) &&
                        w.art>=0 && w.art<65535 && !string.IsNullOrEmpty(w.label),"Weapon ID or art");
                Require(!string.IsNullOrEmpty(w.action) && drivers.ContainsKey(w.action),"Unknown driver / "+w.id);
                w.Action=drivers[w.action];
                if (w.bullet!=BulletKind.None)
                {
                    Require(Enum.IsDefined(typeof(BulletKind),w.bullet) &&
                        (w.family==WeaponFamily.Direct || w.family==WeaponFamily.Dual) &&
                        w.bulletSpeed>0 && !float.IsInfinity(w.bulletSpeed) &&
                        w.pellets>=1 && w.pellets<=w.damage && w.pellets<=32 &&
                        w.spread>=0 && w.spread<=180 &&
                        (w.pellets==1 ? w.spread==0 : w.spread>0),"Invalid bullet / "+w.id);
                }
                Require(w.hotkey==0 || (w.hotkey>=5 && w.hotkey<=9 && keys.Add(w.hotkey)),"Hotkey / "+w.id);
                if (w.Melee) { Require(w.capacity==0,"Melee capacity / "+w.id); continue; }
                Require(w.pool>=0 && w.pool<256 && w.capacity>0 && w.reload>0 && w.interval>0 && w.damage>0 && w.fx>=0 &&
                    (w.family!=WeaponFamily.Launcher || w.blastRadius>0),"Invalid firearm / "+w.id);
                Require(!capacities.TryGetValue(w.pool,out int previous) || previous==w.capacity,
                        "Conflicting capacities in pool "+w.pool);
                capacities[w.pool]=w.capacity;
            }
            Require(roll!=null && !string.IsNullOrWhiteSpace(roll.id) && roll.duration>0 && roll.distance>0 &&
                roll.invulnerable>=0 && roll.invulnerable<=roll.duration && roll.cooldown>=roll.duration,"Roll timing");
        }
    }
}
