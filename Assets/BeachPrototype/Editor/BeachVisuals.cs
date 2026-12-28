using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Random = System.Random;

namespace BeachPrototype.Editor
{
    public static partial class BeachGenerator
    {
        private const string RefreshMenuPath = "Tools/Beach Prototype/Refresh Beach Visuals";
        private const float SandWidth = 112f;
        private const float SandLength = 78f;

        [MenuItem(RefreshMenuPath, true)]
        private static bool CanRefreshBeach()
        {
            Scene scene = SceneManager.GetActiveScene();
            return !EditorApplication.isPlayingOrWillChangePlaymode && scene.name == "Beach"
                && !string.IsNullOrEmpty(scene.path);
        }

        [MenuItem(RefreshMenuPath)]
        private static void RefreshBeach()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.isDirty)
            {
                Debug.LogWarning("Save the active beach scene before refreshing its visuals.");
                return;
            }

            string assetPath = Path.GetDirectoryName(scene.path).Replace('\\', '/')
                + "/Beach Geometry.asset";
            var sand = FindRoot(scene, "Sand Island").GetComponent<MeshFilter>().sharedMesh;
            var water = FindRoot(scene, "Turquoise Ocean").GetComponent<MeshFilter>().sharedMesh;
            var volume = FindRoot(scene, "Beach Rendering").GetComponent<Volume>();
            var palms = FindRoot(scene, "Island Vegetation and Rocks").transform;
            var sun = FindRoot(scene, "Warm Daylight").GetComponent<Light>();
            if (AssetDatabase.GetAssetPath(sand) != assetPath
                || AssetDatabase.GetAssetPath(water) != assetPath
                || !volume.sharedProfile.TryGet(out ScreenSpaceAmbientOcclusionVolumeOverride ambientOcclusion)
                || AssetDatabase.GetAssetPath(ambientOcclusion) != assetPath
                || AssetDatabase.GetAssetPath(RenderSettings.skybox) != assetPath)
                throw new InvalidOperationException("The generated beach resources do not belong to this scene.");

            ConfigureEnvironment(sun, RenderSettings.skybox, ambientOcclusion);
            RefreshPalmMeshes(palms, assetPath);
            ApplySurfaceAppearance(scene, assetPath);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save the updated beach scene.");
            Debug.Log("Updated beach visuals in " + scene.path);
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            return scene.GetRootGameObjects().FirstOrDefault(root => root.name == name)
                ?? throw new InvalidOperationException("Missing generated beach object: " + name);
        }

        private static void ConfigureEnvironment(Light sun, Material sky,
            ScreenSpaceAmbientOcclusionVolumeOverride occlusion)
        {
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(38f, 124f, 0f);
            sun.color = Rgb(255, 229, 193);
            sun.intensity = 1.06f;
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = 0.13f;
            sun.shadowNormalBias = 0.30f;
            sun.GetUniversalAdditionalLightData().softShadowQuality = SoftShadowQuality.Low;

            Color horizon = Rgb(183, 221, 231);
            sky.SetColor("_Horizon", horizon);
            sky.SetColor("_Zenith", Rgb(64, 144, 198));
            sky.SetVector("_SunDirection", -sun.transform.forward);
            RenderSettings.sun = sun;
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Rgb(156, 190, 219);
            RenderSettings.ambientEquatorColor = Rgb(176, 171, 146);
            RenderSettings.ambientGroundColor = Rgb(134, 111, 87);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = horizon;
            RenderSettings.fogStartDistance = 32f;
            RenderSettings.fogEndDistance = 184f;

            occlusion.name = "Beach contact occlusion";
            occlusion.mode = ScreenSpaceAmbientOcclusionMode.SSAO;
            occlusion.quality = ScreenSpaceAmbientOcclusionQuality.Custom;
            occlusion.intensity = 0.36f;
            occlusion.radius = 0.37f;
            occlusion.falloffDistance = 28f;
            occlusion.directLightingStrength = 0.18f;
            occlusion.method = ScreenSpaceAmbientOcclusionNoiseMethod.InterleavedGradient;
            occlusion.sampleCount = ScreenSpaceAmbientOcclusionSampleCount.Low;
            occlusion.normalQuality = ScreenSpaceAmbientOcclusionNormalQuality.Low;
            occlusion.blurQuality = ScreenSpaceAmbientOcclusionBlurQuality.Low;
            occlusion.depthSource = ScreenSpaceAmbientOcclusionDepthSource.Depth;
            occlusion.downsample = true;
            occlusion.afterOpaque = true;
            EditorUtility.SetDirty(occlusion);
            EditorUtility.SetDirty(sky);
        }

        private static void ApplySurfaceAppearance(Scene scene, string assetPath)
        {
            GameObject sand = FindRoot(scene, "Sand Island");
            Mesh sandMesh = sand.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] vertices = sandMesh.vertices;
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
                uv[i] = new Vector2(vertices[i].x / SandWidth + 0.5f, vertices[i].z / SandLength + 0.5f);
            sandMesh.uv = uv;
            sandMesh.RecalculateTangents();
            EditorUtility.SetDirty(sandMesh);

            Material sandMaterial = sand.GetComponent<MeshRenderer>().sharedMaterial;
            sandMaterial.shader = FindShader("Universal Render Pipeline/Lit");
            sandMaterial.SetColor("_BaseColor", Color.white);
            sandMaterial.SetTexture("_BaseMap", BakeTextureAsset(assetPath, "Beach sand colors", BakeSandColor));
            sandMaterial.SetTexture("_DetailAlbedoMap", BakeTextureAsset(assetPath, "Sand grain", BakeSandGrain));
            sandMaterial.SetTexture("_DetailNormalMap", BakeTextureAsset(assetPath, "Sand ripples", BakeSandNormals));
            sandMaterial.SetTextureScale("_DetailAlbedoMap", new Vector2(SandWidth, SandLength) / 2.8f);
            sandMaterial.SetFloat("_DetailAlbedoMapScale", 1f);
            sandMaterial.SetFloat("_DetailNormalMapScale", 1f);
            sandMaterial.SetFloat("_Metallic", 0f);
            sandMaterial.SetFloat("_Smoothness", 0.05f);
            sandMaterial.SetFloat("_EnvironmentReflections", 0f);
            sandMaterial.SetFloat("_SpecularHighlights", 0f);
            sandMaterial.EnableKeyword("_DETAIL_MULX2");
            sandMaterial.DisableKeyword("_DETAIL_SCALED");
            sandMaterial.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            sandMaterial.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            EditorUtility.SetDirty(sandMaterial);

            GameObject ocean = FindRoot(scene, "Turquoise Ocean");
            Mesh waterMesh = ocean.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] waterVertices = waterMesh.vertices;
            Vector2[] waterUv = waterMesh.uv;
            for (int i = 0; i < waterUv.Length; i++)
            {
                IslandCoordinates(waterVertices[i].x, waterVertices[i].z, out float radius, out float angle);
                waterUv[i].y = Mathf.Clamp(-SandHeight(radius, angle), -1.5f, 3f);
            }
            waterMesh.uv = waterUv;
            Bounds bounds = waterMesh.bounds;
            bounds.extents = new Vector3(bounds.extents.x, 0.12f, bounds.extents.z);
            waterMesh.bounds = bounds;
            EditorUtility.SetDirty(waterMesh);

            Material waterMaterial = ocean.GetComponent<MeshRenderer>().sharedMaterial;
            waterMaterial.SetColor("_DeepColor", Rgb(30, 103, 145));
            waterMaterial.SetColor("_ReefColor", Rgb(34, 168, 172));
            waterMaterial.SetColor("_ShallowColor", Rgb(103, 213, 184));
            waterMaterial.SetColor("_FoamColor", Rgb(236, 250, 239));
            waterMaterial.SetVector("_SunDirection", -RenderSettings.sun.transform.forward);
            EditorUtility.SetDirty(waterMaterial);

            ApplyPalmMaterials(FindRoot(scene, "Island Vegetation and Rocks").transform, assetPath);
        }

        private static Texture2D BakeTextureAsset(string assetPath, string name, Func<Texture2D> bake)
        {
            var existing = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Texture2D>()
                .FirstOrDefault(candidate => candidate.name == name);
            Texture2D texture = bake();
            texture.name = name;
            if (existing != null)
            {
                EditorUtility.CopySerialized(texture, existing);
                UnityEngine.Object.DestroyImmediate(texture);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.AddObjectToAsset(texture, assetPath);
            return texture;
        }

        private static Texture2D BakeSandColor()
        {
            const int size = 512;
            Color inland = Rgb(210, 178, 127);
            Color dry = Rgb(234, 212, 174);
            Color damp = Rgb(181, 151, 110);
            return BakeTexture(size, size, false, TextureWrapMode.Clamp, (u, v) =>
            {
                float x = (u - 0.5f) * SandWidth;
                float z = (v - 0.5f) * SandLength;
                IslandCoordinates(x, z, out float radius, out float angle);
                float high = SandHeight(radius, angle);
                float drift = Mathf.PerlinNoise(x * 0.19f + 32f, z * 0.28f + 27f);
                float mottling = Mathf.PerlinNoise(x * 1.02f + 23f, z * 1.16f + 17f);
                float wet = 1f - Mathf.SmoothStep(0f, 1f, (high - drift * 0.07f) / 0.29f);
                Color color = Color.Lerp(inland, dry, Mathf.SmoothStep(0f, 1f, radius * 1.65f + drift * 0.24f));
                color = Color.Lerp(color, damp, wet * 0.72f);
                return color * (0.89f + 0.14f * drift + 0.08f * mottling);
            });
        }

        private static Texture2D BakeSandGrain()
        {
            return BakeTexture(256, 256, true, TextureWrapMode.Repeat, (u, v) =>
            {
                float grain = Mathf.PerlinNoise(u * 118f + 13.6f, v * 118f + 51.3f);
                float grit = Mathf.SmoothStep(0f, 1f, (grain - 0.67f) * 5.2f);
                float tone = 0.51f + RippleHeight(u, v) * 0.026f + (grain - 0.5f) * 0.07f - grit * 0.065f;
                return new Color(tone, tone * 0.99f, tone * 0.97f, 1f);
            });
        }

        private static float RippleHeight(float u, float v)
        {
            const float turn = 2f * Mathf.PI;
            float warp = Mathf.Sin(turn * (u + v)) * 2.25f + Mathf.Sin(turn * (2f * u - v)) * 0.85f;
            float ripples = Mathf.Sin(turn * (2f * u + 8f * v) + warp);
            float exposure = 0.35f + 0.23f * Mathf.Cos(turn * (2f * u + v) + warp);
            return ripples * exposure + Mathf.Sin(turn * (9f * u - 5f * v) - warp) * 0.12f;
        }

        private static Texture2D BakeSandNormals()
        {
            const int size = 256;
            const float step = 1f / size;
            return BakeTexture(size, size, true, TextureWrapMode.Repeat, (u, v) =>
            {
                float dx = RippleHeight(u + step, v) - RippleHeight(u - step, v);
                float dy = RippleHeight(u, v + step) - RippleHeight(u, v - step);
                Vector3 normal = new Vector3(-dx * 0.75f, -dy * 0.75f, 1f).normalized;
                return new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f,
                    normal.z * 0.5f + 0.5f, 1f);
            });
        }

        private static Texture2D BakeTexture(int width, int height, bool linear, TextureWrapMode wrap,
            Func<float, float, Color> sample)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true, linear)
            {
                wrapMode = wrap,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = sample((x + 0.5f) / width, (y + 0.5f) / height);
            texture.SetPixels32(pixels);
            texture.Apply(true);
            return texture;
        }

        private static void ApplyPalmMaterials(Transform root, string assetPath)
        {
            Texture2D bark = BakeTextureAsset(assetPath, "Palm bark bands", () =>
                BakeTexture(128, 128, false, TextureWrapMode.Repeat, (u, v) =>
                {
                    float crease = Mathf.Abs(Mathf.Sin(Mathf.PI * (v + 0.07f * Mathf.Sin(u * 2f * Mathf.PI))));
                    float fiber = Mathf.PerlinNoise(u * 45f, v * 4f + 18f);
                    return Color.Lerp(Rgb(118, 83, 55), Rgb(219, 178, 132),
                        Mathf.SmoothStep(0f, 1f, crease * 5f) * (0.68f + fiber * 0.26f));
                }));
            Texture2D frond = BakeTextureAsset(assetPath, "Palm frond tint", () =>
                BakeTexture(128, 32, false, TextureWrapMode.Clamp, (u, v) =>
                {
                    float lit = Mathf.SmoothStep(0f, 1f, u * 1.15f);
                    float vein = 1f - Mathf.SmoothStep(0f, 1f, v * 10f);
                    return Color.Lerp(Rgb(111, 147, 94), Rgb(235, 242, 168), lit * 0.74f + vein * 0.24f);
                }));
            SetSurface("Palm Trunks", bark, Rgb(201, 168, 130));
            SetSurface("Sunlit Palm Fronds", frond, Rgb(152, 195, 106));
            SetSurface("Palm Frond Undersides", frond, Rgb(106, 170, 119));

            void SetSurface(string name, Texture2D texture, Color tint)
            {
                Material material = root.Find(name).GetComponent<MeshRenderer>().sharedMaterial;
                material.SetColor("_BaseColor", tint);
                material.SetTexture("_BaseMap", texture);
                EditorUtility.SetDirty(material);
            }
        }

        private static void RefreshPalmMeshes(Transform root, string assetPath)
        {
            var trunks = new FacetedMesh();
            var leaves = new FacetedMesh();
            var foldedLeaves = new FacetedMesh();
            int palmIndex = 0;
            foreach (Transform child in root)
            {
                if (child.name != "Palm Collision" || !child.TryGetComponent(out CapsuleCollider _))
                    continue;
                BuildPalm(new Random(28473 + palmIndex++), child.localPosition - Vector3.up * 1.35f,
                    trunks, leaves, foldedLeaves);
            }
            if (palmIndex == 0)
                throw new InvalidOperationException("No generated palms found to refresh.");
            ReplaceMesh("Palm Trunks", trunks);
            ReplaceMesh("Sunlit Palm Fronds", leaves);
            ReplaceMesh("Palm Frond Undersides", foldedLeaves);

            void ReplaceMesh(string name, FacetedMesh geometry)
            {
                Mesh existing = root.Find(name).GetComponent<MeshFilter>().sharedMesh;
                if (AssetDatabase.GetAssetPath(existing) != assetPath)
                    throw new InvalidOperationException("Cannot replace a mesh shared outside this beach: " + name);
                geometry.WriteTo(existing);
                EditorUtility.SetDirty(existing);
            }
        }
    }
}
