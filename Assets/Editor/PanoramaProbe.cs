using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace StreetVR.Editor
{
    /// <summary>
    /// Renders yaw/pitch probes for the real panorama so the correct orientation can be chosen.
    /// </summary>
    public static class PanoramaProbe
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string OutDir = "Assets/Preview/Probe";

        public static void ProbeYaw()
        {
            var cam = OpenSceneAndGetCamera();
            var spheres = FindPanoramaSpheres();
            Directory.CreateDirectory(OutDir);

            foreach (int yaw in new[] { 0, 90, 180, 270 })
            {
                foreach (var t in spheres)
                    t.localRotation = Quaternion.Euler(0f, yaw, 0f);

                Render(cam, $"{OutDir}/Yaw_{yaw}.png");
            }

            Debug.Log("[StreetVR] Yaw probes rendered.");
        }

        public static void ProbePitch()
        {
            var cam = OpenSceneAndGetCamera();
            var spheres = FindPanoramaSpheres();
            Directory.CreateDirectory(OutDir);

            foreach (int pitch in new[] { -20, -10, 0, 10, 20 })
            {
                foreach (var t in spheres)
                    t.localRotation = Quaternion.Euler(pitch, -90f, 0f);

                Render(cam, $"{OutDir}/Pitch_{pitch}.png");
            }

            Debug.Log("[StreetVR] Pitch probes rendered.");
        }

        private static Camera OpenSceneAndGetCamera()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var cam = Camera.main;
            if (cam == null)
                throw new System.Exception("Main Camera not found.");
            cam.transform.position = new Vector3(0f, 1.6f, 0f);
            cam.transform.rotation = Quaternion.identity;
            return cam;
        }

        private static List<Transform> FindPanoramaSpheres()
        {
            return Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(r => r.gameObject.name == "PanoramaSphere")
                .Select(r => r.transform)
                .ToList();
        }

        private static void Render(Camera cam, string path)
        {
            const int width = 960;
            const int height = 540;

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
            AssetDatabase.ImportAsset(path);
        }
    }
}
