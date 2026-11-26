using UnityEditor;
using UnityEngine;

namespace ChromaHide.EditorTools
{
    public class TextureImportRules : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains("Resources/Textures") && !assetPath.Contains("Resources/Generated")) return;
            TextureImporter importer = (TextureImporter)assetImporter;
            bool normal = assetPath.EndsWith("/nor.jpg") || assetPath.EndsWith("weave_normal.png") || assetPath.EndsWith("brushed_normal.png");
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normal;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.maxTextureSize = assetPath.Contains("/portrait_") ? 512 : 1024;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;

            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = assetPath.Contains("/portrait_") ? 512 : 1024;
            android.format = TextureImporterFormat.ASTC_6x6;
            android.compressionQuality = 50;
            importer.SetPlatformTextureSettings(android);
        }
    }
}
