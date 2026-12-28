using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;
using static LastConvoy.FarmMap;

namespace LastConvoy
{
    // A camera-space service bay, on the same 1280 x 720 grid as FarmHud.
    // Repaint only on selection changes, not on every simulation frame.
    internal sealed class GarageView
    {
        readonly Transform root;
        Transform car;
        readonly Font font;
        readonly Sprite pixel;
        readonly List<TextMesh> labels=new List<TextMesh>();
        readonly List<SpriteRenderer> boxes=new List<SpriteRenderer>();
        int words,blocks;
        static readonly Color Ink=new Color32(15,21,40,255), Night=new Color32(23,31,53,255),
            Cell=new Color32(38,50,76,255), Active=new Color32(56,72,102,255),
            Paper=new Color32(255,248,223,255), Gold=new Color32(255,201,20,255),
            Gray=new Color32(178,196,219,255), Good=new Color32(94,239,176,255),
            Cost=new Color32(255,140,98,255);

        public GarageView(Camera camera,Font labelFont)
        {
            font=labelFont;
            root=new GameObject("07 • Motor pool").transform;
            root.SetParent(camera.transform,false);
            root.localPosition=Vector3.forward*7;
            var white=Texture2D.whiteTexture;
            pixel=Sprite.Create(white,new Rect(0,0,white.width,white.height),Vector2.one*.5f,white.width);
            var bay=SpriteAt(VehicleCatalog.SpriteFor("bay"),20001);
            bay.transform.localPosition=At(320,360);
        }

        SpriteRenderer SpriteAt(Sprite sprite,int depth)
        {
            var r=new GameObject("Bay • "+sprite.name).AddComponent<SpriteRenderer>();
            r.transform.SetParent(root,false);
            r.sprite=sprite;
            r.sortingOrder=depth;
            return r;
        }

        public void Assemble(VehicleBuild build,float angle)
        {
            if(car)
            {
                car.gameObject.SetActive(false);
                Object.Destroy(car.gameObject);
            }
            car=new GameObject(build.chassis).transform;
            car.SetParent(root,false);
            car.localPosition=At(320,333);
            car.localScale=Vector3.one*2.30f;
            Rotate(angle);
            var layers=HighwayVehicle.CreateLayers(car,build,20100);
            layers[layers.Length-1].transform.localRotation=Quaternion.Euler(0,0,20);
        }

        public void Rotate(float angle) => car.localRotation=Quaternion.Euler(0,0,angle);

        void Box(float x,float y,float w,float h,Color color)
        {
            if(blocks==boxes.Count) boxes.Add(SpriteAt(pixel,20200+blocks));
            var b=boxes[blocks++];
            b.enabled=true;
            b.color=color;
            b.transform.localPosition=At(x+w*.5f,y+h*.5f);
            b.transform.localScale=new Vector3(w*Px,h*Px,1);
        }

        void Text(float x,float y,string caption,int size,Color color,int align=0,int width=0)
        {
            if(words==labels.Count)
            {
                var t=new GameObject("Garage label").AddComponent<TextMesh>();
                t.transform.SetParent(root,false);
                t.font=font;
                t.richText=false;
                t.fontStyle=FontStyle.Bold;
                t.characterSize=5*Px;
                var r=t.GetComponent<MeshRenderer>();
                r.sharedMaterial=font.material;
                r.sortingOrder=20500+words;
                labels.Add(t);
            }
            var label=labels[words++];
            label.gameObject.SetActive(true);
            label.text=caption;
            label.anchor=align==0 ? TextAnchor.MiddleLeft : align==1 ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight;
            label.fontSize=size*2;
            label.color=color;
            label.transform.localPosition=At(x,y);
            label.transform.localScale=Vector3.one;
            if(width>0)
            {
                float actual=label.GetComponent<MeshRenderer>().bounds.size.x/Px;
                if(actual>width) label.transform.localScale=Vector3.one*(width/actual);
            }
        }

        static Rect Button(int id)
        {
            if(id<12) return new Rect((id&1)==0?820:1200,80+id/2*48,48,42);
            switch(id)
            {
                case 12: return new Rect(36,630,65,57);
                case 13: return new Rect(539,630,65,57);
                case 14: return new Rect(1134,22,114,39);
                case 15: return new Rect(672,637,115,56);
                case 16: return new Rect(796,637,165,56);
                default: return new Rect(970,637,278,56);
            }
        }

        public static int Hit(Vector2 p)
        {
            for(int i=0;i<18;i++) if(Button(i).Contains(p)) return i;
            if(p.x>=672 && p.x<1200 && p.y>=80 && p.y<368 && (p.y-80)%48<42)
                return 2*(int)((p.y-80)/48)+1;
            return -1;
        }

        void Action(int id,int hover,string title,bool primary=false,int size=17)
        {
            var r=Button(id);
            bool hot=id==hover;
            Box(r.x,r.y,r.width,r.height,hot?Paper:primary?Gold:Cell);
            Text(r.center.x,r.center.y,title,size,hot||primary?Ink:Paper,1,(int)r.width-8);
        }

        void Stat(int col,int row,string name,float value,float baseline,bool inverse=false)
        {
            int x=672+col*298,y=425+row*28;
            float delta=value-baseline;
            string fmt="0.##";
            Text(x,y,name,15,Gray);
            Text(x+191,y,value.ToString(fmt),17,Paper,2,87);
            if(Mathf.Abs(delta)>.001f)
                Text(x+274,y,delta.ToString("+0.##;-0.##"),15,(delta>0)^inverse?Good:Cost,2,78);
        }

        internal void Paint(VehicleGarage session,bool inRun,int hover)
        {
            words=blocks=0;
            var build=session.Preview;
            var s=build.stats;
            var b=build.basis;
            Box(0,0,640,81,Ink);
            Box(0,77,640,4,Gold);
            Box(32,20,66,38,Gold);
            Text(65,39,"F6",22,Ink,1);
            Text(114,38,"改装车间",30,Paper);
            Text(605,40,build.chassis,19,Gold,2,250);

            Box(0,582,640,138,Ink);
            Box(0,582,640,3,Gold);
            Text(36,607,"改装预设",16,Gray);
            Text(604,607,"拖动车身旋转",15,Gray,2);
            Box(104,630,432,57,Night);
            Text(320,657,session.KitName,23,Paper,1,280);
            if(session.Preset>=0) Text(125,657,(session.Preset+1).ToString("00"),18,Gold);
            Action(12,hover,"<",true,24);
            Action(13,hover,">",true,24);

            Box(640,0,640,720,Night);
            Box(640,0,4,720,Ink);
            Text(672,40,"零件装配",25,Gold);
            Text(821,41,"上下选择部位    左右更换零件",15,Gray);
            Action(14,hover,"Esc   取消");
            for(int i=0;i<VehicleCatalog.Slots.Length;i++)
            {
                int top=80+i*48;
                bool selected=i==session.Slot;
                var part=session.Data.Part(build.kit.parts[i]);
                Box(672,top,576,42,selected?Active:Cell);
                if(selected) Box(672,top,5,42,Gold);
                Text(690,top+20,(i+1).ToString("00"),14,selected?Gold:Gray);
                Text(722,top+20,VehicleCatalog.Slots[i],17,selected?Gold:Paper);
                Text(1034,top+20,part.label,18,Paper,1,224);
                if(selected) Text(1191,top+20,$"{session.ChoiceIndex+1} / {session.Choices}",13,Gray,2,51);
                Action(2*i,hover,"<",selected,20);
                Action(2*i+1,hover,">",selected,20);
            }
            Text(672,386,"实战属性",20,Gold);
            Text(1248,387,"与原厂对比",14,Gray,2);
            Box(672,403,576,2,Active);
            Box(959,420,2,178,Cell);
            Stat(0,0,"车辆耐久",s.health,b.health);
            Stat(0,1,"巡航  m/s",s.cruiseSpeed,b.cruiseSpeed);
            Stat(0,2,"极速  m/s",s.maxSpeed,b.maxSpeed);
            Stat(0,3,"转向  m/s",s.steerSpeed,b.steerSpeed);
            Stat(0,4,"碰撞损失",s.impactDamage,b.impactDamage,true);
            Stat(0,5,"保护时间  s",s.impactGuard,b.impactGuard);
            Stat(0,6,"弹速  m/s",s.bulletSpeed,b.bulletSpeed);
            Stat(1,0,"单发伤害",s.damage,b.damage);
            Stat(1,1,"射速  发/s",s.shotsPerSecond,b.shotsPerSecond);
            Stat(1,2,"弹匣容量",s.magazine,b.magazine);
            Stat(1,3,"换弹  s",s.reloadSeconds,b.reloadSeconds,true);
            Stat(1,4,"击杀穿透",s.pierceKills,b.pierceKills);
            Stat(1,5,"散布角度",s.spread,b.spread,true);
            Stat(1,6,"持续输出",Dps(s),Dps(b));
            Box(672,616,576,2,Active);
            Action(15,hover,"还原  R");
            Action(16,hover,"应用并返回");
            Action(17,hover,inRun?"应用并重开    ENTER":"上公路    ENTER",true,19);
            for(int i=blocks;i<boxes.Count;i++) boxes[i].enabled=false;
            for(int i=words;i<labels.Count;i++) labels[i].gameObject.SetActive(false);
        }

        static float Dps(HighwaySettings s) =>
            Mathf.Round((float)s.damage*s.magazine/(s.magazine/s.shotsPerSecond+s.reloadSeconds));

        public void Dispose()
        {
            if(root) { root.gameObject.SetActive(false); Object.Destroy(root.gameObject); }
            Object.Destroy(pixel);
        }
    }
}
