using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using GlideLab;

public static class GlideBuilder
{
    const string Game="Assets/SlideBlock.unity",Lab="Assets/MovementTest.unity";
    [MenuItem("Slide Block/Check levels")]
    public static void Validate(){
        var assets=Resources.LoadAll<TextAsset>("Levels").OrderBy(t=>t.name,StringComparer.Ordinal).ToArray();
        if(assets.Length==0)throw new Exception("No levels");
        foreach(var text in assets){
            var board=Puzzle.Create(LevelData.FromJson(text.text,text.name));
            var solver=new PuzzleSolver(board);
            if(solver.Solution.Count==0)throw new Exception(text.name+(solver.Limited?" exceeds search budget":" is unsolvable"));
            var steps=solver.Solution.Select(m=>
                ((char)('A'+board.Pieces[m.Index].Style))+" "+string.Join(" > ",solver.Path(m).Select(i=>$"({i%board.Width},{i/board.Width})")));
            Debug.Log($"{text.name} / {board.Title} / {solver.Solution.Count} drags / {solver.States} states\n"+string.Join("\n",steps));
        }
    }
    [MenuItem("Slide Block/Build Windows")]
    public static void Build()=>Export(BuildTarget.StandaloneWindows64,"Build/Windows/Slide Block.exe");
    [MenuItem("Slide Block/Build WebGL")]
    public static void Web(){
        PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
        Export(BuildTarget.WebGL,"Build/Web");
    }
    static void Export(BuildTarget target,string path){
        Validate();
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Game,true),new EditorBuildSettingsScene(Lab,false)};
        PlayerSettings.productName="Slide Block";
        PlayerSettings.SplashScreen.show=false;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1080;
        PlayerSettings.defaultScreenHeight=734;
        PlayerSettings.resizableWindow=true;
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report=BuildPipeline.BuildPlayer(new[]{Game},path,target,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed");
    }
}
