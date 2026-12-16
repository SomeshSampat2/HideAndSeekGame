using UnityEditor;
using UnityEngine;

namespace ChromaHide.EditorTools
{
    public class TextureImportRules : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            Configure((TextureImporter)assetImporter, assetPath);
        }

        /// <summary>
        /// One rule set for every runtime texture. Albedo and normal maps use ASTC 4x4 at the best
        /// quality (6x6 smeared fine procedural detail), the large floor and wood scans keep their
        /// native 2048 px, and the Kenney colour-palette atlases stay uncompressed without mipmaps so
        /// neighbouring palette cells never bleed into each other.
        /// </summary>
        public static bool Configure(TextureImporter importer, string path)
        {
            bool textures = path.Contains("Resources/Textures");
            bool generated = path.Contains("Resources/Generated");
            bool models = path.Contains("Resources/Models");
            if (!textures && !generated && !models) return false;

            bool normal = path.EndsWith("/nor.jpg") || path.EndsWith("_normal.png");
            bool palette = models && path.EndsWith("colormap.png");
            bool overlay = path.EndsWith("soft_circle.png") || path.EndsWith("shaft.png") || path.EndsWith("flame.png");
            bool splats = path.EndsWith("paint_splats.png") || path.EndsWith("sun_patch.png");
            bool clamp = path.Contains("/sign_") || path.EndsWith("puppet_backdrop.png") || path.EndsWith("day_sky.png")
                || path.Contains("/quilt_") || path.Contains("/blueprint_") || splats;
            bool big = path.Contains("/marble_01/") || path.Contains("/dark_wood/") || path.Contains("/dark_paneled_wood/");
            int size = normal ? 1024 : big ? 2048 : 1024;
            if (path.Contains("/portrait_")) size = 1024;
            // Long runner rugs keep their native 512x1792 resolution so the medallions stay crisp underfoot.
            if (path.Contains("rug_runner_")) size = 2048;

            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normal;
            importer.mipmapEnabled = !palette && !overlay && !splats;
            importer.filterMode = palette ? FilterMode.Bilinear : FilterMode.Trilinear;
            importer.anisoLevel = palette || overlay || splats ? 0 : normal ? 4 : 8;
            importer.wrapMode = palette || overlay || clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.maxTextureSize = palette ? 512 : size;
            importer.alphaIsTransparency = overlay || splats;

            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            if (palette || overlay || splats)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                android.overridden = false;
            }
            else
            {
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                android.overridden = true;
                android.maxTextureSize = size;
                android.format = TextureImporterFormat.ASTC_4x4;
                android.compressionQuality = 100;
            }
            importer.SetPlatformTextureSettings(android);
            return true;
        }
    }
}
