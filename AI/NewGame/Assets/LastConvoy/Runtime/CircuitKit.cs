using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using M = LastConvoy.ModuleId;
using T = LastConvoy.CircuitTag;
using K = LastConvoy.ModuleKind;

namespace LastConvoy
{
    public enum ModuleKind { Active, Support, Gate, Shape, Passive, Aura }
    public enum ModuleId { AP, Barrage, Chop, Grenade, Acid, Shock, Arc, Tower, Slide, Scan, Barrier, Multi, Pierce, Haste, Expand, Cloud, BioPower, Cool, Extend, Jump, Boost, Deploy, Follow, Blade, Drain, Save, OnChannel, OnCrit, OnBlood, OnHurt, OnBlock, OnMove, Fiber, Gland, Bone, OnHit, OnLand }

    [Flags]
    public enum CircuitTag
    {
        None=0, Gun=1, Projectile=2, Channel=4, Melee=8, Heavy=16, Area=32,
        Throw=64, Bio=128, Duration=256, Electric=512, Chain=1024, Construct=2048,
        Fixed=4096, Movement=8192, Impact=16384, Weapon=32768, Cooldown=65536, Deployable=131072
    }

    [Serializable]
    public sealed class ModuleSpec
    {
        public string id,label,kind,tags,tip;
        public int watts,icon,extra,pierce,energy,reserve,jumps;
        public float cd,damage,radius,duration,interval,scale,rate,carry;
        [NonSerialized] public ModuleId code;
        [NonSerialized] public ModuleKind type;
        [NonSerialized] public CircuitTag mask;

        internal void Read()
        {
            if(!Enum.TryParse(id,out code) || !Enum.IsDefined(typeof(M),code) ||
                !Enum.TryParse(kind,out type) || (!string.IsNullOrEmpty(tags) && !Enum.TryParse(tags,out mask)) ||
                string.IsNullOrEmpty(label) || (uint)icon>=16 || (uint)watts>999 || cd<0 || energy<0 ||
                carry<0 || carry>600 || (type==K.Gate && cd<.25f) ||
                ((code==M.OnHit || code==M.OnLand) && type!=K.Gate) ||
                ((code==M.Tower || code==M.Acid) && (interval<.05f || interval>duration)))
                throw new InvalidDataException("V3 芯片参数无效 "+id);
            if(type!=K.Active) return;
            if((mask & (T.Gun|T.Melee))!=0) mask|=T.Weapon;
            if(cd>0) mask|=T.Cooldown;
            if(code==M.AP || code==M.Grenade || code==M.Acid || code==M.Arc) mask|=T.Deployable;
        }
        public bool Accepts(T value) => (value & mask)==mask;
        public bool CharacterEvent => code==M.OnHurt || code==M.OnBlock;
        public bool SequenceOnly => code==M.OnHit || code==M.OnLand;
        public bool InSequence => type!=K.Passive && type!=K.Aura && code!=M.Save;
        public bool CanBeTarget => code==M.Shock || code==M.Acid || code==M.Arc || code==M.Grenade;
    }

    [Serializable]
    public sealed class CircuitPreset
    {
        public string title,hint,weapon;
        public int core,level;
        public bool shield;
        public string[] rows;
        public int[] sequences;
        public bool testCrit;
    }

    [Serializable]
    public sealed class CircuitCatalog
    {
        public int version;
        public float baseCrit;
        public ModuleSpec[] chips;
        public CircuitPreset[] presets;
        public static CircuitCatalog Load()
        {
            var asset=Resources.Load<TextAsset>("Tactics/Circuits");
            if(!asset) throw new InvalidDataException("缺少战术芯片 V3 配置");
            var data=JsonUtility.FromJson<CircuitCatalog>(asset.text);
            if(data?.version!=3 || data.presets==null || data.presets.Length<=CircuitKit.Lab ||
                data.chips==null || data.baseCrit<0 || data.baseCrit>.8f)
                throw new InvalidDataException("V3 配装版本或预设错误");
            var types=new HashSet<M>();
            foreach(var spec in data.chips)
            {
                spec.Read();
                if(!types.Add(spec.code)) throw new InvalidDataException("重复芯片 "+spec.id);
            }
            if(types.Count!=Enum.GetNames(typeof(M)).Length) throw new InvalidDataException("芯片表不完整");
            return data;
        }
    }

    // IDs index a fixed inventory for the life of a kit. Positions, power order,
    // key assignments and gate endpoints can change without destroying identity.
    public sealed class CircuitPlug
    {
        public readonly int id;
        public readonly ModuleSpec spec;
        public int row=-1,hole=-1,key=-1,source=-1,target=-1,order;
        public int step=-1,stage=-1;
        public bool enabled=true;
        public CircuitPlug(int id,ModuleSpec spec) { this.id=id; this.spec=spec; }
        public CircuitPlug Copy() => (CircuitPlug)MemberwiseClone();
        public M Code => spec.code;
        public bool Installed => row>=0;
    }

    public sealed partial class CircuitKit
    {
        public readonly CircuitCatalog catalog;
        public readonly int preset;
        public bool edited;
        public CircuitPreset Template => catalog.presets[preset];
        public readonly List<CircuitPlug> items=new List<CircuitPlug>();
        public int[] priority={3,5,0,1,4,2};
        public int core;
        int sequence;
        public string weapon;
        public bool Shield => Template.shield && weapon=="nailer";
        public int Supply => 20+10*(Template.level/10)+core;
        public int Holes(int row) => row switch {
            0 => Template.shield || Template.level==1 ? 3 : 6,
            1 => Template.shield ? 3 : 0,
            3 => Template.level==1 ? 3 : 6,
            2 or 4 or 5 => Template.level==1 ? 2 : 4,
            _ => 0
        };
        public CircuitPlug At(int row,int hole) => items.Find(x=>x.row==row && x.hole==hole);
        public CircuitPlug Find(M code,int row) => items.Find(x=>x.row==row && x.Code==code);
        public CircuitPlug Owner(int id) => items.Find(x=>x.target==id);
        public CircuitPlug Get(int id) => (uint)id<items.Count ? items[id] : null;
        public CircuitPlug Current(int key) => items.Find(x=>x.Installed && x.key==key);
        CircuitPlug New(ModuleSpec spec)
        {
            var part=new CircuitPlug(items.Count,spec);
            items.Add(part);
            return part;
        }
        public CircuitKit(CircuitCatalog data,int index)
        {
            catalog=data;
            preset=index;
            core=Template.core;
            weapon=Template.weapon;
            if(Template.rows?.Length!=6 || core<=0 || !Array.Exists(ConvoyLibrary.Gear.weapons,w=>w.id==weapon))
                throw new InvalidDataException("配装缺少武器、核心或部位 "+Template.title);
            for(int r=0;r<6;r++)
            {
                int h=0,gates=0,shapes=0;
                foreach(string entry in Template.rows[r].Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries))
                {
                    var tokens=entry.Split(':');
                    var spec=Array.Find(data.chips,c=>c.id==tokens[0]);
                    if(spec==null || h>=Holes(r) || tokens.Length>2) throw new InvalidDataException("预设芯片或孔位无效 "+entry);
                    if(spec.type==K.Gate && ++gates>2 || spec.type==K.Shape && ++shapes>1)
                        throw new InvalidDataException(Template.title+" 每个部位最多两个触发、一个形态");
                    var p=New(spec);
                    p.row=r; p.hole=h++; p.order=++sequence;
                    if(tokens.Length==2 && !SetKey(p.id,int.Parse(tokens[1])))
                        throw new InvalidDataException("无效技能键 "+entry);
                }
            }
            if(Template.sequences!=null)
                foreach(int row in Template.sequences)
                {
                    if((uint)row>=6 || Ordered(row)) throw new InvalidDataException("编排部位错误 "+Template.title);
                    string error=SetOrdered(row,true);
                    if(error!="") throw new InvalidDataException(Template.title+" "+error);
                    if(Fault(row)!=null) throw new InvalidDataException(Template.title+" "+Fault(row));
                }
            foreach(var p in items)
                if(p.spec.type==K.Gate && !Ordered(p.row) && !AutoBind(p))
                    throw new InvalidDataException("预设缺少唯一连线 "+p.spec.id);
            // A spare of every template makes cross-equipment edits and same-name
            // rebinding testable without an inventory or a permanent save.
            foreach(var spec in data.chips) New(spec);
        }
        CircuitKit(CircuitKit other)
        {
            catalog=other.catalog; preset=other.preset; weapon=other.weapon; edited=other.edited;
            sequence=other.sequence; core=other.core;
            priority=(int[])other.priority.Clone();
            Array.Copy(other.orderedRows,orderedRows,6);
            Array.Copy(other.faults,faults,6);
            foreach(var x in other.items) items.Add(x.Copy());
        }
        public CircuitKit Copy() => new CircuitKit(this);
        public void Reorder(int row,int position)
        {
            int i=Array.IndexOf(priority,row);
            if(i<0 || (uint)position>=priority.Length) return;
            Array.Copy(priority,Math.Min(i,position)+(i<position?1:0),
                       priority,Math.Min(i,position)+(i>position?1:0),Math.Abs(i-position));
            priority[position]=row;
        }
        public bool SetKey(int id,int key)
        {
            var p=Get(id);
            if(p==null || !p.Installed || p.spec.type!=K.Active || key< -1 || key>4 || Owner(id)!=null || p.stage>0) return false;
            bool move=p.Code==M.Slide;
            if(key>=0 && ((key==4)!=move || key==0 && (p.spec.mask & T.Weapon)==0)) return false;
            if(key>=0)
            {
                var old=Current(key);
                if(old!=null && old!=p) old.key=-1;
            }
            p.key=key;
            return true;
        }
        bool CanSource(CircuitPlug gate,CircuitPlug src) =>
            src!=null && gate.row==src.row && src.spec.type==K.Active && src.key>=0 &&
            gate.spec.Accepts(src.spec.mask) && Owner(src.id)==null;
        bool CanTarget(CircuitPlug gate,CircuitPlug dest) =>
            dest!=null && dest.row==gate.row && dest.spec.CanBeTarget &&
            !items.Exists(other=>other!=gate && (other.target==dest.id || other.source==dest.id));
        public bool Bind(int id,int source,int target)
        {
            var gate=Get(id);
            var dest=Get(target);
            if(gate==null || !gate.Installed || Ordered(gate.row) || gate.spec.SequenceOnly || gate.spec.type!=K.Gate || source==target ||
               !(gate.spec.CharacterEvent ? source==-1 : CanSource(gate,Get(source))) || !CanTarget(gate,dest)) return false;
            gate.source=source; gate.target=target; dest.key=-1;
            return true;
        }
        public void Unbind(int id)
        {
            var gate=Get(id);
            if(gate?.spec.type==K.Gate && !Ordered(gate.row)) gate.source=gate.target=-1;
        }
        public bool AutoBind(CircuitPlug gate)
        {
            if(!gate.Installed || Ordered(gate.row) || gate.spec.SequenceOnly || gate.spec.type!=K.Gate || gate.target>=0) return false;
            var sources=items.FindAll(x=>CanSource(gate,x));
            var targets=items.FindAll(x=>CanTarget(gate,x));
            return targets.Count==1 && (gate.spec.CharacterEvent || sources.Count==1) &&
                   Bind(gate.id,gate.spec.CharacterEvent ? -1 : sources[0].id,targets[0].id);
        }

        // -1 returns a chip to the bag. Reject the entire move on a conflict.
        public string Move(int id,int row,int hole=0)
        {
            var p=Get(id);
            if(p==null || row< -1 || row>=6 || row>=0 && (hole<0 || hole>=Holes(row))) return "该部位没有可用孔位";
            var old=row<0 ? null : At(row,hole);
            if(old==p) return "";
            bool Conflict(CircuitPlug add,int to)
            {
                if(add==null || to<0) return false;
                if(add.spec.type!=K.Shape && add.spec.type!=K.Gate) return false;
                int n=items.FindAll(x=>x!=p && x!=old && x.row==to && x.spec.type==add.spec.type).Count;
                return add.spec.type==K.Shape && n>=1 || add.spec.type==K.Gate && n>=2;
            }
            if(row!=p.row && (Conflict(p,row) || Conflict(old,p.row))) return "每条总线最多一个形态、两个触发门";
            int previous=p.row,step=p.step;
            if(previous!=row && (Ordered(row) || Ordered(previous)))
            {
                if(Ordered(row) && p.spec.CharacterEvent || Ordered(previous) && old?.spec.CharacterEvent==true)
                    return "受击与格挡使用普通连线，请移到未编排的部位";
                if(Ordered(row) && ExternalLink(p) || Ordered(previous) && ExternalLink(old))
                    return "此芯片仍有普通连线，请先解除";
                Detach(p,old?.step??-1);
                if(old!=null) Detach(old,step);
            }
            bool fresh=!p.Installed;
            if(old!=null)
            {
                old.row=p.row; old.hole=p.hole;
                if(!old.Installed) old.key=-1;
            }
            p.row=row; p.hole=row<0 ? -1 : hole;
            if(row<0) p.key=-1;
            else if(fresh)
            {
                p.order=++sequence;
                if(!Ordered(row) && p.spec.type==K.Active && Owner(id)==null)
                {
                    int k=p.Code==M.Slide ? 4 : (p.spec.mask & T.Weapon)!=0 ? 0 : 1;
                    if(k!=4) while(k<4 && Current(k)!=null) k++;
                    if(k!=4 || p.Code==M.Slide) SetKey(id,k);
                }
            }
            if(previous!=row)
            {
                if(Ordered(previous)) Wire(previous);
                if(Ordered(row)) Wire(row);
            }
            foreach(var gate in items)
                if(gate.row==row && row>=0 && gate.spec.type==K.Gate && gate.target<0) AutoBind(gate);
            return "";
        }
    }
}
