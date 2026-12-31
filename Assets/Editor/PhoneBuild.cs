using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif
using UnityEngine;

namespace LightSnack.Editing
{
    /// <summary>
    /// Makes the Xcode project for iPhone and iPad:
    /// Unity -batchmode -quit -buildTarget iOS -executeMethod LightSnack.Editing.PhoneBuild.Run -out folder
    /// Whose team signs it is told to xcodebuild, and not kept here.
    /// </summary>
    public static class PhoneBuild
    {
        const string Identifier = "com.agge.lightsnack", OldestSystem = "16.0";
        const string Icon = "Assets/Images/press/app_icon.png";

        public static void Run()
        {
            SetUp();
            var options = new BuildPlayerOptions
            {
                scenes = Array.ConvertAll(EditorBuildSettings.scenes, scene => scene.path),
                target = BuildTarget.iOS,
                locationPathName = Argument("-out") ?? throw new ArgumentException("Say where with -out"),
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException($"{report.summary.totalErrors} errors");
            SayWhatIsSecret(options.locationPathName);
        }

        /// <summary>What an iPhone needs, saved in the project.</summary>
        public static void SetUp()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, Identifier);
            PlayerSettings.iOS.targetOSVersionString = OldestSystem;
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            PlayerSettings.iOS.buildNumber = DateTime.UtcNow.ToString("yyMMddHHmm");
            if (File.Exists(Icon))
            {
                AssetDatabase.ImportAsset(Icon);
                var importer = (TextureImporter)AssetImporter.GetAtPath(Icon);
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
                var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(Icon);
                int count = PlayerSettings.GetIconSizes(NamedBuildTarget.iOS, IconKind.Any).Length;
                var icons = new Texture2D[count];
                Array.Fill(icons, picture);
                PlayerSettings.SetIcons(NamedBuildTarget.iOS, icons, IconKind.Any);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Only the play time is sent, over https, which is no encryption that a store would have to ask about.</summary>
        static void SayWhatIsSecret(string folder)
        {
#if UNITY_IOS
            string path = Path.Combine(folder, "Info.plist");
            var list = new PlistDocument();
            list.ReadFromFile(path);
            list.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            list.WriteToFile(path);
#endif
        }

        static string Argument(string name)
        {
            string[] words = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(words, name);
            return at >= 0 && at + 1 < words.Length ? words[at + 1] : null;
        }
    }
}
