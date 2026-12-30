using System;
using UnityEngine;
using K = LastConvoy.ModuleKind;
using M = LastConvoy.ModuleId;

namespace LastConvoy
{
    internal sealed partial class FarmHud
    {
        void SequencePanel(CircuitDesk d)
        {
            var k=d.draft;
            var b=d.view;
            int row=d.row;
            bool on=k.Ordered(row), edit=on && !d.locked;
            var e=Event.current;
            var mouse=e.mousePosition;
            var picked=d.Choice;
            Box(18,84,1244,53,Slate);
            if(Button(27,92,150,36,"Tab   全部装备",false,15)) { d.ShowOrder(false); return; }
            if(d.locked) Label(198,89,800,41,"远征期间只读，可查看各部位的编排和触发条件。",16,Paper);
            else
            {
                Label(195,89,103,41,"N  试验组",15,Gray);
                int width=953/(k.catalog.presets.Length-CircuitKit.Lab);
                for(int j=CircuitKit.Lab;j<k.catalog.presets.Length;j++)
                    if(Button(298+(j-CircuitKit.Lab)*width,92,width-6,36,k.catalog.presets[j].title,k.preset==j,15))
                    { d.Preset(j); return; }
            }
            for(int j=0;j<6;j++)
            {
                int part=k.priority[j];
                int x=21+j*119;
                if(k.Holes(part)==0) { Center(x,145,113,34,"双手占用",14,Gray); continue; }
                if(Button(x,145,113,34,Locations[part]+(k.Ordered(part)?" · 编排":""),row==part,15))
                { d.ShowOrder(true,part); return; }
            }
            Right(742,144,337,36,on?"每段一个主动    /    触发分段    /    增幅跟随本段":"沿用普通连线，开启时按孔位生成顺序",14,on?Mint:Gray);
            if(!d.locked && Button(1092,145,164,34,on?"恢复普通连线":"开启本部位编排",!on,15))
            { d.ToggleOrder(); return; }

            int free=k.Holes(row),hover=-1,slot=-1;
            foreach(var n in b.ordered) if(n.plug.row==row) free--;
            int slots=d.parts.Count+free;
            int energy=0;
            var focus=b.Node(d.selected);
            for(int j=0;j<6;j++)
            {
                int x=22+j*207;
                var cell=new Rect(x,194,196,126);
                if(j>=slots)
                {
                    Box(x,194,196,126,Ink);
                    Center(x,194,196,126,j<k.Holes(row)?"常驻芯片占用":"无孔位",15,Gray);
                    continue;
                }
                bool hot=cell.Contains(mouse);
                if(hot) slot=j;
                if(j>=d.parts.Count)
                {
                    Box(x,194,196,126,hot?Cell:Slate);
                    Center(x,201,196,70,"+",31,hot?Gold:Gray);
                    Center(x,268,196,32,"拖入芯片",14,Gray);
                    continue;
                }
                var n=b.Node(d.parts[j]);
                var p=n.plug;
                if(hot) hover=p.id;
                if(n.online && p.spec.type==K.Active) energy+=n.energy;
                bool gate=p.spec.type==K.Gate;
                bool link=focus!=null && (focus.benefits.Contains(n) || n.benefits.Contains(focus) ||
                    focus.source==n || focus.target==n || n.source==focus || n.target==focus);
                Color tone=!n.online?Amber:Tint(p.spec.type);
                Box(x,194,196,126,hot || d.selected==p.id ? Gold : link ? Mint : Slate);
                Box(x+2,196,192,122,gate?Ink:Deep);
                Box(x+2,196,192,4,tone);
                string tag=gate?"触发  →":on?"第 "+(p.stage+1)+" 段  ·  "+Category(p.spec.type):Category(p.spec.type);
                Label(x+12,203,118,23,tag,14,tone);
                Right(x+127,203,58,23,n.watts+" W",14,Gray);
                Swatch(p,x+10,233,43);
                Label(x+58,232,129,43,p.spec.label,19,Paper);
                string info=n.reason!=null?"待机 · 点选查看":gate?"间隔 "+n.cd.ToString("0.##")+" 秒":
                    n.benefits.Count>0?"强化 "+n.benefits[0].Name:
                    (n.key>=0?TacticalDesk.Keys[n.key]:"自动")+"   "+(n.extra>0?"×"+(1+n.extra)+"   ":"")+n.energy+" 能量";
                Center(x+6,282,184,29,info,14,n.online?Mint:Amber);
            }
            Box(18,329,1244,47,Slate);
            Label(33,332,997,40,b.Preview(row),18,k.Fault(row)==null?Paper:Amber);
            Right(1027,332,217,40,"各段合计    "+energy+" 能量",15,Sky);

            Box(18,388,765,252,Slate);
            Label(32,394,280,35,"可用芯片    "+d.bag.Count,17,Paper);
            Label(234,394,378,35,edit?"拖到实心格替换，拖到空格追加":"常驻芯片在全部装备中调整",14,Gray);
            int pages=Math.Max(1,(d.bag.Count+11)/12);
            if(Button(625,395,36,29,"<")) { d.page=(d.page+pages-1)%pages; return; }
            Center(664,395,64,29,(d.page+1)+" / "+pages,14,Gray);
            if(Button(732,395,36,29,">")) { d.page=(d.page+1)%pages; return; }
            for(int i=0;i<12 && d.page*12+i<d.bag.Count;i++)
            {
                var p=k.Get(d.bag[12*d.page+i]);
                int x=30+i%4*186,y=434+i/4*66;
                bool hot=new Rect(x,y,180,60).Contains(mouse);
                if(hot) hover=p.id;
                Box(x,y,180,60,d.selected==p.id?Gold:hot?Gray:Ink);
                Box(x+2,y+2,176,56,hot?Cell:Deep);
                Swatch(p,x+9,y+8,43);
                Label(x+58,y+4,117,26,p.spec.label,16,Paper);
                Label(x+58,y+29,117,24,Category(p.spec.type)+"   "+p.spec.watts+" W",13,Tint(p.spec.type));
            }
            Box(795,388,467,252,Slate);
            var show=picked??k.Get(hover);
            if(show==null)
            {
                Label(817,404,423,39,"从左到右执行",20,Gold);
                Label(817,457,423,36,"把多重移过暴击触发，比较两段的数量。",16,Paper);
                Label(817,495,423,36,"命中从敌人处释放，落地从投掷物落点释放。",15,Sky);
                Label(817,535,423,36,"每条最多两次触发，按段扣能量。",15,Gray);
            }
            else
            {
                var n=b.Node(show.id);
                Swatch(show,813,405,45);
                Label(874,400,250,32,show.spec.label,20,Paper);
                Label(874,430,346,24,Category(show.spec.type)+"    #"+(show.id+1)+"    "+(n?.watts??show.spec.watts)+" W",14,Tint(show.spec.type));
                Label(815,458,425,30,show.spec.tip,15,Gray);
                string desc=n==null?"点击空格装入，或点击已有芯片替换":
                    n.reason!=null?n.reason:n.Spec.type==K.Gate?(n.source?.Name??"角色事件")+"  →  "+n.target.Name:
                    n.benefits.Count>0?"作用于 "+string.Join("、",n.benefits.ConvertAll(s=>s.Name)):
                    (n.key>=0?TacticalDesk.Keys[n.key]:"自动")+"    "+n.energy+" 能量    "+n.cd.ToString("0.##")+" 秒"+
                    (n.radius>0?"    半径 "+n.radius.ToString("0.#"):"")+(n.extra>0?"    +"+n.extra+" 发":"");
                Label(815,488,424,29,desc,15,n?.reason!=null?Amber:Mint);
                if(edit && show==picked)
                {
                    if(n==null)
                    {
                        if(Button(816,578,152,39,"追加到末尾",false,15)) { d.Place(picked.id,-1); return; }
                    }
                    else
                    {
                        if(n.Spec.type==K.Active && n.plug.stage==0)
                            for(int j=0;j<5;j++)
                                if(Button(816+j*85,527,78,34,TacticalDesk.Keys[j],n.key==j,14)) { d.BindKey(j); return; }
                        if(Button(816,578,100,39,"←  左移",false,15)) { d.Shift(-1); return; }
                        if(Button(923,578,100,39,"右移  →",false,15)) { d.Shift(1); return; }
                        if(Button(1030,578,100,39,show.enabled?"关闭":"开启",false,15)) { d.Toggle(); return; }
                        if(Button(1137,578,100,39,"卸下",false,15)) { d.Move(show.id,-1,0); return; }
                    }
                }
            }
            Box(0,650,1280,70,Ink);
            if(!d.locked)
            {
                if(Button(21,664,108,40,"撤销  Z",false,15)) { d.Undo(); return; }
                if(Button(138,664,124,40,"恢复预设",false,15)) { d.Preset(k.preset,true); return; }
                Label(276,658,670,52,d.notice!=""?d.notice:"拖动调整顺序    /    选中后按 ← → 移动    /    右键卸下    /    Tab 返回配装",15,Paper);
                if(Button(952,664,116,40,"取消  Esc",false,15)) { game.CloseCircuitPanel(); return; }
                if(Button(1077,663,181,42,"F4   应用并试射",true,17)) { game.CloseCircuitPanel(true); return; }
            }
            else if(Button(1077,663,181,42,"I   返回战斗",true,17)) { game.CloseCircuitPanel(); return; }
            if(e.type==EventType.MouseDown)
            {
                game.ConsumeHudPress();
                if(e.button==1 && edit && slot>=0 && hover>=0) d.Move(hover,-1,0);
                else if(e.button==0)
                {
                    if(edit && slot>=0 && picked!=null && !picked.Installed) d.Place(picked.id,slot);
                    else if(hover>=0 && edit) { d.drag=hover; d.start=mouse; }
                    else if(hover>=0) d.Choose(hover);
                    else d.selected=-1;
                }
                e.Use();
            }
            bool moved=(mouse-d.start).sqrMagnitude>36;
            if(d.drag>=0 && e.type==EventType.MouseUp && e.button==0)
            {
                if(!moved) d.Choose(d.drag);
                else if(slot>=0) d.Place(d.drag,slot);
                else if(new Rect(18,388,765,252).Contains(mouse) && k.Get(d.drag).Installed) d.Move(d.drag,-1,0);
                d.drag=-1;
            }
            if(d.drag>=0 && moved) Swatch(k.Get(d.drag),mouse.x-24,mouse.y-24,48);
        }
    }
}
