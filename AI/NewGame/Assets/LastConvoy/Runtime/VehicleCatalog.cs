using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LastConvoy
{
    // Stable indices in Vehicles.json. Part IDs, never list indices, identify
    // installed gear. All mount and collision measurements are logical pixels.
    public enum VehicleSlot { Paint, Tires, Armor, Bumper, Engine, Gun }

    [Serializable]
    public sealed class VehicleFrame
    {
        public string id, label, body, brakes, turntable;
        public Vector2 turret, bumper, engine, exhaust;
        public float halfWidth, front, rear;
    }

    [Serializable]
    public sealed class VehicleMods
    {
        public int health, impactDamage, damage, magazine, pierceKills;
        public float maxSpeed, cruiseSpeed, steerSpeed, impactGuard;
        public float shotsPerSecond, spread, bulletSpeed, reloadSeconds;

        internal void Add(HighwaySettings s)
        {
            checked
            {
                s.health+=health;
                s.maxSpeed+=maxSpeed;
                s.cruiseSpeed+=cruiseSpeed;
                s.steerSpeed+=steerSpeed;
                s.impactDamage+=impactDamage;
                s.impactGuard+=impactGuard;
                s.damage+=damage;
                s.shotsPerSecond+=shotsPerSecond;
                s.magazine+=magazine;
                s.bulletSpeed+=bulletSpeed;
                s.reloadSeconds+=reloadSeconds;
                s.spread+=spread;
                s.pierceKills+=pierceKills;
            }
        }
    }

    [Serializable]
    public sealed class VehiclePart
    {
        public VehicleSlot slot;
        public string id, label, frame, art, alt;
        public float barrel, spacing, extraWidth, extraFront;
        public VehicleMods stats = new VehicleMods();
        public bool Fits(string chassis,VehicleSlot position) =>
            slot==position && (string.IsNullOrEmpty(frame) || frame==chassis);
    }

    [Serializable]
    public sealed class VehicleKit
    {
        public string id, label, frame;
        public string[] parts;

        public VehicleKit Copy() => new VehicleKit {
            id=id, label=label, frame=frame, parts=(string[])parts.Clone()
        };

        public bool Matches(VehicleKit other)
        {
            if(other==null || other.frame!=frame || parts.Length!=other.parts.Length) return false;
            for(int i=0;i<parts.Length;i++) if(parts[i]!=other.parts[i]) return false;
            return true;
        }
    }

    [Serializable]
    public sealed class VehicleCatalog
    {
        public static readonly string[] Slots={"车身涂装","轮胎","车身装甲","前撞角","发动机","主武器"};
        public VehicleFrame[] frames;
        public VehiclePart[] parts;
        public VehicleKit[] presets;

        public static VehicleCatalog Load()
        {
            var asset=Resources.Load<TextAsset>("Vehicles");
            if(!asset) throw new InvalidDataException("缺少 Vehicles.json");
            return Parse(asset.text);
        }

        public static VehicleCatalog Parse(string json)
        {
            var data=JsonUtility.FromJson<VehicleCatalog>(json);
            if(data==null) throw new InvalidDataException("车辆配置为空");
            data.Validate();
            return data;
        }

        public VehiclePart Part(string id) => Array.Find(parts,p=>p.id==id);
        public VehicleFrame Frame(string id) => Array.Find(frames,f=>f.id==id);

        public static Sprite SpriteFor(string art)
        {
            if(string.IsNullOrWhiteSpace(art) || art.Contains("/") || art.Contains("\\"))
                throw new InvalidDataException("请填写 Highway 文件夹中的贴图名称");
            var sprite=Resources.Load<Sprite>("Highway/"+art);
            if(!sprite || sprite.pixelsPerUnit!=64 || (sprite.pivot-sprite.rect.size*.5f).sqrMagnitude>.01f)
                throw new InvalidDataException("检查车辆贴图 "+art+"，需居中、64 PPU");
            return sprite;
        }

        public bool Compatible(VehicleKit kit)
        {
            if(kit==null || kit.parts==null || kit.parts.Length!=Slots.Length || Frame(kit.frame)==null)
                return false;
            for(int i=0;i<Slots.Length;i++)
                if(Part(kit.parts[i])?.Fits(kit.frame,(VehicleSlot)i)!=true) return false;
            return true;
        }

        public void Validate()
        {
            if(frames==null || frames.Length==0 || parts==null || presets==null || presets.Length==0)
                throw new InvalidDataException("至少需要一个车型及一套完整预设");
            var ids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Identity(string id,string label)
            {
                if(string.IsNullOrWhiteSpace(id) || id.Trim()!=id || string.IsNullOrWhiteSpace(label) || !ids.Add(id))
                    throw new InvalidDataException("请检查名称或重复的 ID "+id);
            }
            void Limit(float x,float lo,float hi,string name)
            {
                if(!(x>=lo && x<=hi)) throw new InvalidDataException(name+" 范围为 "+lo+"～"+hi);
            }
            foreach(var f in frames)
            {
                if(f==null) throw new InvalidDataException("车型为空");
                Identity(f.id,f.label);
                SpriteFor(f.body); SpriteFor(f.brakes); SpriteFor(f.turntable);
                Limit(f.halfWidth,8,90,f.label+" 碰撞半宽");
                Limit(f.front,8,120,f.label+" 前长");
                Limit(f.rear,8,120,f.label+" 后长");
                foreach(var pt in new[]{f.turret,f.bumper,f.engine,f.exhaust})
                {
                    Limit(pt.x,-96,96,f.label+" 挂点 X");
                    Limit(pt.y,-144,144,f.label+" 挂点 Y");
                }
            }
            ids.Clear();
            foreach(var p in parts)
            {
                if(p==null || p.stats==null) throw new InvalidDataException("缺少零件或属性");
                Identity(p.id,p.label);
                if((uint)p.slot>=Slots.Length || (!string.IsNullOrEmpty(p.frame) && Frame(p.frame)==null))
                    throw new InvalidDataException(p.label+" 的车型或槽位无效");
                if(!string.IsNullOrEmpty(p.art) || p.slot==VehicleSlot.Gun || p.slot==VehicleSlot.Tires)
                    SpriteFor(p.art);
                if(p.slot==VehicleSlot.Tires) SpriteFor(p.alt);
                if(p.slot==VehicleSlot.Gun)
                {
                    var art=SpriteFor(p.art);
                    Limit(p.barrel,1,art.rect.width/4,p.label+" 炮管长度");
                    Limit(p.spacing,0,art.rect.height/2,p.label+" 枪口间距");
                }
                Limit(p.extraWidth,0,36,p.label+" 额外半宽");
                Limit(p.extraFront,0,52,p.label+" 车头延伸");
                // A part can be selectable in the garage without belonging to any preset.
                // Validate those deltas too, before they reach the live stat accumulator.
                var m=p.stats;
                Limit(m.health,-100000,100000,p.label+" 耐久修正");
                Limit(m.impactDamage,-10000,10000,p.label+" 碰撞损失修正");
                Limit(m.impactGuard,-5,5,p.label+" 碰撞保护修正");
                Limit(m.maxSpeed,-20,20,p.label+" 极速修正");
                Limit(m.cruiseSpeed,-20,20,p.label+" 巡航速度修正");
                Limit(m.steerSpeed,-25,25,p.label+" 转向速度修正");
                Limit(m.damage,-10000,10000,p.label+" 单发伤害修正");
                Limit(m.shotsPerSecond,-40,40,p.label+" 射速修正");
                Limit(m.magazine,-500,500,p.label+" 弹匣容量修正");
                Limit(m.reloadSeconds,-30,30,p.label+" 换弹时间修正");
                Limit(m.spread,-45,45,p.label+" 散布修正");
                Limit(m.bulletSpeed,-120,120,p.label+" 弹速修正");
                Limit(m.pierceKills,-5,5,p.label+" 穿透次数修正");
            }
            ids.Clear();
            foreach(var k in presets)
            {
                if(k==null || !Compatible(k)) throw new InvalidDataException("零件缺失或槽位不符 "+k?.label);
                Identity(k.id,k.label);
            }
        }

        public VehicleBuild Assemble(VehicleKit choice,HighwaySettings road)
        {
            if(!Compatible(choice)) throw new InvalidDataException("这套零件不适配当前车型");
            road.Validate();
            return new VehicleBuild(this,choice,road);
        }
    }

    // The garage, inspector and actual truck all consume this exact layer list.
    public readonly struct VehicleLayer
    {
        public readonly Sprite sprite;
        public readonly Vector2 anchor;
        public readonly bool gun;
        public VehicleLayer(string art,Vector2 anchor,bool gun)
        {
            sprite=VehicleCatalog.SpriteFor(art);
            this.anchor=anchor;
            this.gun=gun;
        }
    }

    public sealed class VehicleBuild
    {
        public readonly VehicleKit kit;
        public readonly string chassis, gunName;
        public readonly VehicleLayer[] layers;
        public readonly Sprite secondTread, brakeLights;
        public readonly Vector2 turret,exhaust;
        public readonly float barrel,halfSpacing,halfWidth,front,rear;
        public readonly HighwaySettings basis,stats;

        internal VehicleBuild(VehicleCatalog catalog,VehicleKit choice,HighwaySettings road)
        {
            kit=choice.Copy();
            var preset=Array.Find(catalog.presets,p=>p.id==choice.id && p.Matches(choice))
                       ?? Array.Find(catalog.presets,p=>p.Matches(choice));
            kit.id=preset?.id ?? "";
            kit.label=preset?.label ?? "自定义";
            var f=catalog.Frame(kit.frame);
            chassis=f.label;
            VehiclePart Item(VehicleSlot slot) => catalog.Part(kit.parts[(int)slot]);
            var gun=Item(VehicleSlot.Gun);
            gunName=gun.label;
            turret=f.turret;
            exhaust=f.exhaust;
            barrel=gun.barrel;
            halfSpacing=gun.spacing*.5f;
            halfWidth=f.halfWidth;
            front=f.front;
            rear=f.rear;
            basis=road.Copy();
            stats=road.Copy();
            foreach(var id in kit.parts)
            {
                var p=catalog.Part(id);
                p.stats.Add(stats);
                halfWidth=Mathf.Max(halfWidth,f.halfWidth+p.extraWidth);
                front=Mathf.Max(front,f.front+p.extraFront);
            }
            // Apply limits once after summing every part. Keep difficulty,
            // pack spacing and the editor's original road profile independent.
            stats.health=Mathf.Clamp(stats.health,1,100000);
            stats.maxSpeed=Mathf.Clamp(stats.maxSpeed,stats.minSpeed,20);
            stats.cruiseSpeed=Mathf.Clamp(stats.cruiseSpeed,stats.minSpeed,stats.maxSpeed);
            stats.steerSpeed=Mathf.Clamp(stats.steerSpeed,1,25);
            stats.impactDamage=Mathf.Clamp(stats.impactDamage,0,10000);
            stats.impactGuard=Mathf.Clamp(stats.impactGuard,.16f,5);
            stats.damage=Mathf.Clamp(stats.damage,1,10000);
            stats.shotsPerSecond=Mathf.Clamp(stats.shotsPerSecond,1,40);
            stats.bulletSpeed=Mathf.Clamp(stats.bulletSpeed,5,120);
            stats.spread=Mathf.Clamp(stats.spread,0,45);
            stats.reloadSeconds=Mathf.Clamp(stats.reloadSeconds,.1f,30);
            stats.magazine=Mathf.Clamp(stats.magazine,1,500);
            stats.pierceKills=Mathf.Clamp(stats.pierceKills,0,5);
            stats.Validate();
            var stack=new List<VehicleLayer>(9);
            void Layer(string name,Vector2 anchor=default,bool upper=false)
            {
                if(!string.IsNullOrEmpty(name)) stack.Add(new VehicleLayer(name,anchor,upper));
            }
            Layer(Item(VehicleSlot.Tires).art);
            Layer(f.body);
            Layer(Item(VehicleSlot.Paint).art);
            Layer(Item(VehicleSlot.Engine).art,f.engine);
            Layer(Item(VehicleSlot.Armor).art);
            Layer(Item(VehicleSlot.Bumper).art,f.bumper);
            Layer(f.turntable,turret);
            Layer(gun.art,turret,true);
            layers=stack.ToArray();
            secondTread=VehicleCatalog.SpriteFor(Item(VehicleSlot.Tires).alt);
            brakeLights=VehicleCatalog.SpriteFor(f.brakes);
        }
    }
}
