using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightSnack.Editing
{
    /// <summary>
    /// Makes the game for Mac, Windows and browsers, for the commands in Tools/Deploy:
    /// Unity -batchmode -quit -executeMethod LightSnack.Editing.ComputerBuild.Mac -out path
    /// </summary>
    public static class ComputerBuild
    {
        const int PieceSize = 12_000_000;
        const string Pressed = ".br";

        public static void Mac() => Build(BuildTarget.StandaloneOSX);

        public static void Windows() => Build(BuildTarget.StandaloneWindows64);

        /// <summary>
        /// For browsers, as a folder with index.html. Drawn with WebGL 2, which every browser has. SNACK_QUICK=1 makes one to try
        /// things with, sooner and slower.
        /// </summary>
        public static void Web()
        {
            bool isQuick = Environment.GetEnvironmentVariable("SNACK_QUICK") == "1";
            NamedBuildTarget web = NamedBuildTarget.WebGL;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.WebGL.template = "PROJECT:LightSnack";
            PlayerSettings.WebGL.compressionFormat = isQuick ? WebGLCompressionFormat.Disabled : WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.initialMemorySize = 256;
            PlayerSettings.WebGL.maximumMemorySize = 2048;
            PlayerSettings.SetIl2CppCodeGeneration(web, Il2CppCodeGeneration.OptimizeSpeed);
            // This belongs to Unity's web support, which not every editor has, so it is looked up by name
            var speed = Type.GetType("UnityEditor.WebGL.UserBuildSettings, UnityEditor.WebGL.Extensions").GetProperty("codeOptimization");
            speed.SetValue(null, Enum.Parse(speed.PropertyType, isQuick ? "BuildTimes" : "RuntimeSpeedLTO"));
            string folder = Build(BuildTarget.WebGL);
            CutUp(Path.Combine(folder, "index.html"), Directory.GetFiles(Path.Combine(folder, "Build"), "*.data*")[0]);
        }

        /// <summary>
        /// Cuts the pictures and sounds into pieces, as Cloudflare takes no file over 25 MB, and tells the page about them. The
        /// page puts them together again. Every piece is pressed for itself, so that the browser can unpack it.
        /// </summary>
        static void CutUp(string page, string file)
        {
            string name = file.EndsWith(Pressed) ? file[..^Pressed.Length] : file;
            byte[] all = File.ReadAllBytes(file);
            if (name != file) all = Unpress(all);
            int count = (all.Length + PieceSize - 1) / PieceSize;
            Parallel.For(0, count, i =>
            {
                Span<byte> piece = all.AsSpan(i * PieceSize, Math.Min(PieceSize, all.Length - i * PieceSize));
                if (name == file) File.WriteAllBytes($"{name}.{i}", piece.ToArray());
                else File.WriteAllBytes($"{name}.{i}{Pressed}", Press(piece));
            });
            File.Delete(file);
            string text = File.ReadAllText(page);
            if (!text.Contains("PIECE_COUNT") || !text.Contains("PIECE_BYTES")) throw new BuildFailedException("index.html does not ask for the pieces");
            File.WriteAllText(page, text.Replace("PIECE_COUNT", count.ToString()).Replace("PIECE_BYTES", all.Length.ToString()));
        }

        static byte[] Press(ReadOnlySpan<byte> bytes)
        {
            var pressed = new byte[BrotliEncoder.GetMaxCompressedLength(bytes.Length)];
            if (!BrotliEncoder.TryCompress(bytes, pressed, out int length, 10, 24)) throw new BuildFailedException("A piece could not be pressed");
            return pressed.AsSpan(0, length).ToArray();
        }

        static byte[] Unpress(byte[] bytes)
        {
            using var from = new BrotliStream(new MemoryStream(bytes), CompressionMode.Decompress);
            using var to = new MemoryStream();
            from.CopyTo(to);
            return to.ToArray();
        }

        static string Build(BuildTarget target)
        {
            string[] words = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(words, "-out");
            if (at < 0 || at + 1 >= words.Length) throw new ArgumentException("Say where with -out");
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                // The second scene is the old arena, which only tests go to
                scenes = new[] { EditorBuildSettings.scenes[0].path }, target = target, locationPathName = words[at + 1],
            });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException($"{report.summary.totalErrors} errors");
            return words[at + 1];
        }
    }
}
