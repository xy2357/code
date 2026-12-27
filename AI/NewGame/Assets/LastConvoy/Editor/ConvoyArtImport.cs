// Manual, scoped texture preparation for the 2D preview. No import callbacks.
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace LastConvoy.Editor
{
    internal static class ConvoyArtImport
    {
        const string BasePath = "Assets/LastConvoy/";
        static int imported, warnings;

        [MenuItem("Tools/Last Convoy/Prepare 2D Textures")]
        static void Apply()
        {
            if (!AssetDatabase.IsValidFolder(BasePath + "Resources/ConvoyLayers"))
            {
                Debug.LogError("Expected Assets/LastConvoy/Resources/ConvoyLayers. No files changed.");
                return;
            }
            if (!EditorUtility.DisplayDialog("Last Convoy", "Apply the 2D preview settings to the named PNG assets in Assets/LastConvoy? Existing settings for those textures may change. Platform overrides are kept.", "Apply", "Cancel")) return;
            Prepare();
        }

        internal static void Prepare()
        {
            imported = warnings = 0;
            Set("Resources/ConvoyLayers/Parts", 2048, 1552);
            Set("Resources/ConvoyLayers/Arsenal", 1024, 1024);
            Set("Resources/ConvoyLayers/ReloadKit", 256, 128);
            Set("Resources/ConvoyLayers/Cartridges", 512, 384);
            Set("Resources/ConvoyLayers/BatFX", 2016, 1904);
            Set("Resources/ConvoyLayers/SweeperFX", 2048, 1280);
            Set("Enemies/Trucker", 2048, 896);
            Set("Enemies/Scarecrow", 2560, 1120);
            Set("Enemies/Hound", 2048, 1024);
            Set("Enemies/Foreman", 4096, 4096);
            Set("World/Route07", 1672, 941, true);
            Set("World/RoadCrew", 1536, 1024);
            Set("World/RoadDrops", 1536, 1024);
            Set("Items/Weapons/Bat-Icon", 1440, 408, true);
            Set("Items/Weapons/Sweeper-Icon", 1248, 624, true);
            for (int i=1; i<=32; ++i) Set("Items/Icons/" + i.ToString("D2"), 32, 32, true, true);
            foreach (string name in new[] { "Bell", "Drum", "Pump", "Shield", "Short" })
                Set("Items/Shotguns/" + name, 32, 32, true, true);
            Debug.Log("Last Convoy | textures checked: " + imported + " | warnings: " + warnings);
            if (warnings > 0 || imported != 52)
                throw new System.InvalidOperationException("Check LastConvoy texture sizes and importer warnings.");
        }

        static void Set(string name, int w, int h, bool sprite=false, bool pixel=false)
        {
            string path = BasePath + name + ".png";
            var tex = AssetImporter.GetAtPath(path) as TextureImporter;
            if (tex == null)
            {
                ++warnings;
                Debug.LogWarning("Missing PNG: " + path);
                return;
            }
            tex.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (sprite)
            {
                tex.spriteImportMode = SpriteImportMode.Single;
                tex.spritePixelsPerUnit = 32;
                var settings = new TextureImporterSettings();
                tex.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                tex.SetTextureSettings(settings);
            }
            tex.sRGBTexture = true;
            tex.npotScale = TextureImporterNPOTScale.None;
            tex.maxTextureSize = Mathf.Max(w,h) > 2048 ? 4096 : 2048;
            tex.mipmapEnabled = false;
            tex.alphaIsTransparency = true;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = pixel ? FilterMode.Point : FilterMode.Bilinear;
            tex.textureCompression = TextureImporterCompression.Uncompressed;
            tex.SaveAndReimport();
            ++imported;
            var image = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!image || image.width != w || image.height != h)
            {
                ++warnings;
                Debug.LogWarning(path + " | Expected " + w + " x " + h + ". Check platform settings.");
            }
        }
    }
}
#endif
