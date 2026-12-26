using System.IO;
using UnityEditor;
using UnityEngine;

namespace LightSnack.Editing
{
    public static partial class ContentBuilder
    {
        static void ImportArt()
        {
            var paint = (TextureImporter)AssetImporter.GetAtPath("Assets/Images/Terrain/rock_paint.png");
            paint.textureType = TextureImporterType.Default;
            paint.sRGBTexture = false;
            paint.wrapMode = TextureWrapMode.Repeat;
            paint.mipmapEnabled = true;
            paint.anisoLevel = 1;
            paint.textureCompression = TextureImporterCompression.CompressedHQ;
            Reimport(paint);
        }

        static void Reimport(AssetImporter importer)
        {
            if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        }

        static void BuildPrefabs()
        {
        }
    }
}
