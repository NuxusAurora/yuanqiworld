using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace YuanQi3D.Editor
{
    /// <summary>Builds a private sound-review Player while unrelated scenes are still being authored.</summary>
    public static class AudioReviewBuild
    {
        public static void Build()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "../.."));
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-audioReviewBuildOutput");
            string output = index >= 0 && index + 1 < args.Length ? Path.GetFullPath(args[index + 1]) :
                Path.Combine(root, "Generated/Acceptance/audio-motion-trace/Player");
            output = Path.GetFullPath(output).Replace('/', Path.DirectorySeparatorChar);
            string allowed = Path.GetFullPath(Path.Combine(root, "Generated", "Acceptance"))
                .Replace('/', Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!output.StartsWith(allowed, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Audio review output must remain inside Generated/Acceptance.");
            string player = Path.Combine(output, "SingleGunSlice.exe");
            if (File.Exists(player)) throw new IOException("Choose a new audio-review directory.");
            var scenes = new[] { "Assets/Scenes/Bootstrap.unity", "Assets/Scenes/MainRoom.unity", "Assets/Scenes/WorldPrototype.unity" };
            if (scenes.Any(path => !File.Exists(path))) throw new IOException("Required audio-review scene is missing.");
            Directory.CreateDirectory(output);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes,
                locationPathName = player, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Audio review build failed.");
            File.WriteAllText(Path.Combine(output, "build-evidence.txt"),
                "Unity build succeeded. Private audio review includes Bootstrap, MainRoom and WorldPrototype. " +
                "EditorBuildSettings and the shared Player were not changed; concurrent source provenance is unconfirmed.");
            Debug.Log("AUDIO_REVIEW_PLAYER_READY " + player);
        }
    }
}
