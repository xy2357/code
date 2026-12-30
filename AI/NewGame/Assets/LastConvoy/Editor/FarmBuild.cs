using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static LastConvoy.FarmMap;
using Object = UnityEngine.Object;

namespace LastConvoy.Editor
{
    public static class FarmBuild
    {
        const string Root = "Assets/LastConvoy/";
        public const string ScenePath = Root + "Scenes/Route07_ArtCheck.unity";
        static readonly string[] Types = { "Trucker", "Scarecrow", "Hound", "Foreman" };

        static T Asset<T>(string path) where T : Object
        {
            var item = AssetDatabase.LoadAssetAtPath<T>(Root + path);
            if (!item) throw new InvalidDataException("No " + typeof(T).Name + " at " + Root + path);
            return item;
        }
        static GameObject Actor(string name, Vector2 p)
        {
            var item = new GameObject(name);
            item.transform.position = p;
            return item;
        }

        static FarmEnemy CreatePrefab(int kind)
        {
            var key = Types[kind];
            string path = Root + "Prefabs/" + key + ".prefab";
            var root = new GameObject(key);
            var view = new GameObject("Visual");
            view.transform.SetParent(root.transform,false);
            var player = view.AddComponent<ConvoyCelPlayer>();
            var fields = new SerializedObject(player);
            fields.FindProperty("sheet").objectReferenceValue = Asset<Texture2D>("Enemies/" + key + ".png");
            fields.FindProperty("timing").objectReferenceValue = Asset<TextAsset>("Enemies/" + key + ".json");
            fields.FindProperty("initialClip").stringValue = "idle";
            fields.ApplyModifiedPropertiesWithoutUndo();
            var enemy = root.AddComponent<FarmEnemy>();
            enemy.kind = kind;
            enemy.visual = player;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root,path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<FarmEnemy>();
        }

        [MenuItem("Tools/Last Convoy/Open Route 07")]
        public static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        // For reproducing the initial handoff only. Building never regenerates a designer's scene.
        public static void Create()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Create is a batch-only authoring command.");
            ConvoyArtImport.Prepare();
            if (!AssetDatabase.IsValidFolder(Root+"Scenes")) AssetDatabase.CreateFolder("Assets/LastConvoy","Scenes");
            if (!AssetDatabase.IsValidFolder(Root+"Prefabs")) AssetDatabase.CreateFolder("Assets/LastConvoy","Prefabs");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var main = new GameObject("Main Camera");
            main.tag = "MainCamera";
            main.transform.position = new Vector3(0,0,-10);
            var camera = main.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 11.25f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(16,21,42,255);
            camera.allowHDR = camera.allowMSAA = camera.useOcclusionCulling = false;
            var ground = new GameObject("Ground").AddComponent<SpriteRenderer>();
            ground.sprite = Asset<Sprite>("World/Route07.png");
            ground.transform.localScale = new Vector3(1280f/1672,720f/941,1);
            ground.sortingOrder = -20000;
            var farm = new GameObject("Farm").AddComponent<FarmMission>();
            farm.lens = camera;
            farm.pickup = Actor("Pickup07",At(134,408)).AddComponent<SpriteRenderer>();
            farm.crew = Asset<Texture2D>("World/RoadCrew.png");
            farm.drops = Asset<Texture2D>("World/RoadDrops.png");
            farm.atlasRects = Asset<TextAsset>("World/AtlasRects.json");
            farm.player = Actor("Player",At(534,413)).transform;
            farm.weapons = farm.player.gameObject.AddComponent<FarmWeapons>();
            var visual = new GameObject("Visual");
            visual.layer = 8;
            visual.transform.SetParent(farm.player,false);
            farm.rig = visual.AddComponent<ConvoyLayerPreview>();
            var gear=ConvoyLibrary.Gear;
            farm.rig.weapon = gear.WeaponIndex(gear.startWeapon);
            farm.rig.aim = ConvoyLayerPreview.Direction.NE;
            farm.rig.showBatContact = false;
            farm.prefabs = new FarmEnemy[Types.Length];
            for (int i = 0; i < Types.Length; ++i) farm.prefabs[i] = CreatePrefab(i);
            if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new IOException("Scene save failed");
            EditorBuildSettings.scenes = new [] { new EditorBuildSettingsScene(ScenePath,true) };
            AssetDatabase.SaveAssets();
            Validate();
        }

        [MenuItem("Tools/Last Convoy/Check Route 07")]
        public static void Validate()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (var root in scene.GetRootGameObjects())
                foreach (var node in root.GetComponentsInChildren<Transform>(true))
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) != 0)
                        throw new InvalidDataException("Missing script on " + node.name);
            var farm = Object.FindFirstObjectByType<FarmMission>();
            var ground = GameObject.Find("Ground").GetComponent<SpriteRenderer>();
            if (!farm || !farm.rig || !farm.lens || !farm.weapons || !farm.player || !farm.pickup ||
                !farm.crew || !farm.drops || !farm.atlasRects || farm.prefabs.Length!=4 ||
                !farm.rig.GetComponent<SortingGroup>() || farm.rig.gameObject.layer != 8 ||
                farm.rig.transform.parent != farm.player || farm.weapons.transform!=farm.player)
                throw new InvalidDataException("Farm bindings");
            if (!farm.lens.orthographic || farm.lens.orthographicSize!=11.25f ||
                farm.lens.transform.position!=new Vector3(0,0,-10) || !ground.sprite ||
                ((Vector2)ground.bounds.size-new Vector2(40,22.5f)).sqrMagnitude > .001f)
                throw new InvalidDataException("Camera or ground dimensions");
            for (int i=0;i<4;++i)
            {
                var enemy=farm.prefabs[i];
                if (!enemy || enemy.kind!=i || !enemy.visual || !enemy.visual.GetComponent<SpriteRenderer>())
                    throw new InvalidDataException(Types[i]+" prefab bindings");
                var so=new SerializedObject(enemy.visual);
                if (so.FindProperty("sheet").objectReferenceValue!=Asset<Texture2D>("Enemies/"+Types[i]+".png") ||
                    so.FindProperty("timing").objectReferenceValue!=Asset<TextAsset>("Enemies/"+Types[i]+".json"))
                    throw new InvalidDataException(Types[i]+" sheet / timing");
            }
            foreach (string key in new[]{"Skeleton","Bat","Idle","Catalog","Arsenal","Gear"})
                if (!Resources.Load<TextAsset>("ConvoyLayers/"+key)) throw new InvalidDataException(key);
            EnemyCatalog.ResetCache();
            var enemies=EnemyCatalog.Current;
            Debug.Log($"[Enemies] {enemies.enemies.Length} profiles / {EnemyCatalog.KindCount} templates");
            ConvoyLibrary.ResetCache();
            var gear=ConvoyLibrary.Gear;
            ConvoyLayerPreview.CheckArt(gear);
            CheckCircuits();
            Debug.Log($"[Actions] {gear.weapons.Length} weapons / {gear.actions.Length} actions / {gear.presets.Length} presets");
            foreach (var id in AssetDatabase.FindAssets("t:Texture2D", new[]{"Assets/LastConvoy"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(id);
                if (!path.EndsWith(".png",StringComparison.OrdinalIgnoreCase)) continue;
                var settings=(TextureImporter)AssetImporter.GetAtPath(path);
                settings.GetSourceTextureWidthAndHeight(out int width,out int height);
                var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex.width!=width || tex.height!=height || settings.mipmapEnabled ||
                    settings.textureCompression!=TextureImporterCompression.Uncompressed)
                    throw new InvalidDataException("Texture import mismatch at "+path);
            }
            Debug.Log("Route 07 OK | scene bindings, 4 prefabs, camera, atlas dimensions, pose banks");
        }

        [MenuItem("Tools/Last Convoy/检查 V3 芯片与编排")]
        static void CheckCircuits()
        {
            var modules=CircuitCatalog.Load();
            for(int i=0;i<modules.presets.Length;i++)
            {
                var kit=new CircuitKit(modules,i);
                var result=new CircuitBuild(kit);
                foreach(var n in result.ordered)
                    if(!n.online) throw new InvalidDataException(kit.Template.title+" / "+n.Name+" / "+n.reason);
                if(kit.InLab && (!kit.Ordered(3) || result.gates.Count==0))
                    throw new InvalidDataException(kit.Template.title+" 缺少躯干编排或有效的触发");
            }
            Debug.Log($"[Circuits] {modules.chips.Length} chips / {modules.presets.Length} presets checked");
        }

        [MenuItem("Tools/Last Convoy/Build Windows x64")]
        public static void Windows() => Build(false);

        // The recording driver only exists in this separate QA player.
        public static void Review() => Build(true);

        static void Build(bool review)
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Validate();
            string output = review ? "Builds/Review" : "Builds/Windows";
            Directory.CreateDirectory(output);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                target = BuildTarget.StandaloneWindows64,
                extraScriptingDefines = review ? new [] { "CONVOY_REVIEW" } : Array.Empty<string>(),
                options = BuildOptions.StrictMode,
                scenes = new [] { ScenePath },
                locationPathName = output+"/LastConvoy.exe"
            });
            if (report.summary.result!=BuildResult.Succeeded)
                throw new InvalidOperationException("Build failed: " + report.summary.result);
            Debug.Log("Windows player built at "+report.summary.outputPath);
        }
    }
}
