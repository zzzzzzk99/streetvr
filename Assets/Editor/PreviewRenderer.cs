using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace StreetVR.Editor
{
    /// <summary>
    /// Renders a flat preview of the first panorama viewpoint for quick orientation checks.
    /// </summary>
    public static class PreviewRenderer
    {
        public static void Render()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);

            var cam = Camera.main;
            if (cam == null)
                throw new System.Exception("Main Camera not found.");

            cam.transform.position = new Vector3(0f, 1.6f, 0f);
            cam.transform.rotation = Quaternion.identity;

            // Hide the placeholder UI so the panorama preview stays clean.
            var ui = GameObject.Find("UI");
            bool uiWasActive = ui != null && ui.activeSelf;
            if (ui != null)
                ui.SetActive(false);

            const int width = 1280;
            const int height = 720;

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            cam.targetTexture = null;

            if (ui != null)
                ui.SetActive(uiWasActive);

            Directory.CreateDirectory("Assets/Preview");
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes("Assets/Preview/StreetVR_Preview.png", png);

            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);

            AssetDatabase.ImportAsset("Assets/Preview/StreetVR_Preview.png");
            Debug.Log("[StreetVR] Preview rendered: Assets/Preview/StreetVR_Preview.png");
        }
    }
}
