using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.WebGL;

public static class WebGLBuild
{
    [MenuItem("Kinetic Shadow/Build Windows offline")]
    public static void Windows()
    {
        string folder="Windows";
        var args=System.Environment.GetCommandLineArgs();
        int index=System.Array.IndexOf(args,"-windowsFolder");
        if(index>=0 && index+1<args.Length && System.Text.RegularExpressions.Regex.IsMatch(args[index+1],@"^Player-\d{8}-\d{6}$"))
            folder=args[index+1];
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Medium);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/_Project/Extraction.unity" },
            locationPathName = $"Builds/{folder}/KineticShadow.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException($"Windows build ended with {report.summary.result}");
    }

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
