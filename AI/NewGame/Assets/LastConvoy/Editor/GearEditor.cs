using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LastConvoy.Editor
{
    // Work on a serialized draft. The game always consumes the same JSON as
    // the validation command and the offline pose checks.
    internal sealed class GearEditor : EditorWindow
    {
        const string PathName="Assets/LastConvoy/Resources/ConvoyLayers/Gear.json";
        [SerializeField] ConvoyLibrary draft;
        [SerializeField] string source;
        SerializedObject data;
        Vector2 scroll;
        string note;
        bool error;

        [MenuItem("Tools/Last Convoy/Equipment and Actions")]
        static void Open() => GetWindow<GearEditor>("装备与动作");

        void OnEnable()
        {
            if(draft==null) Read();
            data=new SerializedObject(this);
        }
        void OnDisable() => data?.Dispose();

        void Read()
        {
            try
            {
                string raw=File.ReadAllText(PathName);
                draft=ConvoyLibrary.Parse(raw);
                source=raw;
                error=false;
                note="已加载 Gear.json";
            }
            catch(Exception ex) { note=ex.Message; error=true; }
        }

        void ValidateDraft(bool save)
        {
            try
            {
                draft.Validate();
                ConvoyLayerPreview.CheckArt(draft);
                if(save)
                {
                    if(File.ReadAllText(PathName)!=source)
                        throw new InvalidOperationException("磁盘配置已变化。请先核对改动，再重新读取。");
                    string json=JsonUtility.ToJson(draft,true)+"\n";
                    ConvoyLibrary.Parse(json);
                    File.WriteAllText(PathName,json,new System.Text.UTF8Encoding(false));
                    source=json;
                    AssetDatabase.ImportAsset(PathName);
                    ConvoyLibrary.ResetCache();
                }
                note=(save?"已保存":"校验通过")+"    "+draft.weapons.Length+" 件武器    "+draft.actions.Length+" 组动作";
                error=false;
            }
            catch(Exception ex) { note=ex.Message; error=true; }
        }

        void OnGUI()
        {
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("从磁盘重新读取")) Read();
                if(GUILayout.Button("检查参数")) ValidateDraft(false);
                using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                    if(GUILayout.Button("校验并保存")) ValidateDraft(true);
            }
            EditorGUILayout.HelpBox(note??"",error?MessageType.Error:MessageType.Info);
            EditorGUILayout.HelpBox("时间用秒，打击帧按 60 Hz 计算。距离用逻辑像素，半角用度。武器通过 action 关联动作 id。保持已有条目顺序，在末尾添加变体。保存后下次进入 Play 生效。",MessageType.None);
            if(draft==null) return;
            data.Update();
            var root=data.FindProperty("draft");
            scroll=EditorGUILayout.BeginScrollView(scroll);
            void Section(string field,string title) =>
                EditorGUILayout.PropertyField(root.FindPropertyRelative(field),new GUIContent(title),true);
            Section("weapons","武器与弹匣");
            Section("actions","动作与命中帧");
            Section("roll","战术翻滚");
            Section("slots","外观部件");
            Section("presets","穿搭预设");
            EditorGUILayout.EndScrollView();
            data.ApplyModifiedProperties();
        }
    }
}
