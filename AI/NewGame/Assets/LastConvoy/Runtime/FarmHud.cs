using System;
using UnityEngine;
using static LastConvoy.FarmMap;
using Mode = LastConvoy.FarmMission.Mode;

namespace LastConvoy
{
    // All HUD coordinates refer to the same 1280 x 720 rectangle as gameplay.
    // Kit thumbnails are atlas UVs, not copies of the reference boards.
    internal sealed partial class FarmHud : IDisposable
    {
        readonly FarmMission game;
        readonly FarmArt art;
        readonly ConvoyLayerPreview rig;
        readonly FarmWeapons gun;
        readonly Font font;
        internal Font LabelFont => font;
        Camera closeup;
        RenderTexture image;
        Texture2D backdrop;
        GUIStyle text;
#if UNITY_6000_3_OR_NEWER
        readonly GUIContent measure = new GUIContent();
#endif
        static readonly Color Ink = new Color32(16,21,42,255), Panel = new Color32(14,20,39,238),
            Gold = new Color32(255,205,19,255), Paper = new Color32(255,246,211,255),
            Gray = new Color32(187,201,221,255), Cell = new Color32(41,54,79,255),
            Red = new Color32(252,67,40,255), Mint = new Color32(67,255,174,255);
        readonly ConvoyLibrary gear=ConvoyLibrary.Gear;
        static readonly string[] Pieces = { "head","coat","shoe","bag","scarf","gun" };
        readonly string wardrobeKeys;
        int presetPage, wardrobeWeapon, rangePage;
        string rangeSelection;
        readonly int[] pages = new int[6];
        int Count(int slot) => slot==5 ? gear.weapons.Length : gear.slots[slot].items.Length;
        string ItemName(int slot) => slot==5 ? rig.Equipped.label : gear.slots[slot].items[Current(slot)].label;
        public FarmHud(FarmMission mission, FarmArt art)
        {
            game = mission;
            this.art = art;
            rig = game.rig;
            gun = game.weapons;
            var bound=Array.FindAll(gear.weapons,w=>w.hotkey>0);
            Array.Sort(bound,(a,b)=>a.hotkey.CompareTo(b.hotkey));
            var keys=Array.ConvertAll(bound,w=>w.hotkey+"  "+w.label);
            int presets=Mathf.Min(4,gear.presets.Length);
            wardrobeKeys=(presets==1?"1":"1–"+presets)+"  整套     E  循环     "+string.Join("     ",keys);
            font = Font.CreateDynamicFontFromOSFont(new []{"Microsoft YaHei","Microsoft YaHei UI","SimHei","Noto Sans CJK SC","Arial"},20);
        }

        public void PrepareCloseup()
        {
            for (int slot=0;slot<6;++slot) pages[slot]=Current(slot)/8;
            presetPage=Mathf.Max(0,Outfit)/4;
            wardrobeWeapon=Current(5);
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
#if UNITY_6000_3_OR_NEWER
            // A translated name or a new variant may be longer than the old
            // button. Measure only strings that could exceed the available width.
            if (!string.IsNullOrEmpty(s) && s.Length*size>w-4)
            {
                measure.text=s;
                float width=text.CalcSize(measure).x;
                if (width>w-4)
                {
                    text.fontSize=Mathf.Clamp(Mathf.FloorToInt(size*(w-4)/width),12,size);
                    if (text.CalcSize(measure).x>w-4)
                    {
                        int keep=Mathf.Max(1,Mathf.FloorToInt((w-4)/text.fontSize)-1);
                        if (keep<s.Length)
                        {
                            // Keep a variant suffix visible when several guns share a prefix.
                            int tail=keep>=5 ? 2 : 0;
                            int head=keep-tail;
                            if (char.IsHighSurrogate(s[head-1])) head--;
                            if (tail>0 && char.IsLowSurrogate(s[s.Length-tail])) tail--;
                            s=s.Substring(0,head)+"…"+s.Substring(s.Length-tail);
                        }
                    }
                }
            }
#endif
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
            if (Event.current.type!=EventType.Repaint && Event.current.type!=EventType.MouseDown &&
                !(game.Panel!=null && Event.current.type==EventType.MouseUp)) return;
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
            if(game.Panel!=null)
            {
                CircuitMenu(game.Panel);
                GUI.matrix=original;
                return;
            }
            if (game.InGarage || game.InTactics || (game.GarageWasOpen && Event.current.type==EventType.MouseDown))
            { GUI.matrix=original; return; }
            if (game.InHighway) HighwayHud();
            else if (game.Dressing) Wardrobe();
            else if (game.Finished) Result();
            else if (!game.HideHud) Battlefield();
            if(game.MapOpen) DrawMap();
            GUI.matrix=original;
        }

        static readonly Rect bar = new Rect(307,18,666,53);
        public bool RangeBar(Vector2 world) => game.CircuitRange ? new Rect(282,10,747,game.Circuit.Build.kit.InLab?140:68).Contains(ScreenPoint(world)) : bar.Contains(ScreenPoint(world));

        void RangeStrip()
        {
            const int perPage=4;
            var ids=FarmMission.RangeWeapons;
            int count=(ids.Length+perPage-1)/perPage;
            // Follow Q and the number keys. Browsing a different page alone
            // never changes the equipped weapon or interrupts its reload.
            if (rangeSelection!=rig.Equipped.id)
            {
                rangeSelection=rig.Equipped.id;
                rangePage=Mathf.Max(0,Array.IndexOf(ids,rangeSelection))/perPage;
            }
            Box(bar.x,bar.y,bar.width,bar.height,Ink);
            Center(307,18,86,53,game.TacticalActive?"X  换枪":"Q  换枪",15,Gold);
            if (count>1)
            {
                if(Button(854,24,28,40,"<")) rangePage=(rangePage+count-1)%count;
                if(Button(939,24,28,40,">")) rangePage=(rangePage+1)%count;
                Center(883,24,55,40,(rangePage+1)+"/"+count,14,Gray);
            }
            int pitch=count>1 ? 115 : 580/ids.Length;
            for(int col=0;col<perPage;col++)
            {
                int i=rangePage*perPage+col;
                if(i>=ids.Length) break;
                var entry=gear.weapons[gear.WeaponIndex(ids[i])];
                var cell=new Rect(393+col*pitch,23,pitch-6,42);
                bool active=entry==rig.Equipped;
                Box(cell.x,cell.y,cell.width,cell.height,active?Gold:Cell);
                if(!active && cell.Contains(Event.current.mousePosition))
                    Box(cell.x,cell.yMax-3,cell.width,3,Gold);
                Center(cell.x,cell.y,cell.width,cell.height,entry.label,16,active?Ink:Paper);
                if(Click(cell)) game.RangeGun(i);
            }
        }

        string WeaponTip(WeaponSpec weapon)
        {
            if (weapon.family==WeaponFamily.Axe)
            {
                var strikes=weapon.Action.strikes;
                return "左键点按  "+strikes[0].label+"    蓄力松开  "+strikes[1].label+"      E  切换武器";
            }
            if (weapon.Melee) return "左键  攻击      空格  战术翻滚      E  切换武器";
            if (!game.InRange)
                return weapon.family==WeaponFamily.Dual ? "左键集中射击    自动模式分头瞄准      R  换弹" :
                    "左键  射击      R  换弹      E  切换武器      F4  流派靶场";
            string mode;
            if (weapon.family==WeaponFamily.Launcher) mode="抛射    爆炸半径 "+weapon.blastRadius.ToString("0.#")+" 像素";
            else if (weapon.bullet==BulletKind.None) mode="瞬间命中";
            else
            {
                string ammo=weapon.bullet==BulletKind.Buckshot?"霰弹":weapon.bullet==BulletKind.Rifle?"步枪弹":"手枪弹";
                mode=weapon.pellets>1 ? weapon.pellets+" 颗"+ammo+"    散布 "+weapon.spread.ToString("0.#")+"°" :
                    ammo+"    弹速 "+weapon.bulletSpeed.ToString("0.#")+" 像素/秒";
                mode+="    在途 "+gun.BulletsInFlight;
            }
            return mode+"      左键  射击    R  换弹";
        }

        void Battlefield()
        {
            bool ready = game.State==Mode.Ready, practice = game.State==Mode.Practice;
            var boss = game.Boss;
            if (boss && boss.Alive)
            {
                Vector2 b = game.HudPoint(boss.Position);
                float x=b.x, y=b.y-(boss.Attacking ? 122 : 94);
                Center(x-62,y-21,126,21,boss.Spec.label,14,Ink);
                Center(x-63,y-22,126,21,boss.Spec.label,14,Paper);
                Box(x-43,y,86,8,Ink);
                Box(x-41,y+2,82f*boss.Health/boss.MaxHealth,4,Red);
                for (int i=-2;i<=2;++i) Box(x+i*14,y+2,1,4,Ink);
            }
            if (game.State==Mode.Exit)
            {
                var e=game.HudPoint(game.ExitPoint);
                Center(e.x-65,e.y-72,130,24,"返回皮卡",16,Mint);
            }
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
            Right(188,22,71,26,practice && game.Circuit==null ? "免伤" : game.Health+" / 100",13,Paper);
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
            if(gun.Field!=null) MapStatus();
            else
            {
                Box(1044,18,217,64,Panel);
                Box(1256,18,5,64,Gold);
                Label(1059,23,194,22,ready ? "密苏里州    /    07 号公路" :
                    (game.InRange ? "实弹靶场" : game.InTrial ? "武器训练" : practice ? "动作训练" : "农场围猎")+"    /    击杀 "+game.Kills,13,Gold);
                string task = ready ? "随机农场" : "消灭感染者", progress = ready ? "待命" : game.Kills+" / "+game.waveKills;
                switch (game.State)
                {
                    case Mode.Boss: task="击败"+boss.Spec.label; progress=Mathf.CeilToInt(100f*boss.Health/boss.MaxHealth)+"%"; break;
                    case Mode.Collect: task="拾取中继芯片"; progress="0 / 1"; break;
                    case Mode.Exit: task="返回左侧皮卡"; progress="撤离"; break;
                    case Mode.Practice: task="回车进农场"; progress=game.InRange?
                        (game.CircuitRange || game.TacticalActive?"F4 重置":"Shift+F4"):game.InTrial?"F3 重置":"F2 重置"; break;
                }
                Label(1059,45,141,30,task,16,Paper);
                Right(1183,45,58,30,progress,15,Paper);
            }
            Box(19,657,250,43,Panel);
            Icon(5,Current(5),29,663,40,29);
            string hint=gun.Chain ? "连锁放电" : rig.Equipped.hint;
            Label(77,657,189,42,rig.Equipped.label+(string.IsNullOrEmpty(hint)?"":"   ·   "+hint),14,Paper);
            if(!ready)
            {
                float readyFraction=Mathf.Clamp01(1-game.Cooldown/(game.EvadeCooldown>0?game.EvadeCooldown:gear.roll.cooldown));
                Box(19,620,171,30,Panel);
                Box(19,647,171*readyFraction,3,readyFraction>=1?Mint:Gold);
                string evade=game.EvadeName;
                Label(30,620,158,28,game.Rolling?evade:game.Cooldown>0?
                    evade+"    "+game.Cooldown.ToString("0.0")+" 秒":game.TacticKey(4)+"    "+evade+"就绪",14,readyFraction>=1?Mint:Paper);
            }
            if (game.Manual && !ready)
            {
                var q = game.HudPoint(game.CursorPoint);
                Box(q.x-8,q.y-1,16,2,Ink); Box(q.x-1,q.y-8,2,16,Ink);
                Box(q.x-6,q.y,13,1,Gold); Box(q.x,q.y-6,1,13,Gold);
            }
            if(game.CircuitRange) CircuitBar();
            else if(game.InRange) RangeStrip();
            else rangeSelection=null;
            if (game.Frozen || game.Slow || game.Notice.Length>0)
            {
                float top=game.CircuitRange?(game.Circuit.Build.kit.InLab?151:113):game.InRange?79:24;
                Box(409,top,462,34,Panel);
                Center(409,top,462,34,game.Frozen ? "已定格    /    F 继续    ·    H 隐藏界面" :
                    game.Slow ? "慢放  0.25 ×    /    T 恢复" : game.Notice,15,Gold);
            }
            if(game.Inspecting) DetailPanel(pose);
            if (ready && !game.Frozen)
            {
                MapSelector();
                Box(283,665,714,37,Panel);
                Center(283,665,714,37,game.TacticalActive?$"WASD  移动     {game.TacticKey(2)}  扫射     {game.TacticKey(3)}  炮塔     X  换枪     I  配装     C  外观":"WASD  移动     左键  攻击     空格  翻滚     E  换枪     C  外观     I  配装",15,Paper);
                ReadyActions();
            }
            else if(game.Circuit!=null && !ready) CircuitHud(game.Circuit);
            else if(game.TacticalActive && !ready) TacticalStrip();
            else
            {
                Box(288,657,640,43,Panel);
                Center(288,657,640,43,WeaponTip(rig.Equipped)+"      V  特写      T  慢放",15,Gold);
                Box(947,657,314,43,Panel);
                Center(947,657,314,43,(game.autoAttack ? "自动攻击" : "手动攻击")+"    TAB 切换    C 换装    F 定格",14,Paper);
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
            float x=game.HudPoint(game.Feet).x>895 ? 19 : 933;
            Box(x,106,328,302,Ink);
            Box(x,106,5,42,Gold);
            Label(x+16,106,194,42,rig.Equipped.label,18,Paper);
            Right(x+204,106,109,42,"特写   V",14,Gray);
            RenderCloseup(new Rect(x+6,148,316,237),true);
            string action=game.Rolling?"战术翻滚":pose.charging?(pose.charge>=1?"蓄力完成    松开释放":"蓄力中") :
                pose.swinging ? pose.strike.label+(pose.impact?"    命中":"") :
                gun.ReloadProgress>0?"换弹中":rig.Equipped.family==WeaponFamily.Dual && gun.ShotAge<.24f?
                (gun.LastHand==1?"左手开火":"右手开火"):game.InTrial?"F3   重置训练":"动作观察";
            Center(x,385,328,23,action,14,Gold);
            if(pose.charging) Box(x+6,381,316*pose.charge,4,pose.charge>=1?Mint:Red);
            if(game.State==Mode.Practice && !game.InTrial && !game.InRange) EnemyReadout(x);
        }

        // In F2 the player is immune. Show attack damage beside live health
        // so designers can check the loaded profile without changing the hunt.
        void EnemyReadout(float x)
        {
            Box(x,416,328,166,Panel);
            Box(x,416,5,34,Gold);
            Label(x+15,416,135,34,"训练怪物  /  F2",15,Gold);
            Right(x+155,416,92,34,"生命",13,Gray);
            Right(x+252,416,60,34,"伤害",13,Gray);
            var actors=game.Enemies;
            for(int i=0;i<actors.Count;i++)
            {
                var actor=actors[i];
                float y=450+31*i;
                Box(x+14,y+28,298,2,Cell);
                Box(x+14,y+28,298f*actor.Health/actor.MaxHealth,2,actor.Attacking?Gold:Mint);
                Label(x+15,y,137,27,actor.Spec.label,14,actor.Attacking?Gold:Paper);
                Right(x+151,y,96,27,actor.Health+" / "+actor.MaxHealth,14,Paper);
                Right(x+252,y,60,27,actor.Spec.damage.ToString(),14,Paper);
            }
            if(actors.Count==0) Center(x,468,328,64,"按 F2 重置训练",15,Gray);
        }

        void Result()
        {
            Box(0,0,1280,720,new Color(0,0,.06f,.55f));
            Box(392,234,496,241,Panel);
            Box(392,234,496,6,Gold);
            Center(392,257,496,57,game.State==Mode.Won ? "信号恢复，撤离成功" : "救援中断",30,Paper);
            Center(392,317,496,39,"击杀  "+game.Kills+"      /      用时  "+game.Clock.ToString("0.0")+" 秒",18,Gray);
            if (Button(536,387,208,49,"再来一次    ENTER",true,18)) game.PlayFarm();
        }

        void Wardrobe()
        {
            Box(0,0,1280,720,new Color(.03f,.05f,.12f,.82f));
            Box(56,47,1168,622,Ink);
            Box(56,47,7,58,Gold);
            Label(82,54,340,42,"分层换装    /    07 号公路",23,Paper);
            Right(431,54,626,42,wardrobeKeys,15,Gray);
            if (Button(1080,56,121,37,"返回   C",true)) game.SetDressing(false);

            RenderCloseup(new Rect(78,115,542,406.5f),false);
            if (wardrobeWeapon!=Current(5))
            {
                wardrobeWeapon=Current(5);
                pages[5]=wardrobeWeapon/8;
            }
            Box(96,133,165,36,Ink);
            Center(96,133,165,36,Outfit<0 ? "自由混搭" : gear.presets[Outfit].label,18,Gold);
            Right(216,467,380,40,(Current(5)+1).ToString("D2")+"    /    "+ItemName(5),20,Ink);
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
                Label(652,y+40,104,29,ItemName(i),14,Gold);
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
                    if(i==5 && gear.weapons[j].hotkey>0)
                    {
                        Box(box.x+3,box.y+3,15,16,Ink);
                        Center(box.x+3,box.y+3,15,16,gear.weapons[j].hotkey.ToString(),12,Gold);
                    }
                    if (i==5 && hot)
                    {
                        // Multiple variants can use the same thumbnail.
                        Box(278,133,322,36,Ink);
                        Center(284,133,310,36,gear.weapons[j].label,16,Paper);
                    }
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
