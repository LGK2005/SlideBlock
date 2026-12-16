using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using System.IO;
public static class GlideBuilder
{
    [MenuItem("Glide Lab/Build Windows")]
    public static void Build()
    {
        const string scenePath="Assets/GlideLab.unity";
        if(!File.Exists(scenePath)){
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var go=new GameObject("Glide Lab",typeof(Camera),typeof(GlideLab.GlidePlayground));
            go.tag="MainCamera";
            EditorSceneManager.SaveScene(scene,scenePath);
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scenePath,true)};
        PlayerSettings.companyName="LocalMotionStudy";
        PlayerSettings.productName="Glide Lab";
        PlayerSettings.SplashScreen.show=false;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1080;
        PlayerSettings.defaultScreenHeight=734;
        PlayerSettings.resizableWindow=true;
        AssetDatabase.SaveAssets();
        var report=BuildPipeline.BuildPlayer(new[]{scenePath},"Build/GlideLab.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed");
    }
}
