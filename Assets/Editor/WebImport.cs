using UnityEditor;
using UnityEngine;

namespace LightSnack.Editing
{
    /// <summary>
    /// Packs pictures and sounds tighter for browsers, where the player waits for all of it before the game begins.
    /// The other versions keep what is set for each file.
    /// </summary>
    sealed class WebImport : AssetPostprocessor
    {
        /// <summary>From 0 to 1 for sounds, and to 100 for pictures.</summary>
        const float MusicQuality = 0.1f, EffectQuality = 0.6f;
        const int PictureQuality = 75;
        /// <summary>Bytes. A larger sound is music or the sea.</summary>
        const long Music = 2_000_000;

        /// <summary>Has Unity import everything again. Raise it when something here changes.</summary>
        public override uint GetVersion() => 3;

        bool IsForWeb => context.selectedBuildTarget == BuildTarget.WebGL && assetPath.StartsWith("Assets/");

        void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            // What is not compressed anywhere is read exactly, or shows it
            if (!IsForWeb || importer.textureCompression == TextureImporterCompression.Uncompressed) return;
            importer.crunchedCompression = true;
            importer.compressionQuality = PictureQuality;
        }

        void OnPreprocessAudio()
        {
            if (!IsForWeb) return;
            var importer = (AudioImporter)assetImporter;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.compressionFormat = AudioCompressionFormat.AAC;
            settings.quality = new System.IO.FileInfo(assetPath).Length > Music ? MusicQuality : EffectQuality;
            importer.defaultSampleSettings = settings;
        }
    }
}
