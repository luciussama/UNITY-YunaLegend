using System.IO;
using UnityEditor;
using UnityEngine;

namespace YunaLegend.EditorScripts
{
    /// <summary>Ensures painted Theatre Part 2 dance sprites import as crisp Single sprites with bottom-center foot pivots.</summary>
    public sealed class TheatreDanceSpriteImporter : AssetPostprocessor
    {
        private const string FolderPrefix = "Assets/Art/Theatre/Resources/TheatreDance/Sprites/";

        private void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath) || !assetPath.StartsWith(FolderPrefix))
            {
                return;
            }

            var importer = assetImporter as TextureImporter;
            if (importer == null)
            {
                return;
            }

            string fileName = Path.GetFileNameWithoutExtension(assetPath);
            bool isBackdrop = fileName == "palco-vazio";

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsToUnits = 100f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = !isBackdrop;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.npotScale = TextureImporterNPOTScale.None;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)(isBackdrop ? SpriteAlignment.Center : SpriteAlignment.BottomCenter);
            settings.spritePivot = isBackdrop ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0f);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }

        public static void ReimportAll()
        {
            string[] files = Directory.GetFiles(FolderPrefix, "*.png", SearchOption.TopDirectoryOnly);
            foreach (string file in files)
            {
                string assetPath = file.Replace('\\', '/');
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("THEATRE_DANCE_SPRITES_REIMPORTED count=" + files.Length);
        }
    }
}
