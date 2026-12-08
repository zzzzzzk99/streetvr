using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.SpatialTracking;
using UnityEngine.UI;
using Unity.XR.CoreUtils;
using StreetVR;

namespace StreetVR.Editor
{
    /// <summary>
    /// Builds a minimal 3DoF panorama test scene: XR Origin + 3 viewpoints + simple UI.
    /// </summary>
    public static class SceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";

        public static void Build()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Materials");
            Directory.CreateDirectory("Assets/Textures");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- XR Origin ----------
            var originGO = new GameObject("XR Origin");
            var origin = originGO.AddComponent<XROrigin>();

            var offsetGO = new GameObject("Camera Offset");
            offsetGO.transform.SetParent(originGO.transform, false);
            offsetGO.transform.localPosition = new Vector3(0f, 1.6f, 0f);

            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            camGO.transform.SetParent(offsetGO.transform, false);

            var cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 200f;

            camGO.AddComponent<AudioListener>();

            var tpd = camGO.AddComponent<TrackedPoseDriver>();
            tpd.SetPoseSource(TrackedPoseDriver.DeviceType.GenericXRDevice, TrackedPoseDriver.TrackedPose.Center);
            tpd.trackingType = TrackedPoseDriver.TrackingType.RotationOnly;
            tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;

            origin.Camera = cam;
            origin.CameraFloorOffsetObject = offsetGO;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            origin.CameraYOffset = 1.6f;

            // ---------- Test panorama ----------
            Texture2D tex = CreateTestPanorama();

            Shader shader = Shader.Find("StreetVR/InsideSphere");
            if (shader == null)
            {
                Debug.LogWarning("[StreetVR] InsideSphere shader missing, falling back to Unlit/Texture.");
                shader = Shader.Find("Unlit/Texture");
            }

            var mat = new Material(shader) { name = "TestPanorama" };
            mat.mainTexture = tex;
            AssetDatabase.CreateAsset(mat, "Assets/Materials/TestPanorama.mat");

            // ---------- Viewpoints ----------
            var vpRoot = new GameObject("Viewpoints");
            var managerGO = new GameObject("Managers");
            var manager = managerGO.AddComponent<ViewpointManager>();
            manager.viewpoints = new List<ViewpointManager.Viewpoint>();

            for (int i = 0; i < 3; i++)
            {
                var vp = new GameObject($"VP0{i + 1}");
                vp.transform.SetParent(vpRoot.transform, false);
                // Sphere centre must sit at eye height so the panorama horizon
                // lines up with the 1.6 m camera.
                vp.transform.position = new Vector3(i * 5f, 1.6f, 0f);

                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.name = "PanoramaSphere";
                sphere.transform.SetParent(vp.transform, false);
                sphere.transform.localScale = Vector3.one * 50f;

                var mr = sphere.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;

                // Keep the primitive SphereCollider for later gaze work; it does not block the camera.
                sphere.GetComponent<SphereCollider>().isTrigger = true;

                manager.viewpoints.Add(new ViewpointManager.Viewpoint
                {
                    id = $"VP0{i + 1}",
                    panoramaRoot = sphere,
                    anchor = vp.transform
                });

                sphere.SetActive(i == 0);
            }

            manager.xrOrigin = originGO.transform;
            managerGO.AddComponent<KeyboardViewpointSwitch>().manager = manager;
            managerGO.AddComponent<CsvLogger>();

            // ---------- UI ----------
            var canvasGO = new GameObject("UI");
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;

            canvasGO.transform.position = new Vector3(0f, 1.5f, 3f);
            canvasGO.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            canvasGO.transform.localScale = Vector3.one * 0.001f;

            var rect = canvasGO.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(1200f, 600f);

            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();

            var textGO = new GameObject("Info");
            textGO.transform.SetParent(canvasGO.transform, false);

            var text = textGO.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null)
                text.font = Font.CreateDynamicFontFromOSFont("Arial", 48);
            text.fontSize = 48;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = "StreetVR\nXR setup OK\n\nKeys 1 / 2 / 3: switch viewpoint";

            var tr = textGO.GetComponent<RectTransform>();
            tr.sizeDelta = new Vector2(1100f, 500f);
            tr.anchoredPosition = Vector2.zero;
            // The canvas is rotated 180° to face the camera, which mirrors its local X.
            // Flip the text back so it reads correctly.
            tr.localScale = new Vector3(-1f, 1f, 1f);

            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

            // ---------- Save ----------
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[StreetVR] Scene created: " + ScenePath);
        }

        private static Texture2D CreateTestPanorama()
        {
            const int w = 2048;
            const int h = 1024;

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    Color c;

                    if (v < 0.45f)
                    {
                        // ground
                        c = Color.Lerp(new Color(0.16f, 0.17f, 0.16f), new Color(0.45f, 0.44f, 0.40f), v / 0.45f);
                    }
                    else
                    {
                        // sky
                        c = Color.Lerp(new Color(0.70f, 0.82f, 0.94f), new Color(0.30f, 0.50f, 0.78f), (v - 0.45f) / 0.55f);
                    }

                    if (Mathf.Abs(v - 0.45f) < 0.003f)
                        c = Color.black;
                    if (Mathf.Abs(v - 0.50f) < 0.002f)
                        c = new Color(0.85f, 0.15f, 0.10f);

                    if (x % 256 < 2)
                        c = Color.white;

                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();

            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes("Assets/Textures/TestPanorama.png", png);
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset("Assets/Textures/TestPanorama.png", ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Textures/TestPanorama.png");
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/TestPanorama.png");
        }
    }
}
