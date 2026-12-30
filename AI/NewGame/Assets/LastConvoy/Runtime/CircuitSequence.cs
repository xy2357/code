using System;
using System.Collections.Generic;
using K = LastConvoy.ModuleKind;
using M = LastConvoy.ModuleId;

namespace LastConvoy
{
    // Physical sockets and the attack order are independent. A gate separates
    // two stages. The two-gate socket limit bounds an attack to three stages.
    public sealed partial class CircuitKit
    {
        public const int Lab=4;
        public bool InLab => preset>=Lab;
        readonly bool[] orderedRows=new bool[6];
        readonly string[] faults=new string[6];
        public bool Ordered(int row) => (uint)row<6 && orderedRows[row];
        public string Fault(int row) => Ordered(row)?faults[row]:null;
        public List<CircuitPlug> Sequence(int row)
        {
            var parts=items.FindAll(p=>p.row==row && p.spec.InSequence);
            parts.Sort((a,b)=>Ordered(row)?a.step.CompareTo(b.step):a.hole.CompareTo(b.hole));
            return parts;
        }
        bool ExternalLink(CircuitPlug p) => p!=null && !Ordered(p.row) &&
            (p.target>=0 || items.Exists(g=>!Ordered(g.row) && (g.target==p.id || g.source==p.id)));
        static void Detach(CircuitPlug p,int step)
        {
            p.source=p.target=p.stage=-1;
            p.step=step<0?int.MaxValue:step;
        }
        public string SetOrdered(int row,bool value)
        {
            if(Holes(row)==0) return "这个部位没有孔位";
            if(Ordered(row)==value) return "";
            var parts=Sequence(row);
            if(value)
            {
                if(parts.Exists(p=>p.spec.CharacterEvent)) return "受击与格挡使用普通连线，请先移到其他部位";
                if(items.Exists(g=>g.row!=row && g.target>=0 &&
                    (Get(g.target)?.row==row || Get(g.source)?.row==row))) return "请先解除跨部位的待修复连线";
            }
            orderedRows[row]=value;
            faults[row]=null;
            for(int i=0;i<parts.Count;i++) Detach(parts[i],i);
            if(value) Wire(row);
            else foreach(var p in parts) AutoBind(p);
            return "";
        }
        // Moving a modifier through a gate transfers all of its effects, including
        // penalties. Swapping actions exchanges the payloads without moving gates.
        public string Arrange(int id,int position,bool swap=false)
        {
            var p=Get(id);
            if(p==null || !Ordered(p.row) || !p.spec.InSequence) return "请先开启该部位的编排";
            var parts=Sequence(p.row);
            if((uint)position>=parts.Count) return "已经到达边界";
            if(swap) parts[p.step]=parts[position];
            else { parts.Remove(p); parts.Insert(position,p); }
            if(swap) parts[position]=p;
            for(int i=0;i<parts.Count;i++) parts[i].step=i;
            Wire(p.row);
            return "";
        }
        void Wire(int row)
        {
            var parts=Sequence(row);
            var actions=new CircuitPlug[3];
            var links=new CircuitPlug[2];
            string issue=null;
            int stage=0;
            for(int i=0;i<parts.Count;i++)
            {
                var p=parts[i];
                Detach(p,i);
                p.stage=stage;
                if(p.spec.type==K.Gate)
                {
                    links[stage++]=p;
                    continue;
                }
                if(p.spec.type!=K.Active) continue;
                if(stage>0) p.key=-1;
                if(actions[stage]!=null) issue??="第 "+(stage+1)+" 段只能有一个主动，请在两个主动间插入触发";
                else actions[stage]=p;
            }
            for(int j=0;j<=stage;j++)
                if(actions[j]==null) issue??="第 "+(j+1)+" 段缺少主动芯片";
            faults[row]=issue;
            if(issue!=null) return;
            for(int i=0;i<stage;i++)
            {
                links[i].source=actions[i].id;
                links[i].target=actions[i+1].id;
            }
            var head=actions[0];
            if(head.key>=0) return;
            int key=head.Code==M.Slide?4:(head.spec.mask&CircuitTag.Weapon)!=0?0:1;
            while(key<4 && Current(key)!=null) key++;
            if(key<4 || head.Code==M.Slide && Current(4)==null) SetKey(head.id,key);
        }
    }
}
