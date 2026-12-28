using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Random = System.Random;

namespace BeachPrototype.Editor
{
    public static partial class BeachGenerator
    {
        private const string LitterMenuPath = "Tools/Beach Prototype/Populate Beach Litter";
        private const string LitterRootName = "Beach Litter";
        private const int LitterSectors = 8;
        private const int ItemsPerSector = 25;

        private enum LitterKind { Bottle, Can, Cup, Carton, Bag, Wrapper, Tray, Cap }

        private enum LitterColor
        {
            Turquoise, Silver, Red, Cream, Brown, Green, White, Violet, Gold, Blue, Dark
        }

        private static readonly Color32[] LitterPalette =
        {
            new Color32(66, 162, 162, 255), new Color32(181, 190, 188, 255),
            new Color32(178, 58, 45, 255), new Color32(230, 215, 176, 255),
            new Color32(149, 109, 70, 255), new Color32(96, 142, 71, 255),
            new Color32(215, 220, 213, 255), new Color32(137, 83, 145, 255),
            new Color32(217, 159, 58, 255), new Color32(57, 108, 166, 255),
            new Color32(65, 66, 65, 255)
        };

        [MenuItem(LitterMenuPath, true)]
        private static bool CanPopulateLitter() => CanRefreshBeach();

        [MenuItem(LitterMenuPath)]
        private static void PopulateLitter()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.isDirty)
            {
                Debug.LogWarning("Save the active beach scene before populating litter.");
                return;
            }

            string folder = Path.GetDirectoryName(scene.path).Replace('\\', '/');
            string assetPath = folder + "/Beach Litter.asset";
            BuildBeachLitter(scene, assetPath, FindShader("Universal Render Pipeline/Simple Lit"));
            AssetDatabase.SaveAssetIfDirty(AssetDatabase.GUIDFromAssetPath(assetPath));
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save the beach with litter.");
        }

        private static void BuildBeachLitter(Scene scene, string assetPath, Shader shader)
        {
            MeshCollider sand = FindRoot(scene, "Sand Island").GetComponent<MeshCollider>();
            var decor = FindRoot(scene, "Island Vegetation and Rocks").GetComponentsInChildren<Collider>();
            var root = scene.GetRootGameObjects().FirstOrDefault(candidate => candidate.name == LitterRootName);
            UnityEngine.Object mainAsset = AssetDatabase.LoadMainAssetAtPath(assetPath);
            Material material = mainAsset as Material;
            if (mainAsset != null && material == null)
                throw new InvalidOperationException("The generated litter asset path is occupied.");
            if (root != null && (material == null || root.transform.childCount != LitterSectors))
                throw new InvalidOperationException("The existing Beach Litter hierarchy is not a generated litter batch.");

            var sectors = new GameObject[LitterSectors];
            if (root != null)
            {
                for (int i = 0; i < sectors.Length; i++)
                {
                    sectors[i] = root.transform.Find(LitterSectorName(i))?.gameObject;
                    if (sectors[i] == null || !sectors[i].TryGetComponent(out MeshFilter filter)
                        || AssetDatabase.GetAssetPath(filter.sharedMesh) != assetPath)
                        throw new InvalidOperationException("The existing litter sector cannot be replaced safely.");
                }
            }

            Physics.SyncTransforms();
            var occupied = new List<Vector3>(LitterSectors * ItemsPerSector);
            var random = new Random(75321);
            var kinds = (LitterKind[])Enum.GetValues(typeof(LitterKind));
            Mesh[] templates = kinds.Select(CreateLitterTemplate).ToArray();
            var batches = new Mesh[LitterSectors];
            int[] counts = new int[kinds.Length];
            try
            {
                for (int sector = 0; sector < LitterSectors; sector++)
                {
                    var instances = new CombineInstance[ItemsPerSector];
                    for (int item = 0; item < instances.Length; item++)
                    {
                        int templateIndex = (sector * ItemsPerSector + item) % templates.Length;
                        RaycastHit ground = FindLitterGround(sand, decor, occupied, sector, item, random);
                        Quaternion rotation = Quaternion.FromToRotation(Vector3.up, ground.normal)
                            * Quaternion.AngleAxis(Range(random, 0f, 360f), Vector3.up);
                        float scale = Range(random, 0.78f, 1.28f);
                        instances[item] = new CombineInstance
                        {
                            mesh = templates[templateIndex],
                            transform = Matrix4x4.TRS(ground.point + ground.normal * 0.009f,
                                rotation, Vector3.one * scale)
                        };
                        occupied.Add(ground.point);
                        counts[templateIndex]++;
                    }
                    var batch = new Mesh { name = LitterSectorName(sector) };
                    batch.CombineMeshes(instances, true, true);
                    batches[sector] = batch;
                }

                if (material == null)
                {
                    material = new Material(shader) { name = "Litter palette material" };
                    material.SetColor("_SpecColor", Color.black);
                    material.SetFloat("_Smoothness", 0f);
                    AssetDatabase.CreateAsset(material, assetPath);
                    var palette = new Texture2D(LitterPalette.Length, 1, TextureFormat.RGBA32, false)
                    {
                        name = "Litter color palette",
                        filterMode = FilterMode.Point,
                        wrapMode = TextureWrapMode.Clamp
                    };
                    palette.SetPixels32(LitterPalette);
                    palette.Apply(false);
                    AssetDatabase.AddObjectToAsset(palette, assetPath);
                    material.SetTexture("_BaseMap", palette);
                    EditorUtility.SetDirty(material);
                }

                if (root == null)
                {
                    var storedMeshes = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Mesh>().ToArray();
                    root = new GameObject(LitterRootName);
                    for (int i = 0; i < batches.Length; i++)
                    {
                        Mesh target = storedMeshes.FirstOrDefault(mesh => mesh.name == batches[i].name);
                        if (target == null)
                        {
                            target = batches[i];
                            AssetDatabase.AddObjectToAsset(target, assetPath);
                        }
                        else
                        {
                            EditorUtility.CopySerialized(batches[i], target);
                            EditorUtility.SetDirty(target);
                        }
                        CreateSurface(target.name, target, material, root.transform);
                    }
                }
                else
                {
                    for (int i = 0; i < batches.Length; i++)
                    {
                        Mesh target = sectors[i].GetComponent<MeshFilter>().sharedMesh;
                        EditorUtility.CopySerialized(batches[i], target);
                        EditorUtility.SetDirty(target);
                    }
                }

                Debug.Log($"Placed {occupied.Count} beach litter items in {LitterSectors} meshes ("
                    + string.Join(", ", kinds.Select(kind => $"{kind}: {counts[(int)kind]}")) + ").", root);
            }
            finally
            {
                foreach (Mesh mesh in templates)
                    UnityEngine.Object.DestroyImmediate(mesh);
                foreach (Mesh mesh in batches)
                    if (mesh != null && !AssetDatabase.Contains(mesh))
                        UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        private static string LitterSectorName(int sector) => $"Shore Sector {sector + 1:00}";

        private static RaycastHit FindLitterGround(MeshCollider sand, Collider[] decor, List<Vector3> occupied,
            int sector, int item, Random random)
        {
            float turn = 2f * Mathf.PI;
            float center = (item + Range(random, 0.12f, 0.88f)) / ItemsPerSector;
            for (int attempt = 0; attempt < 160; attempt++)
            {
                float fraction = attempt < 32 ? Mathf.Clamp01(center + Range(random, -0.035f, 0.035f))
                    : Range(random, 0f, 1f);
                float angle = (sector + fraction) * turn / LitterSectors;
                float drift = 0.035f * Mathf.Sin(7f * angle + 0.76f) + 0.018f * Mathf.Sin(15f * angle);
                float radius = Mathf.Clamp(Range(random, 0.80f, 0.965f) + drift, 0.76f, 0.985f) * ShoreShape(angle);
                var local = new Vector3(AxisX * Mathf.Cos(angle) * radius, 10f, AxisZ * Mathf.Sin(angle) * radius);
                var ray = new Ray(sand.transform.TransformPoint(local), -sand.transform.up);
                if (!sand.Raycast(ray, out RaycastHit hit, 20f)
                    || sand.transform.InverseTransformPoint(hit.point).y < 0.108f
                    || Vector3.Dot(hit.normal, sand.transform.up) < 0.91f)
                    continue;

                if (occupied.Any(point => (point - hit.point).sqrMagnitude < 0.42f * 0.42f))
                    continue;
                if (decor.Any(collider => (collider.ClosestPoint(hit.point) - hit.point).sqrMagnitude < 0.22f * 0.22f))
                    continue;
                return hit;
            }
            throw new InvalidOperationException($"Could not find dry sand for litter in sector {sector + 1}.");
        }

        private static Mesh CreateLitterTemplate(LitterKind kind)
        {
            var mesh = new FacetedMesh();
            switch (kind)
            {
                case LitterKind.Bottle:
                    AddLitterTube(mesh, 8,
                        new[] { -0.16f, -0.135f, -0.055f, 0.045f, 0.095f, 0.13f, 0.16f },
                        new[] { 0.041f, 0.047f, 0.045f, 0.046f, 0.036f, 0.017f, 0.021f },
                        new[] { LitterColor.Turquoise, LitterColor.Turquoise, LitterColor.Cream,
                            LitterColor.Turquoise, LitterColor.Turquoise, LitterColor.Blue }, 0.047f);
                    break;
                case LitterKind.Can:
                    AddLitterTube(mesh, 9,
                        new[] { -0.088f, -0.071f, -0.019f, 0.027f, 0.071f, 0.087f },
                        new[] { 0.042f, 0.047f, 0.039f, 0.046f, 0.048f, 0.043f },
                        new[] { LitterColor.Silver, LitterColor.Red, LitterColor.Cream, LitterColor.Red,
                            LitterColor.Silver }, 0.046f, LitterColor.Silver);
                    LitterQuad(mesh, LitterColor.Dark, new Vector3(-0.013f, 0.040f, 0.088f),
                        new Vector3(0.010f, 0.039f, 0.088f), new Vector3(0.015f, 0.057f, 0.088f),
                        new Vector3(-0.013f, 0.061f, 0.088f));
                    break;
                case LitterKind.Cup:
                    AddLitterTube(mesh, 10,
                        new[] { -0.100f, -0.084f, -0.025f, 0.068f, 0.088f, 0.094f },
                        new[] { 0.041f, 0.042f, 0.051f, 0.057f, 0.065f, 0.058f },
                        new[] { LitterColor.Cream, LitterColor.Cream, LitterColor.Brown, LitterColor.Cream,
                            LitterColor.White }, 0.058f, LitterColor.Dark);
                    break;
                case LitterKind.Carton:
                    AddLitterBox(mesh, new Vector3(-0.062f, 0f, -0.097f), new Vector3(0.062f, 0.09f, 0.071f),
                        LitterColor.Green, LitterColor.Cream);
                    LitterQuad(mesh, LitterColor.Cream, new Vector3(-0.062f, 0.09f, 0.071f),
                        new Vector3(-0.053f, 0.048f, 0.119f), new Vector3(0.063f, 0.050f, 0.119f),
                        new Vector3(0.062f, 0.09f, 0.071f));
                    AddLitterBox(mesh, new Vector3(-0.031f, 0.09f, -0.064f), new Vector3(0.006f, 0.103f, -0.029f),
                        LitterColor.White, LitterColor.White);
                    break;
                case LitterKind.Bag:
                    AddLitterSheet(mesh, new Vector2(0.155f, 0.175f), LitterColor.Violet, LitterColor.White);
                    LitterQuad(mesh, LitterColor.Violet, new Vector3(-0.14f, 0.014f, 0.11f),
                        new Vector3(-0.13f, 0.028f, 0.25f), new Vector3(-0.105f, 0.030f, 0.25f),
                        new Vector3(-0.094f, 0.018f, 0.13f));
                    LitterQuad(mesh, LitterColor.Violet, new Vector3(0.096f, 0.020f, 0.12f),
                        new Vector3(0.09f, 0.042f, 0.26f), new Vector3(0.115f, 0.036f, 0.247f),
                        new Vector3(0.141f, 0.018f, 0.12f));
                    break;
                case LitterKind.Wrapper:
                    AddLitterSheet(mesh, new Vector2(0.092f, 0.128f), LitterColor.Gold, LitterColor.Red);
                    LitterQuad(mesh, LitterColor.Silver, new Vector3(-0.082f, 0.012f, 0.097f),
                        new Vector3(-0.087f, 0.014f, 0.134f), new Vector3(0.082f, 0.017f, 0.139f),
                        new Vector3(0.095f, 0.018f, 0.097f));
                    break;
                case LitterKind.Tray:
                    AddLitterTray(mesh);
                    break;
                case LitterKind.Cap:
                    AddLitterCap(mesh);
                    break;
            }
            return mesh.ToMesh(kind.ToString());
        }

        private static void AddLitterTube(FacetedMesh mesh, int sides, float[] z, float[] radii,
            LitterColor[] bands, float centerY, LitterColor? endColor = null)
        {
            var rings = new Vector3[z.Length, sides];
            for (int ring = 0; ring < z.Length; ring++)
                for (int side = 0; side < sides; side++)
                {
                    float angle = side * (2f * Mathf.PI / sides);
                    rings[ring, side] = new Vector3(Mathf.Cos(angle) * radii[ring],
                        centerY + Mathf.Sin(angle) * radii[ring], z[ring]);
                }

            for (int side = 0; side < sides; side++)
            {
                int next = (side + 1) % sides;
                for (int ring = 0; ring < bands.Length; ring++)
                    LitterQuad(mesh, bands[ring], rings[ring, side], rings[ring, next],
                        rings[ring + 1, next], rings[ring + 1, side]);
                int last = z.Length - 1;
                LitterTriangle(mesh, bands[0], new Vector3(0f, centerY, z[0]), rings[0, next], rings[0, side]);
                LitterTriangle(mesh, endColor ?? bands[last - 1], new Vector3(0f, centerY, z[last]),
                    rings[last, side], rings[last, next]);
            }
        }

        private static void AddLitterBox(FacetedMesh mesh, Vector3 min, Vector3 max, LitterColor side, LitterColor top)
        {
            var a = new Vector3(min.x, min.y, min.z);
            var b = new Vector3(min.x, min.y, max.z);
            var c = new Vector3(max.x, min.y, max.z);
            var d = new Vector3(max.x, min.y, min.z);
            var lift = Vector3.up * (max.y - min.y);
            LitterQuad(mesh, top, a + lift, b + lift, c + lift, d + lift);
            LitterQuad(mesh, side, a, b, b + lift, a + lift);
            LitterQuad(mesh, side, b, c, c + lift, b + lift);
            LitterQuad(mesh, side, c, d, d + lift, c + lift);
            LitterQuad(mesh, side, d, a, a + lift, d + lift);
        }

        private static void AddLitterSheet(FacetedMesh mesh, Vector2 size, LitterColor body, LitterColor stripe)
        {
            var a = new Vector3(-size.x * 0.83f, 0.008f, -size.y);
            var b = new Vector3(-size.x, 0.018f, size.y);
            var c = new Vector3(size.x, 0.021f, size.y * 0.77f);
            var d = new Vector3(size.x * 0.88f, 0.010f, -size.y * 0.91f);
            var crease = new Vector3(-size.x * 0.17f, size.x * 0.33f, -size.y * 0.08f);
            LitterTriangle(mesh, body, a, b, crease);
            LitterTriangle(mesh, stripe, b, c, crease);
            LitterTriangle(mesh, body, c, d, crease);
            LitterTriangle(mesh, body, d, a, crease);
        }

        private static void AddLitterTray(FacetedMesh mesh)
        {
            var rim = new[]
            {
                new Vector3(-0.14f, 0.032f, -0.091f), new Vector3(-0.14f, 0.032f, 0.091f),
                new Vector3(0.14f, 0.032f, 0.091f), new Vector3(0.14f, 0.032f, -0.091f)
            };
            Vector3[] baseInside = rim.Select(point => new Vector3(point.x * 0.74f, 0.007f, point.z * 0.70f)).ToArray();
            LitterQuad(mesh, LitterColor.Cream, baseInside[0], baseInside[1], baseInside[2], baseInside[3]);
            for (int corner = 0; corner < 4; corner++)
            {
                int next = (corner + 1) % 4;
                LitterQuad(mesh, LitterColor.White, rim[corner], rim[next], baseInside[next], baseInside[corner]);
                LitterQuad(mesh, LitterColor.Cream, rim[next], rim[corner],
                    baseInside[corner] - Vector3.up * 0.007f, baseInside[next] - Vector3.up * 0.007f);
            }
        }

        private static void AddLitterCap(FacetedMesh mesh)
        {
            const int sides = 12;
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Direction(i * 2f * Mathf.PI / sides);
                Vector3 b = Direction(((i + 1) % sides) * 2f * Mathf.PI / sides);
                float radiusA = i % 2 == 0 ? 0.047f : 0.043f;
                float radiusB = i % 2 == 0 ? 0.043f : 0.047f;
                Vector3 topA = a * 0.038f + Vector3.up * 0.029f;
                Vector3 topB = b * 0.038f + Vector3.up * 0.029f;
                LitterQuad(mesh, LitterColor.Blue, a * radiusA, topA, topB, b * radiusB);
                LitterTriangle(mesh, LitterColor.Turquoise, Vector3.up * 0.029f, topB, topA);
            }
        }

        private static Vector2 LitterUv(LitterColor color) => new Vector2(((int)color + 0.5f) / LitterPalette.Length, 0.5f);

        private static void LitterTriangle(FacetedMesh mesh, LitterColor color, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector2 uv = LitterUv(color);
            mesh.Triangle(a, b, c, uv, uv, uv);
        }

        private static void LitterQuad(FacetedMesh mesh, LitterColor color, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector2 uv = LitterUv(color);
            mesh.Quad(a, b, c, d, uv, uv, uv, uv);
        }
    }
}
