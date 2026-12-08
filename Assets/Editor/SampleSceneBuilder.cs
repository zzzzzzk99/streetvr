using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using StreetVR;

namespace StreetVR.Editor
{
    /// <summary>
    /// Builds the desktop before/after sample scene using the generated Guilin street images.
    /// </summary>
    public static class SampleSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Sample.unity";
        private const string BeforeTexturePath = "Assets/Textures/Sample_Before.png";
        private const string AfterTexturePath = "Assets/Textures/Sample_After.png";

        public static void Build()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Materials");

            ConfigureTexture(BeforeTexturePath);
            ConfigureTexture(AfterTexturePath);

            var beforeTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BeforeTexturePath);
            var afterTex = AssetDatabase.LoadAssetAtPath<Texture2D>(AfterTexturePath);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- Camera ----------
            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            camGO.transform.position = new Vector3(0f, 1.6f, 0f);
            camGO.transform.rotation = Quaternion.identity;

            var cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.035f, 0.035f, 0.045f);
            cam.fieldOfView = 52f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 200f;
            camGO.AddComponent<AudioListener>();

            // ---------- Curved screens ----------
            const float radius = 12f;
            const float arc = 100f;
            const float height = 11.78f;
            float yCenter = 1.6f + 0.02f * height;

            Mesh mesh = CreateCurvedMesh(radius, arc, height, 96);

            var shader = Shader.Find("StreetVR/InsideSphere");
            if (shader == null)
            {
                Debug.LogWarning("[StreetVR] InsideSphere shader missing, using Unlit/Texture.");
                shader = Shader.Find("Unlit/Texture");
            }

            var beforeMat = new Material(shader) { name = "Sample_Before" };
            beforeMat.mainTexture = beforeTex;
            AssetDatabase.CreateAsset(beforeMat, "Assets/Materials/Sample_Before.mat");

            var afterMat = new Material(shader) { name = "Sample_After" };
            afterMat.mainTexture = afterTex;
            AssetDatabase.CreateAsset(afterMat, "Assets/Materials/Sample_After.mat");

            var beforeScreen = CreateScreen("Screen_Before", mesh, beforeMat, yCenter);
            var afterScreen = CreateScreen("Screen_After", mesh, afterMat, yCenter);

            // ---------- UI ----------
            var canvasGO = new GameObject("UI");
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            canvasGO.transform.position = new Vector3(0f, 0.95f, 2.0f);
            canvasGO.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            canvasGO.transform.localScale = Vector3.one * 0.0011f;

            var canvasRect = canvasGO.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1500f, 230f);

            var panelGO = new GameObject("Panel");
            panelGO.transform.SetParent(canvasGO.transform, false);
            var panel = panelGO.AddComponent<Image>();
            panel.color = new Color(0f, 0f, 0f, 0.62f);
            var panelRect = panelGO.GetComponent<RectTransform>();
            panelRect.sizeDelta = new Vector2(1500f, 230f);

            var textGO = new GameObject("Label");
            textGO.transform.SetParent(canvasGO.transform, false);
            var text = textGO.AddComponent<Text>();
            text.font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 40);
            text.fontSize = 46;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = "改造后\n按住鼠标左键拖动视角　·　按 1 看现状　·　按 2 看改造后";

            var textRect = textGO.GetComponent<RectTransform>();
            textRect.sizeDelta = new Vector2(1450f, 200f);
            textRect.anchoredPosition = Vector2.zero;
            // Canvas is rotated 180° to face the camera; flip text back.
            textRect.localScale = new Vector3(-1f, 1f, 1f);

            // ---------- Controller ----------
            var controllerGO = new GameObject("SampleController");
            var controller = controllerGO.AddComponent<SampleController>();
            controller.beforeScreen = beforeScreen;
            controller.afterScreen = afterScreen;
            controller.label = text;
            controller.view = camGO.transform;

            // ---------- Save ----------
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true)
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[StreetVR] Sample scene created: " + ScenePath);
        }

        public static void BuildPlayer()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string outputDir = Path.Combine(projectRoot, "Build_Sample");
            Directory.CreateDirectory(outputDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(outputDir, "StreetVR_Sample.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[StreetVR] Sample build result: {report.summary.result}");
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("[StreetVR] Sample build failed.");
        }

        private static GameObject CreateScreen(string name, Mesh mesh, Material material, float yCenter)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(0f, yCenter, 0f);

            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            return go;
        }

        private static Mesh CreateCurvedMesh(float radius, float arcDegrees, float height, int segments)
        {
            var mesh = new Mesh { name = "CurvedScreen" };
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            float half = arcDegrees * 0.5f * Mathf.Deg2Rad;

            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float angle = Mathf.Lerp(-half, half, t);
                float x = Mathf.Sin(angle) * radius;
                float z = Mathf.Cos(angle) * radius;

                vertices.Add(new Vector3(x, -height * 0.5f, z));
                vertices.Add(new Vector3(x, height * 0.5f, z));
                uvs.Add(new Vector2(t, 0f));
                uvs.Add(new Vector2(t, 1f));
            }

            for (int i = 0; i < segments; i++)
            {
                int b = i * 2;
                triangles.Add(b);
                triangles.Add(b + 2);
                triangles.Add(b + 1);
                triangles.Add(b + 1);
                triangles.Add(b + 2);
                triangles.Add(b + 3);
            }

            mesh.vertices = vertices.ToArray();
            mesh.uv = uvs.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void ConfigureTexture(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning("[StreetVR] Texture not found: " + path);
                return;
            }

            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
        }
    }
}
