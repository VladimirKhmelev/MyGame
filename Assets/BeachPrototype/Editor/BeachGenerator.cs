using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace BeachPrototype.Editor
{
    public static partial class BeachGenerator
    {
        private const string MenuPath = "Tools/Beach Prototype/Generate Beach";
        private const int ShoreSegments = 96;
        private const float AxisX = 44f;
        private const float AxisZ = 28f;

        [MenuItem(MenuPath, true)]
        private static bool CanGenerateFromMenu() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(MenuPath)]
        private static void GenerateFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Generate();
        }

        public static void Generate()
        {
            Shader simpleLit = FindShader("Universal Render Pipeline/Simple Lit");
            Shader water = FindShader("Beach Prototype/Water");
            Shader sky = FindShader("Beach Prototype/Sky");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string requestedFolder = AssetDatabase.GenerateUniqueAssetPath("Assets/Scenes/Generated Beach");
            string folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(
                "Assets/Scenes", System.IO.Path.GetFileName(requestedFolder)));
            if (string.IsNullOrEmpty(folder))
                throw new InvalidOperationException("Could not create the generated beach folder.");

            string assetPath = folder + "/Beach Geometry.asset";
            var terrainRings = new List<float>();
            for (int ring = 1; ring <= 32; ring++)
                terrainRings.Add(ring / 32f);
            terrainRings.AddRange(new[] { 1.04f, 1.10f, 1.18f });

            Mesh sand = CreateRadialMesh("Island surface", terrainRings, true);
            AssetDatabase.CreateAsset(sand, assetPath);
            Material sandMaterial = CreateSandMaterial(simpleLit, assetPath);
            GameObject terrain = CreateSurface("Sand Island", sand, sandMaterial);
            terrain.AddComponent<MeshCollider>().sharedMesh = sand;

            var waterRings = new List<float> { 0.87f, 0.92f, 0.96f };
            for (int ring = 0; ring <= 13; ring++)
                waterRings.Add(0.98f + ring * 0.012f);
            waterRings.AddRange(new[] { 1.18f, 1.24f, 1.32f, 1.42f, 1.55f, 1.75f, 2.2f, 3f, 5f, 8f, 13f });
            Mesh ocean = CreateRadialMesh("Ocean surface", waterRings, false);
            AssetDatabase.AddObjectToAsset(ocean, assetPath);
            Material waterMaterial = SaveMaterial("Animated turquoise water", water, assetPath);
            GameObject oceanObject = CreateSurface("Turquoise Ocean", ocean, waterMaterial);
            MeshRenderer oceanRenderer = oceanObject.GetComponent<MeshRenderer>();
            oceanRenderer.shadowCastingMode = ShadowCastingMode.Off;
            oceanRenderer.receiveShadows = false;

            CreateEnvironment(sky, assetPath);
            CreateDecorations(simpleLit, assetPath);
            GameObject player = CreatePlayer();

            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, folder + "/Beach.unity"))
                throw new InvalidOperationException("Could not save the generated beach scene.");
            Selection.activeGameObject = player;
            Debug.Log("Generated beach at " + scene.path, player);
        }

        private static Shader FindShader(string name)
        {
            Shader shader = Shader.Find(name);
            if (shader == null)
                throw new InvalidOperationException("Shader not found: " + name);
            return shader;
        }

        private static float ShoreShape(float angle)
        {
            return 1f + 0.095f * Mathf.Cos(3f * angle + 0.6f)
                + 0.055f * Mathf.Sin(2f * angle - 0.4f)
                + 0.03f * Mathf.Sin(5f * angle + 1.2f);
        }

        private static float SandHeight(float radius, float angle)
        {
            float upland = Mathf.Max(0f, 1f - radius);
            float dunes = 0.52f * Mathf.Sin(3f * angle + radius * 9f)
                + 0.25f * Mathf.Cos(5f * angle - radius * 12f);
            return 1.5f * (1f - radius) + 2.4f * upland * upland
                + dunes * Mathf.Sin(Mathf.PI * Mathf.Clamp01(radius))
                - 11.5f * Mathf.Max(0f, radius - 1f);
        }

        private static Vector3 OnIsland(float x, float z)
        {
            float angle = Mathf.Atan2(z / AxisZ, x / AxisX);
            float radius = new Vector2(x / AxisX, z / AxisZ).magnitude / ShoreShape(angle);
            return new Vector3(x, SandHeight(radius, angle), z);
        }

        private static Mesh CreateRadialMesh(string name, List<float> radii, bool terrain)
        {
            var vertices = new List<Vector3> { Vector3.up * (terrain ? SandHeight(0f, 0f) : 0f) };
            var uv = new List<Vector2> { Vector2.zero };
            var triangles = new List<int>();
            foreach (float radius in radii)
            {
                for (int segment = 0; segment < ShoreSegments; segment++)
                {
                    float angle = segment * (2f * Mathf.PI / ShoreSegments);
                    float shapedRadius = radius * ShoreShape(angle);
                    vertices.Add(new Vector3(
                        AxisX * Mathf.Cos(angle) * shapedRadius,
                        terrain ? SandHeight(radius, angle) : 0f,
                        AxisZ * Mathf.Sin(angle) * shapedRadius));
                    uv.Add(new Vector2(radius, 0.5f));
                }
            }

            for (int segment = 0; segment < ShoreSegments; segment++)
            {
                int next = (segment + 1) % ShoreSegments;
                triangles.AddRange(new[] { 0, next + 1, segment + 1 });
                for (int ring = 1; ring < radii.Count; ring++)
                {
                    int inner = 1 + (ring - 1) * ShoreSegments;
                    int outer = inner + ShoreSegments;
                    triangles.AddRange(new[]
                    {
                        inner + segment, inner + next, outer + segment,
                        outer + segment, inner + next, outer + next
                    });
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            if (!terrain)
            {
                Bounds bounds = mesh.bounds;
                bounds.Expand(Vector3.up * 0.1f);
                mesh.bounds = bounds;
            }
            return mesh;
        }

        private static Material CreateSandMaterial(Shader shader, string assetPath)
        {
            var texture = new Texture2D(128, 1, TextureFormat.RGBA32, false)
            {
                name = "Sand color ramp",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var ramp = new Gradient();
            ramp.SetKeys(new[]
            {
                new GradientColorKey(Rgb(219, 180, 118), 0f),
                new GradientColorKey(Rgb(244, 211, 153), 0.42f),
                new GradientColorKey(Rgb(248, 224, 172), 0.79f),
                new GradientColorKey(Rgb(205, 176, 125), 0.997f)
            }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            for (int pixel = 0; pixel < texture.width; pixel++)
                texture.SetPixel(pixel, 0, ramp.Evaluate((pixel + 0.5f) / texture.width));
            texture.Apply(false);
            AssetDatabase.AddObjectToAsset(texture, assetPath);

            Material material = CreateMatte("Dry and wet sand", shader, Color.white, assetPath);
            material.SetTexture("_BaseMap", texture);
            return material;
        }

        private static void CreateEnvironment(Shader skyShader, string assetPath)
        {
            var sun = new GameObject("Warm Daylight").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(43f, 144f, 0f);
            sun.color = Rgb(255, 232, 198);
            sun.intensity = 1.22f;
            sun.shadows = LightShadows.Hard;
            sun.shadowBias = 0.17f;

            Color horizon = Rgb(182, 224, 229);
            Material sky = SaveMaterial("Tropical sky", skyShader, assetPath);
            sky.SetColor("_Horizon", horizon);
            sky.SetVector("_SunDirection", -sun.transform.forward);
            RenderSettings.sun = sun;
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Rgb(149, 183, 199);
            RenderSettings.ambientEquatorColor = Rgb(165, 161, 133);
            RenderSettings.ambientGroundColor = Rgb(120, 99, 77);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = horizon;
            RenderSettings.fogStartDistance = 36f;
            RenderSettings.fogEndDistance = 214f;

            var volume = new GameObject("Beach Rendering").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Beach rendering profile";
            AssetDatabase.AddObjectToAsset(profile, assetPath);
            var ambientOcclusion = profile.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(true);
            ambientOcclusion.name = "Disable screen-space ambient occlusion";
            ambientOcclusion.intensity = 0f;
            AssetDatabase.AddObjectToAsset(ambientOcclusion, assetPath);
            volume.sharedProfile = profile;
        }

        private static GameObject CreatePlayer()
        {
            var player = new GameObject("First Person Player");
            player.transform.SetPositionAndRotation(OnIsland(7f, -20.8f) + Vector3.up * 0.1f,
                Quaternion.Euler(0f, 66f, 0f));
            CharacterController controller = player.AddComponent<CharacterController>();
            controller.height = 1.78f;
            controller.center = new Vector3(0f, 0.89f, 0f);
            controller.radius = 0.31f;
            controller.skinWidth = 0.035f;
            controller.stepOffset = 0.28f;
            controller.minMoveDistance = 0f;

            var view = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener),
                typeof(UniversalAdditionalCameraData));
            view.tag = "MainCamera";
            view.transform.SetParent(player.transform, false);
            view.transform.localPosition = Vector3.up * 1.62f;
            view.transform.localRotation = Quaternion.Euler(4.5f, 0f, 0f);
            Camera camera = view.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = 0.08f;
            camera.farClipPlane = 300f;
            camera.fieldOfView = 65f;
            camera.allowHDR = false;
            camera.allowMSAA = false;

            var cameraData = view.GetComponent<UniversalAdditionalCameraData>();
            cameraData.allowHDROutput = false;
            cameraData.renderPostProcessing = false;
            cameraData.requiresColorOption = CameraOverrideOption.Off;
            cameraData.requiresDepthOption = CameraOverrideOption.Off;
            cameraData.antialiasing = AntialiasingMode.None;

            var movement = new SerializedObject(player.AddComponent<BeachFirstPerson>());
            movement.FindProperty("view").objectReferenceValue = view.transform;
            movement.ApplyModifiedPropertiesWithoutUndo();
            return player;
        }

        private static GameObject CreateSurface(string name, Mesh mesh, Material material,
            Transform parent = null)
        {
            var surface = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            surface.transform.SetParent(parent, false);
            surface.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = surface.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return surface;
        }

        private static Color Rgb(byte r, byte g, byte b) => new Color32(r, g, b, 255);

        private static Material SaveMaterial(string name, Shader shader, string assetPath)
        {
            var material = new Material(shader) { name = name };
            AssetDatabase.AddObjectToAsset(material, assetPath);
            return material;
        }

        private static Material CreateMatte(string name, Shader shader, Color color, string assetPath)
        {
            Material material = SaveMaterial(name, shader, assetPath);
            material.SetColor("_BaseColor", color);
            material.SetColor("_SpecColor", Color.black);
            material.SetFloat("_Smoothness", 0f);
            return material;
        }
    }
}
