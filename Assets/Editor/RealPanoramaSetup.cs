using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace StreetVR.Editor
{
    /// <summary>
    /// Imports the supplied 2:1 street panorama and assigns it to every PanoramaSphere
    /// in Main.unity, replacing the procedural test texture.
    /// </summary>
    public static class RealPanoramaSetup
    {
        private const string SourcePath = "Assets/Textures/StreetPanorama_Real_8K.png";
        private const string MaterialPath = "Assets/Materials/RealPanorama.mat";
        private const string ScenePath = "Assets/Scenes/Main.unity";

        public static void Apply()
        {
            var importer = AssetImporter.GetAtPath(SourcePath) as TextureImporter;
            if (importer == null)
                throw new Exception("[StreetVR] Panorama not found: " + SourcePath);

            importer.maxTextureSize = 8192;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(SourcePath);
            var shader = Shader.Find("StreetVR/InsideSphere");
            if (shader == null)
            {
                Debug.LogWarning("[StreetVR] InsideSphere shader missing, using Unlit/Texture.");
                shader = Shader.Find("Unlit/Texture");
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(shader) { name = "RealPanorama" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            material.shader = shader;
            material.mainTexture = texture;
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var camera = Camera.main;
            if (camera != null && camera.GetComponent<DesktopLook>() == null)
                camera.gameObject.AddComponent<DesktopLook>();

            int count = 0;

            foreach (var renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (renderer.gameObject.name == "PanoramaSphere")
                {
                    renderer.sharedMaterial = material;
                    // Yaw 90° turns the panorama's street-receding view toward +Z,
                    // which is the camera's default forward.
                    renderer.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    count++;
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[StreetVR] Real panorama applied to {count} panorama spheres.");
        }
    }
}
