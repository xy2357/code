using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LastConvoy
{
    public enum GearSite { 主手, 副手, 头部, 躯干, 手部, 足部, 护符, 手环, 右手环, 动力核心 }
    // The first six effects map to the six slots on the V2 combat strip.
    public enum ChipEffect { 主射击, 榴弹, 引导射击, 炮塔, 位移, 毒区, 辅助, 触发, 被动 }
    [Flags] public enum SkillTags { 无=0, 投射物=1, 范围=2, 毒素=4, 召唤=8 }

    [Serializable]
    public sealed class TacticalItem
    {
        public string id,label,weapon;
        public GearSite slot;
        public int icon,holes,endurance,armor,supply;
        public float damage,move,fullCooldown;
        public bool Fits(int i) => (int)slot==i || (i==8 && slot==GearSite.手环);
    }

    [Serializable]
    public sealed class ChipSpec
    {
        public string id,label,source,target;
        public ChipEffect effect;
        public SkillTags tags;
        public int icon,watts,damage,extra,pierce,heal,supply;
        public float rate,scale,spread,radius,range,duration,cooldown,interval,area,boost,haste;
        public bool Active => effect<=ChipEffect.毒区;
        public SkillTags Accepts => effect switch {
            ChipEffect.主射击 or ChipEffect.引导射击 => SkillTags.投射物,
            ChipEffect.榴弹 => SkillTags.范围,
            ChipEffect.炮塔 => SkillTags.召唤,
            ChipEffect.毒区 => SkillTags.范围|SkillTags.毒素,
            _ => SkillTags.无
        };
        public string Detail
        {
            get
            {
                switch(effect)
                {
                    case ChipEffect.主射击: case ChipEffect.引导射击: return $"实弹武器   伤害 {scale}%   射速 ×{rate:0.##}";
                    case ChipEffect.榴弹: return $"伤害 {damage}   半径 {radius}   冷却 {cooldown:0.#} 秒";
                    case ChipEffect.毒区: return $"每 {interval:0.##} 秒 {damage} 伤害   持续 {duration} 秒";
                    case ChipEffect.位移: return $"位移沿途伤害 {damage}   冷却 {cooldown:0.##} 秒";
                    case ChipEffect.炮塔: return $"伤害 {damage}   持续 {duration} 秒   冷却 {cooldown} 秒";
                    case ChipEffect.触发: return $"同件装备内触发   间隔 {cooldown:0.##} 秒";
                    case ChipEffect.被动: return supply>0?$"全身供电 +{supply} W":$"击杀时回复 {heal} 生命";
                    default:
                        string s=tags+"  ";
                        if(extra>0) s+=$" 弹数 +{extra}";
                        if(pierce>0) s+=$" 穿透 +{pierce}";
                        if(haste!=0) s+=$" 射速 {haste:+0;-0}%";
                        if(area!=0) s+=$" 半径 {area:+0;-0}%";
                        if(boost!=0) s+=$" 伤害 {boost:+0;-0}%";
                        return s;
                }
            }
        }
    }

    [Serializable] public sealed class TacticalPiece
    {
        public string item;
        public string[] plugs;
    }

    [Serializable] public sealed class TacticalSet
    {
        public TacticalPiece[] gear;
        public List<string> bag;
        public string[] innate;
        // Maps handler index to physical control. Only a permutation is legal.
        public int[] keys;
        public void SwapKeys(int a,int b) => (keys[a],keys[b])=(keys[b],keys[a]);
        public int priority=-1;
        public TacticalSet Copy() => JsonUtility.FromJson<TacticalSet>(JsonUtility.ToJson(this));

        public string Equip(TacticalItem item,int i,int capacity)
        {
            if(i<0 || i>=gear.Length || !item.Fits(i)) return "装备部位不匹配";
            var old=gear[i];
            var plugs=new string[item.holes];
            var excess=new List<string>();
            for(int j=0;j<old.plugs.Length;j++)
            {
                string id=old.plugs[j];
                if(j<plugs.Length) plugs[j]=id;
                else if(!string.IsNullOrEmpty(id)) excess.Add(id);
            }
            for(int j=0;j<plugs.Length && excess.Count>0;j++)
                if(string.IsNullOrEmpty(plugs[j])) { plugs[j]=excess[0]; excess.RemoveAt(0); }
            if(bag.Count+excess.Count>capacity) return "背包空间不足，无法收回多出的芯片";
            bag.AddRange(excess);
            gear[i]=new TacticalPiece { item=item.id,plugs=plugs };
            return "";
        }

        public string Install(string id,int i,int j)
        {
            if(!bag.Remove(id)) return "背包中没有这枚芯片";
            string old=gear[i].plugs[j];
            if(!string.IsNullOrEmpty(old)) bag.Add(old);
            gear[i].plugs[j]=id;
            return "";
        }
        public string Remove(int i,int j,int capacity)
        {
            var row=gear[i].plugs;
            if(string.IsNullOrEmpty(row[j])) return "";
            if(bag.Count>=capacity) return "背包已满，可拖动芯片直接交换";
            bag.Add(row[j]);
            row[j]="";
            return "";
        }
        public void Swap(int i,int j,int a,int b)
        {
            var first=gear[i].plugs;
            var second=gear[a].plugs;
            (first[j],second[b])=(second[b],first[j]);
        }
    }

    [Serializable]
    public sealed class TacticalData
    {
        public int capacity,killsPerDose,restore;
        public TacticalItem[] items;
        public ChipSpec[] chips;
        public TacticalSet start;
        public TacticalItem Item(string id) => Array.Find(items,p=>p.id==id);
        public ChipSpec Chip(string id) => Array.Find(chips,c=>c.id==id);
        public static TacticalData Load() => Parse(Resources.Load<TextAsset>("Tactics/Loadout")?.text);
        public static TacticalData Parse(string text)
        {
            var d=JsonUtility.FromJson<TacticalData>(text);
            if(d==null) throw new InvalidDataException("找不到战术配装配置");
            d.Validate();
            return d;
        }
        static void Require(bool ok,string message)
        {
            if(!ok) throw new InvalidDataException(message);
        }
        public void Validate()
        {
            Require(items!=null && chips!=null && start!=null,"装备、芯片或默认搭配为空");
            Require(capacity>=1 && capacity<=999 && killsPerDose>=1 && killsPerDose<=1000 &&
                restore>=1 && restore<=100,"背包容量 1–999，充能击杀数 1–1000，血清回复量 1–100");
            var ids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Unique(string id,string label)
            {
                Require(!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(label) &&
                    id.Trim()==id && ids.Add(id),"名称为空或 ID 重复 "+id);
            }
            foreach(var p in items)
            {
                Require(p!=null,"装备为空");
                Unique(p.id,p.label);
                Require((uint)p.slot<10 && (uint)p.icon<9 && (uint)p.holes<=6 &&
                    (p.slot<GearSite.护符 ? p.holes>=1 : p.holes==0),p.label+" 武器与防具需要 1–6 孔，其他部位无孔");
                Require((uint)p.endurance<=100 && (uint)p.armor<=100 && (uint)p.supply<=9999 &&
                    p.damage>=-90 && p.damage<=500 && p.move>=-90 && p.move<=200 &&
                    p.fullCooldown>=0 && p.fullCooldown<=80,p.label+" 属性越界");
                if(p.slot==GearSite.主手)
                    Require(Array.Exists(ConvoyLibrary.Gear.weapons,w=>w.id==p.weapon),p.label+" 缺少武器 "+p.weapon);
                if(p.slot==GearSite.动力核心) Require(p.supply>0,p.label+" 必须提供电力");
            }
            ids.Clear();
            foreach(var c in chips)
            {
                Require(c!=null,"芯片为空");
                Unique(c.id,c.label);
                Require((uint)c.icon<16 && (uint)c.effect<=8 && (uint)c.watts<=999 &&
                    (uint)c.damage<=10000 && (uint)c.heal<=100 && (uint)c.supply<=999 &&
                    (uint)c.extra<=8 && (uint)c.pierce<=5 && c.boost>=-90 && c.boost<=500 &&
                    c.haste>=-80 && c.haste<=300 && c.area>=-80 && c.area<=300 &&
                    c.cooldown>=0 && c.cooldown<=300 && c.duration>=0 && c.duration<=120 &&
                    c.radius>=0 && c.radius<=1000 && c.range>=0 && c.range<=1280 && c.interval>=0 && c.interval<=20 &&
                    c.spread>=0 && c.spread<=120 && c.rate>=0 && c.rate<=5 && c.scale>=0 && c.scale<=500,
                    c.label+" 数值越界");
                if(c.effect==ChipEffect.辅助) Require(c.tags!=0 && (uint)c.tags<=15,c.label+" 需要适用标签");
                if(c.effect==ChipEffect.被动 && c.supply>0) Require(c.watts==0,"供电芯片自身功耗须为零");
                if(c.Accepts==SkillTags.投射物) Require(c.rate>=.1f && c.scale>=1,c.label+" 需要伤害倍率与射速倍率");
                if(c.Active && c.Accepts!=SkillTags.投射物)
                    Require(c.radius>0 && c.cooldown>=.1f && c.damage>0,c.label+" 需要有效半径、冷却和伤害");
                if(c.effect==ChipEffect.毒区 || c.effect==ChipEffect.炮塔)
                    Require(c.interval>=.05f && c.duration>=c.interval,c.label+" 作用时间须不小于间隔，间隔至少 0.05 秒");
            }
            foreach(var c in chips)
                if(c.effect==ChipEffect.触发)
                    Require(Chip(c.source)?.effect==ChipEffect.引导射击 && Chip(c.target)?.effect==ChipEffect.毒区 &&
                        c.cooldown>=.1f,c.label+" 需要引导射击来源、毒区目标与触发间隔");
            ValidateSet(start);
        }
        public void ValidateSet(TacticalSet set)
        {
            Require(set?.gear?.Length==10 && set.bag!=null && set.innate!=null &&
                set.priority>=-1 && set.priority<6,"默认搭配需要 10 件装备，优先部位填写 -1 或 0–5");
            Require(set.keys?.Length==5,"须指定五个手动按键");
            int mask=0;
            foreach(int key in set.keys)
            {
                Require((uint)key<5 && (mask & 1<<key)==0,"快捷键重复或无效");
                mask|=1<<key;
            }
            for(int i=0;i<10;i++)
            {
                var p=set.gear[i];
                var part=Item(p?.item);
                Require(part!=null && part.Fits(i) && p.plugs?.Length==part.holes,"检查部位与孔数 "+(GearSite)i);
                foreach(var id in p.plugs)
                    Require(string.IsNullOrEmpty(id) || Chip(id)!=null,"不存在的芯片 "+id);
            }
            Require(set.bag.Count<=capacity,"芯片背包已满");
            foreach(var id in set.bag) Require(Chip(id)!=null,"不存在的备用芯片 "+id);
            foreach(var id in set.innate)
                Require(string.IsNullOrEmpty(id) || Chip(id) is ChipSpec c && c.Active && c.watts==0 && c.effect!=ChipEffect.毒区,
                    "固有技能应为免供电的手动技能 "+id);
        }
    }

    public sealed class CombatSkill
    {
        public readonly ChipSpec chip;
        public readonly int row,hole;
        public string reason;
        public bool Ready => string.IsNullOrEmpty(reason);
        public int extra,pierce;
        public float damage,rate,radius,cooldown;
        internal CombatSkill(ChipSpec spec,int i,int j,string why)
        {
            chip=spec;
            row=i;
            hole=j;
            reason=why;
            damage=spec.Accepts==SkillTags.投射物 ? spec.scale*.01f : spec.damage;
            rate=spec.rate;
            radius=spec.radius;
            cooldown=spec.cooldown;
        }
    }

    // Power is decided before matching supports. A dead end never grants
    // an affix or powers a trigger. Source and target must share a host.
    public sealed class TacticalBuild
    {
        public readonly CombatSkill[] skills=new CombatSkill[6];
        public readonly string[,] reason=new string[6,6];
        public readonly bool[,] powered=new bool[6,6];
        public readonly bool[] full=new bool[6];
        public readonly int load,supply,used,armor,heal,holes;
        public readonly float move,damage,cdr;
        public readonly WeaponSpec weapon;
        public readonly ChipSpec trigger;
        public readonly TacticalItem[] equipment=new TacticalItem[10];

        public TacticalBuild(TacticalData data,TacticalSet set,WeaponSpec actual=null)
        {
            data.ValidateSet(set);
            var chips=new ChipSpec[6,6];
            for(int i=0;i<10;i++)
            {
                var p=equipment[i]=data.Item(set.gear[i].item);
                armor+=p.armor;
                move+=p.move;
                damage+=p.damage;
                supply+=p.supply;
                holes+=p.holes;
                for(int j=0;j<p.holes;j++)
                {
                    var c=chips[i,j]=data.Chip(set.gear[i].plugs[j]);
                    if(c==null) continue;
                    used++;
                    load+=c.watts;
                    if(c.effect==ChipEffect.被动) supply+=c.supply;
                }
            }
            move=Mathf.Clamp(1+move*.01f,.25f,3);
            damage=Mathf.Clamp(1+damage*.01f,.1f,10);
            var weapons=ConvoyLibrary.Gear;
            weapon=actual ?? weapons.weapons[weapons.WeaponIndex(equipment[0].weapon)];
            // Pin one row first, then consume in visual order. Never skip an
            // expensive plug just to turn on a cheaper one at the end.
            int spent=0;
            for(int k=-1;k<6;k++)
            {
                int i=k<0 ? set.priority : k;
                if(i<0 || (k>=0 && i==set.priority)) continue;
                full[i]=true;
                var seen=new HashSet<string>();
                for(int j=0;j<equipment[i].holes;j++)
                {
                    var c=chips[i,j];
                    if(c==null) { full[i]=false; continue; }
                    spent+=c.watts;
                    powered[i,j]=spent<=supply || c.watts==0;
                    if(!powered[i,j]) { reason[i,j]="供电不足"; full[i]=false; }
                    else if(c.effect==ChipEffect.辅助 && !seen.Add(c.id))
                        reason[i,j]="同名辅助只生效一次";
                    else if(c.effect==ChipEffect.被动) heal+=c.heal;
                }
                if(full[i]) cdr+=equipment[i].fullCooldown;
            }
            cdr=Mathf.Clamp(cdr,0,80);
            for(int i=0;i<6;i++)
            for(int j=0;j<equipment[i].holes;j++)
            {
                var c=chips[i,j];
                if(c==null || !c.Active) continue;
                int key=(int)c.effect;
                if(c.Accepts==SkillTags.投射物 && weapon.bullet==BulletKind.None && reason[i,j]==null)
                    reason[i,j]="需要实弹武器";
                var other=skills[key];
                if(other!=null && (other.Ready || reason[i,j]!=null))
                {
                    reason[i,j]??="该按键已有技能";
                    continue;
                }
                skills[key]=new CombatSkill(c,i,j,reason[i,j]);
            }
            foreach(string id in set.innate)
            {
                if(string.IsNullOrEmpty(id)) continue;
                var c=data.Chip(id);
                int key=(int)c.effect;
                if(skills[key]?.Ready!=true)
                    skills[key]=new CombatSkill(c,-1,-1,c.Accepts==SkillTags.投射物 &&
                        weapon.bullet==BulletKind.None?"需要实弹武器":null);
            }
            var channel=skills[2];
            var auto=skills[5];
            for(int i=0;i<6;i++)
            for(int j=0;j<equipment[i].holes;j++)
            {
                var c=chips[i,j];
                if(c?.effect!=ChipEffect.触发 || !powered[i,j]) continue;
                if(trigger==null && channel?.Ready==true && auto?.Ready==true && channel.row==i && auto.row==i &&
                   channel.chip.id==c.source && auto.chip.id==c.target) trigger=c;
                else reason[i,j]="同件装备缺少可用的来源或目标";
            }
            if(auto?.Ready==true && trigger==null) auto.reason=reason[auto.row,auto.hole]="缺少同件引导技能或触发芯片";
            for(int i=0;i<6;i++)
            for(int j=0;j<equipment[i].holes;j++)
            {
                var c=chips[i,j];
                if(c?.effect!=ChipEffect.辅助 || reason[i,j]!=null) continue;
                bool applies=false;
                foreach(var skill in skills)
                {
                    if(skill==null || skill.row!=i || !skill.Ready || (skill.chip.Accepts & c.tags)==0) continue;
                    applies=true;
                    skill.extra=Math.Min(8,skill.extra+c.extra);
                    skill.pierce=Math.Min(5,skill.pierce+c.pierce);
                    skill.damage*=1+c.boost*.01f;
                    skill.rate*=1+c.haste*.01f;
                    skill.radius*=1+c.area*.01f;
                }
                if(!applies) reason[i,j]="同件装备没有匹配的技能";
            }
            foreach(var s in skills)
            {
                if(s==null) continue;
                s.cooldown*=1-cdr*.01f;
                s.damage=Mathf.Clamp(s.damage*damage,.01f,s.chip.Accepts==SkillTags.投射物?10:10000);
                s.rate=Mathf.Clamp(s.rate,.1f,5);
                s.radius=Mathf.Clamp(s.radius,0,1280);
            }
        }
    }
}
