using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LastConvoy.Editor
{
    internal sealed partial class GearEditor
    {
        static readonly string[] Families={"直持枪械","榴弹发射器","连击近战","双持手枪","蓄力近战"};
        static readonly string[] Projectiles={"瞬间命中","手枪弹","步枪弹","霰弹"};
        static readonly string[] Traces={"亮黄","橘红","琥珀","电蓝"};
        static readonly string[] Magazines={"钉枪弹盒","成对霰弹","步枪弹匣","能量电芯"};
        static readonly int[] Hotkeys={0,5,6,7,8,9};
        static readonly string[] KeyLabels={"无，使用 E 或换装页","5","6","7","8","9"};

        // Draw the same atlas rectangles as the game's wardrobe.
        [Serializable] sealed class Atlas { public Piece[] entries; }
        [Serializable] sealed class Piece { public string name; public int id,i,x,y,w,h; }
        Atlas parts, arsenal;
        void Thumbnail(WeaponSpec w,WeaponFamily family)
        {
            bool icon=family==WeaponFamily.Dual || family==WeaponFamily.Axe;
            Rect r=GUILayoutUtility.GetRect(122,70,GUILayout.Width(122),GUILayout.Height(70));
            if(Event.current.type!=EventType.Repaint) return;
            EditorGUI.DrawRect(r,new Color(.85f,.67f,.38f));
            const string path="ConvoyLayers/";
            Atlas Read(string key) => JsonUtility.FromJson<Atlas>(Resources.Load<TextAsset>(path+key).text);
            var sheet=Resources.Load<Texture2D>(path+(icon?"Arsenal":"Parts"));
            var atlas=icon ? (arsenal??=Read("Arsenal")) : (parts??=Read("Catalog"));
            var p=Array.Find(atlas.entries,e=>e.id==w.art && e.i==0 && e.name==(icon?"icon":"gun"));
            if(!sheet || p==null) return;
            float width=sheet.width, height=sheet.height, scale=Mathf.Min((r.width-10)/p.w,(r.height-10)/p.h);
            var box=new Rect(0,0,p.w*scale,p.h*scale){center=r.center};
            GUI.DrawTextureWithTexCoords(box,sheet,new Rect(p.x/width,1-(p.y+p.h)/height,p.w/width,p.h/height));
        }

        void SelectWeapon(int index)
        {
            tab=0;
            selected=index;
            filter="";
            scroll=Vector2.zero;
            listScroll.y=Mathf.Max(0,index*39-115);
            GUI.FocusControl(null);
            Repaint();
            GUIUtility.ExitGUI();
        }

        void Weapons()
        {
            selected=Mathf.Clamp(selected,0,draft.weapons.Length-1);
            using var columns=new EditorGUILayout.HorizontalScope();
            using(new EditorGUILayout.VerticalScope(GUILayout.Width(212)))
            {
                GUILayout.Label("武器库    "+draft.weapons.Length,EditorStyles.boldLabel);
                filter=EditorGUILayout.TextField(filter,EditorStyles.toolbarSearchField);
                using var list=new EditorGUILayout.ScrollViewScope(listScroll);
                listScroll=list.scrollPosition;
                var style=new GUIStyle(EditorStyles.miniButton){alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip};
                for(int i=0;i<draft.weapons.Length;i++)
                {
                    var item=draft.weapons[i];
                    if(!string.IsNullOrEmpty(filter) &&
                        (item.label+" "+item.id).IndexOf(filter,StringComparison.OrdinalIgnoreCase)<0) continue;
                    var label=(item.hotkey==0?"":"["+item.hotkey+"]  ")+item.label+"\n"+item.id;
                    if(GUILayout.Toggle(selected==i,new GUIContent(label,item.label+" / "+item.id),style,
                        GUILayout.Height(37),GUILayout.ExpandWidth(true)) && selected!=i) SelectWeapon(i);
                }
            }
            using var panel=new EditorGUILayout.VerticalScope();
            var w=draft.weapons[selected];
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("复制为新武器",GUILayout.Height(25)))
                    Change(()=>{
                        selected=GearDraft.Duplicate(draft,selected);
                        filter="";
                        listScroll.y=selected*40;
                        scroll=Vector2.zero;
                    });
                if(IsRanged(w))
                {
                    bool included=draft.rangeWeapons.Contains(w.id);
                    if(GUILayout.Button(included?"移出 F4 靶场":"加入 F4 靶场",GUILayout.Height(25)))
                        Change(()=>SetInRange(w.id,!included));
                }
                if(GUILayout.Button("删除",GUILayout.Width(58),GUILayout.Height(25)) &&
                   EditorUtility.DisplayDialog("从草稿删除武器","删除「"+w.label+"」？保存前可以撤销。","删除","取消"))
                    Change(()=>{GearDraft.Remove(draft,selected); selected=Mathf.Max(0,selected-1);});
            }
            using var view=new EditorGUILayout.ScrollViewScope(scroll);
            scroll=view.scrollPosition;
            var a=Array.Find(draft.actions,x=>x.id==w.action);
            if(a==null || !Enum.IsDefined(typeof(WeaponFamily),a.family))
            {
                EditorGUILayout.HelpBox("未找到动作 "+w.action+"，请在动作页恢复该 ID。",MessageType.Error);
                return;
            }
            using(new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                Thumbnail(w,a.family);
                using var title=new EditorGUILayout.VerticalScope();
                GUILayout.Label(w.label,EditorStyles.boldLabel);
                GUILayout.Label(Families[(int)a.family]+"    /    "+w.action,EditorStyles.miniLabel);
                if(IsRanged(w) && w.interval>0)
                    GUILayout.Label($"{60/w.interval:0.#} 发/分     每匣 {w.capacity} 发     换弹 {w.reload:0.##} 秒");
                else GUILayout.Label(w.hint??"");
            }
            using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                w.label=EditorGUILayout.TextField("显示名称",w.label);
                string id=EditorGUILayout.DelayedTextField("唯一 ID",w.id);
                if(id!=w.id) Change(()=>GearDraft.Rename(draft,selected,id));
                w.hint=EditorGUILayout.TextField("简短说明",w.hint);
                var looks=draft.weaponLooks.Where(x=>x.family==a.family).ToArray();
                if(looks.Length>0)
                {
                    int old=Array.FindIndex(looks,x=>x.art==w.art);
                    int choice=EditorGUILayout.Popup("武器外观",old,looks.Select(x=>x.label).ToArray());
                    if(choice>=0 && old!=choice) w.art=looks[choice].art;
                }
                w.hotkey=EditorGUILayout.IntPopup("数字快捷键",w.hotkey,KeyLabels,Hotkeys);
                w.keepForTrial=EditorGUILayout.Toggle("F3 保留当前武器",w.keepForTrial);
                var other=Array.Find(draft.weapons,x=>x!=w && x.hotkey==w.hotkey);
                if(w.hotkey!=0 && other!=null)
                    EditorGUILayout.HelpBox("快捷键已被「"+other.label+"」使用。",MessageType.Warning);
            }
            if(IsRanged(w)) Firearm(w,a.family);
            else Melee(w,a);
        }

        void Magazine(WeaponSpec w)
        {
            var pools=draft.weapons.Where(other=>w!=other && IsRanged(other)).GroupBy(x=>x.pool).ToArray();
            var names=pools.Select(g=>"共用 "+g.Key+"   ·   "+string.Join("、",g.Select(x=>x.label))).Prepend("独立弹匣").ToArray();
            int current=Array.FindIndex(pools,g=>g.Key==w.pool)+1;
            int choice=EditorGUILayout.Popup("弹匣和射击冷却",current,names);
            if(choice!=current)
            {
                if(choice==0) w.pool=GearDraft.FreePool(draft);
                else
                {
                    var target=pools[choice-1];
                    w.pool=target.Key;
                    w.capacity=target.First().capacity;
                }
            }
            w.capacity=EditorGUILayout.IntField("弹匣容量（发）",w.capacity);
            if(choice!=0)
            {
                var group=pools[choice-1];
                bool mismatch=group.Any(x=>x.capacity!=w.capacity);
                if(mismatch)
                {
                    EditorGUILayout.HelpBox("共用弹匣必须容量一致。选择独立弹匣即可单独调整。",MessageType.Warning);
                    if(GUILayout.Button("将 "+w.capacity+" 发同步给同组的 "+group.Count()+" 把武器"))
                        Change(()=>{foreach(var other in group) other.capacity=w.capacity;});
                }
            }
        }

        void Firearm(WeaponSpec w,WeaponFamily family)
        {
            using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("射击",EditorStyles.boldLabel);
                w.damage=EditorGUILayout.IntField("单次总伤害",w.damage);
                w.interval=EditorGUILayout.FloatField("射击间隔（秒）",w.interval);
                w.knock=EditorGUILayout.FloatField("普通敌人击退",w.knock);
                w.bossKnock=EditorGUILayout.FloatField("首领击退",w.bossKnock);
                if(family==WeaponFamily.Launcher)
                {
                    w.blastRadius=EditorGUILayout.FloatField("爆炸半径（像素）",w.blastRadius);
                    w.blastFalloff=EditorGUILayout.Slider("边缘伤害衰减",w.blastFalloff,0,1);
                    w.flightTimeScale=EditorGUILayout.FloatField("飞行时长倍率",w.flightTimeScale);
                    w.arcHeightScale=EditorGUILayout.FloatField("抛物线高度倍率",w.arcHeightScale);
                }
                else
                {
                    var next=(BulletKind)EditorGUILayout.Popup("弹道表现",(int)w.bullet,Projectiles);
                    if(next!=w.bullet)
                    {
                        if(w.bullet==BulletKind.None && w.bulletSpeed<=0)
                        {
                            var template=Array.Find(draft.weapons,x=>x.bullet==next);
                            w.bulletSpeed=template?.bulletSpeed??900;
                            w.pellets=Mathf.Clamp(template?.pellets??1,1,Mathf.Max(1,w.damage));
                            w.spread=w.pellets==1 ? 0 : template.spread;
                        }
                        w.bullet=next;
                    }
                    if(w.bullet==BulletKind.None)
                        w.fx=EditorGUILayout.Popup("射线颜色",w.fx,Traces);
                    else
                    {
                        w.bulletSpeed=EditorGUILayout.FloatField("弹速（像素/秒）",w.bulletSpeed);
                        int count=EditorGUILayout.IntSlider("每发弹丸数",w.pellets,1,32);
                        if(count!=w.pellets)
                        {
                            if(count==1) w.spread=0;
                            else if(w.pellets==1) w.spread=12;
                            w.pellets=count;
                        }
                        if(w.pellets>1)
                        {
                            w.spread=EditorGUILayout.FloatField("总散布角（度）",w.spread);
                            EditorGUILayout.LabelField("总伤害由弹丸平分，余数分配给靠近中心的弹丸。",EditorStyles.miniLabel);
                        }
                    }
                }
            }
            using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("弹匣与换弹动作",EditorStyles.boldLabel);
                Magazine(w);
                w.reload=EditorGUILayout.FloatField("换弹时长（秒）",w.reload);
                if(family==WeaponFamily.Dual)
                    w.handDelay=EditorGUILayout.Slider("左手延迟占比",w.handDelay,0,.4f);
                else
                {
                    if(family==WeaponFamily.Direct)
                        w.reloadStyle=(ReloadStyle)EditorGUILayout.Popup("装入部件",(int)w.reloadStyle,Magazines);
                    w.reloadMount=EditorGUILayout.Slider(family==WeaponFamily.Launcher?"弹鼓位置占枪长":"插入点占枪长",w.reloadMount,0,1);
                    w.reloadTilt=EditorGUILayout.Slider("抬枪角度（度）",w.reloadTilt,0,80);
                }
            }
        }

        void Melee(WeaponSpec w,ActionSpec a)
        {
            using var group=new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            GUILayout.Label("近战动作    /    60 帧每秒",EditorStyles.boldLabel);
            var options=draft.actions.Where(x=>x.family==a.family).ToArray();
            int choice=EditorGUILayout.Popup("动作组",Array.IndexOf(options,a),options.Select(x=>x.id).ToArray());
            if(options[choice]!=a) Change(()=>w.action=options[choice].id);
            int users=draft.weapons.Count(x=>x.action==w.action);
            if(users>1)
            {
                EditorGUILayout.HelpBox("此动作由 "+users+" 把武器共用，改动会同时生效。",MessageType.Warning);
                if(GUILayout.Button("创建独立动作")) Change(()=>GearDraft.OwnAction(draft,w));
            }
            if(a.family==WeaponFamily.Axe) a.chargeTime=EditorGUILayout.FloatField("蓄满时间（秒）",a.chargeTime);
            else a.comboWindow=EditorGUILayout.FloatField("连击窗口（秒）",a.comboWindow);
            if(a.strikes==null) return;
            for(int i=0;i<a.strikes.Length;i++)
            {
                using var row=new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
                var s=a.strikes[i];
                s.label=EditorGUILayout.TextField("第 "+(i+1)+" 段名称",s.label);
                s.damage=EditorGUILayout.IntField("伤害",s.damage);
                s.knock=EditorGUILayout.IntField("击退",s.knock);
                s.reach=EditorGUILayout.FloatField("攻击距离（像素）",s.reach);
                s.halfAngle=EditorGUILayout.FloatField("攻击半角（度）",s.halfAngle);
                s.step=EditorGUILayout.FloatField("前移（像素）",s.step);
                if(a.family==WeaponFamily.Bat) s.start=EditorGUILayout.IntField("动作起始帧",s.start);
                s.length=EditorGUILayout.IntField("总帧数",s.length);
                s.contact=EditorGUILayout.IntField("命中帧（从 0 开始）",s.contact);
                s.hold=EditorGUILayout.IntField("命中停顿帧数",s.hold);
            }
        }
    }
}
