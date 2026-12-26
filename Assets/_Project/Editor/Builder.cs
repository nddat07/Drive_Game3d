using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public static class Builder {
    const string R = "Assets/_Project/Prefabs/Resources", SET = "Assets/_Project/Settings", SC = "Assets/_Project/Scenes/SC_Main.unity";
    [MenuItem("DrivingSim/1. Setup")]
    public static void Setup() {
        Directory.CreateDirectory(R); Directory.CreateDirectory(SET); AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);
        EditorSceneManager.SaveScene(scene, SC);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SC, true) };
        var data = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(data, SET + "/URP_Renderer.asset");
        var urp = UniversalRenderPipelineAsset.Create(data); AssetDatabase.CreateAsset(urp, SET + "/URP.asset");
        GraphicsSettings.defaultRenderPipeline = urp; QualitySettings.renderPipeline = urp;
        AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<SimConfig>(), R + "/SO_SimConfig.asset");
        foreach (NpcAgent.Kind k in System.Enum.GetValues(typeof(NpcAgent.Kind))) {
            var g = NpcAgent.Build(k);
            AssetDatabase.CreateAsset(g.GetComponentInChildren<Renderer>().sharedMaterial, $"{R}/M_{k}.mat");
            PrefabUtility.SaveAsPrefabAsset(g, $"{R}/PF_{k}.prefab"); Object.DestroyImmediate(g);
        }
        var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        ps.FindProperty("activeInputHandler").intValue = 2; ps.ApplyModifiedPropertiesWithoutUndo();
        PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
        AssetDatabase.SaveAssets();
    }
    [MenuItem("DrivingSim/2. Build Windows EXE")]
    public static void BuildWindows() {
        var report = BuildPipeline.BuildPlayer(new[] { SC }, "Build/DrivingSim3D.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
    }
}
