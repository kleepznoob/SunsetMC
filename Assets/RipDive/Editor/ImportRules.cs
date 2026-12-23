using System.IO;
using UnityEditor;
using UnityEngine;

namespace RipDive.EditorTools
{
    /// <summary>Import settings for the game's own pictures, sounds and fonts, so nobody has to click through them.</summary>
    public sealed class ImportRules : AssetPostprocessor
    {
        private const string Root = "Assets/RipDive/Resources/";

        public override uint GetVersion() => 3;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            var t = (TextureImporter)assetImporter; string n = Path.GetFileNameWithoutExtension(assetPath);
            bool bumps = n.EndsWith("_n"), tiles = n.StartsWith("atlas_") || n.StartsWith("water_") || n.StartsWith("soak") || n.StartsWith("flesh") || n.StartsWith("blood"), sky = n.StartsWith("sky_");
            bool cutout = n.StartsWith("foe_"), picture = !tiles && !sky && !bumps;
            t.textureType = bumps ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = !bumps; t.npotScale = TextureImporterNPOTScale.ToNearest; t.maxTextureSize = 2048; t.isReadable = false;
            t.mipmapEnabled = true; t.streamingMipmaps = false; t.filterMode = FilterMode.Trilinear; t.anisoLevel = tiles || sky ? 6 : 3;
            t.wrapModeU = tiles || sky ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; t.wrapModeV = tiles ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            // Blood and soak use alpha as a pattern, so their colours must be left alone where alpha is low.
            t.alphaIsTransparency = picture && t.DoesSourceTextureHaveAlpha();
            t.mipMapsPreserveCoverage = cutout; if (cutout) t.alphaTestReferenceValue = 0.5f;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            t.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android", overridden = true, maxTextureSize = 2048,
                format = sky || n.StartsWith("map_") ? TextureImporterFormat.ASTC_8x8 : bumps ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6
            });
        }

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root)) return;
            var a = (AudioImporter)assetImporter; bool music = Path.GetFileName(assetPath).StartsWith("music_");
            a.forceToMono = true; a.loadInBackground = music;
            AudioImporterSampleSettings s = a.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.quality = 0.6f; s.preloadAudioData = true;
            a.defaultSampleSettings = s;
        }

        private void OnPreprocessAsset()
        {
            if (assetPath.StartsWith(Root) && assetImporter is TrueTypeFontImporter f) { f.fontTextureCase = FontTextureCase.Dynamic; f.fontSize = 32; }
        }
    }
}
