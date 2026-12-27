using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace LightSnack.Editing
{
    /// <summary>
    /// Makes the game for Mac and Windows, for the commands in Tools/Deploy:
    /// Unity -batchmode -quit -executeMethod LightSnack.Editing.ComputerBuild.Mac -out path
    /// </summary>
    public static class ComputerBuild
    {
        public static void Mac() => Build(BuildTarget.StandaloneOSX);

        public static void Windows() => Build(BuildTarget.StandaloneWindows64);

        static void Build(BuildTarget target)
        {
            string[] words = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(words, "-out");
            if (at < 0 || at + 1 >= words.Length) throw new ArgumentException("Say where with -out");
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Array.ConvertAll(EditorBuildSettings.scenes, scene => scene.path), target = target, locationPathName = words[at + 1],
            });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException($"{report.summary.totalErrors} errors");
        }
    }
}
