using UnityEditor;
using UnityEngine;

namespace VoidStunts.EditorTools
{
    /// <summary>Import settings by file name: *_n normal maps, *_m / noise masks are linear data, *_a colour (sRGB). ASTC on iOS.</summary>
    public class ImportRules : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/Textures/") && !assetPath.Contains("/Icons/")) return;
            var ti = (TextureImporter)assetImporter; string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            ti.mipmapEnabled = !assetPath.Contains("/Icons/"); ti.anisoLevel = 4; ti.wrapMode = TextureWrapMode.Repeat; ti.filterMode = FilterMode.Trilinear; ti.isReadable = false;
            var ios = new TextureImporterPlatformSettings { name = "iPhone", overridden = true, maxTextureSize = 2048, compressionQuality = 60 };
            if (assetPath.Contains("/Icons/")) { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.npotScale = TextureImporterNPOTScale.None; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.isReadable = true; return; }
            if (n == "carmask")
            {
                // the VS-02 panel lines, type and accent rules as masks: read on the CPU to compose custom paint jobs
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; ti.isReadable = true; ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.wrapMode = TextureWrapMode.Clamp;
                foreach (var pl in new[] { "iPhone", "WebGL" }) ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = pl, overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.RGBA32 });
                return;
            }
            if (n.EndsWith("_n")) { ti.textureType = TextureImporterType.NormalMap; ios.format = TextureImporterFormat.ASTC_4x4; }
            else if (n.EndsWith("_m") || n.StartsWith("noise")) { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; ios.format = TextureImporterFormat.ASTC_5x5; }
            else
            {
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ios.format = TextureImporterFormat.ASTC_6x6;
                if (n.StartsWith("leaves") || n.StartsWith("blossom") || n.StartsWith("livery") || n.StartsWith("board")) { ti.alphaIsTransparency = true; ti.alphaSource = TextureImporterAlphaSource.FromInput; ios.format = TextureImporterFormat.ASTC_5x5; }
                if (n.StartsWith("livery") || n.StartsWith("board") || n.StartsWith("sign") || n.StartsWith("banner") || n.StartsWith("ad_")) ti.wrapMode = TextureWrapMode.Clamp;
            }
            ti.SetPlatformTextureSettings(ios);
            // browser builds: smaller textures keep Safari's tab under its memory limit (ad sheets keep their frames readable)
            ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "WebGL", overridden = true, maxTextureSize = n.StartsWith("ad_") ? 2048 : 1024, format = TextureImporterFormat.Automatic, compressionQuality = 50 });
        }
    }
}
