using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace LastConvoy
{
    internal sealed class TacticalArt : IDisposable
    {
        public readonly Sprite bench,white;
        public readonly Sprite[] gear,skills,controls;
        readonly Dictionary<int,Sprite> weapons=new Dictionary<int,Sprite>();
        readonly List<Sprite> parts=new List<Sprite>();
        public Sprite MainHand(WeaponSpec w) =>
            w.bullet==BulletKind.Rifle || !weapons.TryGetValue(w.art,out var image)?gear[0]:image;

        public TacticalArt(FarmArt farm,ConvoyLayerPreview rig)
        {
            foreach(var w in ConvoyLibrary.Gear.weapons)
            {
                if(weapons.ContainsKey(w.art)) continue;
                if(w.family==WeaponFamily.Axe || w.family==WeaponFamily.Dual)
                {
                    if(rig.WeaponIcon(w.art) is Sprite icon) weapons.Add(w.art,icon);
                    continue;
                }
                var rect=farm.Icon("gun_"+w.art+"_0");
                if(rect.width<=0 || rect.height<=0) continue;
                var part=Sprite.Create(farm.parts,rect,Vector2.one*.5f,Mathf.Max(rect.width,rect.height),0,SpriteMeshType.FullRect);
                parts.Add(part);
                weapons.Add(w.art,part);
            }
            Sprite[] Cut(string name,int[] rects)
            {
                var texture=Resources.Load<Texture2D>("Tactics/"+name);
                if(!texture) throw new System.IO.InvalidDataException("缺少战术图集 "+name);
                var result=new Sprite[rects.Length/4];
                for(int i=0;i<result.Length;i++)
                {
                    int k=i*4;
                    var rect=new Rect(rects[k],texture.height-rects[k+1]-rects[k+3],rects[k+2],rects[k+3]);
                    result[i]=Sprite.Create(texture,rect,Vector2.one*.5f,Mathf.Max(rect.width,rect.height),0,SpriteMeshType.FullRect);
                }
                return result;
            }
            // Pixel coordinates from the two source atlases in Loadout-v2.
            gear=Cut("Equipment",new[]{26,111,385,237,465,39,326,369,857,70,353,297,32,456,372,327,
                483,471,283,315,871,466,347,314,79,849,251,360,440,899,346,280,862,857,335,351});
            skills=Cut("Skills",new[]{23,32,279,270,340,31,262,274,648,18,256,297,946,33,286,263,
                18,338,271,273,341,352,260,253,633,351,280,258,954,339,279,263,18,659,285,248,
                327,653,279,257,634,671,323,225,1020,643,156,279,22,976,274,245,341,958,256,280,
                630,998,293,199,945,975,288,253});
            var cells=new int[96];
            for(int i=0;i<24;i++)
            {
                cells[i*4]=i%4*144; cells[i*4+1]=i/4*144; cells[i*4+2]=cells[i*4+3]=144;
            }
            controls=Cut("Controls",cells);
            bench=Cut("Bench",new[]{0,0,1920,1080})[0];
            var tex=Texture2D.whiteTexture;
            white=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,tex.width);
        }
        public void Dispose()
        {
            foreach(var part in parts) Object.Destroy(part);
            Object.Destroy(bench); Object.Destroy(white);
            foreach(var array in new[]{gear,skills,controls}) foreach(var s in array) Object.Destroy(s);
        }
    }

    public sealed partial class TacticalDesk
    {
        const float Px=1f/48;
        static Color RGB(int code) => new Color32((byte)(code>>16),(byte)(code>>8),(byte)code,255);
        static readonly Color Gold=RGB(0xffcf28),Ink=RGB(0x10182b),Parchment=RGB(0xfff7df),Bright=RGB(0xdce5ef),
            Body=RGB(0xc2cede),Dim=RGB(0x9baec4),Sea=RGB(0x62e4d2),Line=RGB(0x344661),Red=RGB(0xff896d),
            Plate=RGB(0x24354e),Panel=RGB(0x18263d),HotColor=RGB(0x39475d);
        readonly List<SpriteRenderer> sprites=new List<SpriteRenderer>();
        readonly List<TextMesh> texts=new List<TextMesh>();
        int pics,words,depth;
        Transform root;
        SpriteRenderer ghost;
        TacticalArt art;
        static Vector3 At(float x,float y) => new Vector3((x-960)*Px,(540-y)*Px,0);
        void Init()
        {
            art=game.TacticArt;
            root=new GameObject("Tactical loadout • V2").transform;
            root.SetParent(game.lens.transform,false);
            root.localPosition=Vector3.forward*6;
            ghost=NewImage();
            ghost.enabled=false;
        }
        SpriteRenderer NewImage()
        {
            var s=new GameObject("Panel").AddComponent<SpriteRenderer>();
            s.transform.SetParent(root,false);
            return s;
        }
        void Ghost(Vector2 p,ChipSpec spec)
        {
            if(spec==null) return;
            ghost.sprite=art.skills[spec.icon];
            ghost.enabled=true;
            ghost.color=new Color(1,1,1,.85f);
            ghost.sortingOrder=25000;
            ghost.transform.localPosition=At(p.x,p.y);
            ghost.transform.localScale=Vector3.one*(76*Px);
        }
        void Picture(Sprite s,float x,float y,float w,float h,Color? tint=null,float angle=0,bool stretch=false)
        {
            if(pics==sprites.Count) sprites.Add(NewImage());
            var r=sprites[pics++];
            r.sprite=s; r.enabled=true;
            r.color=tint??Color.white;
            r.sortingOrder=depth++;
            var t=r.transform;
            t.localPosition=At(x,y);
            t.localRotation=angle==0?Quaternion.identity:Quaternion.Euler(0,0,angle);
            var size=s.rect.size/s.pixelsPerUnit;
            float scale=Mathf.Min(w/size.x,h/size.y);
            t.localScale=stretch?new Vector3(w*Px/size.x,h*Px/size.y,1):Vector3.one*(scale*Px);
        }
        void Box(float x,float y,float w,float h,Color c)
        {
            if(w>0 && h>0) Picture(art.white,x+w/2,y+h/2,w,h,c,0,true);
        }
        void Text(float x,float y,string caption,int size,Color c,int align=0,float width=0,bool bold=false)
        {
            if(words==texts.Count)
            {
                var text=new GameObject("Caption").AddComponent<TextMesh>();
                text.transform.SetParent(root,false);
                text.richText=false;
                text.font=game.InterfaceFont;
                text.characterSize=5*Px;
                text.GetComponent<MeshRenderer>().sharedMaterial=game.InterfaceFont.material;
                texts.Add(text);
            }
            var t=texts[words++];
            var r=t.GetComponent<MeshRenderer>();
            r.sortingOrder=depth++;
            t.gameObject.SetActive(true);
            t.anchor=align==0?TextAnchor.MiddleLeft:align==1?TextAnchor.MiddleCenter:TextAnchor.MiddleRight;
            t.text=caption;
            t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            t.fontSize=size*2;
            t.color=c;
            t.transform.localPosition=At(x,y);
            t.transform.localScale=Vector3.one;
            if(width<=0) return;
            float actual=r.bounds.size.x/Px;
            if(actual>width) t.transform.localScale=Vector3.one*(width/actual);
        }
        bool Zone(float x,float y,float w,float h,Act act,int a=0,int b=0,string tip="")
        {
            var z=new Hot(new Rect(x,y,w,h),act,a,b,tip);
            zones.Add(z);
            return z.Same(hover);
        }
        void Button(float x,float y,float w,float h,string label,Act act,int i=0,bool gold=false,string tip="",int size=20)
        {
            bool hot=Zone(x,y,w,h,act,i,0,tip);
            Box(x,y,w,h,hot?Bright:gold?Gold:Plate);
            Text(x+w/2,y+h/2-1,label,size,hot||gold?Ink:Bright,1,w-9,true);
        }
        void Icon(int k,float x,float y,float size,Color? c=null) => Picture(art.controls[k],x,y,size,size,c);
        void Chip(ChipSpec c,float x,float y,float r,bool selected,bool off=false)
        {
            int shape=c==null?3:c.effect==ChipEffect.触发?2:c.effect==ChipEffect.辅助 || c.heal>0?1:0;
            Icon(shape+(selected?4:off?8:0),x,y,r*(shape==2?2.85f:2.3f));
            if(c!=null) Picture(art.skills[c.icon],x,y,r*1.51f,r*1.51f,off?new Color(.72f,.67f,.67f,.73f):Color.white);
            if(off) { Box(x+r*.49f,y-r,25,25,Red); Text(x+r*.49f+12,y-r+12,"!",19,Ink,1,0,true); }
        }
        void Paint()
        {
            pics=words=0; depth=21000; zones.Clear();
            Picture(art.bench,960,540,1920,1080);
            Header();
            Equipment();
            Backpack();
            Bar();
            if(Overview) AllSlots();
            else Detail();
            for(int i=pics;i<sprites.Count;i++) sprites[i].enabled=false;
            for(int i=words;i<texts.Count;i++) texts[i].gameObject.SetActive(false);
        }
        void Header()
        {
            Text(134,58,"战术配装",42,Parchment,0,187,true);
            Box(338,42,2,37,Line);
            Text(368,59,IsPreview?"配装草稿":"黄线信使",24,Body);
            if(game.Tactical!=null) Button(504,36,132,48,"恢复原操作",Act.Disable,0,false,"停用芯片和装备加成，恢复旧版战斗按键",18);
            Button(660,36,144,48,"F4   试射",Act.Range,0,false,"应用搭配并从靶场起点试射");
            Button(817,36,153,48,"应用   Enter",Act.Apply,0,true,"应用配装并返回，游戏中按 I 可再次配装");
            Color c=Build.load>Build.supply?Red:Gold;
            Icon(14,1018,60,32,c);
            Text(1045,59,"供电负载",22,Bright);
            Box(1165,55,266,10,Line);
            Box(1165,55,266*Mathf.Clamp01((float)Build.load/Build.supply),10,c);
            Text(1457,58,$"{Build.load} / {Build.supply} W",25,c==Gold?Parchment:Red,0,157,true);
            Icon(15,1635,60,29,Dim);
            Text(1635,59,"?",17,Dim,1,0,true);
            Zone(1000,26,668,68,Act.Info,101,0,"超载会从末端断电，可在全部插槽中优先供电给一件装备。");
            Box(1695,40,2,40,Line);
            Button(1730,35,154,50,"ESC   返回",Act.Cancel,0,false,"返回并放弃本次配装改动");
        }
        Sprite ItemArt(int i) => i==0 && Build.equipment[0].icon==0 ?
            art.MainHand(Build.weapon):art.gear[Build.equipment[i].icon];
        void Equipment()
        {
            Text(54,176,"角色装备",28,Parchment,0,0,true);
            Text(482,176,"10  /  10",21,Body,2);
            for(int k=0;k<9;k++)
            {
                int i=k==8?9:k;
                var part=Build.equipment[i];
                int x=54+k%3*147,y=227+k/3*157;
                bool selected=(Row==i || (Row==8 && i==7)) && !Overview;
                bool hot=Zone(x,y,134,144,Act.Gear,i,0,i==7?"再次点击切换左右手环":part.label+"   "+((GearSite)i));
                Icon(selected?13:12,x+67,y+72,144);
                if(hot && !selected) Box(x+7,y+137,120,2,Dim);
                if(i==7)
                {
                    Picture(art.gear[Build.equipment[8].icon],x+77,y+41,59,48);
                    Picture(art.gear[part.icon],x+57,y+65,59,48);
                }
                else Picture(ItemArt(i),x+67,y+55,i==0?101:82,76);
                string title=i==7?(Build.equipment[8].id==part.id?part.label+" ×2":"双手环"):part.label;
                Text(x+67,y+115,title,21,selected?Gold:Bright,1,124,selected);
            }
            Box(54,750,428,2,Line);
            Text(54,814,"战术血清带",22,Bright,0,0,true);
            Text(54,852,"击杀充能",19,Dim);
            for(int j=0;j<3;j++)
            {
                int x=298+j*74;
                Picture(art.skills[11],x,823,48,62);
                Box(x-20,864,40,4,Line);
                Box(x-20,864,40*Mathf.Clamp01((float)game.SerumKills/Data.killsPerDose-j),4,Red);
            }
            Zone(48,770,438,112,Act.Info,102,0,$"每击杀 {Data.killsPerDose} 只充能一格，按 G 消耗一格回复 {Data.restore} 生命。");
        }
        void Backpack()
        {
            Text(1441,176,"芯片背包",28,Parchment,0,0,true);
            Text(1866,176,$"{Draft.bag.Count}  /  {Data.capacity}",21,Body,2);
            for(int k=page*5;k<Math.Min(page*5+5,bag.Count);k++)
            {
                int y=269+k%5*101;
                var c=Data.Chip(bag[k]);
                bool selected=held==c.id;
                bool hot=Zone(1429,y-49,446,98,Act.Bag,k,0,Info(c));
                if(selected || hot) Box(1429,y-49,446,98,selected?RGB(0x353742):Plate);
                if(k%5>0) Box(1546,y-52,319,1,Line);
                Chip(c,1479,y,37,selected);
                Text(1548,y,c.label,24,selected?Gold:Bright,0,173,true);
                Text(1800,y,c.supply>0?"+"+c.supply+" W":c.watts+" W",18,c.supply>0?Sea:Dim,2,75);
                Text(1866,y,"× "+Draft.bag.FindAll(a=>a==c.id).Count,22,Body,2,58);
            }
            if(bag.Count==0) Text(1653,472,"芯片已全部装入",22,Dim,1);
            Box(1441,750,425,2,Line);
            if(bag.Count>5)
            {
                Button(1719,760,42,39,"<",Act.Page,-1);
                Text(1800,778,$"{page+1}/{(bag.Count+4)/5}",18,Body,1);
                Button(1840,760,42,39,">",Act.Page,1);
            }
            if(from>=0) Button(1441,807,425,64,"卸下所选芯片",Act.Stow);
            else
            {
                Icon(16,1454,820,28,Dim);
                Text(1484,819,Overview?"拖动芯片可跨装备换位":"点击或拖动芯片装入空槽",20,Dim);
                Text(1484,857,"右键卸下已装芯片",20,Dim);
            }
        }
        string Info(ChipSpec c)
        {
            string effect=c.effect==ChipEffect.触发 ? Data.Chip(c.source).label+"  →  "+Data.Chip(c.target).label:c.Detail;
            return $"{c.label}    {c.watts} W    {effect}";
        }
        void Bar()
        {
            Text(54,1003,"战斗技能",24,Body,0,0,true);
            for(int k=0;k<6;k++)
            {
                int x=k==5?1630:260+k*270;
                var s=Build.skills[k];
                bool on=s?.Ready==true;
                Color c=on?Bright:Dim;
                string tip=s==null?"未装配技能":s.reason??((s.row<0?"固有技能":Build.equipment[s.row].label)+"   "+s.chip.Detail);
                int key=k==5?5:Draft.keys[k];
                if(k<5) tip+="   ·   右键交换快捷键";
                if(Zone(x-10,960,233,90,Act.Ability,k,0,tip) || k==bind)
                    Box(x-10,960,233,90,k==bind?HotColor:Plate);
                if(s!=null) Picture(art.skills[s.chip.icon],x+28,1004,57,57,on?Color.white:new Color(.5f,.5f,.5f,.6f));
                else Icon(3,x+28,1004,56);
                if(k==5)
                {
                    Box(x-50,969,2,69,Line);
                    Icon(14,x+92,979,24,on?Sea:Dim);
                    Text(x+109,979,"自动触发",19,on?Sea:Dim);
                }
                else if(key<2)
                {
                    Icon(16+key,x+91,979,27,Dim);
                    Text(x+111,979,Keys[key],18,Dim);
                }
                else
                {
                    float w=key==4?53:32;
                    Box(x+83,966,w,27,Plate);
                    Text(x+83+w/2,978,Keys[key],18,Body,1,0,true);
                }
                Text(x+83,1026,s?.chip.label??"未装配",23,on?c:s!=null?Red:Dim,0,155,true);
            }
        }
        void Stat(int y,string name,string value,bool locked=false)
        {
            Text(991,y,name,22,locked?Dim:Bright);
            if(locked)
            {
                Icon(18,1118,y,23,Dim);
                Text(1136,y,"未激活",17,Dim);
            }
            Text(1343,y,value,25,locked?Dim:Sea,2,135,true);
        }
        void Detail()
        {
            int i=Row;
            var p=Build.equipment[i];
            if(i==7 || i==8) Picture(art.gear[Build.equipment[15-i].icon],767,272,172,140);
            Picture(ItemArt(i),i==7 || i==8?699:730,i==7 || i==8?346:313,
                i==0?320:i==7 || i==8?176:260,i==7 || i==8?150:236,null,i==5?7:0);
            Text(989,210,p.label+(i==7?" · 左":i==8?" · 右":""),45,Parchment,0,274,true);
            Button(1260,187,42,48,"<",Act.Alt,-1,false,"切换同部位装备，保留兼容孔位");
            Button(1310,187,42,48,">",Act.Alt,1,false,"切换同部位装备，保留兼容孔位");
            if(i==9)
            {
                Stat(293,"供电上限",Build.supply+" W");
                Stat(363,"当前负载",Build.load+" W");
                Stat(433,"剩余容量",(Build.supply-Build.load)+" W");
            }
            else
            {
                Text(990,284,"改装耐久",21,Body);
                Text(1343,282,p.endurance+" / 100",22,Bright,2,0,true);
                Box(991,315,352,7,Line); Box(991,315,3.52f*p.endurance,7,Body);
                Zone(982,264,379,71,Act.Info,105,0,"普通芯片插拔不消耗改装耐久。");
                int y=361;
                if(p.holes>0) { Stat(y,"通用算力","+"+p.holes); y+=54; }
                if(p.move!=0) { Stat(y,"移动速度",p.move.ToString("+0.#;-0.#")+"%"); y+=54; }
                if(p.armor!=0) { Stat(y,"伤害减免","+"+p.armor); y+=54; }
                if(p.damage!=0 && y<491) { Stat(y,"技能伤害",p.damage.ToString("+0.#;-0.#")+"%"); y+=54; }
                if(p.fullCooldown>0 && i<6 && y<491)
                {
                    Stat(y,"冷却缩减","+"+p.fullCooldown+"%",!Build.full[i]);
                    Zone(980,y-23,378,47,Act.Info,106,0,"本件插槽全部装满并通电后，激活冷却缩减。");
                }
                if(i==0 && y<491) Stat(y,"实战武器",Build.weapon.label);
            }
            Box(530,525,860,2,Line);
            Text(576,581,i==9?"供电状态":"芯片插槽",28,Parchment,0,0,true);
            if(p.holes>0)
            {
                Text(724,581,Busy(i)+" / "+p.holes,22,Body);
                Icon(15,812,581,29,Dim);
                Text(812,580,"?",17,Dim,1,0,true);
                Zone(786,552,57,52,Act.Info,107,0,"同一装备的孔位默认互通。重复辅助只生效一次。");
                Rail(i,680,false);
            }
            else if(i==9)
            {
                Box(640,675,640,13,Line);
                Box(640,675,640*Mathf.Clamp01((float)Build.load/Build.supply),13,Build.load>Build.supply?Red:Gold);
                Text(960,743,"总供电负载 "+Mathf.RoundToInt(100f*Build.load/Build.supply)+"%",24,Bright,1);
            }
            else Text(960,702,"无可用插槽",26,Dim,1);
            Button(1170,559,175,47,"    全部插槽  >",Act.Overview,0,false,"Tab   查看总览，点击行末可优先供电");
            Icon(19,1193,582,24,Dim);
            Hint();
        }
        int Busy(int i) => Array.FindAll(Draft.gear[i].plugs,s=>!string.IsNullOrEmpty(s)).Length;
        void AllSlots()
        {
            Box(530,138,860,762,Panel);
            Text(574,182,"全部插槽",28,Parchment,0,0,true);
            Text(727,182,Build.used+" / "+Build.holes,22,Body);
            Text(886,182,"点击行末调整供电顺序",19,Dim);
            Button(1170,160,175,47,"<   装备详情",Act.Overview);
            for(int i=0;i<6;i++)
            {
                int y=275+i*96;
                if(i==Row) Box(548,y-46,823,92,Plate);
                Box(576,y-48,769,1,Line);
                Text(566,y,Build.equipment[i].label,22,i==Row?Gold:Bright,0,148,i==Row);
                Zone(548,y-46,170,92,Act.Gear,i,1,"点击查看装备详情");
                Rail(i,y,true);
                bool pin=Draft.priority==i;
                Button(1280,y-20,84,40,pin?"优先中":"优先",Act.Pin,i,pin,"优先给这一行供电，其余按从上到下的顺序。",17);
            }
            Hint();
        }
        void Rail(int i,int y,bool compact)
        {
            var arr=Draft.gear[i].plugs;
            int n=arr.Length;
            float step=compact?95:n>=5?131:n==3?228:194;
            float r=compact?34:n>=5?43:55;
            float x0=compact?747:960-(n-1)*step/2;
            for(int j=1;j<n;j++)
                Box(x0+(j-1)*step,y-2,step,4,Build.powered[i,j] && Build.powered[i,j-1]?Sea:Line);
            for(int j=0;j<n;j++)
            {
                float x=x0+j*step;
                var c=Data.Chip(arr[j]);
                string why=Build.reason[i,j];
                bool hot=Zone(x-r-6,y-r-6,2*r+12,compact?2*r+12:r+125,Act.Slot,i,j,
                    c==null?"拖动芯片到此处，或点击选择空槽":why!=null?c.label+"   ·   "+why:Info(c));
                bool selected=hot || (focus==j && Row==i) || (held!=null && c==null);
                Chip(c,x,y,r,selected,why!=null);
                if(!compact)
                    Text(x,y+(n>=5?80:99),c?.label??(n>=5?"空槽":"装入芯片"),n>=5?19:23,
                        why!=null?Red:selected?Gold:c!=null?Bright:Dim,1,step-8,c!=null);
            }
        }
        void Hint()
        {
            Box(576,813,769,2,Line);
            bool borrowed=Build.skills[0]?.row==Row && !Overview;
            string t=Notice;
            Color color=Gold;
            if(string.IsNullOrEmpty(t))
            {
                if(held!=null) t="已选择 "+Data.Chip(held).label+"，点击插槽装入或替换。";
                else if(from>=0) t="选择其他孔位交换，或将芯片移回背包。";
                else if(focus>=0) t="从背包选择芯片装入第 "+(focus+1)+" 孔。";
                else if(!string.IsNullOrEmpty(hover.tip)) { t=hover.tip; color=Bright; }
                else if(Build.load>Build.supply) { t="超载 "+(Build.load-Build.supply)+" W，红色标记的芯片已停用。"; color=Red; }
                else if(borrowed)
                {
                    var s=Build.skills[0];
                    t=s.reason??(s.chip.label+(Row==0?"":"借用"+Build.equipment[Row].label+"插槽，")+"由主手"+Build.equipment[0].label+"触发。");
                    color=s.Ready?Body:Red;
                }
                else
                {
                    t=Overview?"同件插槽互通，拖动芯片可跨装备换位。":Build.trigger!=null && Build.skills[2].row==Row?
                        "按住 Q 开火时自动触发"+Build.skills[5].chip.label+"。":"同件插槽互通，方向键左右切换同部位装备。";
                    color=Body;
                }
            }
            if(borrowed) Picture(ItemArt(0),602,854,51,38);
            else Icon(14,600,854,27,color);
            Text(647,854,t,20,color,0,697);
        }
        public void Dispose()
        {
            if(root) { root.gameObject.SetActive(false); Object.Destroy(root.gameObject); }
        }
    }
}
