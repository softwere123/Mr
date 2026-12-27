using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.XR.Oculus;

public static class QuestBuild
{
    private const BuildTargetGroup Group = BuildTargetGroup.Android;
    private const string Scene = "Assets/Scenes/WaterGarden.unity";

    public static void Configure()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new InvalidOperationException("Open the project with -buildTarget Android.");
        var xr = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(
            "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
        if (!xr.HasManagerSettingsForBuildTarget(Group))
            xr.CreateDefaultManagerSettingsForBuildTarget(Group);
        var settings = xr.SettingsForBuildTarget(Group);
        settings.InitManagerOnStart = true;
        var manager = settings.Manager;
        if (manager.activeLoaders.Count == 0 &&
            !XRPackageMetadataStore.AssignLoader(manager, typeof(OculusLoader).FullName, Group))
            throw new InvalidOperationException("Could not register Oculus XR loader.");
        if (manager.activeLoaders.Count != 1 || !(manager.activeLoaders[0] is OculusLoader))
            throw new InvalidOperationException("Check the existing Android XR loaders.");

        const string key = "Unity.XR.Oculus.Settings";
        if (!EditorBuildSettings.TryGetConfigObject(key, out OculusSettings oculus))
        {
            oculus = ScriptableObject.CreateInstance<OculusSettings>();
            AssetDatabase.CreateAsset(oculus, "Assets/XR/OculusSettings.asset");
            EditorBuildSettings.AddConfigObject(key, oculus, true);
        }
        oculus.TargetQuest2 = true;
        oculus.TargetQuestPro = true;
        oculus.TargetQuest3 = true;
        oculus.TargetQuest3S = true;
        oculus.m_StereoRenderingModeAndroid = OculusSettings.StereoRenderingModeAndroid.Multiview;
        EditorUtility.SetDirty(oculus);
        EditorUtility.SetDirty(settings);
        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(xr);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.elementrobot.watergarden");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
        PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
        EditorUserBuildSettings.buildAppBundle = false;
        var config = OVRProjectConfig.CachedProjectConfig;
        config.systemLoadingScreenBackground = OVRProjectConfig.SystemLoadingScreenBackground.ContextualPassthrough;
        OVRProjectConfig.CommitProjectConfig(config);
        AssetDatabase.SaveAssets();
        Debug.Log("MR QUEST CONFIG Oculus XR, Multiview, Vulkan, ARM64, IL2CPP");
    }

    public static void Build()
    {
        var output = Environment.GetEnvironmentVariable("MR_APK");
        if (string.IsNullOrWhiteSpace(output))
            throw new InvalidOperationException("Set MR_APK to the output APK path.");
        output = Path.GetFullPath(output);
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new[] { Scene }, output, BuildTarget.Android, BuildOptions.None);
        Debug.Log($"MR QUEST BUILD {report.summary.result}: {report.summary.totalSize} bytes");
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Quest build failed. See the Unity build log.");
    }
}
