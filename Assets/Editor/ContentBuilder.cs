using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LightSnack.Editing
{
    /// <summary>
    /// Puts together everything in the game that is made from other files: import settings, materials, prefabs, the
    /// list of content and the Deep scene. Safe to run again at any time.
    /// </summary>
    public static partial class ContentBuilder
    {
        const string ContentPath = "Assets/Resources/GameContent.asset";
        const string ArenaPath = "Assets/Scenes/SampleScene.unity";
        const string DeepPath = "Assets/Scenes/Deep.unity";

        static readonly string[] ContentFolders =
        {
            "Assets/Images", "Assets/Sound", "Assets/Prefabs", "Assets/Materials", "Assets/Levels",
        };

        [MenuItem("Light Snack/Build Content")]
        public static void Build()
        {
            ImportArt();
            BuildMaterials();
            BuildPlantMaterials();
            BuildPlayerPrefab();
            BuildPrefabs();
            ListContent();
            BuildDeepScene();
            AssetDatabase.SaveAssets();
            Debug.Log("CONTENT BUILT");
        }

        /// <summary>For the command line: -executeMethod LightSnack.Editing.ContentBuilder.Run</summary>
        public static void Run()
        {
            try
            {
                Build();
                EditorApplication.Exit(0);
            }
            catch (System.Exception problem)
            {
                Debug.Log("CONTENT FAILED " + problem);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Pictures for the store pages, and the sea of the old arena, would only make the game larger.</summary>
        static bool IsLeftOut(string path) => path.StartsWith("Assets/Images/press/") || path.StartsWith("Assets/Images/background_");

        static void ListContent()
        {
            var items = new List<Object>();
            foreach (string guid in AssetDatabase.FindAssets("", ContentFolders).Distinct())
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.IsValidFolder(path) || path.EndsWith(".md") || IsLeftOut(path)) continue;
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (asset is Sprite or AudioClip or Material or TextAsset || asset is GameObject && AssetDatabase.IsMainAsset(asset))
                        items.Add(asset);
                if (path.Contains("/Terrain/")) items.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            }

            var content = AssetDatabase.LoadAssetAtPath<GameContent>(ContentPath);
            if (content == null)
            {
                content = ScriptableObject.CreateInstance<GameContent>();
                AssetDatabase.CreateAsset(content, ContentPath);
            }
            content.Fill(items.OrderBy(i => AssetDatabase.GetAssetPath(i)).ThenBy(i => i.name).ToArray());
            EditorUtility.SetDirty(content);
            Debug.Log($"CONTENT lists {items.Count} items");
        }

        static void BuildMaterials()
        {
            var paint = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Images/Terrain/rock_paint.png");
            Material terrain = MakeMaterial("Terrain", "Light Snack/Terrain");
            terrain.SetTexture("_Paint", paint);
            terrain.SetFloat("_Depth", 2.2f);
            MakeMaterial("Cave Walls", "Light Snack/Cave Walls").SetTexture("_Paint", paint);
            MakeMaterial("Sky", "Light Snack/Sky").SetTexture("_Paint", paint);
        }

        static Material MakeMaterial(string name, string shader)
        {
            string path = $"Assets/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The player is shared by the original scene, now used for tests, and the Deep scene.</summary>
        static void BuildPlayerPrefab()
        {
            const string path = "Assets/Prefabs/Player.prefab";
            if (File.Exists(path)) return;
            Scene arena = EditorSceneManager.OpenScene(ArenaPath);
            PlayerController player = FindInScene<PlayerController>(arena);
            PrefabUtility.SaveAsPrefabAssetAndConnect(player.gameObject, path, InteractionMode.AutomatedAction);
            EditorSceneManager.SaveScene(arena);
        }

        static T FindInScene<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).First();

        static void BuildDeepScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ArenaPath);
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name is "World" or "Spawners" or "IntroController")
                    Object.DestroyImmediate(root);
            Object.DestroyImmediate(FindInScene<RockSpawner>(scene));
            new GameObject("Game", typeof(DeepGame));
            EditorSceneManager.SaveScene(scene, DeepPath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(DeepPath, true), new EditorBuildSettingsScene(ArenaPath, true),
            };
        }

        /// <summary>Sets a serialized field, whatever its type.</summary>
        static void Set(Object target, string field, object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field)
                ?? throw new System.ArgumentException($"{target} has no {field}");
            Assign(property, value);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Assign(SerializedProperty property, object value)
        {
            switch (value)
            {
                case System.Array array:
                    property.arraySize = array.Length;
                    for (int i = 0; i < array.Length; i++) Assign(property.GetArrayElementAtIndex(i), array.GetValue(i));
                    break;
                case null: property.objectReferenceValue = null; break;
                case Object reference: property.objectReferenceValue = reference; break;
                case float number: property.floatValue = number; break;
                case int whole: property.intValue = whole; break;
                case bool flag: property.boolValue = flag; break;
                case string text: property.stringValue = text; break;
                case Color colour: property.colorValue = colour; break;
                case Vector2 vector: property.vector2Value = vector; break;
                case Vector3 vector: property.vector3Value = vector; break;
                default: throw new System.ArgumentException($"Can't set {property.propertyPath} to {value}");
            }
        }
    }
}
