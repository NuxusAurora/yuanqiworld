using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace YuanQi3D.Editor
{
    public static class ShowcaseBuild
    {
        public static void Build()
        {
            var args=Environment.GetCommandLineArgs();
            string output=args[Array.IndexOf(args,"-showcaseBuildOutput")+1];
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),
                locationPathName=output, target=BuildTarget.StandaloneWindows64, options=BuildOptions.None });
            if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Showcase build failed: "+report.summary.result);
        }
    }
}
