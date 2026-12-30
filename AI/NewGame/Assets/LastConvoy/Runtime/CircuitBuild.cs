using System;
using System.Collections.Generic;
using UnityEngine;
using M = LastConvoy.ModuleId;
using T = LastConvoy.CircuitTag;
using K = LastConvoy.ModuleKind;

namespace LastConvoy
{
    public sealed class CircuitNode
    {
        public readonly CircuitPlug plug;
        public ModuleSpec Spec => plug.spec;
        public M Code => plug.Code;
        public int Id => plug.id;
        public T tags;
        public string reason;
        public int watts,energy,extra,pierce,jumps,key;
        public float damage,rate,radius,cd,duration,interval,leech,blood,reach=1;
        public bool online;
        public CircuitNode shape,gate,source,target,next;
        public bool Sequenced => plug.stage>=0;
        public bool SameStage(CircuitNode other) => plug.stage==other.plug.stage;
        public bool CanCarryHit => IsWeapon || Code==M.Arc || Code==M.Shock || Code==M.Tower || IsTower && Code==M.AP;
        public readonly List<CircuitNode> benefits=new List<CircuitNode>();
        public bool IsTower => (tags&T.Construct)!=0;
        public bool Follows => shape?.Code==M.Follow;
        public bool IsWeapon => !IsTower && (tags&T.Weapon)!=0;
        public string Name => Follows ? "伴飞机枪" : shape!=null ? Spec.label+"塔" : Spec.label;
        public CircuitNode(CircuitPlug chip)
        {
            plug=chip;
            key=chip.key;
            var d=Spec;
            tags=d.mask;
            energy=d.energy; extra=d.extra; pierce=d.pierce; jumps=d.jumps;
            damage=d.damage>0 ? d.damage : Code==M.Chop || d.scale==0 ? 1 : d.scale;
            radius=d.radius; cd=d.cd; rate=d.rate>0 ? d.rate : 1; duration=d.duration; interval=d.interval;
            watts=d.watts;
        }
        public void Transform(CircuitNode modifier,WeaponSpec weapon)
        {
            shape=modifier;
            if(modifier.Code==M.Follow)
            {
                tags &= ~T.Fixed;
                damage*=modifier.Spec.scale;
                return;
            }
            tags |= T.Construct|T.Fixed|T.Duration|T.Cooldown;
            interval=Mathf.Max(.4f,Code==M.AP ? weapon.interval : cd);
            damage*=.7f;
            energy=24; cd=8; duration=10;
        }
        public void Support(ModuleSpec mod)
        {
            switch(mod.code)
            {
                case M.Multi: extra+=mod.extra; damage*=mod.scale; break;
                case M.Pierce: pierce=Math.Min(5,pierce+mod.pierce); break;
                case M.Haste: rate+=mod.rate-1; break;
                case M.Expand: case M.Cloud: radius+=Spec.radius*(mod.scale-1); reach+=mod.scale-1; break;
                case M.BioPower: case M.Boost: damage*=mod.scale; break;
                case M.Cool: cd*=mod.scale; break;
                case M.Extend: duration*=mod.scale; break;
                case M.Jump: jumps+=mod.jumps; break;
                case M.Drain: leech=mod.scale; break;
                case M.Blade: blood=mod.scale; break;
            }
        }
    }

    // Single resolver for the panel and the battle. Demand is computed on the
    // legal graph first. A failed grant never consumes the remaining budget.
    public sealed class CircuitBuild
    {
        public readonly CircuitKit kit;
        public readonly WeaponSpec weapon;
        public readonly List<CircuitNode> ordered=new List<CircuitNode>();
        public readonly List<CircuitNode> gates=new List<CircuitNode>();
        public readonly CircuitNode[] keys=new CircuitNode[5],nodes;
        public int Demand { get; private set; }
        public int Spent { get; private set; }
        public int Reserved { get; private set; }
        public int Supply => kit.Supply;
        public bool Shield => kit.Shield && weapon.id==kit.weapon;
        public float Crit => Mathf.Clamp(kit.catalog.baseCrit+(Has(M.Scan) ? .05f : 0),0,.8f);
        public bool Has(M id) => effects.Contains(id);
        readonly HashSet<M> effects=new HashSet<M>();
        public CircuitNode Node(int id) => (uint)id<nodes.Length ? nodes[id] : null;
        public CircuitNode At(int row,int hole) => Node(kit.At(row,hole)?.id??-1);
        public string Preview(int row)
        {
            if(!kit.Ordered(row)) return "普通连线，增幅由同件内匹配的技能共享";
            if(kit.Fault(row)!=null) return kit.Fault(row);
            var text=new System.Text.StringBuilder();
            foreach(var n in ordered)
            {
                if(!n.Sequenced || n.plug.row!=row) continue;
                if(n.Spec.type==K.Gate)
                {
                    if(!n.online) return text+"    /    "+n.Name+" · "+n.reason;
                    text.Append("  →  ").Append(n.Name).Append("  →  ");
                }
                if(n.Spec.type!=K.Active) continue;
                if(!n.online) return n.Name+" · "+n.reason;
                if(n.key>=0) text.Append(TacticalDesk.Keys[n.key]).Append("  ");
                text.Append(n.Name);
                if(n.extra>0) text.Append(" ×").Append(1+n.extra);
            }
            return text.ToString();
        }

        public CircuitBuild(CircuitKit set,WeaponSpec actual=null)
        {
            kit=set;
            var gear=ConvoyLibrary.Gear;
            weapon=actual??gear.weapons[gear.WeaponIndex(set.weapon)];
            nodes=new CircuitNode[set.items.Count];
            var unique=new HashSet<M>();
            foreach(int row in kit.priority)
            {
                var group=new List<CircuitNode>();
                foreach(var p in kit.items)
                    if(p.row==row) group.Add(nodes[p.id]=new CircuitNode(p));
                group.Sort((a,b)=>{
                    if(a.Sequenced!=b.Sequenced) return a.Sequenced?-1:1;
                    return a.Sequenced ? a.plug.step.CompareTo(b.plug.step) : a.plug.order.CompareTo(b.plug.order);
                });
                ordered.AddRange(group);
                Resolve(group,unique);
            }
        }
        void Resolve(List<CircuitNode> group,HashSet<M> unique)
        {
            var local=new HashSet<(int,M)>();
            foreach(var n in group)
            {
                var spec=n.Spec;
                if(!n.plug.enabled) n.reason="已关闭";
                else if(n.Sequenced && kit.Fault(n.plug.row)!=null) n.reason=kit.Fault(n.plug.row);
                else if(spec.SequenceOnly && !n.Sequenced) n.reason="请在 Tab 技能编排中开启本部位";
                else if((spec.type==K.Passive || spec.type==K.Aura) && !unique.Add(n.Code)) n.reason="同名效果全身仅一次";
                else if(spec.type==K.Support && !local.Add((n.plug.stage,n.Code))) n.reason="同段增幅只计算一次";
                else if(spec.type==K.Active)
                {
                    if((n.tags&T.Gun)!=0 && weapon.family!=WeaponFamily.Direct && weapon.family!=WeaponFamily.Dual)
                        n.reason="需要枪械";
                    else if((n.tags&T.Melee)!=0 && weapon.family!=WeaponFamily.Axe) n.reason="需要消防斧";
                    else if(n.plug.key<0 && kit.Owner(n.Id)==null) n.reason="待分配按键";
                }
            }
            var shape=group.Find(n=>n.Spec.type==K.Shape && n.reason==null);
            var save=group.Find(n=>n.Code==M.Save && n.reason==null);
            foreach(var n in group)
            {
                if(save!=null) n.watts=Mathf.CeilToInt(n.Spec.watts*save.Spec.scale);
                if(n.Spec.type==K.Active && n.reason==null && shape!=null && n.SameStage(shape) && shape.Spec.Accepts(n.tags))
                {
                    n.Transform(shape,weapon);
                    // A gun converted to a deployable needs a free casting key.
                    // Keep LMB for the basic weapon, restore its binding on removal.
                    if(n.key==0)
                    {
                        int spare=1;
                        while(spare<4 && kit.Current(spare)!=null) spare++;
                        if(spare==4) n.reason="炮塔需要空闲的右键、Q 或 E";
                        else n.key=spare;
                    }
                }
            }
            foreach(var gate in group)
            {
                if(gate.Spec.type!=K.Gate || gate.reason!=null) continue;
                var p=gate.plug;
                var src=Node(p.source);
                var target=Node(p.target);
                bool fromHere=src!=null && src.plug.row==p.row;
                if(p.target<0) gate.reason="待绑定来源与目标";
                else if(target==null || target.plug.row!=p.row || !gate.Spec.CharacterEvent && !fromHere)
                    gate.reason="需要同件的来源和目标";
                else if(target.reason!=null || target.IsTower || !target.Spec.CanBeTarget)
                    gate.reason="目标不可触发";
                else if(!gate.Spec.CharacterEvent && (src.reason!=null || src.key<0 && src.gate==null))
                    gate.reason="上一段不可用";
                else if(gate.Spec.SequenceOnly && (gate.Code==M.OnHit ? !src.CanCarryHit : !gate.Spec.Accepts(src.tags)))
                    gate.reason=gate.Code==M.OnHit?"需要枪、近战、电弧、震地或机枪塔":"需要榴弹或强酸瓶落地";
                else if(!gate.Spec.CharacterEvent && !gate.Spec.SequenceOnly &&
                    (src.plug.key<0 || src.IsTower || !gate.Spec.Accepts(src.tags)))
                    gate.reason="手动来源不可用";
                else if(gate.Code==M.OnBlock && !Shield) gate.reason="需要防暴盾";
                else if(gate.Code==M.OnBlood && !group.Exists(x=>x.Code==M.Blade && x.SameStage(src) && x.reason==null))
                    gate.reason="需要血刃";
                else
                {
                    gate.source=src; gate.target=target; target.gate=gate;
                }
            }
            foreach(var n in group)
                if(n.Spec.type==K.Active && n.plug.key<0 && n.reason==null && n.gate==null)
                    n.reason="等待原触发器恢复";
            foreach(var n in group)
            {
                if(n.reason!=null) continue;
                if((n.Spec.type==K.Support && n!=save) || n.Spec.type==K.Shape)
                {
                    foreach(var a in group)
                        if(a.Spec.type==K.Active && a.reason==null && n.SameStage(a) &&
                           (n==shape ? a.shape==n : n.Spec.Accepts(a.tags))) n.benefits.Add(a);
                    if(n.benefits.Count==0) { n.reason=n.Sequenced?"这一段没有匹配的技能":"同件没有匹配的技能"; continue; }
                }
                Demand+=n.watts;
            }
            // A shape and its first beneficiary are indivisible. A gate can be
            // disabled without disabling the hand-fired source it listens to.
            foreach(var n in group)
                if(n.reason==null && n.Spec.type==K.Active && n.key>=0 && Grant(n,n.shape))
                    keys[n.key]=n;
            foreach(var n in group)
            {
                if(n.reason!=null || n.Spec.type!=K.Gate) continue;
                if(n.source!=null && !n.source.online)
                    n.reason=n.target.reason="来源未供电";
                else
                {
                    // A trauma gate without the power to pay for Blood Blade
                    // would occupy watts but could never receive an event.
                    var blade=n.Code==M.OnBlood ? group.Find(x=>x.Code==M.Blade && x.SameStage(n.source) && x.reason==null) : null;
                    if(Grant(n,n.target,blade))
                    {
                        gates.Add(n);
                        if(n.Sequenced) n.source.next=n;
                    }
                }
            }
            // Auras and passives precede optional supports even when a support
            // was inserted first. Within a tier, use the stable install order.
            foreach(var n in group)
            {
                if(n.reason!=null || n.Spec.type!=K.Aura && n.Spec.type!=K.Passive) continue;
                if(Reserved+n.Spec.reserve>75) n.reason="保留量超出上限";
                else if(Grant(n)) { effects.Add(n.Code); Reserved+=n.Spec.reserve; }
            }
            if(shape!=null && shape.reason==null && !shape.online) shape.reason="形态与技能需一起通电";
            foreach(var n in group)
            {
                if(n.reason!=null || n.Spec.type!=K.Support) continue;
                if(n==save) { Grant(n); continue; }
                if(!n.benefits.Exists(a=>a.online)) { n.reason="受益技能未通电"; continue; }
                if(n.online || Grant(n)) foreach(var a in n.benefits) if(a.online) a.Support(n.Spec);
            }
        }
        bool Grant(CircuitNode n,CircuitNode paired=null,CircuitNode required=null)
        {
            int total=n.watts+(paired==null || paired.online ? 0 : paired.watts);
            if(required!=null && !required.online) total+=required.watts;
            if(Spent+total>Supply)
            {
                n.reason="供电不足，还差 "+(total+Spent-Supply)+" W";
                if(paired!=null && paired.Spec.type==K.Active) paired.reason=n.reason;
                return false;
            }
            Spent+=total;
            n.online=true;
            if(paired!=null) paired.online=true;
            if(required!=null) required.online=true;
            return true;
        }
    }
}
