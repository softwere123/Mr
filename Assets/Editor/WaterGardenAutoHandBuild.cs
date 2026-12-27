using MR;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

// Use the local prefab in the processed scene only. The saved scene stays package-independent.
public sealed class WaterGardenAutoHandBuild : IProcessSceneWithReport
{
    public int callbackOrder => 0;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (scene.path != "Assets/Scenes/WaterGarden.unity") return;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/AutoHand/Examples/Prefabs/RobotHand (No Controller).prefab");
        if (prefab == null) return;

        foreach (var root in scene.GetRootGameObjects())
        {
            if (!root.TryGetComponent<WaterGarden>(out var garden)) continue;
            var settings = new SerializedObject(garden);
            settings.FindProperty("autoHandPrefab").objectReferenceValue = prefab;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
