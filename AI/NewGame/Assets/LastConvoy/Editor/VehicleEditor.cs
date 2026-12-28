using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LastConvoy.Editor
{
    internal sealed class VehicleEditor : EditorWindow
    {
        const string PathName="Assets/LastConvoy/Resources/Vehicles.json";
        const string DirectoryName="Assets/LastConvoy/Resources/Highway/";
        [SerializeField] VehicleCatalog draft;
        [SerializeField] string source,saved;
        [SerializeField] int current,slot,tab;
        VehicleBuild preview;
        string status;
        bool error;
        Vector2 scroll;
        VehicleKit Kit => draft.presets[current];

        [MenuItem("Tools/Last Convoy/车辆改装配置",false,6)]
        static void Open() => GetWindow<VehicleEditor>("车辆改装配置").Show();

        void OnEnable()
        {
            minSize=new Vector2(795,570);
            saveChangesMessage="车辆改装配置有未保存的改动。";
            if(draft==null || string.IsNullOrEmpty(source)) Read();
            else Refresh();
            Undo.undoRedoPerformed+=Refresh;
        }
        void OnDisable() => Undo.undoRedoPerformed-=Refresh;

        void Read()
        {
            try
            {
                string text=File.ReadAllText(PathName);
                draft=VehicleCatalog.Parse(text);
                source=text;
                saved=JsonUtility.ToJson(draft);
                Undo.ClearUndo(this);
                Refresh();
            }
            catch(Exception e) { Fail(e); }
        }

        void Fail(Exception e)
        {
            status=e.Message;
            error=true;
            preview=null;
        }

        void Refresh()
        {
            if(draft==null) return;
            hasUnsavedChanges=JsonUtility.ToJson(draft)!=saved;
            try
            {
                current=Mathf.Clamp(current,0,draft.presets.Length-1);
                draft.Validate();
                var road=HighwaySettings.Load();
                preview=draft.Assemble(Kit,road);
                error=false;
                status="第一套是默认预设。零件属性由引用它的预设共享。单独调整时，请先复制零件。";
            }
            catch(Exception e) { Fail(e); }
            Repaint();
        }

        public override void SaveChanges()
        {
            try
            {
                Refresh();
                if(preview==null) throw new InvalidDataException(status);
                if(File.ReadAllText(PathName)!=source)
                    throw new IOException("磁盘上的 Vehicles.json 已变化，请先核对并重新读取。");
                var json=JsonUtility.ToJson(draft,true)+"\n";
                var data=VehicleCatalog.Parse(json);
                var baseStats=HighwaySettings.Load();
                foreach(var kit in data.presets) data.Assemble(kit,baseStats);
                string temp=FileUtil.GetUniqueTempPathInProject();
                try
                {
                    File.WriteAllText(temp,json,new System.Text.UTF8Encoding(false));
                    File.Replace(temp,PathName,null);
                }
                finally { if(File.Exists(temp)) File.Delete(temp); }
                source=json;
                saved=JsonUtility.ToJson(draft);
                AssetDatabase.ImportAsset(PathName,ImportAssetOptions.ForceSynchronousImport);
                Undo.ClearUndo(this);
                base.SaveChanges();
                status="已保存。返回开场后重新进入改装车间读取。";
            }
            catch(Exception e) { Fail(e); EditorUtility.DisplayDialog("未保存车辆配置",status,"返回修改"); }
        }

        void Preview()
        {
            try
            {
                var game=UnityEngine.Object.FindFirstObjectByType<FarmMission>();
                if(!game) throw new InvalidOperationException("请先运行 Route07_ArtCheck 场景");
                game.PreviewVehicle(draft,Kit);
                status="已用当前草稿重开公路战，未写入配置。";
            }
            catch(Exception e) { EditorUtility.DisplayDialog("无法试车",e.Message,"返回"); }
        }

        void OnGUI()
        {
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if(GUILayout.Button("重新读取",EditorStyles.toolbarButton) &&
                   (!hasUnsavedChanges || EditorUtility.DisplayDialog("重新读取","放弃当前改动？","重新读取","取消")))
                { GUI.FocusControl(null); Read(); GUIUtility.ExitGUI(); }
                if(GUILayout.Button("定位 JSON",EditorStyles.toolbarButton))
                    EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<TextAsset>(PathName));
                GUILayout.FlexibleSpace();
                GUILayout.Label(hasUnsavedChanges?"● 未保存":"Vehicles.json",EditorStyles.miniLabel);
                using(new EditorGUI.DisabledScope(preview==null || error))
                    if(GUILayout.Button("校验并保存",EditorStyles.toolbarButton)) SaveChanges();
            }
            EditorGUILayout.HelpBox(status??"",error?MessageType.Error:MessageType.Info);
            if(draft==null) return;
            float width=EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth=130;
            try
            {
                var type=Event.current.type;
                if(type!=EventType.Layout && type!=EventType.Repaint && type!=EventType.MouseMove)
                    Undo.RecordObject(this,"修改车辆配置");
                using var changed=new EditorGUI.ChangeCheckScope();
                using(var columns=new EditorGUILayout.HorizontalScope())
                {
                    using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox,GUILayout.Width(298)))
                    {
                        current=EditorGUILayout.Popup(current,Array.ConvertAll(draft.presets,k=>k.label+"   /   "+k.id));
                        var frame=GUILayoutUtility.GetRect(286,282,GUILayout.ExpandWidth(true));
                        if(preview!=null) Paint(frame);
                        if(preview!=null)
                        {
                            var s=preview.stats;
                            GUILayout.Label($"{preview.chassis}    耐久 {s.health}    碰撞损失 {s.impactDamage}");
                            GUILayout.Label($"巡航 {s.cruiseSpeed:0.##}    极速 {s.maxSpeed:0.##}    转向 {s.steerSpeed:0.##} 米/秒");
                            GUILayout.Label($"{preview.gunName}    伤害 {s.damage}    射速 {s.shotsPerSecond:0.#}");
                            GUILayout.Label($"弹匣 {s.magazine}    换弹 {s.reloadSeconds:0.##} 秒    穿透 {s.pierceKills}");
                        }
                        GUILayout.FlexibleSpace();
                        using(new EditorGUI.DisabledScope(!EditorApplication.isPlaying || preview==null))
                            if(GUILayout.Button(EditorApplication.isPlaying?"按草稿重开公路战":"进入 Play 后可试车",GUILayout.Height(32))) Preview();
                    }
                    using(new EditorGUILayout.VerticalScope())
                    {
                        int next=GUILayout.Toolbar(tab,new[]{"整车预设","零件属性","车型与挂点"});
                        if(next!=tab) { tab=next; scroll=Vector2.zero; GUI.FocusControl(null); }
                        using var area=new EditorGUILayout.ScrollViewScope(scroll);
                        scroll=area.scrollPosition;
                        if(tab==0) Presets();
                        else if(tab==1) Parts();
                        else Chassis();
                    }
                }
                if(changed.changed) Refresh();
            }
            finally { EditorGUIUtility.labelWidth=width; }
        }

        void Paint(Rect rect)
        {
            if(Event.current.type!=EventType.Repaint) return;
            EditorGUI.DrawRect(rect,new Color32(36,43,62,255));
            var prior=GUI.matrix;
            const float scale=1.26f;
            foreach(var layer in preview.layers)
            {
                var center=rect.center+new Vector2(layer.anchor.x,-layer.anchor.y)*scale;
                var size=layer.sprite.rect.size*(scale*.5f);
                if(layer.gun) GUIUtility.RotateAroundPivot(-26,center);
                GUI.DrawTexture(new Rect(center-size*.5f,size),layer.sprite.texture);
                GUI.matrix=prior;
            }
        }

        static string Unique(string prefix,Predicate<string> occupied)
        {
            int n=2;
            while(occupied(prefix+"_"+n)) n++;
            return prefix+"_"+n;
        }

        static T Copy<T>(T item) => JsonUtility.FromJson<T>(JsonUtility.ToJson(item));

        void Complete()
        {
            GUI.FocusControl(null);
            Refresh();
            GUIUtility.ExitGUI();
        }

        void Presets()
        {
            var k=Kit;
            EditorGUILayout.LabelField("预设 ID",k.id);
            k.label=EditorGUILayout.TextField("显示名称",k.label);
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("复制为新预设"))
                {
                    var next=k.Copy();
                    next.id=Unique(k.id,id=>Array.Exists(draft.presets,t=>t.id==id));
                    next.label+=" 副本";
                    ArrayUtility.Add(ref draft.presets,next);
                    current=draft.presets.Length-1;
                    Complete();
                }
                using(new EditorGUI.DisabledScope(current==0))
                    if(GUILayout.Button("设为默认预设"))
                    {
                        draft.presets[current]=draft.presets[0];
                        draft.presets[0]=k;
                        current=0;
                        Complete();
                    }
                using(new EditorGUI.DisabledScope(draft.presets.Length<2))
                    if(GUILayout.Button("移除预设"))
                    {
                        ArrayUtility.RemoveAt(ref draft.presets,current);
                        current=0;
                        Complete();
                    }
            }
            GUILayout.Space(16);
            int idx=Array.FindIndex(draft.frames,f=>f.id==k.frame);
            int nextFrame=EditorGUILayout.Popup("车型",idx,Array.ConvertAll(draft.frames,f=>f.label+"   /   "+f.id));
            if(nextFrame!=idx)
            {
                var id=draft.frames[nextFrame].id;
                var copy=k.Copy();
                copy.frame=id;
                for(int i=0;i<copy.parts.Length;i++)
                    if(!draft.Part(copy.parts[i]).Fits(id,(VehicleSlot)i))
                        copy.parts[i]=Array.Find(draft.parts,p=>p.Fits(id,(VehicleSlot)i))?.id;
                if(draft.Compatible(copy)) draft.presets[current]=copy;
                else EditorUtility.DisplayDialog("没有匹配的零件","请为目标车型配置完整的兼容零件。","返回");
                Complete();
            }
            for(int i=0;i<VehicleCatalog.Slots.Length;i++)
                using(new EditorGUILayout.HorizontalScope())
                {
                    Selector(i);
                    if(GUILayout.Button("编辑",GUILayout.Width(48))) { slot=i; tab=1; Complete(); }
                }
            EditorGUILayout.HelpBox("只保存整车搭配时，请在此页选择零件。公路战配置提供基础值，装备属性在基础值上相加。",MessageType.Info);
        }

        void Selector(int i)
        {
            var list=Array.FindAll(draft.parts,p=>p.Fits(Kit.frame,(VehicleSlot)i));
            int index=Array.FindIndex(list,p=>p.id==Kit.parts[i]);
            int chosen=EditorGUILayout.Popup(VehicleCatalog.Slots[i],index,Array.ConvertAll(list,p=>p.label+"   /   "+p.id));
            if(chosen>=0 && chosen!=index) Kit.parts[i]=list[chosen].id;
        }

        static string Art(string label,string value)
        {
            using var row=new EditorGUILayout.HorizontalScope();
            value=EditorGUILayout.TextField(label,value??"");
            var old=string.IsNullOrWhiteSpace(value)?null:Resources.Load<Sprite>("Highway/"+value);
            var sprite=(Sprite)EditorGUILayout.ObjectField(old,typeof(Sprite),false,GUILayout.Width(106),GUILayout.Height(19));
            if(sprite==old) return value;
            if(!sprite) return "";
            if(AssetDatabase.GetAssetPath(sprite)!=DirectoryName+sprite.name+".png")
            {
                EditorUtility.DisplayDialog("请检查贴图","请选择 Resources/Highway 下的单张 PNG 精灵。","返回");
                return value;
            }
            return sprite.name;
        }

        void Parts()
        {
            slot=EditorGUILayout.Popup("编辑部位",slot,VehicleCatalog.Slots);
            Selector(slot);
            var p=draft.Part(Kit.parts[slot]);
            if(p==null) return;
            EditorGUILayout.LabelField("零件 ID",p.id);
            if(GUILayout.Button("复制零件并装到当前预设"))
            {
                var q=Copy(p);
                q.id=Unique(p.id,id=>draft.Part(id)!=null);
                q.label+=" 副本";
                ArrayUtility.Add(ref draft.parts,q);
                Kit.parts[slot]=q.id;
                Complete();
            }
            p.label=EditorGUILayout.TextField("零件名称",p.label);
            bool locked=EditorGUILayout.Toggle("仅适配本车型",!string.IsNullOrEmpty(p.frame));
            p.frame=locked?Kit.frame:"";
            p.art=Art("贴图",p.art);
            if(p.slot==VehicleSlot.Tires) p.alt=Art("滚动第二帧",p.alt);
            if(p.slot==VehicleSlot.Gun)
            {
                p.barrel=EditorGUILayout.FloatField("枪口前伸（像素）",p.barrel);
                p.spacing=EditorGUILayout.FloatField("双管间距（0 单管）",p.spacing);
            }
            p.extraWidth=EditorGUILayout.FloatField("单侧加宽（像素）",p.extraWidth);
            p.extraFront=EditorGUILayout.FloatField("车头延伸（像素）",p.extraFront);
            EditorGUILayout.Space();
            GUILayout.Label("相对基础值的增减量",EditorStyles.boldLabel);
            var m=p.stats;
            m.health=EditorGUILayout.IntField("耐久",m.health);
            m.cruiseSpeed=EditorGUILayout.FloatField("巡航速度",m.cruiseSpeed);
            m.maxSpeed=EditorGUILayout.FloatField("极速",m.maxSpeed);
            m.steerSpeed=EditorGUILayout.FloatField("转向速度",m.steerSpeed);
            m.impactDamage=EditorGUILayout.IntField("碰撞损失",m.impactDamage);
            m.impactGuard=EditorGUILayout.FloatField("碰撞保护时间",m.impactGuard);
            m.damage=EditorGUILayout.IntField("单发伤害",m.damage);
            m.shotsPerSecond=EditorGUILayout.FloatField("每秒射速",m.shotsPerSecond);
            m.magazine=EditorGUILayout.IntField("弹匣容量",m.magazine);
            m.reloadSeconds=EditorGUILayout.FloatField("换弹时间",m.reloadSeconds);
            m.spread=EditorGUILayout.FloatField("散布角度",m.spread);
            m.bulletSpeed=EditorGUILayout.FloatField("弹速",m.bulletSpeed);
            m.pierceKills=EditorGUILayout.IntField("击杀穿透次数",m.pierceKills);
        }

        void Chassis()
        {
            var f=draft.Frame(Kit.frame);
            EditorGUILayout.LabelField("车型 ID",f.id);
            if(GUILayout.Button("复制为新车型并用于当前预设"))
            {
                var q=Copy(f);
                q.id=Unique(f.id,id=>draft.Frame(id)!=null);
                q.label+=" 副本";
                ArrayUtility.Add(ref draft.frames,q);
                Kit.frame=q.id;
                for(int i=0;i<Kit.parts.Length;i++)
                {
                    var p=draft.Part(Kit.parts[i]);
                    if(string.IsNullOrEmpty(p.frame)) continue;
                    var mod=Copy(p);
                    mod.id=Unique(mod.id,id=>draft.Part(id)!=null);
                    mod.frame=q.id;
                    ArrayUtility.Add(ref draft.parts,mod);
                    Kit.parts[i]=mod.id;
                }
                Complete();
            }
            f.label=EditorGUILayout.TextField("车型名称",f.label);
            f.body=Art("底车",f.body);
            f.brakes=Art("刹车灯",f.brakes);
            f.turntable=Art("炮座",f.turntable);
            EditorGUILayout.HelpBox("坐标以车身中心为原点，单位为逻辑像素，右为正 X，车头为正 Y。排气口镜像到两侧。",MessageType.Info);
            f.turret=EditorGUILayout.Vector2Field("炮座",f.turret);
            f.engine=EditorGUILayout.Vector2Field("发动机",f.engine);
            f.bumper=EditorGUILayout.Vector2Field("撞角",f.bumper);
            f.exhaust=EditorGUILayout.Vector2Field("排气口",f.exhaust);
            f.halfWidth=EditorGUILayout.FloatField("碰撞半宽",f.halfWidth);
            f.front=EditorGUILayout.FloatField("碰撞前长",f.front);
            f.rear=EditorGUILayout.FloatField("碰撞后长",f.rear);
        }
    }
}
