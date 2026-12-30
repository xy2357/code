using System;
using UnityEngine;
using K = LastConvoy.ModuleKind;
using M = LastConvoy.ModuleId;

namespace LastConvoy
{
    internal sealed partial class FarmHud
    {
        static readonly Color Deep=new Color32(15,24,41,255), Slate=new Color32(27,41,61,255),
            Sky=new Color32(116,204,255,255), Amber=new Color32(255,163,97,255), Iris=new Color32(193,164,255,255);
        static readonly string[] Locations={"主手","副手","头部","躯干","手部","足部"};
        static Color Tint(K kind) => kind switch {
            K.Active=>Gold, K.Gate=>Iris, K.Support=>Sky, K.Shape=>Amber, _=>Mint
        };
        static string Category(K kind) => kind switch {
            K.Active=>"主动", K.Gate=>"触发", K.Support=>"增幅",
            K.Shape=>"形态", K.Passive=>"被动", _=>"光环"
        };
        static string Binding(CircuitKit kit,CircuitPlug p)
        {
            if(p.key>=0) return TacticalDesk.Keys[p.key];
            if(kit.Owner(p.id)!=null) return "自动";
            return Category(p.spec.type);
        }
        void SpriteTile(Sprite sprite,float x,float y,float size) =>
            Tile(sprite.texture,sprite.rect,x,y,size,size);
        void Swatch(CircuitPlug p,float x,float y,float size)
        {
            SpriteTile(game.TacticArt.skills[p.spec.icon],x,y,size);
        }
        bool TabButton(int x,int y,int w,string label,bool active)
        {
            var rect=new Rect(x,y,w,39);
            bool over=rect.Contains(Event.current.mousePosition);
            Box(x,y,w,39,active?Gold:over?Cell:Slate);
            if(!active && over) Box(x,y+36,w,3,Gold);
            Center(x,y,w,39,label,16,active?Ink:Paper);
            return Click(rect);
        }

        void CircuitMenu(CircuitDesk d)
        {
            var e=Event.current;
            var mouse=e.mousePosition;
            var b=d.view;
            var k=d.draft;
            int lack=Math.Max(0,b.Demand-b.Supply);
            var cursor=d.Choice;
            var picked=b.Node(d.selected);
            Box(0,0,1280,720,Deep);
            Box(0,0,1280,4,Gold);
            Box(0,4,1280,69,Ink);
            SpriteTile(game.TacticArt.gear[8],20,13,49);
            Label(79,9,132,30,d.arranging?"技能编排":"战术配装",23,Paper);
            Label(80,39,140,23,d.locked?"远征中  /  只读":"07  号公路    /    V3",13,Gold);
            for(int i=0;i<4;i++)
                if(TabButton(210+111*i,18,106,(i+1)+"  "+k.catalog.presets[i].title,k.preset==i))
                { d.Preset(i); return; }
            if(TabButton(654,18,109,"F8  编排试验",k.InLab)) { d.Preset(CircuitKit.Lab); return; }
            Label(777,11,225,24,"供电    "+b.Spent+"  /  "+b.Supply+" W",17,Paper);
            Right(997,11,239,24,"总需求 "+b.Demand+" W"+(lack>0?"    缺 "+lack+" W":"    余 "+(b.Supply-b.Spent)+" W"),15,lack>0?Amber:Mint);
            Box(778,43,456,10,Cell);
            Box(778,43,456*b.Spent/(float)b.Supply,10,lack>0?Gold:Mint);
            if(d.arranging) { SequencePanel(d); return; }
            Box(18,85,790,454,Slate);
            if(Button(29,90,147,30,"Tab   技能编排",false,15)) { d.ShowOrder(true); return; }
            Label(195,89,356,34,"拖动部位排序   /   拖动芯片装入   /   右键卸下",14,Gray);
            Right(560,89,232,34,d.TestWeapon?"试换中   "+b.weapon.label:b.weapon.label+"    Lv."+k.Template.level,14,Sky);
            int overRow=-1,overHole=-1,hover=-1,rank=-1;
            var art3=game.TacticArt;
            for(int i=0;i<6;i++)
            {
                int row=k.priority[i],slots=k.Holes(row);
                float y=126+i*68;
                var part=new Rect(25,y,150,63);
                if(mouse.y>=y && mouse.y<=y+65 && mouse.x<806) rank=i;
                bool on=part.Contains(mouse);
                Box(part.x,y,150,63,on||d.dragRow==row?Cell:Deep);
                if(rank==i && d.dragRow>=0) Box(24,y,777,3,Gold);
                Center(26,y,24,63,(i+1).ToString(),15,i==0?Gold:Gray);
                var image=row==0?art3.MainHand(b.weapon):art3.gear[row];
                if(slots>0) SpriteTile(image,48,y+11,41);
                string name=row==1?(b.Shield?"防暴盾":slots==0?"双手占用":"副手"):Locations[row];
                int spent=0;
                foreach(var n in b.ordered) if(n.plug.row==row && n.online) spent+=n.watts;
                Label(94,y+8,77,23,name,15,slots==0?Gray:Paper);
                Label(94,y+32,77,22,spent+" W"+(k.Ordered(row)?" 编排":""),13,Mint);
                if(on && e.type==EventType.MouseDown && e.button==0 && !d.locked)
                { d.start=mouse; d.dragRow=row; e.Use(); }
                if(slots==0) Label(195,y,490,61,"双手武器已占用此位置",14,Gray);
                for(int j=0;j<slots;j++)
                {
                    int x=181+j*103;
                    var n=b.At(row,j);
                    var cell=new Rect(x,y,98,63);
                    bool hot=cell.Contains(mouse);
                    if(hot) { overRow=row; overHole=j; hover=n?.Id??-1; }
                    Box(x,y,98,63,Deep);
                    if(n==null)
                    {
                        Box(x+2,y+2,94,59,hot?Cell:Slate);
                        Center(x,y,98,63,"+",25,hot?Gold:Gray);
                        continue;
                    }
                    var p=n.plug;
                    Color c=n.online?Tint(p.spec.type):Amber;
                    bool linked=picked!=null && (picked.benefits.Contains(n) || n.benefits.Contains(picked) ||
                        picked.source==n || picked.target==n || n.source==picked || n.target==picked);
                    bool focus=d.selected==n.Id || d.source==n.Id;
                    if(hot || focus || linked)
                    {
                        Box(x,y,98,63,focus?Gold:linked?Mint:Gray);
                        Box(x+2,y+2,94,59,Cell);
                    }
                    Box(x+3,y+3,3,56,c);
                    Swatch(p,x+9,y+4,33);
                    Center(x+41,y+2,54,18,n.online?(n.key>=0?TacticalDesk.Keys[n.key]:Binding(k,p)):"待机",12,c);
                    Center(x+41,y+20,54,17,n.watts+" W",12,n.online?Gray:Amber);
                    Center(x+4,y+36,92,24,p.spec.label,14,n.online?Paper:Amber);
                }
            }

            Box(18,549,790,89,Slate);
            Label(32,552,180,27,"动力核心   "+k.core+" W",15,Paper);
            Label(204,552,170,27,"基础   "+(b.Supply-k.core)+" W",14,Gray);
            Label(332,552,235,27,"能量   "+(100-b.Reserved)+"    保留   "+b.Reserved,14,Mint);
            if(!d.locked && Button(662,555,132,26,"切换动力核心",false,14)) { d.Core(); return; }
            for(int key=0;key<5;key++)
            {
                int x=29+key*154;
                var n=b.keys[key];
                string title=n?.Name??(key==0?"普通攻击":key==4?"翻滚":"空位");
                Box(x,586,148,41,Deep);
                Center(x,586,44,41,TacticalDesk.Keys[key],14,Gold);
                Center(x+44,586,100,41,title,14,n!=null?Paper:Gray);
                if(n!=null && Click(new Rect(x,586,148,41))) d.Choose(n.Id);
            }

            Box(819,85,443,196,Slate);
            Box(819,290,443,348,Slate);
            int pages=Math.Max(1,(d.bag.Count+11)/12);
            Label(835,293,211,38,"芯片背包    "+d.bag.Count,17,Paper);
            if(Button(1107,298,36,28,"<")) { d.page=(d.page+pages-1)%pages; return; }
            Center(1145,297,64,29,(d.page+1)+" / "+pages,14,Gray);
            if(Button(1210,298,36,28,">")) { d.page=(d.page+1)%pages; return; }
            int bagHover=-1;
            for(int i=0;i<12 && d.page*12+i<d.bag.Count;i++)
            {
                var item=k.Get(d.bag[d.page*12+i]);
                int x=831+i%3*141,y=337+i/3*73;
                var hot=new Rect(x,y,136,67).Contains(mouse);
                if(hot) hover=bagHover=item.id;
                Color tone=Tint(item.spec.type);
                Box(x,y,136,67,d.selected==item.id?Gold:hot?Gray:Deep);
                Box(x+2,y+2,132,63,d.selected==item.id || hot?Cell:Deep);
                Swatch(item,x+7,y+11,43);
                Label(x+53,y+7,80,27,item.spec.label,14,Paper);
                Label(x+53,y+33,80,23,Category(item.spec.type)+" "+item.spec.watts+"W",12,tone);
            }

            // With a selection, keep its controls stable while moving to them.
            var show=cursor??k.Get(hover);
            if(show!=null) Inspector(d,show);
            else
            {
                Label(839,99,399,36,k.Template.title,21,Gold);
                Label(839,145,400,31,k.Template.hint,15,Paper);
                Label(839,186,401,30,"点选芯片查看数值、作用目标和按键。",15,Sky);
                Label(839,216,400,30,"拖动部位改变顺序，单击部位直接置顶。",15,Gray);
            }

            Box(0,649,1280,71,Ink);
            if(d.locked)
            {
                if(e.type==EventType.MouseDown && hover>=0) { d.Choose(hover); e.Use(); }
                Label(24,649,785,70,"正式远征期间锁定配装，可查看技能、功耗和绑定关系。",16,Paper);
                if(Button(1084,662,174,43,"I   返回战斗",true)) game.CloseCircuitPanel();
                return;
            }
            if(Button(20,664,103,40,"撤销  Z",false,15)) { d.Undo(); return; }
            if(Button(130,664,120,40,"恢复预设",false,15)) { d.Preset(k.preset,true); return; }
            int offset=265;
            if(k.preset==3)
            {
                if(Button(261,664,127,40,k.Find(M.Shock,-1)!=null?"装入震地":"手套置顶",false,15))
                { d.Lesson(); return; }
                offset=401;
            }
            string msg=d.notice!=""?d.notice: d.TestWeapon?"试换只影响预览，试射时还原预设武器":k.Template.hint;
            Label(offset,661,954-offset,45,msg,15,d.gate>=0?Iris:lack>0?Amber:Gray);
            if(Button(964,662,115,44,"取消  Esc",false,15)) { game.CloseCircuitPanel(); return; }
            if(Button(1087,662,172,44,"F4   应用并试射",true,17)) { game.CloseCircuitPanel(true); return; }

            if(e.type==EventType.MouseDown)
            {
                game.ConsumeHudPress();
                if(e.button==1)
                {
                    if(overRow>=0 && hover>=0) d.Move(hover,-1,0);
                    else d.selected=d.gate=d.source=-1;
                }
                else if(e.button==0)
                {
                    if(d.gate>=0 && hover>=0) d.Choose(hover);
                    else if(hover>=0)
                    {
                        if(overRow>=0 && cursor!=null && !cursor.Installed) d.Move(cursor.id,overRow,overHole);
                        else { d.drag=hover; d.start=mouse; }
                    }
                    else if(overRow>=0 && cursor!=null) d.Move(cursor.id,overRow,overHole);
                    else d.selected=-1;
                }
                e.Use();
            }
            bool moved=(mouse-d.start).sqrMagnitude>36;
            if(e.type==EventType.MouseUp && e.button==0)
            {
                if(d.dragRow>=0 && rank>=0) d.Pin(d.dragRow,moved?rank:0);
                else if(d.drag>=0)
                {
                    if(!moved) d.Choose(d.drag);
                    else if(overRow>=0) d.Move(d.drag,overRow,overHole);
                    else if((bagHover>=0 || new Rect(819,290,443,348).Contains(mouse)) && k.Get(d.drag).Installed)
                        d.Move(d.drag,-1,0);
                }
                d.drag=d.dragRow=-1;
            }
            if(d.drag>=0 && moved) Swatch(k.Get(d.drag),mouse.x-24,mouse.y-24,48);
        }

        void Inspector(CircuitDesk d,CircuitPlug p)
        {
            var n=d.view.Node(p.id);
            var spec=p.spec;
            var k=d.draft;
            Swatch(p,835,98,48);
            Label(896,95,223,32,spec.label,20,Paper);
            Right(1118,96,126,32,Category(spec.type)+"    "+(n?.watts??spec.watts)+" W",15,Tint(spec.type));
            Label(896,126,354,23,spec.tip,13,Gray);
            string desc=n?.reason??"";
            if(n==null) desc="拖入装备孔位，或选中后点击目标孔位";
            else if(desc=="")
            {
                if(spec.type==K.Gate)
                    desc=(n.source?.Name??"角色事件")+"  →  "+n.target.Name+"     最短间隔 "+Mathf.Max(n.cd,n.target.cd).ToString("0.##")+" 秒";
                else if(n.benefits.Count>0)
                    desc="作用于   "+string.Join("、",n.benefits.ConvertAll(x=>x.Name));
                else if(spec.type==K.Active)
                    desc=n.Name+"   "+(n.gate!=null?n.gate.Name:TacticalDesk.Keys[n.key])+"   "+n.energy+" 能量"+
                        (n.cd>0?"    "+n.cd.ToString("0.##")+" 秒":"")+(n.extra>0?"   +"+n.extra+" 发":"")+
                        (n.radius>0?"   半径 "+n.radius.ToString("0.#"):"");
                else desc="已启用   "+spec.tip;
            }
            Label(836,154,408,29,desc,15,n?.reason!=null?Amber:Mint);
            Label(836,181,408,25,"实例 #"+(p.id+1)+"    "+(p.Installed?Locations[p.row]+"  /  第 "+(p.hole+1)+" 孔":"背包")+
                (n?.online==true?"    已通电":"")+(n?.shape!=null?"    "+n.shape.Name:""),13,Gray);
            if(d.locked || p.id!=d.selected || n==null) return;
            if(k.Ordered(p.row) && spec.InSequence)
            {
                if(Button(836,220,130,37,"编辑技能编排",false,14)) d.ShowOrder(true,p.row);
            }
            else if(spec.type==K.Gate)
            {
                if(Button(836,220,108,37,"指定连线",d.gate>=0,14)) d.Link(false);
                if(Button(951,220,90,37,"解除",false,14)) d.Link(true);
            }
            else if(spec.type==K.Active && k.Owner(p.id)!=null)
            {
                if(Button(836,220,128,37,"解除自动绑定",false,14))
                {
                    d.selected=k.Owner(p.id).id;
                    d.Link(true);
                    d.selected=p.id;
                }
            }
            else if(spec.type==K.Active)
            {
                for(int i=0;i<5;i++)
                    if(Button(834+i*54,221,50,36,TacticalDesk.Keys[i],n.key==i,13)) d.BindKey(i);
            }
            if(Button(1106,221,65,36,p.enabled?"关闭":"开启",false,14)) d.Toggle();
            if(Button(1178,221,68,36,"卸下",false,14)) d.Move(p.id,-1,0);
        }
    }
}
