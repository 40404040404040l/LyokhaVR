using System;
using System.IO;
using System.Linq;
using LyokhaVR;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;

public static class BuildQuestPlayer
{
    const string Scenes = "Assets/_Project/Scenes/";
    const string Output = "Build/LyokhaVR-Quest3.apk";

    // Unity can invoke this entry point with -buildTarget Android -executeMethod BuildQuestPlayer.Build.
    public static void Build()
    {
        if (EditorApplication.isPlaying || EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new InvalidOperationException("Switch to Android and exit Play Mode before building the Quest APK.");

        ConfigureOpenXR();
        var android = NamedBuildTarget.Android;
        PlayerSettings.SetApplicationIdentifier(android, "com.university.lyokhavr");
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

        AssetDatabase.SaveAssets();
        Directory.CreateDirectory(Path.GetDirectoryName(Output));
        var activeScenes = new[]
        {
            GameSceneFlow.MainMenu(true), GameSceneFlow.Courtyard(true),
            GameSceneFlow.Detention(true), GameSceneFlow.Bus(true)
        };

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = activeScenes.Select(scene => Scenes + scene + ".unity").ToArray(),
            locationPathName = Output,
            target = BuildTarget.Android,
            options = BuildOptions.CompressWithLz4HC
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Quest build returned {report.summary.result} with {report.summary.totalErrors} errors.");
        Debug.Log($"Quest APK built at {Path.GetFullPath(Output)} ({report.summary.totalSize} bytes).");
    }

    static void ConfigureOpenXR()
    {
        const BuildTargetGroup android = BuildTargetGroup.Android;
        var settings = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget")
            .Select(guid => AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(AssetDatabase.GUIDToAssetPath(guid)))
            .FirstOrDefault();
        if (!settings) throw new InvalidOperationException("The project is missing XR Plug-in Management settings.");
        EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, settings, true);

        var general = settings.SettingsForBuildTarget(android);
        if (!general)
        {
            settings.CreateDefaultSettingsForBuildTarget(android);
            general = settings.SettingsForBuildTarget(android);
        }
        if (!general.Manager) settings.CreateDefaultManagerSettingsForBuildTarget(android);
        if (!XRPackageMetadataStore.AssignLoader(general.Manager, "UnityEngine.XR.OpenXR.OpenXRLoader", android) &&
            !general.Manager.activeLoaders.Any(loader => loader is OpenXRLoader))
            throw new InvalidOperationException("Could not enable the Android OpenXR loader.");

        FeatureHelpers.RefreshFeatures(android);
        var openXR = OpenXRSettings.GetSettingsForBuildTargetGroup(android);
        var touch = openXR.GetFeature<OculusTouchControllerProfile>();
        var plus = openXR.GetFeature<MetaQuestTouchPlusControllerProfile>();
        var quest = openXR.GetFeatures<UnityEngine.XR.OpenXR.Features.OpenXRFeature>()
            .FirstOrDefault(feature => feature && feature.GetType().Name == "MetaQuestFeature");
        if (!quest || !touch || !plus)
            throw new InvalidOperationException("The OpenXR package is missing Meta Quest support or its controller profiles.");

        quest.enabled = true;
        touch.enabled = true;
        plus.enabled = true;
        foreach (var feature in openXR.GetFeatures<UnityEngine.XR.OpenXR.Features.OpenXRFeature>())
            if (feature && (feature.GetType().Name == "MockRuntime" || feature.GetType().Name == "OculusQuestFeature"))
                feature.enabled = false;
        openXR.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
        general.InitManagerOnStart = true;
        EditorUtility.SetDirty(quest);
        EditorUtility.SetDirty(touch);
        EditorUtility.SetDirty(plus);
        EditorUtility.SetDirty(openXR);
        EditorUtility.SetDirty(general);
        EditorUtility.SetDirty(general.Manager);
        EditorUtility.SetDirty(settings);
    }
}
