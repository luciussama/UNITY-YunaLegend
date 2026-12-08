using UnityEditor;
using UnityEngine;

namespace YunaLegend.City.Editor
{
    /// <summary>
    /// Ensures City PBR textures in Assets/Art/City/Resources/CityMaterials/ import with
    /// Repeat wrap mode, Trilinear filtering, and proper NormalMap type for *_normal.png files.
    /// </summary>
    public sealed class CityMaterialTextureImporter : AssetPostprocessor
    {
        private const string MaterialsFolder = "Assets/Art/City/Resources/CityMaterials/";

        private void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath) || !assetPath.StartsWith(MaterialsFolder))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.maxTextureSize = 1024;
            importer.mipmapEnabled = true;

            if (assetPath.EndsWith("_normal.png"))
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.sRGBTexture = false;
            }
            else
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
            }
        }
    }
}
