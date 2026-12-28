using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LastConvoy.Editor
{
    internal sealed partial class EnemyEditor : EditorWindow
    {
        const string PathName="Assets/LastConvoy/Resources/Enemies.json";
        static readonly string[] Tabs={"怪物属性","出场配置"};
        [SerializeField] EnemyCatalog draft;
        [SerializeField] string source,saved;
        [SerializeField] int selected,tab;
        Vector2 scroll,listScroll;
        string filter="",note;
        bool error;

        [MenuItem("Tools/Last Convoy/怪物配置",false,3)]
        internal static void Open() => GetWindow<EnemyEditor>("怪物配置").Show();

        void OnEnable()
        {
            minSize=new Vector2(790,540);
            saveChangesMessage="怪物配置有未保存的修改。";
            if(draft==null || string.IsNullOrEmpty(source)) Read();
            else UpdateDirty();
            Undo.undoRedoPerformed+=OnUndo;
        }

        void OnDisable() => Undo.undoRedoPerformed-=OnUndo;
        void OnUndo()
        {
            UpdateDirty();
            Repaint();
        }

        void Status(string text,bool failed=false)
        {
            note=text;
            error=failed;
        }

        void UpdateDirty()
        {
            hasUnsavedChanges=draft!=null && JsonUtility.ToJson(draft)!=saved;
            Status(hasUnsavedChanges?"草稿已修改，保存后下次进入 Play 生效。":"已加载 Enemies.json");
        }

        void Read()
        {
            try
            {
                string raw=File.ReadAllText(PathName);
                draft=EnemyCatalog.Parse(raw);
                source=raw;
                saved=JsonUtility.ToJson(draft);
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
                if(save)
                {
                    if(EditorApplication.isPlayingOrWillChangePlaymode)
                        throw new InvalidOperationException("请退出 Play 后再保存。");
                    if(File.ReadAllText(PathName)!=source)
                        throw new InvalidOperationException("磁盘上的怪物配置已变化。请先核对改动，再重新读取。");
                    string json=JsonUtility.ToJson(draft,true)+"\n";
                    EnemyCatalog.Parse(json);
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
                    EnemyCatalog.ResetCache();
                    hasUnsavedChanges=false;
                    Undo.ClearUndo(this);
                }
                Status((save?"已保存，下次进入 Play 生效":"校验通过")+"    "+draft.enemies.Length+" 份怪物配置");
                return true;
            }
            catch(Exception ex) { Status(ex.Message,true); return false; }
        }

        public override void SaveChanges()
        {
            if(ValidateDraft(true)) base.SaveChanges();
            else EditorUtility.DisplayDialog("无法保存配置",note,"返回修改");
        }

        void Change(Action edit)
        {
            GUI.FocusControl(null);
            Undo.RecordObject(this,"修改怪物配置");
            try { edit(); UpdateDirty(); }
            catch(Exception ex) { Status(ex.Message,true); }
            Repaint();
            GUIUtility.ExitGUI();
        }

        void Select(int index)
        {
            tab=0;
            selected=index;
            filter="";
            scroll=Vector2.zero;
            listScroll.y=Mathf.Max(0,index*41-100);
            GUI.FocusControl(null);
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
                    GUILayout.Label(hasUnsavedChanges?"●  未保存":"Enemies.json",EditorStyles.miniLabel);
                    if(GUILayout.Button("检查参数",EditorStyles.toolbarButton,GUILayout.Width(88))) ValidateDraft(false);
                    using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                        if(GUILayout.Button("校验并保存",EditorStyles.toolbarButton,GUILayout.Width(100))) ValidateDraft(true);
                }
            }
            EditorGUILayout.HelpBox(note??"",error?MessageType.Error:MessageType.Info);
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
            if(Event.current.type==EventType.MouseDown || Event.current.type==EventType.KeyDown ||
                Event.current.type==EventType.ExecuteCommand || Event.current.type==EventType.MouseDrag)
                Undo.RecordObject(this,"调整怪物配置");
            float previous=EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth=155;
            try
            {
                if(tab==0) Profiles();
                else Assignments();
            }
            finally { EditorGUIUtility.labelWidth=previous; }
        }

        string Usage(EnemySpec e)
        {
            bool active=draft.activeIds[e.kind]==e.id, training=draft.trainingIds[e.kind]==e.id;
            return active ? training?"围猎 + 训练":"围猎" : training?"训练":"备用";
        }

        void Profiles()
        {
            selected=Mathf.Clamp(selected,0,draft.enemies.Length-1);
            using var columns=new EditorGUILayout.HorizontalScope();
            using(new EditorGUILayout.VerticalScope(GUILayout.Width(215)))
            {
                GUILayout.Label("怪物库    "+draft.enemies.Length,EditorStyles.boldLabel);
                filter=EditorGUILayout.TextField(filter,EditorStyles.toolbarSearchField);
                using var list=new EditorGUILayout.ScrollViewScope(listScroll);
                listScroll=list.scrollPosition;
                var style=new GUIStyle(EditorStyles.miniButton){alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip};
                for(int i=0;i<draft.enemies.Length;i++)
                {
                    var e=draft.enemies[i];
                    string caption=e.label+"\n"+Usage(e)+"    /    "+e.id;
                    if(!string.IsNullOrEmpty(filter) && caption.IndexOf(filter,StringComparison.OrdinalIgnoreCase)<0)
                        continue;
                    if(GUILayout.Toggle(selected==i,new GUIContent(caption,caption),style,GUILayout.Height(39),
                            GUILayout.ExpandWidth(true)) && selected!=i)
                    {
                        Select(i);
                        GUIUtility.ExitGUI();
                    }
                }
            }
            using var panel=new EditorGUILayout.VerticalScope();
            var profile=draft.enemies[selected];
            int kind=profile.kind;
            bool active=draft.activeIds[kind]==profile.id;
            bool training=draft.trainingIds[kind]==profile.id;
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("复制为训练变体",GUILayout.Height(25)))
                    Change(()=>{
                        Select(EnemyDraft.Duplicate(draft,selected));
                        draft.trainingIds[kind]=draft.enemies[selected].id;
                    });
                using(new EditorGUI.DisabledScope(training))
                    if(GUILayout.Button(training?"训练中使用":"用于训练",GUILayout.Height(25)))
                        Change(()=>draft.trainingIds[kind]=profile.id);
                using(new EditorGUI.DisabledScope(active))
                    if(GUILayout.Button(active?"围猎中使用":"用于围猎",GUILayout.Height(25)))
                        Change(()=>draft.activeIds[kind]=profile.id);
                using(new EditorGUI.DisabledScope(active || training))
                    if(GUILayout.Button("删除",GUILayout.Width(55),GUILayout.Height(25)) &&
                       EditorUtility.DisplayDialog("移除备用配置","删除「"+profile.label+"」？保存前可以撤销。","删除","取消"))
                        Change(()=>{ EnemyDraft.Remove(draft,selected); Select(0); });
            }
            using var view=new EditorGUILayout.ScrollViewScope(scroll);
            scroll=view.scrollPosition;
            EditorGUILayout.HelpBox(active && training ? "围猎和训练共用这份配置。只想试数值时，先复制为训练变体。" :
                active ? "当前用于开场和正式围猎。训练场使用另一份配置。" :
                training ? "仅供训练。保存后进入 Play，按 F2 观察，验收通过后可点「用于围猎」。" :
                "这份配置尚未出场。点击「用于训练」或「用于围猎」启用。", MessageType.None);
            using var check=new EditorGUI.ChangeCheckScope();
            Fields(profile);
            if(check.changed) UpdateDirty();
        }

        void Assignments()
        {
            using var view=new EditorGUILayout.ScrollViewScope(scroll);
            scroll=view.scrollPosition;
            EditorGUILayout.HelpBox("每种原型可分别指定围猎和训练使用的配置。F2、F3 和 F4 共用训练配置，F4 的怪物为固定靶。",MessageType.Info);
            for(int i=0;i<EnemyCatalog.KindCount;i++)
            {
                using var row=new EditorGUILayout.HorizontalScope(EditorStyles.helpBox);
                DrawPortrait(i);
                using var panel=new EditorGUILayout.VerticalScope();
                GUILayout.Label(AttackNames[i],EditorStyles.boldLabel);
                var options=draft.enemies.Where(e=>e.kind==i).ToArray();
                var names=options.Select(e=>e.label+"    /    "+e.id).ToArray();
                void Pick(string label,string[] ids)
                {
                    using var line=new EditorGUILayout.HorizontalScope();
                    int current=Array.FindIndex(options,e=>e.id==ids[i]);
                    int next=EditorGUILayout.Popup(label,current,names);
                    if(next!=current) Change(()=>ids[i]=options[next].id);
                    if(GUILayout.Button("编辑",GUILayout.Width(62)))
                    {
                        Select(Array.IndexOf(draft.enemies,options[current]));
                        GUIUtility.ExitGUI();
                    }
                }
                Pick("开场与围猎",draft.activeIds);
                Pick("训练与靶场",draft.trainingIds);
                GUILayout.Label(draft.activeIds[i]==draft.trainingIds[i]?"共用一份配置":"分别配置",EditorStyles.miniLabel);
            }
        }
    }
}
