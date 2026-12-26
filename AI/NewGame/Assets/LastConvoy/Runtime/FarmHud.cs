using System;
using UnityEngine;
using static LastConvoy.FarmMap;
using Mode = LastConvoy.FarmMission.Mode;

namespace LastConvoy
{
    // All HUD coordinates refer to the same 1280 x 720 rectangle as gameplay.
    // Kit thumbnails are atlas UVs, not copies of the reference boards.
    internal sealed class FarmHud : IDisposable
    {
        readonly FarmMission game;
        readonly FarmArt art;
        readonly ConvoyLayerPreview rig;
        readonly FarmWeapons gun;
        readonly Font font;
        Camera closeup;
        RenderTexture image;
        Texture2D backdrop;
        GUIStyle text;
        static readonly Color Ink = new Color32(16,21,42,255), Panel = new Color32(14,20,39,238),
            Gold = new Color32(255,205,19,255), Paper = new Color32(255,246,211,255),
            Gray = new Color32(187,201,221,255), Cell = new Color32(41,54,79,255),
            Red = new Color32(252,67,40,255), Mint = new Color32(67,255,174,255);
        readonly ConvoyLibrary gear=ConvoyLibrary.Gear;
        static readonly string[] Pieces = { "head","coat","shoe","bag","scarf","gun" };
        int presetPage;
        readonly int[] pages = new int[6];
        int Count(int slot) => slot==5 ? gear.weapons.Length : gear.slots[slot].items.Length;
        string ItemName(int slot) => slot==5 ? rig.Equipped.label : gear.slots[slot].items[Current(slot)].label;
        public FarmHud(FarmMission mission, FarmArt art)
        {
            game = mission;
            this.art = art;
            rig = game.rig;
            gun = game.weapons;
            font = Font.CreateDynamicFontFromOSFont(new []{"Microsoft YaHei","Microsoft YaHei UI","SimHei","Noto Sans CJK SC","Arial"},20);
        }

        public void PrepareCloseup()
        {
            for (int slot=0;slot<6;++slot) pages[slot]=Current(slot)/8;
            presetPage=Mathf.Max(0,Outfit)/4;
            if (closeup) return;
            image = new RenderTexture(640,480,16,RenderTextureFormat.ARGB32);
            closeup = new GameObject("Wardrobe camera").AddComponent<Camera>();
            closeup.enabled = false;
            closeup.targetTexture = image;
            closeup.cullingMask = 1 << rig.gameObject.layer;
            closeup.clearFlags = CameraClearFlags.SolidColor;
            closeup.backgroundColor = Color.clear;
            closeup.orthographic = true;
            closeup.orthographicSize = 1.56f;
            closeup.aspect = 4f / 3;
            closeup.allowHDR = false;
            backdrop = BuildBackdrop();
        }

        // A smaller version of the wardrobe stage from Authoring/Source/closet.js.
        // This view has its own camera. The field camera and player stay in place.
        static Texture2D BuildBackdrop()
        {
            const int w=640, h=480;
            var sheet = new Texture2D(w,h,TextureFormat.RGBA32,false);
            var pixels = new Color32[w*h];
            var gold = new Color32(255,212,101,255);
            var floor = new Color32(233,174,69,255);
            var sun = new Color32(255,240,190,255);
            var tick = new Color32(217,163,79,255);
            for (int j=0;j<h;++j)
            for (int i=0;i<w;++i)
            {
                float x=i-w/2f, y=j-h/2f, road = y-.075f*x;
                float radius=Mathf.Sqrt(x*x+y*y);
                var color = radius<158 ? sun : radius<173 ? new Color32(255,234,172,255) : gold;
                if (Mathf.Abs(radius-165)<.7f ||
                    (radius>160 && radius<177 && Mathf.Abs(Mathf.Sin(24*Mathf.Atan2(y,x)))<.075f))
                    color=tick;
                if (road < -97) color=floor;
                if (Mathf.Abs(road+136)<4 || Mathf.Abs(road+149)<4) color=new Color32(255,221,120,255);
                float corner = Mathf.Abs(x)+Mathf.Abs(y)-370;
                if (corner>0 && (i%9-4)*(i%9-4)+(j%9-4)*(j%9-4) < corner*.046f)
                    color=tick;
                if (x*x/5700+(y+101)*(y+101)/220 < 1) color=new Color32(188,134,59,255);
                pixels[j*w+i] = color;
            }
            sheet.SetPixels32(pixels);
            sheet.Apply(false,true);
            return sheet;
        }

        static void Box(float x,float y,float w,float h,Color color)
        {
            if (w<=0 || h<=0) return;
            GUI.color=color;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        void Label(float x,float y,float w,float h,string s,int size,Color c,TextAnchor align=TextAnchor.MiddleLeft)
        {
            text.fontSize=size;
            text.normal.textColor=c;
            text.alignment=align;
            GUI.Label(new Rect(x,y,w,h),s,text);
        }
        void Center(float x,float y,float w,float h,string s,int size,Color c) =>
            Label(x,y,w,h,s,size,c,TextAnchor.MiddleCenter);
        void Right(float x,float y,float w,float h,string s,int size,Color c) =>
            Label(x,y,w,h,s,size,c,TextAnchor.MiddleRight);
        bool Click(Rect r)
        {
            var e = Event.current;
            if (e.type!=EventType.MouseDown || e.button!=0 || !r.Contains(e.mousePosition)) return false;
            game.ConsumeHudPress();
            e.Use();
            return true;
        }
        bool Button(float x,float y,float w,float h,string caption,bool active=false,int size=16)
        {
            var rect = new Rect(x,y,w,h);
            bool lit = active || rect.Contains(Event.current.mousePosition);
            Box(x+2,y+3,w,h,Ink);
            Box(x,y,w,h,lit?Gold:Cell);
            Center(x,y,w,h,caption,size,lit?Ink:Paper);
            return Click(rect);
        }
        static void Tile(Texture2D texture, Rect pixels, float x,float y,float w,float h,float angle=0)
        {
            if (pixels.width<=0 || pixels.height<=0) return;
            float k = Mathf.Min(w/pixels.width,h/pixels.height);
            var rect = new Rect(0,0,pixels.width*k,pixels.height*k) { center = new Vector2(x+w/2,y+h/2) };
            var uv = new Rect(pixels.x/texture.width,pixels.y/texture.height,pixels.width/texture.width,pixels.height/texture.height);
            var prior = GUI.matrix;
            if (angle!=0)
            {
#if UNITY_6000_3_OR_NEWER
                // Rotate in HUD space before the viewport scale/offset. IMGUI's
                // RotateAroundPivot would rotate the letterbox offset as well.
                GUI.matrix=prior*Matrix4x4.TRS(rect.center,Quaternion.Euler(0,0,angle),Vector3.one);
                rect.center=Vector2.zero;
#else
                GUIUtility.RotateAroundPivot(angle,rect.center);
#endif
            }
            GUI.DrawTextureWithTexCoords(rect,texture,uv);
            GUI.matrix=prior;
        }
        int Current(int slot) => slot==0 ? (int)rig.head : slot==1 ? (int)rig.jacket :
            slot==2 ? (int)rig.trousers : slot==3 ? (int)rig.pack : slot==4 ? (int)rig.scarf : (int)rig.weapon;
        int Outfit
        {
            get
            {
                for(int i=0;i<gear.presets.Length;i++)
                {
                    bool match=true;
                    for(int slot=0;slot<5;slot++)
                        if (Current(slot)!=gear.presets[i].pieces[slot]) { match=false; break; }
                    if(match) return i;
                }
                return -1;
            }
        }

        void Icon(int slot,int id,float x,float y,float w,float h)
        {
            if(slot==5)
            {
                var weapon=gear.weapons[id];
                id=weapon.art;
                if (weapon.family==WeaponFamily.Dual || weapon.family==WeaponFamily.Axe)
                {
                    var sprite=rig.WeaponIcon(id);
                    if (sprite) Tile(sprite.texture,sprite.rect,x,y,w,h);
                    return;
                }
            }
            else id=gear.slots[slot].items[id].art;
            if (id<0) { Center(x,y,w,h,"隐藏",13,Gray); return; }
            string prefix = Pieces[slot]+"_"+id+"_";
            if(slot==4) Tile(art.parts,art.Icon(prefix+"1"),x,y+7,w*.9f,h,-25);
            if(slot==2)
            {
                Tile(art.parts,art.Icon("thigh_"+id+"_0"),x+w*.11f,y,w*.8f,h*.42f,66);
                Tile(art.parts,art.Icon("shin_"+id+"_0"),x+w*.06f,y+h*.28f,w*.8f,h*.43f,100);
                y+=h*.55f;
                h*=.48f;
            }
            Tile(art.parts,art.Icon(prefix+"0"),x,y,w,h,slot==5 ? -28 : slot==4 ? -25 : 0);
        }

        public void Draw()
        {
            if (Event.current.type!=EventType.Repaint && Event.current.type!=EventType.MouseDown) return;
            if (text==null) text = new GUIStyle(GUI.skin.label) {
                font=font, fontStyle=FontStyle.Bold, padding=new RectOffset(), margin=new RectOffset(),
                richText=false, wordWrap=false
            };
            var original = GUI.matrix;
            var rect = game.lens.pixelRect;
            float scale = rect.width/1280;
            if (scale<=0) return;
            Box(0,0,Screen.width,rect.y,Color.black);
            Box(0,Screen.height-rect.y,Screen.width,rect.y,Color.black);
            Box(0,0,rect.x,Screen.height,Color.black);
            Box(Screen.width-rect.x,0,rect.x,Screen.height,Color.black);
            GUI.matrix=Matrix4x4.TRS(new Vector3(rect.x,rect.y,0),Quaternion.identity,new Vector3(scale,scale,1));
            if (game.Dressing) Wardrobe();
            else if (game.Finished) Result();
            else if (!game.HideHud) Battlefield();
            GUI.matrix=original;
        }

        static readonly Rect bar = new Rect(307,18,666,53);
        public bool RangeBar(Vector2 world) => bar.Contains(ScreenPoint(world));

        void RangeStrip()
        {
            Box(bar.x,bar.y,bar.width,bar.height,Ink);
            Center(307,18,86,53,"Q  换枪",15,Gold);
            for(int i=0;i<FarmMission.RangeWeapons.Length;i++)
            {
                var entry=gear.weapons[gear.WeaponIndex(FarmMission.RangeWeapons[i])];
                string caption=i==3?"线圈枪 · 对照":entry.label;
                var cell=new Rect(393+i*145,23,139,42);
                bool active=entry==rig.Equipped;
                Box(cell.x,cell.y,cell.width,cell.height,active?Gold:Cell);
                if(!active && cell.Contains(Event.current.mousePosition))
                    Box(cell.x,cell.yMax-3,cell.width,3,Gold);
                Center(cell.x,cell.y,cell.width,cell.height,caption,16,active?Ink:Paper);
                if(Click(cell)) game.RangeGun(i);
            }
        }

        void Battlefield()
        {
            bool ready = game.State==Mode.Ready, practice = game.State==Mode.Practice;
            var boss = game.Boss;
            if (boss && boss.Alive)
            {
                Vector2 b = ScreenPoint(boss.Position);
                float x=b.x, y=b.y-(boss.Attacking ? 122 : 94);
                Center(x-62,y-21,126,21,"封路工头",14,Ink);
                Center(x-63,y-22,126,21,"封路工头",14,Paper);
                Box(x-43,y,86,8,Ink);
                Box(x-41,y+2,82f*boss.Health/boss.MaxHealth,4,Red);
                for (int i=-2;i<=2;++i) Box(x+i*14,y+2,1,4,Ink);
            }
            if (game.State==Mode.Exit) Center(156,346,130,24,"返回皮卡",16,Mint);
            if (game.Hurt>0)
            {
                Color red = new Color(1,.21f,.1f,.65f*game.Hurt);
                Box(0,0,1280,7,red); Box(0,713,1280,7,red);
                Box(0,0,7,720,red); Box(1273,0,7,720,red);
            }
            Box(19,18,255,74,Panel);
            Box(19,18,5,74,Gold);
            var face = art["Courier"];
            if (Outfit==0) Tile(face.texture,face.rect,30,26,58,56);
            else Icon(0,Current(0),32,27,54,53);
            Label(94,22,103,26,Outfit<0 ? "自由混搭" : gear.presets[Outfit].label,15,Paper);
            Right(188,22,71,26,practice ? "免伤" : game.Health+" / 100",13,Paper);
            Box(94,51,165,9,new Color32(82,41,52,255));
            Box(94,51,1.65f*game.Health,9,Red);
            bool axe=rig.Equipped.family==WeaponFamily.Axe;
            var pose=gun.Pose;
            if(axe)
            {
                Box(94,68,101,10,Cell);
                float amount=pose.charging?pose.charge:pose.swinging?1-pose.swing:0;
                Box(94,68,101*amount,10,pose.charge>=1?Mint:Gold);
                Right(195,62,64,23,pose.charging?(pose.charge>=1?"松开！":"蓄力"):pose.swinging?pose.strike.label:"就绪",13,Paper);
            }
            else
            {
                int count = gun.Capacity==0 ? rig.Equipped.Action.strikes.Length : gun.Capacity;
                int lit = gun.Capacity==0 ? Mathf.Max(1,gun.Combo) : gun.Ammo;
                if (gun.ReloadProgress>0) lit = Mathf.FloorToInt(count*gun.ReloadProgress);
                if (count>32)
                {
                    Box(94,68,101,10,Cell);
                    Box(94,68,101f*lit/count,10,Gold);
                }
                else
                {
                    float pitch = Mathf.Min(24,102f/count);
                    for (int i=0;i<count;++i) Box(94+i*pitch,68,pitch-1.6f,10,i<lit ? Gold : Cell);
                }
                Right(195,62,64,23,gun.Capacity==0 ? (pose.strike!=null?pose.strike.label:"就绪") :
                    gun.ReloadProgress>0 ? "换弹" : gun.Ammo+" / "+count,13,Paper);
            }
            Box(1044,18,217,64,Panel);
            Box(1256,18,5,64,Gold);
            Label(1059,23,194,22,ready ? "密苏里州    /    07 号公路" :
                (game.InRange ? "实弹靶场" : game.InTrial ? "武器训练" : practice ? "动作训练" : "农场围猎")+"    /    击杀 "+game.Kills,13,Gold);
            string task = "消灭感染者", progress = game.Kills+" / "+game.waveKills;
            switch (game.State)
            {
                case Mode.Boss: task="击败封路工头"; progress=Mathf.CeilToInt(100f*boss.Health/boss.MaxHealth)+"%"; break;
                case Mode.Collect: task="拾取中继芯片"; progress="0 / 1"; break;
                case Mode.Exit: task="返回左侧皮卡"; progress="撤离"; break;
                case Mode.Practice: task="回车进围猎"; progress=game.InRange?"F4 重置":game.InTrial?"F3 重置":"F2 重置"; break;
            }
            Label(1059,45,141,30,task,16,Paper);
            Right(1183,45,58,30,progress,15,Paper);
            Box(19,657,250,43,Panel);
            Icon(5,Current(5),29,663,40,29);
            Label(77,657,189,42,rig.Equipped.label+"   ·   "+(gun.Chain ? "连锁放电" : rig.Equipped.hint),14,Paper);
            if(!ready)
            {
                float readyFraction=1-game.Cooldown/gear.roll.cooldown;
                Box(19,620,171,30,Panel);
                Box(19,647,171*readyFraction,3,readyFraction>=1?Mint:Gold);
                Label(30,620,158,28,game.Rolling?"战术翻滚":game.Cooldown>0?
                    "翻滚    "+game.Cooldown.ToString("0.0")+" 秒":"空格    翻滚就绪",14,readyFraction>=1?Mint:Paper);
            }
            if (game.Manual && !ready)
            {
                var q = ScreenPoint(game.CursorPoint);
                Box(q.x-8,q.y-1,16,2,Ink); Box(q.x-1,q.y-8,2,16,Ink);
                Box(q.x-6,q.y,13,1,Gold); Box(q.x,q.y-6,1,13,Gold);
            }
            if(game.InRange) RangeStrip();
            if (game.Frozen || game.Slow || game.Notice.Length>0)
            {
                float top=game.InRange?79:24;
                Box(409,top,462,34,Panel);
                Center(409,top,462,34,game.Frozen ? "已定格    /    F 继续    ·    H 隐藏界面" :
                    game.Slow ? "慢放  0.25 ×    /    T 恢复" : game.Notice,15,Gold);
            }
            if(game.Inspecting) DetailPanel(pose);
            if (ready && !game.Frozen)
            {
                Box(283,665,714,37,Panel);
                Center(283,665,714,37,"WASD  移动     左键  攻击     空格  翻滚     7  双枪     8  消防斧     C  换装     F2  训练",15,Paper);
                Box(328,607,624,53,Ink);
                if (Button(332,611,224,45,"开始任务    ENTER",true,18)) game.Begin(Mode.Hunt);
                if (Button(563,611,183,45,"F3    动作训练",false,17)) game.StartTrial();
                if (Button(753,611,195,45,"F4    实弹靶场",false,17)) game.StartRange();
            }
            else
            {
                Box(288,657,640,43,Panel);
                string tip=axe ? "左键点按快劈    按住蓄力，松开重劈      7  双枪" :
                    rig.Equipped.family==WeaponFamily.Dual ? "左键集中射击    自动模式分头瞄准      8  消防斧" :
                    rig.Equipped.bullet!=BulletKind.None ? "按住左键瞄准射击      R  换弹      F4  实弹靶场" :
                    "7  双持手枪     8  消防斧     空格  战术翻滚";
                if(game.InRange)
                {
                    var weapon=rig.Equipped;
                    tip=weapon.bullet!=BulletKind.None ?
                        (weapon.bullet==BulletKind.Buckshot ? weapon.pellets+" 颗霰弹   /   "+weapon.spread+"° 散布" :
                         weapon.bullet==BulletKind.Rifle ? "高速尖头弹" : "双枪交替射击")+
                        "      在途  "+gun.BulletsInFlight+"      左键  手动瞄准" :
                        weapon.id=="coil"?"原版光束    /    瞬间命中       Q  切换实弹":"Q  返回实弹对比";
                }
                Center(288,657,640,43,tip+"      V  特写      T  慢放",15,Gold);
                Box(947,657,314,43,Panel);
                Center(947,657,314,43,(game.autoAttack ? "自动攻击" : "手动攻击")+"   TAB    /    C  换装    F  定格",14,Paper);
            }
        }

        void RenderCloseup(Rect rect, bool detail)
        {
            if (Event.current.type!=EventType.Repaint) return;
            closeup.transform.position=game.player.position + new Vector3(0,.64f,-10);
            closeup.orthographicSize=rig.Equipped.family==WeaponFamily.Axe ? 2.12f : detail ? 1.72f : 1.56f;
            closeup.Render();
            GUI.DrawTexture(rect,backdrop);
            GUI.DrawTexture(rect,image);
        }

        void DetailPanel(ActionPose pose)
        {
            float x=ScreenPoint(game.Feet).x>895 ? 19 : 933;
            Box(x,106,328,302,Ink);
            Box(x,106,5,42,Gold);
            Label(x+16,106,217,42,rig.Equipped.label,18,Paper);
            Right(x+204,106,109,42,"特写   V",14,Gray);
            RenderCloseup(new Rect(x+6,148,316,237),true);
            string action=game.Rolling?"战术翻滚":pose.charging?(pose.charge>=1?"蓄力完成    松开重劈":"蓄力中") :
                pose.swinging ? pose.strike.label+(pose.impact?"    命中":"") :
                gun.ReloadProgress>0?"换弹中":rig.Equipped.family==WeaponFamily.Dual && gun.ShotAge<.24f?
                (gun.LastHand==1?"左手开火":"右手开火"):game.InTrial?"F3   重置训练":"动作观察";
            Center(x,385,328,23,action,14,Gold);
            if(pose.charging) Box(x+6,381,316*pose.charge,4,pose.charge>=1?Mint:Red);
        }

        void Result()
        {
            Box(0,0,1280,720,new Color(0,0,.06f,.55f));
            Box(392,234,496,241,Panel);
            Box(392,234,496,6,Gold);
            Center(392,257,496,57,game.State==Mode.Won ? "信号恢复，撤离成功" : "救援中断",30,Paper);
            Center(392,317,496,39,"击杀  "+game.Kills+"      /      用时  "+game.Clock.ToString("0.0")+" 秒",18,Gray);
            if (Button(536,387,208,49,"再来一次    ENTER",true,18)) game.Begin(Mode.Hunt);
        }

        void Wardrobe()
        {
            Box(0,0,1280,720,new Color(.03f,.05f,.12f,.82f));
            Box(56,47,1168,622,Ink);
            Box(56,47,7,58,Gold);
            Label(82,54,340,42,"分层换装    /    07 号公路",23,Paper);
            Right(431,54,626,42,"1–4  整套     5  清道夫     6  球棒     7  双枪     8  消防斧     E  循环",15,Gray);
            if (Button(1080,56,121,37,"返回   C",true)) game.SetDressing(false);

            RenderCloseup(new Rect(78,115,542,406.5f),false);
            Box(96,133,165,36,Ink);
            Center(96,133,165,36,Outfit<0 ? "自由混搭" : gear.presets[Outfit].label,18,Gold);
            Right(345,467,251,40,(Current(5)+1).ToString("D2")+"    /    "+ItemName(5),20,Ink);
            if(gear.presets.Length>4 && Button(95,471,108,35,"下组预设"))
                presetPage=(presetPage+1)%((gear.presets.Length+3)/4);
            for(int col=0;col<4;col++)
            {
                int index=presetPage*4+col;
                if(index>=gear.presets.Length) break;
                var preset=gear.presets[index];
                float x=78+col*137;
                if(Button(x,537,131,106,"",Outfit==index)) game.Wear(-1,index);
                Icon(0,preset.pieces[0],x+33,543,65,59);
                Center(x,605,131,28,(index+1)+"   "+preset.label,15,Outfit==index?Ink:Paper);
            }
            for(int i=0;i<6;i++)
            {
                float y=115+i*89;
                Box(640,y,562,82,Panel);
                Label(652,y+9,114,29,i==5?"武器":gear.slots[i].label,17,Paper);
                Label(652,y+40,114,29,ItemName(i),14,Gold);
                int count=Count(i);
                bool compact=count>6;
                if(count>8 && Button(707,y+7,43,29,">",false,14))
                    pages[i]=(pages[i]+1)%((count+7)/8);
                for (int col=0;col<8;col++)
                {
                    int j=pages[i]*8+col;
                    if(j>=count) break;
                    var box = compact ? new Rect(761+55*col,y+15,51,51) : new Rect(765+72*col,y+7,65,65);
                    bool hot = box.Contains(Event.current.mousePosition), selected=Current(i)==j;
                    Box(box.x,box.y,box.width,box.height,selected?Gold:hot?Gray:Cell);
                    if (selected || hot) Box(box.x+3,box.y+3,box.width-6,box.height-6,Cell);
                    Icon(i,j,box.x+5,box.y+7,box.width-10,box.height-14);
                    if (Click(box)) game.Wear(i,j);
                }
            }
        }
        public void Dispose()
        {
            if (closeup)
            {
                closeup.targetTexture = null;
                UnityEngine.Object.Destroy(closeup.gameObject);
            }
            if (image) { image.Release(); UnityEngine.Object.Destroy(image); }
            if (backdrop) UnityEngine.Object.Destroy(backdrop);
            if (font) UnityEngine.Object.Destroy(font);
        }
    }
}
