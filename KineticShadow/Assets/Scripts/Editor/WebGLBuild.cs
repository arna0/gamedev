using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.WebGL;

public static class WebGLBuild
{
    [MenuItem("Kinetic Shadow/Build WebGL")]
    public static void Run()
    {
        UserBuildSettings.codeOptimization = WasmCodeOptimization.BuildTimes;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = false;
        AssetDatabase.ImportAsset("Assets/Sprites/MainMenuKeyArt.jpg", ImportAssetOptions.ForceUpdate);

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled)
                .Select(scene => scene.path).ToArray(),
            locationPathName = "Builds/WebGL",
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException($"WebGL build ended with {report.summary.result}");
    }
}
