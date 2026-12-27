using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LightSnack.Editing
{
    public static partial class ContentBuilder
    {
        const float PixelsPerUnit = 100f;

        /// <summary>Folders with pictures from Tools/art, which all are imported in the same way.</summary>
        static readonly string[] DrawnFolders =
        {
            "Species", "Plants", "Items", "Enemies", "Icons", "Monsters", "Environment", "Menu",
        };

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

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string folder in DrawnFolders)
                foreach (string path in Directory.GetFiles("Assets/Images/" + folder, "*.png"))
                    ImportSprite(path, folder);
                ImportSprite("Assets/Images/Fx/puff.png", "Fx");
                foreach (string path in Directory.GetFiles("Assets/Sound/Music", "*.mp3")) ImportMusic(path);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
        }

        static void ImportSprite(string path, string folder)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            // Pictures that were there before keep the settings they have.
            if (importer.userData == "drawn" || folder == "Environment" && !path.EndsWith("boulder.png")) return;
            importer.userData = "drawn";
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.mipmapEnabled = true;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = folder == "Menu" ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            string name = Path.GetFileNameWithoutExtension(path);
            bool isStanding = folder == "Plants";
            settings.spriteMeshType = folder is "Icons" or "Menu" ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            settings.spriteAlignment = (int)(!isStanding ? SpriteAlignment.Center
                : name.StartsWith("vines") ? SpriteAlignment.TopCenter : SpriteAlignment.BottomCenter);
            // These are stretched without their corners.
            if (name is "key_cap" or "plate" or "frame") settings.spriteBorder = Vector4.one * 36f;
            settings.spriteGenerateFallbackPhysicsShape = folder == "Species";
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        static void ImportMusic(string path)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            if (settings.loadType == AudioClipLoadType.Streaming) return;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.6f;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = true;
            importer.SaveAndReimport();
        }

        static void Reimport(AssetImporter importer)
        {
            if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        }

        static void BuildPlantMaterials()
        {
            MakePlant("Plant", sway: 0.3f, tall: 3f, emission: 0f);
            MakePlant("Tall Plant", sway: 1.1f, tall: 10f, emission: 0f);
            MakePlant("Still Plant", sway: 0f, tall: 3f, emission: 0f);
            MakePlant("Silhouette", sway: 0f, tall: 3f, emission: 1f);
            MakePlant("Glowing Plant", sway: 0f, tall: 3f, emission: 1.1f);
            MakeMaterial("Glow Line", "Light Snack/Glow Line");
            MakeMaterial("Cord", "Light Snack/Ribbon");
            MakeMaterial("Tentacle", "Light Snack/Ribbon").SetTexture("_MainTex",
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Images/Monsters/jelly_tentacle.png"));
            MakeMaterial("Level Chart", "Light Snack/Level Chart");
        }

        static void MakePlant(string name, float sway, float tall, float emission)
        {
            Material material = MakeMaterial(name, "Light Snack/Plant");
            material.SetFloat("_Sway", sway);
            material.SetFloat("_Tall", tall);
            material.SetFloat("_Emission", emission);
            // Shapes far away are just darker water.
            material.SetFloat("_Response", name == "Silhouette" ? 0.35f : 1f);
        }

        // ---- Fish ----

        static void BuildPrefabs()
        {
            BuildSpecies("Striker", size: 0.8f, dash: 15f);
            BuildSpecies("Stonehead", size: 0.9f, dash: 8f);
            BuildSpecies("Raider", size: 0.7f, dash: 14f);
            BuildSpecies("Brute", size: 1.15f, dash: 11f);
            BuildSpecies("Lancer", size: 0.95f, dash: 20f);
        }

        /// <summary>A fish like the original one, with other pictures.</summary>
        static void BuildSpecies(string name, float size, float dash)
        {
            GameObject root = PrefabUtility.LoadPrefabContents("Assets/Prefabs/Fish.prefab");
            root.name = name;
            Object.DestroyImmediate(root.GetComponent<RandomColorAssigner>());
            foreach (RandomSpriteAssigner random in root.GetComponentsInChildren<RandomSpriteAssigner>(true)) Object.DestroyImmediate(random);

            string art = name.ToLowerInvariant() + "_";
            Transform character = root.GetComponentsInChildren<Transform>(true).First(t => t.name == "Character");
            Show("Body", "body");
            Show("Fins/Back", "fin_back");
            Show("Fins/Top", "fin_top");
            Show("Fins/Bottom", "fin_bottom");
            SpriteRenderer eye = Show("Eye", "eye");
            Show("Eye/PupilContainer/Pupil", "pupil").transform.localPosition = Vector3.zero;
            character.Find("Eye/EyeBallMask").GetComponent<SpriteMask>().sprite = eye.sprite;
            if (Picture("brow") is { } drawnBrow)
            {
                SpriteRenderer brow = Object.Instantiate(eye, character);
                foreach (Transform child in brow.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
                brow.name = "Brow";
                brow.sprite = drawnBrow;
                brow.sortingOrder = 22;
            }
            Set(root.GetComponent<FishData>(), "initialScale", Vector3.one * size);
            Set(root.GetComponent<FishMovement>(), "dashSpeed", dash);
            Set(root.GetComponent<FishMovement>(), "acceleration", 7f);
            PrefabUtility.SaveAsPrefabAsset(root, $"Assets/Prefabs/{name}.prefab");
            PrefabUtility.UnloadPrefabContents(root);

            Sprite Picture(string part) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Images/Species/{art}{part}.png");

            SpriteRenderer Show(string place, string part)
            {
                var drawn = character.Find(place).GetComponent<SpriteRenderer>();
                drawn.sprite = Picture(part);
                drawn.color = Color.white;
                return drawn;
            }
        }
    }
}
