using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LastConvoy.Editor
{
    // A draft survives domain reloads. Only a validated, explicitly saved
    // catalogue can reach the running game or the next player build.
    internal sealed partial class GearEditor : EditorWindow
    {
        const string PathName="Assets/LastConvoy/Resources/ConvoyLayers/Gear.json";
        static readonly string[] Tabs={"武器配置","开局与靶场","动作、换装与翻滚"};
        [SerializeField] ConvoyLibrary draft;
        [SerializeField] string source, saved;
        [SerializeField] int selected, tab;
        Vector2 scroll, listScroll;
        string note, filter="";
        bool error;
        SerializedObject data;

        [MenuItem("Tools/Last Convoy/武器配置",false,1)]
        [MenuItem("Tools/Last Convoy/Equipment and Actions",false,2)]
        internal static void Open()
        {
            var window=GetWindow<GearEditor>("武器配置");
            window.minSize=new Vector2(760,520);
            window.Show();
        }

        void OnEnable()
        {
            minSize=new Vector2(760,520);
            saveChangesMessage="装备配置有未保存的修改。";
            if(draft==null || string.IsNullOrEmpty(source)) Read();
            else UpdateDirty();
            data=new SerializedObject(this);
            Undo.undoRedoPerformed+=OnUndo;
        }
        void OnDisable()
        {
            Undo.undoRedoPerformed-=OnUndo;
            data?.Dispose();
        }
        void OnUndo()
        {
            UpdateDirty();
            Repaint();
        }
        void UpdateDirty()
        {
            hasUnsavedChanges=draft!=null && saved!=JsonUtility.ToJson(draft);
            if(hasUnsavedChanges) Status("草稿已修改，校验并保存后下次进入 Play 生效。");
            else Status("已加载 Gear.json");
        }
        void Status(string message,bool failed=false)
        {
            note=message;
            error=failed;
        }
        void Read()
        {
            try
            {
                string raw=File.ReadAllText(PathName);
                draft=ConvoyLibrary.Parse(raw);
                source=raw;
                saved=JsonUtility.ToJson(draft);
                selected=Mathf.Clamp(selected,0,draft.weapons.Length-1);
                Undo.ClearUndo(this);
                UpdateDirty();
            }
            catch(Exception ex) { Status(ex.Message,true); }
        }
        bool ValidateDraft(bool save)
        {
            try
            {
                draft.Validate();
                ConvoyLayerPreview.CheckArt(draft);
                if(save)
                {
                    if(EditorApplication.isPlayingOrWillChangePlaymode)
                        throw new InvalidOperationException("请退出 Play 后再保存。");
                    if(File.ReadAllText(PathName)!=source)
                        throw new InvalidOperationException("磁盘配置已变化。请先核对改动，再重新读取。");
                    string json=JsonUtility.ToJson(draft,true)+"\n";
                    ConvoyLibrary.Parse(json);
                    // Replace only the JSON, preserving its Unity GUID even if a write fails.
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
                    ConvoyLibrary.ResetCache();
                    hasUnsavedChanges=false;
                    Undo.ClearUndo(this);
                }
                Status((save?"已保存，下次进入 Play 生效":"校验通过")+"    "+draft.weapons.Length+" 件武器    "+draft.actions.Length+" 组动作");
                return true;
            }
            catch(Exception ex) { Status(ex.Message,true); return false; }
        }
        public override void SaveChanges()
        {
            if(ValidateDraft(true)) base.SaveChanges();
            else EditorUtility.DisplayDialog("无法保存配置",note,"返回修改");
        }

        // Stop drawing after structural changes so IMGUI never uses the old
        // layout or a stale keyboard focus with the newly selected weapon.
        void Change(Action edit)
        {
            GUI.FocusControl(null);
            Undo.RecordObject(this,"修改装备配置");
            try { edit(); UpdateDirty(); }
            catch(Exception ex) { Status(ex.Message,true); }
            Repaint();
            GUIUtility.ExitGUI();
        }

        void OnGUI()
        {
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if(GUILayout.Button("重新读取",EditorStyles.toolbarButton,GUILayout.Width(80)) &&
                   (!hasUnsavedChanges || EditorUtility.DisplayDialog("重新读取","放弃当前草稿？","重新读取","取消")))
                {
                    GUI.FocusControl(null);
                    Read();
                    GUIUtility.ExitGUI();
                }
                if(GUILayout.Button("定位 JSON",EditorStyles.toolbarButton,GUILayout.Width(82)))
                    EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<TextAsset>(PathName));
                GUILayout.FlexibleSpace();
                if(draft!=null)
                {
                    GUILayout.Label(hasUnsavedChanges?"●  未保存":"Gear.json",EditorStyles.miniLabel);
                    if(GUILayout.Button("检查参数",EditorStyles.toolbarButton,GUILayout.Width(88))) ValidateDraft(false);
                    using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                        if(GUILayout.Button("校验并保存",EditorStyles.toolbarButton,GUILayout.Width(100))) ValidateDraft(true);
                }
            }
            EditorGUILayout.HelpBox(note??"修改后请校验并保存。",error?MessageType.Error:MessageType.Info);
            if(draft==null) return;
            int next=GUILayout.Toolbar(tab,Tabs,GUILayout.Height(25));
            if(next!=tab)
            {
                GUI.FocusControl(null);
                tab=next;
                scroll=Vector2.zero;
                GUIUtility.ExitGUI();
            }
            GUILayout.Space(4);
            if(tab==2) { Advanced(); return; }
            if(draft.weapons==null || draft.weapons.Length==0 || draft.actions==null)
            {
                EditorGUILayout.HelpBox("请先修复动作与武器数据。",MessageType.Warning);
                return;
            }
            if(Event.current.type==EventType.MouseDown || Event.current.type==EventType.KeyDown ||
               Event.current.type==EventType.ExecuteCommand || Event.current.type==EventType.MouseDrag)
                Undo.RecordObject(this,"调整武器配置");
            float before=EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth=136;
            try
            {
                EditorGUI.BeginChangeCheck();
                if(tab==0) Weapons();
                else Range();
                if(EditorGUI.EndChangeCheck()) UpdateDirty();
            }
            finally { EditorGUIUtility.labelWidth=before; }
        }

        void Advanced()
        {
            EditorGUILayout.HelpBox("共享动作和外观会影响所有引用它们的武器。单独调近战数值时，请先在武器页创建独立动作。",MessageType.None);
            data.Update();
            var root=data.FindProperty("draft");
            using(var view=new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll=view.scrollPosition;
                void Section(string field,string title) =>
                    EditorGUILayout.PropertyField(root.FindPropertyRelative(field),new GUIContent(title),true);
                EditorGUI.indentLevel++;
                Section("actions","动作与命中帧");
                Section("weaponLooks","武器外观与图集编号");
                Section("roll","战术翻滚");
                Section("slots","外观部件");
                Section("presets","穿搭预设");
                EditorGUI.indentLevel--;
            }
            if(data.ApplyModifiedProperties()) UpdateDirty();
        }

        string[] Labels() => draft.weapons.Select(w=>w.label+"  ·  "+w.id).ToArray();
        void Range()
        {
            using var view=new EditorGUILayout.ScrollViewScope(scroll);
            scroll=view.scrollPosition;
            using var area=new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            var labels=Labels();
            string Pick(string title,string id) => draft.weapons[EditorGUILayout.Popup(title,draft.WeaponIndex(id),labels)].id;
            draft.startWeapon=Pick("场景初始武器",draft.startWeapon);
            draft.trialWeapon=Pick("F3 训练默认武器",draft.trialWeapon);
            EditorGUILayout.HelpBox("勾选「F3 保留当前武器」的武器在进入训练场时继续使用。",MessageType.None);
            GUILayout.Space(10);
            GUILayout.Label("F4 实弹靶场",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("第一把是默认武器，Q 按列表顺序切换。每页显示四把，新增武器可在下方加入。",MessageType.None);
            var ids=draft.rangeWeapons;
            for(int i=0;i<ids.Length;i++)
            {
                int index=draft.WeaponIndex(ids[i]);
                using var row=new EditorGUILayout.HorizontalScope();
                GUILayout.Label((i+1).ToString("D2"),GUILayout.Width(28));
                GUILayout.Label(labels[index]);
                if(GUILayout.Button("编辑",GUILayout.Width(58))) SelectWeapon(index);
                using(new EditorGUI.DisabledScope(i==0))
                    if(GUILayout.Button("上移",GUILayout.Width(54))) Change(()=>(ids[i],ids[i-1])=(ids[i-1],ids[i]));
                using(new EditorGUI.DisabledScope(i+1==ids.Length))
                    if(GUILayout.Button("下移",GUILayout.Width(54))) Change(()=>(ids[i],ids[i+1])=(ids[i+1],ids[i]));
                using(new EditorGUI.DisabledScope(ids.Length==1))
                    if(GUILayout.Button("移出",GUILayout.Width(54))) Change(()=>SetInRange(ids[i],false));
            }
            GUILayout.Space(8);
            var options=draft.weapons.Where(w=>!ids.Contains(w.id) && IsRanged(w)).ToArray();
            if(options.Length>0)
            {
                var add=options.Select(w=>w.label+"  ·  "+w.id).Prepend("选择加入靶场的武器…").ToArray();
                int choice=EditorGUILayout.Popup("添加远程武器",0,add);
                if(choice>0) Change(()=>SetInRange(options[choice-1].id,true));
            }
        }

        bool IsRanged(WeaponSpec w)
        {
            var action=Array.Find(draft.actions,a=>a.id==w.action);
            return action!=null && action.family!=WeaponFamily.Axe && action.family!=WeaponFamily.Bat;
        }
        void SetInRange(string id,bool included)
        {
            if(!included && draft.rangeWeapons.Length==1)
                throw new InvalidDataException("F4 靶场至少需要一把远程武器。");
            draft.rangeWeapons=included ? draft.rangeWeapons.Append(id).ToArray() :
                draft.rangeWeapons.Where(v=>v!=id).ToArray();
        }
    }
}
