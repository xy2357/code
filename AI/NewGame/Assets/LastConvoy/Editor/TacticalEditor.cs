using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LastConvoy.Editor
{
    internal sealed class TacticalEditor : EditorWindow
    {
        const string FileName="Assets/LastConvoy/Resources/Tactics/Loadout.json";
        [SerializeField] TacticalData draft;
        [SerializeField] string disk,saved;
        [SerializeField] int tab,item,chip,row,add;
        string message;
        Vector2 scroll;
        TacticalBuild build;
        TacticalSet Kit => draft.start;
        string[] chipNames,chipIds;
        static readonly string[] Tabs={"装备","技能与芯片","初始配装","背包与血清"};
        static readonly string[] Sites={"主手","副手","头部","躯干","手部","足部","护符","左手环","右手环","动力核心"};

        [MenuItem("Tools/Last Convoy/战术配装配置",false,7)]
        static void Open() => GetWindow<TacticalEditor>("战术配装配置").Show();

        void OnEnable()
        {
            minSize=new Vector2(830,560);
            saveChangesMessage="战术配装有未保存的改动。";
            if(draft==null || string.IsNullOrEmpty(disk)) Read();
            else Refresh();
            Undo.undoRedoPerformed+=Refresh;
        }
        void OnDisable() => Undo.undoRedoPerformed-=Refresh;
        void Read()
        {
            try
            {
                string raw=File.ReadAllText(FileName);
                draft=TacticalData.Parse(raw);
                disk=raw;
                saved=JsonUtility.ToJson(draft);
                Undo.ClearUndo(this);
                Refresh();
            }
            catch(Exception e) { message=e.Message; build=null; }
        }
        void Refresh()
        {
            if(draft==null) return;
            hasUnsavedChanges=JsonUtility.ToJson(draft)!=saved;
            item=Mathf.Clamp(item,0,draft.items.Length-1);
            chip=Mathf.Clamp(chip,0,draft.chips.Length-1);
            add=Mathf.Clamp(add,0,draft.chips.Length-1);
            chipNames=Array.ConvertAll(draft.chips,c=>c.label+"  /  "+c.id);
            chipIds=Array.ConvertAll(draft.chips,c=>c.id);
            try
            {
                draft.Validate();
                build=new TacticalBuild(draft,Kit);
                message="初始搭配引用装备和芯片 ID。修改同一 ID 会影响全部引用，独立调试请先复制。";
            }
            catch(Exception e) { message=e.Message; build=null; }
            Repaint();
        }
        public override void SaveChanges()
        {
            try
            {
                Refresh();
                if(build==null) throw new InvalidDataException(message);
                if(File.ReadAllText(FileName)!=disk) throw new IOException("磁盘上的配装已修改，请核对后重新读取。");
                var json=JsonUtility.ToJson(draft,true)+"\n";
                TacticalData.Parse(json);
                string temp=FileUtil.GetUniqueTempPathInProject();
                try
                {
                    File.WriteAllText(temp,json,new System.Text.UTF8Encoding(false));
                    File.Replace(temp,FileName,null);
                }
                finally { if(File.Exists(temp)) File.Delete(temp); }
                disk=json;
                saved=JsonUtility.ToJson(draft);
                AssetDatabase.ImportAsset(FileName,ImportAssetOptions.ForceSynchronousImport);
                Undo.ClearUndo(this);
                base.SaveChanges();
                message="已保存。初始配装在下次 Play 生效，当前可按草稿试装。";
            }
            catch(Exception e) { message=e.Message; EditorUtility.DisplayDialog("未保存配装",message,"返回修改"); }
        }
        void Preview()
        {
            var game=UnityEngine.Object.FindFirstObjectByType<FarmMission>();
            if(!game || game.InHighway || game.Dressing || game.MapOpen || game.Finished || game.InGarage)
            { message="请先运行 Route07_ArtCheck 并按 F1 返回开场。"; return; }
            game.OpenTactics(draft);
            message="已在 Game 视图打开草稿，按 F4 直接试射，Esc 取消。";
        }
        void OnGUI()
        {
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if(GUILayout.Button("重新读取",EditorStyles.toolbarButton) &&
                   (!hasUnsavedChanges || EditorUtility.DisplayDialog("重新读取","放弃未保存的改动？","读取","返回")))
                { GUI.FocusControl(null); Read(); GUIUtility.ExitGUI(); }
                if(GUILayout.Button("定位 JSON",EditorStyles.toolbarButton))
                    EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<TextAsset>(FileName));
                GUILayout.FlexibleSpace();
                GUILayout.Label(hasUnsavedChanges?"● 未保存":"Loadout.json",EditorStyles.miniLabel);
                using(new EditorGUI.DisabledScope(build==null))
                    if(GUILayout.Button("校验并保存",EditorStyles.toolbarButton)) SaveChanges();
            }
            EditorGUILayout.HelpBox(message??"",build==null?MessageType.Error:MessageType.Info);
            if(draft==null) return;
            float w=EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth=142;
            try
            {
                if(Event.current.type!=EventType.Layout && Event.current.type!=EventType.Repaint &&
                   Event.current.type!=EventType.MouseMove) Undo.RecordObject(this,"调整战术配装");
                using var change=new EditorGUI.ChangeCheckScope();
                using(new EditorGUILayout.HorizontalScope())
                {
                    using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox,GUILayout.Width(290)))
                    {
                        GUILayout.Label("初始配装预览",EditorStyles.boldLabel);
                        if(build!=null) Summary();
                        GUILayout.FlexibleSpace();
                        using(new EditorGUI.DisabledScope(!EditorApplication.isPlaying || build==null))
                            if(GUILayout.Button(EditorApplication.isPlaying?"按草稿试装":"进入 Play 后可试装",GUILayout.Height(35))) Preview();
                    }
                    using(new EditorGUILayout.VerticalScope())
                    {
                        int next=GUILayout.Toolbar(tab,Tabs);
                        if(tab!=next) { GUI.FocusControl(null); tab=next; scroll=Vector2.zero; }
                        using var view=new EditorGUILayout.ScrollViewScope(scroll);
                        scroll=view.scrollPosition;
                        if(tab==0) Gear();
                        if(tab==1) Ability();
                        if(tab==2) Preset();
                        if(tab==3) Inventory();
                    }
                }
                if(change.changed) Refresh();
            }
            finally { EditorGUIUtility.labelWidth=w; }
        }
        void Summary()
        {
            GUILayout.Label($"供电 {build.load} / {build.supply} W    已用 {build.used} / {build.holes} 孔");
            GUILayout.Label($"移速 ×{build.move:0.##}     减伤 {build.armor}     冷却缩减 {build.cdr:0.#}%");
            GUILayout.Label($"技能伤害 ×{build.damage:0.##}     击杀回复 {build.heal}");
            if(build.load>build.supply) EditorGUILayout.HelpBox("供电不足，末端插槽停用。",MessageType.Warning);
            GUILayout.Space(10);
            for(int i=0;i<6;i++)
            {
                var s=build.skills[i];
                string name=s?.chip.label??"未装配";
                string key=TacticalDesk.Keys[i==5?5:Kit.keys[i]];
                if(s==null) { GUILayout.Label(key+"    "+name); continue; }
                string owner=s.row<0?"固有":build.equipment[s.row].label;
                if(GUILayout.Button(key+"   "+name+"  ·  "+owner))
                { chip=Array.IndexOf(draft.chips,s.chip); tab=1; Done(); }
                string text=s.chip.Accepts==SkillTags.投射物?
                    $"伤害 ×{s.damage:0.##}  弹数 +{s.extra}  穿透 +{s.pierce}  射速 ×{s.rate:0.##}":
                    $"伤害 {s.damage:0.#}   半径 {s.radius:0.#}   冷却 {s.cooldown:0.##} 秒";
                GUILayout.Label(s.reason??text,EditorStyles.miniLabel);
            }
        }
        static string NewId(string id,Predicate<string> taken)
        {
            int n=2;
            while(taken(id+"_"+n)) n++;
            return id+"_"+n;
        }
        void Done()
        {
            GUI.FocusControl(null);
            Refresh();
            GUIUtility.ExitGUI();
        }
        void Gear()
        {
            item=EditorGUILayout.Popup("装备模板",item,Array.ConvertAll(draft.items,p=>p.label+"  /  "+p.id));
            var p=draft.items[item];
            if(GUILayout.Button("复制为新装备"))
            {
                var copy=JsonUtility.FromJson<TacticalItem>(JsonUtility.ToJson(p));
                copy.id=NewId(p.id,id=>draft.Item(id)!=null);
                copy.label+=" 副本";
                ArrayUtility.Add(ref draft.items,copy);
                item=draft.items.Length-1;
                Done();
            }
            EditorGUILayout.LabelField("固定部位",p.slot.ToString());
            p.label=EditorGUILayout.TextField("显示名称",p.label);
            p.icon=EditorGUILayout.IntSlider("装备图集序号",p.icon,0,8);
            if(p.slot==GearSite.主手)
            {
                var all=ConvoyLibrary.Gear.weapons;
                int index=EditorGUILayout.Popup("实战武器",Array.FindIndex(all,w=>w.id==p.weapon),
                    Array.ConvertAll(all,w=>w.label+"  /  "+w.id));
                if(index>=0) p.weapon=all[index].id;
            }
            if(p.slot<GearSite.护符)
            {
                int holes=EditorGUILayout.IntSlider("通用孔数",p.holes,1,6);
                if(holes!=p.holes)
                {
                    int old=p.holes;
                    p.holes=holes;
                    int i=(int)p.slot;
                    if(Kit.gear[i].item==p.id && Kit.Equip(p,i,draft.capacity)!="")
                    {
                        p.holes=old;
                        EditorUtility.DisplayDialog("背包容量不足","缩减插槽前请先腾出备用芯片容量。","确定");
                    }
                }
                p.fullCooldown=EditorGUILayout.Slider("满孔通电冷却缩减 %",p.fullCooldown,0,80);
            }
            p.endurance=EditorGUILayout.IntSlider("改装耐久",p.endurance,0,100);
            p.supply=EditorGUILayout.IntField("供电上限 W",p.supply);
            p.damage=EditorGUILayout.FloatField("技能伤害加成 %",p.damage);
            p.move=EditorGUILayout.FloatField("移速加成 %",p.move);
            p.armor=EditorGUILayout.IntField("每次固定减伤",p.armor);
            if(GUILayout.Button("用于初始配装"))
            {
                string issue=Kit.Equip(p,(int)p.slot,draft.capacity);
                if(issue!="") EditorUtility.DisplayDialog("无法更换",issue,"返回");
                Done();
            }
        }
        string Choose(string caption,string id,Predicate<ChipSpec> test=null)
        {
            var all=test==null?draft.chips:Array.FindAll(draft.chips,test);
            var names=new string[all.Length+1];
            names[0]="空";
            for(int i=0;i<all.Length;i++) names[i+1]=all[i].label+"  /  "+all[i].id;
            int current=Array.FindIndex(all,c=>c.id==id)+1;
            int next=EditorGUILayout.Popup(caption,current,names);
            return next==current?id:next==0?"":all[next-1].id;
        }
        void Ability()
        {
            chip=EditorGUILayout.Popup("技能 / 芯片模板",chip,chipNames);
            var c=draft.chips[chip];
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("复制为新芯片"))
                {
                    var copy=JsonUtility.FromJson<ChipSpec>(JsonUtility.ToJson(c));
                    copy.id=NewId(c.id,id=>draft.Chip(id)!=null);
                    copy.label+=" 副本";
                    ArrayUtility.Add(ref draft.chips,copy);
                    chip=draft.chips.Length-1;
                    Done();
                }
                using(new EditorGUI.DisabledScope(Kit.bag.Count>=draft.capacity))
                    if(GUILayout.Button("加入初始背包")) { Kit.bag.Add(c.id); Done(); }
            }
            c.label=EditorGUILayout.TextField("显示名称",c.label);
            c.icon=EditorGUILayout.IntSlider("芯片图集序号",c.icon,0,15);
            EditorGUILayout.LabelField("效果类型",c.effect.ToString());
            c.watts=EditorGUILayout.IntField("功耗 W",c.watts);
            if(c.effect==ChipEffect.辅助)
            {
                c.tags=(SkillTags)EditorGUILayout.EnumFlagsField("适用技能",c.tags);
                c.boost=EditorGUILayout.FloatField("伤害增减 %",c.boost);
                c.area=EditorGUILayout.FloatField("范围增减 %",c.area);
                c.haste=EditorGUILayout.FloatField("射速增减 %",c.haste);
                c.extra=EditorGUILayout.IntSlider("附加弹丸",c.extra,0,8);
                c.pierce=EditorGUILayout.IntSlider("额外穿透",c.pierce,0,5);
            }
            else if(c.effect==ChipEffect.被动)
            {
                c.supply=EditorGUILayout.IntField("增加供电 W",c.supply);
                c.heal=EditorGUILayout.IntField("击杀回血",c.heal);
            }
            else if(c.effect==ChipEffect.触发)
            {
                c.source=Choose("触发来源",c.source,v=>v.effect==ChipEffect.引导射击);
                c.target=Choose("触发目标",c.target,v=>v.effect==ChipEffect.毒区);
                c.cooldown=EditorGUILayout.FloatField("最小间隔（秒）",c.cooldown);
            }
            else if(c.Accepts==SkillTags.投射物)
            {
                c.scale=EditorGUILayout.FloatField("单颗伤害 %",c.scale);
                c.rate=EditorGUILayout.FloatField("武器射速倍率",c.rate);
                c.spread=EditorGUILayout.FloatField("最小散角（度）",c.spread);
            }
            else
            {
                c.damage=EditorGUILayout.IntField("单次伤害",c.damage);
                c.cooldown=EditorGUILayout.FloatField("冷却（秒）",c.cooldown);
                if(c.effect!=ChipEffect.位移) c.range=EditorGUILayout.FloatField("施放距离（默认 600）",c.range);
                c.radius=EditorGUILayout.FloatField("半径（逻辑像素）",c.radius);
                if(c.effect==ChipEffect.炮塔 || c.effect==ChipEffect.毒区)
                {
                    c.duration=EditorGUILayout.FloatField("持续时间（秒）",c.duration);
                    c.interval=EditorGUILayout.FloatField("作用间隔（秒）",c.interval);
                }
            }
            EditorGUILayout.HelpBox(c.Detail+"。复制同类模板可保留动作、瞄准及触发方式。",MessageType.Info);
        }
        void Preset()
        {
            GUILayout.Label("默认按键 · 选择已占用按键会自动互换",EditorStyles.boldLabel);
            string[] available={"左键","右键","Q","E","空格"};
            for(int i=0;i<5;i++)
            {
                int b=EditorGUILayout.Popup(((ChipEffect)i).ToString(),Kit.keys[i],available);
                if(b!=Kit.keys[i]) { Kit.SwapKeys(i,Array.IndexOf(Kit.keys,b)); Done(); }
            }
            GUILayout.Space(10);
            var priority=new[]{"默认顺序","主手","副手","头部","躯干","手部","足部"};
            Kit.priority=EditorGUILayout.Popup("优先供电",Kit.priority+1,priority)-1;
            row=EditorGUILayout.Popup("编辑部位",row,Sites);
            var piece=Kit.gear[row];
            var options=Array.FindAll(draft.items,p=>p.Fits(row));
            int current=Array.FindIndex(options,p=>p.id==piece.item);
            int next=EditorGUILayout.Popup("穿戴装备",current,Array.ConvertAll(options,p=>p.label+"  /  "+p.id));
            if(next!=current && next>=0)
            {
                var error=Kit.Equip(options[next],row,draft.capacity);
                if(error!="") EditorUtility.DisplayDialog("无法换装",error,"确定");
                Done();
            }
            if(current>=0 && GUILayout.Button("编辑这件装备")) { item=Array.IndexOf(draft.items,options[current]); tab=0; Done(); }
            GUILayout.Space(12);
            for(int j=0;j<piece.plugs.Length;j++)
            {
                using var line=new EditorGUILayout.HorizontalScope();
                piece.plugs[j]=Choose("通用插槽 "+(j+1),piece.plugs[j]);
                if(!string.IsNullOrEmpty(piece.plugs[j]) && GUILayout.Button("编辑",GUILayout.Width(52)))
                { chip=Array.IndexOf(chipIds,piece.plugs[j]); tab=1; Done(); }
            }
            GUILayout.Space(10);
            for(int j=0;j<Kit.innate.Length;j++)
                Kit.innate[j]=Choose("固有技能 "+(j+1),Kit.innate[j],
                    c=>c.Active && c.effect!=ChipEffect.毒区 && c.watts==0);
            EditorGUILayout.HelpBox("此处指定开局直接装入的芯片，备用芯片单独在背包页设置。同一按键只能使用一个技能，按部位顺序选择首个可用芯片。",MessageType.Info);
        }
        void Inventory()
        {
            draft.killsPerDose=EditorGUILayout.IntField("每格血清击杀数",draft.killsPerDose);
            draft.restore=EditorGUILayout.IntField("每格血清回复值",draft.restore);
            draft.capacity=EditorGUILayout.IntField("背包容量",draft.capacity);
            add=EditorGUILayout.Popup("新增芯片",add,chipNames);
            using(new EditorGUI.DisabledScope(Kit.bag.Count>=draft.capacity))
                if(GUILayout.Button("加入背包")) { Kit.bag.Add(chipIds[add]); Done(); }
            for(int i=0;i<Kit.bag.Count;i++)
            {
                using var line=new EditorGUILayout.HorizontalScope();
                int idx=EditorGUILayout.Popup("备用芯片 "+(i+1),Array.IndexOf(chipIds,Kit.bag[i]),chipNames);
                if(idx>=0) Kit.bag[i]=chipIds[idx];
                if(GUILayout.Button("移除",GUILayout.Width(58))) { Kit.bag.RemoveAt(i); Done(); }
            }
        }
    }
}
