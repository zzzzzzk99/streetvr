using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace StreetVR.Editor
{
    /// <summary>
    /// One-shot project configuration for the StreetVR panorama evaluation app.
    /// Run from the command line:
    /// Unity.exe -batchmode -quit -projectPath <path> -executeMethod StreetVR.Editor.ProjectSetup.Configure
    /// </summary>
    public static class ProjectSetup
    {
        private const string XRAssetDir = "Assets/XR/Settings";
        private const string SettingsAssetPath = XRAssetDir + "/XRGeneralSettingsPerBuildTarget.asset";

        public static void Configure()
        {
            ConfigureXR();
            ConfigureOpenXR();
            ConfigurePlayerSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[StreetVR] Project setup complete.");
        }

        public static void ConfigureAll()
        {
            Configure();
            SceneBuilder.Build();
        }

        private static void ConfigureXR()
        {
            Directory.CreateDirectory(XRAssetDir);

            var perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(SettingsAssetPath);
            if (perTarget == null)
            {
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perTarget, SettingsAssetPath);
            }

            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);

            ConfigureTarget(perTarget, BuildTargetGroup.Android);
            ConfigureTarget(perTarget, BuildTargetGroup.Standalone);

            EditorUtility.SetDirty(perTarget);
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureTarget(XRGeneralSettingsPerBuildTarget perTarget, BuildTargetGroup group)
        {
            if (!perTarget.HasSettingsForBuildTarget(group))
                perTarget.CreateDefaultSettingsForBuildTarget(group);

            if (!perTarget.HasManagerSettingsForBuildTarget(group))
                perTarget.CreateDefaultManagerSettingsForBuildTarget(group);

            var manager = perTarget.ManagerSettingsForBuildTarget(group);
            manager.automaticLoading = true;
            manager.automaticRunning = true;

            bool assigned = XRPackageMetadataStore.AssignLoader(
                manager,
                "UnityEngine.XR.OpenXR.OpenXRLoader",
                group);

            Debug.Log($"[StreetVR] OpenXR loader for {group}: {assigned}");
        }

        private static void ConfigureOpenXR()
        {
            var groups = new[] { BuildTargetGroup.Android, BuildTargetGroup.Standalone };

            foreach (var group in groups)
            {
                FeatureHelpers.RefreshFeatures(group);

                var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
                if (settings == null)
                {
                    Debug.LogWarning($"[StreetVR] No OpenXR settings for {group}.");
                    continue;
                }

                settings.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;

                foreach (var feature in settings.GetFeatures<OpenXRFeature>())
                {
                    if (feature.GetType().Name == "MetaQuestFeature")
                        feature.enabled = true;
                }

                foreach (var feature in settings.GetFeatures<OpenXRInteractionFeature>())
                {
                    switch (feature.GetType().Name)
                    {
                        case "OculusTouchControllerProfile":
                        case "MetaQuestTouchPlusControllerProfile":
                        case "MetaQuestTouchProControllerProfile":
                        case "KHRSimpleControllerProfile":
                        case "ValveIndexControllerProfile":
                        case "HTCViveControllerProfile":
                            feature.enabled = true;
                            break;
                    }
                }

                EditorUtility.SetDirty(settings);
                Debug.Log($"[StreetVR] OpenXR configured for {group}.");
            }

            AssetDatabase.SaveAssets();
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "ClawsGO";
            PlayerSettings.productName = "StreetVR";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.gpuSkinning = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.clawsgo.streetvr");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.forceSDCardPermission = false;

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(
                BuildTarget.Android,
                new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });

            // Enable both input backends so XR Interaction Toolkit and the legacy
            // TrackedPoseDriver test rig can coexist.
            var settingsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (settingsAssets != null && settingsAssets.Length > 0)
            {
                var so = new SerializedObject(settingsAssets[0]);
                var inputHandler = so.FindProperty("activeInputHandler");
                if (inputHandler != null)
                {
                    inputHandler.intValue = 2; // 0 = old, 1 = new, 2 = both
                    so.ApplyModifiedProperties();
                }
            }

            Debug.Log("[StreetVR] Android player settings configured.");
        }
    }
}
