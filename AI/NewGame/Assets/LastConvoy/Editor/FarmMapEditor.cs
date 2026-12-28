using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LastConvoy.Editor
{
    internal sealed class FarmMapEditor : EditorWindow
    {
        const string PathName = "Assets/LastConvoy/Resources/FarmMaps.json";
        static readonly string[] Sizes = { "小型", "中型", "大型" };
        [SerializeField] FarmSettings draft;
        [SerializeField] string source, saved;
        [SerializeField] int previewSeed;
        FarmLayout layout;
        string status;
        bool error;
        bool showBlocks = true, showGroups = true, showCaches = true, showAltars = true;
        Vector2 parameterScroll;

        [MenuItem("Tools/Last Convoy/地图配置", false, 4)]
        static void Open() => GetWindow<FarmMapEditor>("地图配置").Show();

        void OnEnable()
        {
            minSize = new Vector2(800, 525);
            saveChangesMessage = "农场地图有未保存的配置。";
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
                draft = FarmSettings.Parse(raw);
                source = raw;
                saved = JsonUtility.ToJson(draft);
                previewSeed = draft.seed;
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

        // Run the gameplay generator only on edits. Keep preview rerolls independent
        // of the saved settings until the designer explicitly locks the seed.
        void Refresh()
        {
            if (draft == null) return;
            hasUnsavedChanges = JsonUtility.ToJson(draft) != saved;
            layout = null;
            try
            {
                draft.Validate();
                layout = FarmLayout.Generate(draft.scales[draft.size], previewSeed);
                error = false;
                status = "三档参数校验通过。保存后，默认进入" + Sizes[draft.size] + "农场，" +
                    (draft.lockSeed ? "固定种子 " + draft.seed + "。" : "每局随机生成。");
            }
            catch (Exception e) { Fail(e); }
            Repaint();
        }

        public override void SaveChanges()
        {
            try
            {
                Refresh();
                if (layout == null) throw new InvalidDataException(status);
                if (File.ReadAllText(PathName) != source)
                    throw new IOException("磁盘上的 FarmMaps.json 已变化。请先核对改动，再重新读取。");
                string json = JsonUtility.ToJson(draft, true) + "\n";
                FarmSettings.Parse(json);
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
                status = "已保存 FarmMaps.json。新配置在下次开局生效。";
            }
            catch (Exception e)
            {
                Fail(e);
                EditorUtility.DisplayDialog("地图配置未保存", status, "返回修改");
            }
        }

        void PlayPreview()
        {
            try
            {
                var mission = UnityEngine.Object.FindFirstObjectByType<FarmMission>();
                if (!mission) throw new InvalidOperationException("请先运行 Route07_ArtCheck 场景。");
                // Never let later edits to the draft change an in-progress run.
                mission.StartFarm(FarmSettings.Parse(JsonUtility.ToJson(draft)), previewSeed);
                error = false;
                status = "已按预览重新开局。种子 " + previewSeed + "，未写入配置文件。";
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
                GUILayout.Label(hasUnsavedChanges ? "●  未保存" : "FarmMaps.json", EditorStyles.miniLabel);
                using (new EditorGUI.DisabledScope(layout == null))
                    if (GUILayout.Button("校验并保存", EditorStyles.toolbarButton)) SaveChanges();
            }
            EditorGUILayout.HelpBox(status ?? "", error ? MessageType.Error : MessageType.Info);
            if (draft == null) return;
            using var main = new EditorGUILayout.HorizontalScope();
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(285)))
            {
                using var scroll = new EditorGUILayout.ScrollViewScope(parameterScroll, GUILayout.ExpandHeight(true));
                parameterScroll = scroll.scrollPosition;
                float width = EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth = 132;
                try { Parameters(); }
                finally { EditorGUIUtility.labelWidth = width; }
            }
            using var right = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(layout == null ? "07 号公路  /  农场" :
                    $"07 号公路  /  农场    {layout.Width:0} × {layout.Height:0}", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                showBlocks = GUILayout.Toggle(showBlocks, "碰撞");
                showGroups = GUILayout.Toggle(showGroups, "怪群");
                showCaches = GUILayout.Toggle(showCaches, "补给");
                showAltars = GUILayout.Toggle(showAltars, "祭坛");
            }
            var area = GUILayoutUtility.GetRect(1, 1, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type == EventType.Repaint) DrawMap(area);
            using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying || layout == null))
                if (GUILayout.Button(EditorApplication.isPlaying ? "按预览重新开局" : "进入 Play 后可按预览开局", GUILayout.Height(29)))
                    PlayPreview();
        }

        void Parameters()
        {
            var type = Event.current.type;
            if (type == EventType.MouseDown || type == EventType.MouseUp || type == EventType.MouseDrag ||
                type == EventType.KeyDown || type == EventType.ExecuteCommand)
                Undo.RecordObject(this, "调整农场配置");
            using var changes = new EditorGUI.ChangeCheckScope();
            GUILayout.Label("默认规模与当前编辑档", EditorStyles.boldLabel);
            int next = GUILayout.Toolbar(draft.size, Sizes, GUILayout.Height(25));
            if (next != draft.size) GUI.FocusControl(null);
            draft.size = next;
            var p = draft.scales[next];
            GUILayout.Space(8);
            GUILayout.Label("区域划分", EditorStyles.boldLabel);
            p.columns = EditorGUILayout.IntField("横向列数  (3～10)", p.columns);
            p.rows = EditorGUILayout.IntField("纵向行数  (3～10)", p.rows);
            p.clutter = EditorGUILayout.IntSlider("杂物密度  (%)", p.clutter, 0, 100);
            GUILayout.Space(8);
            GUILayout.Label("遭遇与补给", EditorStyles.boldLabel);
            p.groups = EditorGUILayout.IntField("怪群数量", p.groups);
            p.minPack = EditorGUILayout.IntField("每群最少  (2～9)", p.minPack);
            p.maxPack = EditorGUILayout.IntField("每群最多  (2～9)", p.maxPack);
            p.caches = EditorGUILayout.IntField("补给箱数量", p.caches);
            GUILayout.Label(layout == null ? "检查参数后可预览怪物数量。" : $"初始怪群共 {p.groups * p.minPack}～{p.groups * p.maxPack} 只，另有 1 名工头。", EditorStyles.miniLabel);
            GUILayout.Space(8);
            GUILayout.Label("尸潮祭坛", EditorStyles.boldLabel);
            p.altars = EditorGUILayout.IntSlider("数量（0 关闭）", p.altars, 0, 5);
            var altar = p.altar;
            altar.radius = EditorGUILayout.FloatField("半径（世界单位）", altar.radius);
            altar.holdSeconds = EditorGUILayout.FloatField("圈内激活时间（秒）", altar.holdSeconds);
            altar.resetOnLeave = EditorGUILayout.Toggle("激活前离圈清零", altar.resetOnLeave);
            altar.waves = EditorGUILayout.IntField("总波数（1～99）", altar.waves);
            altar.interval = EditorGUILayout.FloatField("波次间隔（秒）", altar.interval);
            altar.batch = EditorGUILayout.IntField("每波最多出怪数", altar.batch);
            altar.aliveCap = EditorGUILayout.IntField("单座存活上限", altar.aliveCap);
            EditorGUILayout.HelpBox($"每座共 {altar.waves} 波，最多 {(long)altar.waves * altar.batch} 只。存活满员时等待减员，最后一波出完即停。清完该祭坛召出的怪物后，本局不再激活。", MessageType.None);
            GUILayout.Space(8);
            GUILayout.Label("种子复现", EditorStyles.boldLabel);
            previewSeed = EditorGUILayout.IntField("当前预览种子", previewSeed);
            using (new EditorGUILayout.HorizontalScope())
            {
                draft.lockSeed = GUILayout.Toggle(draft.lockSeed, "锁定开局种子");
                using (new EditorGUI.DisabledScope(draft.lockSeed))
                    if (GUILayout.Button("换一张图", GUILayout.Width(110)))
                    {
                        GUI.FocusControl(null);
                        previewSeed = draft.RollSeed();
                        GUI.changed = true;
                    }
            }
            if (draft.lockSeed) draft.seed = previewSeed;
            EditorGUILayout.HelpBox("相同参数和种子可复现布局。锁定后保存，正常开局也会使用预览种子。", MessageType.None);
            if (changes.changed) Refresh();
        }

        static readonly Color StartColor = new Color32(100, 220, 246, 255);
        static readonly Color BossColor = new Color32(255, 75, 77, 255);
        static readonly Color ExitColor = new Color32(99, 239, 146, 255);
        static readonly Color CacheColor = new Color32(255, 208, 86, 255);
        static readonly Color GroupColor = new Color32(255, 143, 97, 255);
        static readonly Color BuildingColor = new Color32(223, 211, 180, 255);
        static readonly Color AltarColor = new Color32(224, 159, 255, 255);

        void DrawMap(Rect area)
        {
            EditorGUI.DrawRect(area, new Color32(25, 31, 30, 255));
            if (layout == null) return;
            float scale = Mathf.Min((area.width - 24) / layout.Width, (area.height - 52) / layout.Height);
            if (scale <= 0) return;
            Vector2 center = area.center - new Vector2(0, 13);
            Vector2 Map(Vector2 p) => center + new Vector2(p.x, -p.y) * scale;
            void Square(Vector2 p, float r, Color color) =>
                EditorGUI.DrawRect(new Rect(p.x-r, p.y-r, 2*r, 2*r), color);
            float w = layout.Width * scale, h = layout.Height * scale;
            Rect bounds = new Rect(center.x - w/2, center.y - h/2, w, h);
            EditorGUI.DrawRect(bounds, new Color32(62, 76, 60, 255));
            using (new Handles.DrawingScope(new Color32(160, 145, 110, 255)))
            {
                foreach (var road in layout.Roads)
                {
                    var points = new Vector3[road.Length];
                    for (int i = 0; i < road.Length; i++) points[i] = Map(road[i]);
                    Handles.DrawAAPolyLine(3f, points);
                }
            }
            if (showBlocks)
                foreach (Rect b in layout.Blocks)
                    EditorGUI.DrawRect(new Rect(Map(new Vector2(b.xMin, b.yMax)), b.size * scale), new Color32(35, 39, 35, 255));
            foreach (var p in layout.Landmarks) Square(Map(p), 2.5f, BuildingColor);
            if (showGroups) foreach (var p in layout.Groups) Square(Map(p), 2.1f, GroupColor);
            if (showCaches) foreach (var p in layout.Caches) Square(Map(p), 3, CacheColor);
            if (showAltars)
            {
                float radius = draft.scales[draft.size].altar.radius * scale;
                using var color = new Handles.DrawingScope(AltarColor);
                foreach (var p in layout.Altars)
                {
                    var point = Map(p);
                    Handles.DrawWireDisc(point, Vector3.forward, radius);
                    Square(point, 2, AltarColor);
                }
            }
            Square(Map(layout.Exit), 7, ExitColor);
            Square(Map(layout.Start), 4, StartColor);
            Square(Map(layout.Boss), 6, BossColor);
            float x = area.x + 13, y = area.yMax - 16;
            void Legend(string label, Color color)
            {
                Square(new Vector2(x, y), 4, color);
                GUI.Label(new Rect(x+9, y-10, 54, 20), label, EditorStyles.whiteLabel);
                x += area.width / 7;
            }
            Legend("出生", StartColor);
            Legend("撤离", ExitColor);
            Legend("工头", BossColor);
            Legend("地标", BuildingColor);
            if (showGroups) Legend("怪群", GroupColor);
            if (showCaches) Legend("补给", CacheColor);
            if (showAltars) Legend("祭坛", AltarColor);
        }
    }
}
