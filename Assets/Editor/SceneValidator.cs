using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Unity.XR.CoreUtils;
using StreetVR;

namespace StreetVR.Editor
{
    /// <summary>
    /// Loads Main.unity and reports missing references or configuration problems.
    /// </summary>
    public static class SceneValidator
    {
        public static void Validate()
        {
            const string scenePath = "Assets/Scenes/Main.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var report = new StringBuilder();
            bool ok = true;

            var origin = Object.FindFirstObjectByType<XROrigin>();
            if (origin == null)
            {
                report.AppendLine("FAIL: XROrigin missing");
                ok = false;
            }
            else
            {
                report.AppendLine(origin.Camera != null ? "PASS: XROrigin.Camera" : "FAIL: XROrigin.Camera");
                report.AppendLine(origin.CameraFloorOffsetObject != null ? "PASS: XROrigin.CameraFloorOffsetObject" : "FAIL: XROrigin.CameraFloorOffsetObject");
                ok &= origin.Camera != null && origin.CameraFloorOffsetObject != null;
            }

            var manager = Object.FindFirstObjectByType<ViewpointManager>();
            if (manager == null)
            {
                report.AppendLine("FAIL: ViewpointManager missing");
                ok = false;
            }
            else
            {
                report.AppendLine($"INFO: viewpoints = {manager.viewpoints.Count}");
                for (int i = 0; i < manager.viewpoints.Count; i++)
                {
                    var vp = manager.viewpoints[i];
                    bool valid = vp.panoramaRoot != null && vp.anchor != null;
                    report.AppendLine($"{(valid ? "PASS" : "FAIL")}: viewpoint {i} ({vp.id})");
                    ok &= valid;
                }
                report.AppendLine(manager.xrOrigin != null ? "PASS: ViewpointManager.xrOrigin" : "FAIL: ViewpointManager.xrOrigin");
                ok &= manager.xrOrigin != null;
            }

            var renderer = Object.FindFirstObjectByType<MeshRenderer>();
            if (renderer == null || renderer.sharedMaterial == null)
            {
                report.AppendLine("FAIL: panorama material missing");
                ok = false;
            }
            else
            {
                report.AppendLine($"PASS: material = {renderer.sharedMaterial.name}, shader = {renderer.sharedMaterial.shader.name}");
            }

            var text = Object.FindFirstObjectByType<Text>();
            report.AppendLine(text != null ? "PASS: UI text" : "FAIL: UI text");

            report.AppendLine($"INFO: active build target = {EditorUserBuildSettings.activeBuildTarget}");
            report.AppendLine($"INFO: scene count = {EditorBuildSettings.scenes.Length}");

            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (settings != null && settings.Length > 0)
            {
                var so = new SerializedObject(settings[0]);
                var input = so.FindProperty("activeInputHandler");
                report.AppendLine($"INFO: activeInputHandler = {input?.intValue}");
            }

            Debug.Log("[StreetVR-VALIDATE]\n" + report);
            if (!ok)
                throw new System.Exception("[StreetVR] Scene validation failed. See log.");
        }
    }
}
