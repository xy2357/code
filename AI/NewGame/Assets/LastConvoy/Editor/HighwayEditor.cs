using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LastConvoy.Editor
{
    internal sealed class HighwayEditor : EditorWindow
    {
        const string PathName = "Assets/LastConvoy/Resources/Highway.json";
        [SerializeField] HighwaySettings draft;
        [SerializeField] string source, saved;
        Vector2 scroll;
        bool valid, error;
        string status;

        [MenuItem("Tools/Last Convoy/公路战配置", false, 5)]
        static void Open() => GetWindow<HighwayEditor>("公路战配置").Show();

        void OnEnable()
        {
            minSize = new Vector2(610, 420);
            saveChangesMessage = "公路战配置有未保存的改动。";
            if (draft == null || string.IsNullOrEmpty(source)) Read();
            else Refresh();
            Undo.undoRedoPerformed += Refresh;
        }

        void OnDisable() => Undo.undoRedoPerformed -= Refresh;

        void Read()
        {
            try
            {
                string raw = File.ReadAllText(PathName);
                draft = HighwaySettings.Parse(raw);
                source = raw;
                saved = JsonUtility.ToJson(draft);
                Undo.ClearUndo(this);
                Refresh();
            }
            catch (Exception e) { Fail(e); }
        }

        void Fail(Exception e)
        {
            status = e.Message;
            error = true;
        }

        void Refresh()
        {
            valid = false;
            if (draft == null) return;
            hasUnsavedChanges = JsonUtility.ToJson(draft) != saved;
            try
            {
                draft.Validate();
                valid = true;
                status = "这里填写基础值，装车后会叠加零件属性。距离用米，速度用米/秒。";
                error = false;
            }
            catch (Exception e) { Fail(e); }
            Repaint();
        }

        public override void SaveChanges()
        {
            try
            {
                Refresh();
                if (!valid) throw new InvalidDataException(status);
                if (File.ReadAllText(PathName) != source)
                    throw new IOException("磁盘上的 Highway.json 已变化。请先核对改动，再重新读取。");
                string json = JsonUtility.ToJson(draft, true) + "\n";
                HighwaySettings.Parse(json);
                string temp = FileUtil.GetUniqueTempPathInProject();
                try
                {
                    File.WriteAllText(temp, json, new System.Text.UTF8Encoding(false));
                    File.Replace(temp, PathName, null);
                }
                finally { if (File.Exists(temp)) File.Delete(temp); }
                source = json;
                saved = JsonUtility.ToJson(draft);
                AssetDatabase.ImportAsset(PathName, ImportAssetOptions.ForceSynchronousImport);
                Undo.ClearUndo(this);
                base.SaveChanges();
                status = "已保存 Highway.json。下次进入公路战生效。";
            }
            catch (Exception e)
            {
                Fail(e);
                EditorUtility.DisplayDialog("公路战配置未保存", status, "返回修改");
            }
        }

        void PlayPreview()
        {
            try
            {
                var game = UnityEngine.Object.FindFirstObjectByType<FarmMission>();
                if (!game) throw new InvalidOperationException("请先运行 Route07_ArtCheck 场景。");
                var preview = draft.Copy();
                preview.Validate();
                game.StartHighway(preview);
                status = $"已按草稿重开公路战。种子 {preview.seed}，未写入配置文件。";
                error = false;
            }
            catch (Exception e) { Fail(e); }
        }

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("重新读取", EditorStyles.toolbarButton) &&
                    (!hasUnsavedChanges || EditorUtility.DisplayDialog("重新读取", "放弃当前草稿？", "重新读取", "取消")))
                {
                    GUI.FocusControl(null);
                    Read();
                    GUIUtility.ExitGUI();
                }
                if (GUILayout.Button("定位 JSON", EditorStyles.toolbarButton))
                    EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<TextAsset>(PathName));
                GUILayout.FlexibleSpace();
                GUILayout.Label(hasUnsavedChanges ? "●  未保存" : "Highway.json", EditorStyles.miniLabel);
                using (new EditorGUI.DisabledScope(!valid))
                    if (GUILayout.Button("校验并保存", EditorStyles.toolbarButton)) SaveChanges();
            }
            EditorGUILayout.HelpBox(status ?? "", error ? MessageType.Error : MessageType.Info);
            if (draft == null) return;
            using (var area = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll = area.scrollPosition;
                float width = EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth = 137;
                try { Parameters(); }
                finally { EditorGUIUtility.labelWidth = width; }
            }
            using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying || !valid))
                if (GUILayout.Button(EditorApplication.isPlaying ? "按草稿重开公路战" : "进入 Play 后可按草稿重开公路战",
                                     GUILayout.Height(30))) PlayPreview();
        }

        void Parameters()
        {
            var type = Event.current.type;
            if (type == EventType.MouseDown || type == EventType.MouseUp || type == EventType.MouseDrag ||
                type == EventType.KeyDown || type == EventType.ExecuteCommand)
                Undo.RecordObject(this, "调整公路战配置");
            using var changes = new EditorGUI.ChangeCheckScope();
            using var columns = new EditorGUILayout.HorizontalScope();
            var p = draft;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(position.width * .48f)))
            {
                GUILayout.Label("07 号公路", EditorStyles.boldLabel);
                p.distance = EditorGUILayout.FloatField("通关距离（0 无尽）", p.distance);
                p.roadHalfWidth = EditorGUILayout.FloatField("公路半宽（6～9）", p.roadHalfWidth);
                p.seed = EditorGUILayout.IntField("随机种子", p.seed);
                GUILayout.Space(8);
                GUILayout.Label("皮卡驾驶", EditorStyles.boldLabel);
                p.minSpeed = EditorGUILayout.FloatField("最低车速", p.minSpeed);
                p.cruiseSpeed = EditorGUILayout.FloatField("巡航车速", p.cruiseSpeed);
                p.maxSpeed = EditorGUILayout.FloatField("最高车速", p.maxSpeed);
                p.steerSpeed = EditorGUILayout.FloatField("横移速度", p.steerSpeed);
                p.health = EditorGUILayout.IntField("车辆耐久", p.health);
                p.impactDamage = EditorGUILayout.IntField("碰撞损失", p.impactDamage);
                p.impactGuard = EditorGUILayout.FloatField("碰撞保护（秒）", p.impactGuard);
                GUILayout.Space(8);
                GUILayout.Label("节奏预估", EditorStyles.boldLabel);
                string time = p.distance == 0 ? "无尽模式" :
                    p.cruiseSpeed > 0 && p.distance > 0 ? $"巡航通关约 {p.distance / p.cruiseSpeed:0.#} 秒" : "请调整车速和距离";
                GUILayout.Label(time);
                GUILayout.Label($"每批左右合计最多 {2L * p.pack} 只");
                GUILayout.Label($"每行驶 {p.spawnInterval * p.cruiseSpeed:0.##} 米刷新一批");
                GUILayout.Label($"单发最多击中 {1L + p.pierceKills} 只，未击杀时停止穿透");
            }
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("车载机枪", EditorStyles.boldLabel);
                p.shotsPerSecond = EditorGUILayout.FloatField("射速（发/秒）", p.shotsPerSecond);
                p.bulletSpeed = EditorGUILayout.FloatField("子弹速度", p.bulletSpeed);
                p.damage = EditorGUILayout.IntField("单发伤害", p.damage);
                p.pierceKills = EditorGUILayout.IntField("击杀穿透次数", p.pierceKills);
                p.spread = EditorGUILayout.FloatField("散布角度（度）", p.spread);
                p.magazine = EditorGUILayout.IntField("弹匣容量", p.magazine);
                p.reloadSeconds = EditorGUILayout.FloatField("换弹时间（秒）", p.reloadSeconds);
                GUILayout.Space(8);
                GUILayout.Label("道路两侧尸群", EditorStyles.boldLabel);
                p.spawnInterval = EditorGUILayout.FloatField("巡航出怪间隔（秒）", p.spawnInterval);
                p.pack = EditorGUILayout.IntField("每侧出怪数", p.pack);
                p.enemyCap = EditorGUILayout.IntField("场上怪物上限", p.enemyCap);
                p.enemySpeed = EditorGUILayout.FloatField("追击速度", p.enemySpeed);
            }
            if (changes.changed) Refresh();
        }
    }
}
