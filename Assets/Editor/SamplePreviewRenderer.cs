using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace StreetVR.Editor
{
    /// <summary>
    /// Renders flat previews of the before/after sample scene.
    /// </summary>
    public static class SamplePreviewRenderer
    {
        public static void Render()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Sample.unity", OpenSceneMode.Single);

            var cam = Camera.main;
            var controller = Object.FindFirstObjectByType<SampleController>();
            if (cam == null || controller == null)
                throw new System.Exception("Sample camera or controller missing.");

            Directory.CreateDirectory("Assets/Preview");

            controller.ShowBefore();
            RenderTo(cam, "Assets/Preview/Sample_Before_View.png");

            controller.ShowAfter();
            RenderTo(cam, "Assets/Preview/Sample_After_View.png");

            AssetDatabase.Refresh();
            Debug.Log("[StreetVR] Sample previews rendered.");
        }

        private static void RenderTo(Camera cam, string path)
        {
            Canvas.ForceUpdateCanvases();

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

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);

            AssetDatabase.ImportAsset(path);
        }
    }
}
