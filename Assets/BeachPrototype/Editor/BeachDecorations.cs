using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace BeachPrototype.Editor
{
    public static partial class BeachGenerator
    {
        private static void CreateDecorations(Shader shader, string assetPath)
        {
            var random = new Random(28473);
            Transform root = new GameObject("Island Vegetation and Rocks").transform;
            var trunks = new FacetedMesh();
            var leaves = new FacetedMesh();
            var leafShadows = new FacetedMesh();
            var rocks = new FacetedMesh();
            var palmPositions = new[]
            {
                new Vector2(1f, -10f), new Vector2(-4f, -7f), new Vector2(-9f, -11f),
                new Vector2(13f, -5f), new Vector2(17f, -9f), new Vector2(20f, -4f),
                new Vector2(-16f, 4f), new Vector2(-19f, 10f), new Vector2(-11f, 11f),
                new Vector2(6f, 12f), new Vector2(12f, 15f), new Vector2(1f, 15f)
            };
            for (int palmIndex = 0; palmIndex < palmPositions.Length; palmIndex++)
            {
                Vector2 position = palmPositions[palmIndex];
                Vector3 ground = OnIsland(position.x, position.y);
                Vector3 stemBase = ground - Vector3.up * 0.10f;
                BuildPalm(new Random(28473 + palmIndex), stemBase, trunks, leaves, leafShadows);
                AddPalmCollider(stemBase, root);
            }

            var plants = new FacetedMesh();
            var tips = new FacetedMesh();
            BuildPalmGrass(root, random, plants, tips);
            var rockPositions = new[]
            {
                new Vector2(11f, -14f), new Vector2(-8f, -15f), new Vector2(23f, -7f),
                new Vector2(-25f, 3f), new Vector2(-20f, 12f), new Vector2(22f, 9f),
                new Vector2(3f, 19f), new Vector2(-12f, -3f)
            };
            foreach (Vector2 position in rockPositions)
            {
                Vector3 ground = OnIsland(position.x, position.y);
                AddRock(random, ground, Range(random, 0.67f, 1.22f), rocks, root);
                for (int small = 0; small < 4; small++)
                {
                    Vector3 offset = Direction(Range(random, 0f, 2f * Mathf.PI)) * Range(random, 0.55f, 2.3f);
                    AddRock(random, OnIsland(ground.x + offset.x, ground.z + offset.z),
                        Range(random, 0.17f, 0.40f), rocks, root);
                }
            }

            SaveDecoration(trunks, "Palm Trunks", Rgb(151, 110, 75), true);
            SaveDecoration(leaves, "Sunlit Palm Fronds", Rgb(84, 150, 68), true);
            SaveDecoration(leafShadows, "Palm Frond Undersides", Rgb(43, 109, 65), true);
            SaveDecoration(rocks, "Coastal Rocks", Rgb(136, 137, 131), true);
            SaveDecoration(plants, "Beach Grass", Rgb(81, 130, 58), false);
            SaveDecoration(tips, "Golden Grass Tips", Rgb(150, 166, 72), false);

            void SaveDecoration(FacetedMesh geometry, string name, Color color, bool castsShadows)
            {
                Mesh mesh = geometry.ToMesh(name);
                AssetDatabase.AddObjectToAsset(mesh, assetPath);
                Material material = CreateMatte(name, shader, color, assetPath);
                material.SetFloat("_Cull", (float)(geometry == trunks || geometry == rocks
                    ? CullMode.Back : CullMode.Off));
                var renderer = CreateSurface(name, mesh, material, root).GetComponent<MeshRenderer>();
                if (!castsShadows)
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static (Vector3 center, float radius, Vector3 crown) BuildPalm(Random random, Vector3 ground, FacetedMesh trunks,
            FacetedMesh leaves, FacetedMesh leafShadows, FacetedMesh stump = null, FacetedMesh stumpTop = null, int boards = 3)
        {
            float height = 3.95f + (boards-2)*1.6f + Range(random,-.32f,.32f);
            Vector3 lean = Direction(Range(random, 0f, 2f * Mathf.PI)) * Range(random, .65f, 1.7f) * (boards*.34f);
            float twist = Range(random, 0f, Mathf.PI);
            const int trunkSides = 12;
            const int trunkRings = 18;
            int cutRing = boards == 2 ? 3 : 2;
            Vector3 cutCenter = Vector3.zero;
            float cutRadius = 0f;
            var rings = new Vector3[trunkRings + 1, trunkSides];
            for (int ring = 0; ring <= trunkRings; ring++)
            {
                float t = ring / (float)trunkRings;
                Vector3 center = ground + Vector3.up * (t * height) + lean * (t * t);
                float radius = Mathf.Lerp(.23f,.105f,t) * (1f + .17f*(boards-3)) + .106f * Mathf.Exp(-10f * t)
                    + (ring % 2 == 0 ? .019f : 0f) + .105f*Mathf.Pow(t,15);
                if (ring == cutRing)
                {
                    cutCenter = center;
                    cutRadius = radius;
                }
                for (int side = 0; side < trunkSides; side++)
                    rings[ring, side] = center + Direction(twist + side * (2f * Mathf.PI / trunkSides)) * radius;
            }
            for (int ring = 1; ring <= trunkRings; ring++)
            {
                FacetedMesh trunkSection = stump != null && ring <= cutRing ? stump : trunks;
                float bottom = (ring - 1) * (height / trunkRings) * 3.2f;
                float top = ring * (height / trunkRings) * 3.2f;
                for (int side = 0; side < trunkSides; side++)
                {
                    int next = (side + 1) % trunkSides;
                    float u = side / (float)trunkSides;
                    float nextU = (side + 1f) / trunkSides;
                    trunkSection.Quad(rings[ring - 1, side], rings[ring, side],
                        rings[ring, next], rings[ring - 1, next],
                        new Vector2(u, bottom), new Vector2(u, top),
                        new Vector2(nextU, top), new Vector2(nextU, bottom));
                }
            }
            if (stumpTop != null)
                for (int side = 0; side < trunkSides; side++)
                    stumpTop.Triangle(cutCenter, rings[cutRing, (side + 1) % trunkSides], rings[cutRing, side]);

            Vector3 crown = ground + Vector3.up * height + lean;
            int frondCount = 10 + 3*boards;
            const int frondSegments = 24;
            for (int frond = 0; frond < frondCount; frond++)
            {
                Vector3 forward = Direction(twist + frond * 2.40f + Range(random, -0.15f, 0.15f));
                Vector3 side = Vector3.Cross(Vector3.up, forward);
                bool lowerFrond = frond < frondCount/2;
                bool spear = frond >= frondCount-3;
                float length = lowerFrond ? Range(random, 2.55f, 3.42f)
                    : spear ? Range(random, 0.85f, 1.48f) : Range(random, 1.95f, 2.85f);
                length *= boards == 2 ? .74f : boards == 4 ? 1.17f : 1f;
                float width = Range(random, .49f, .68f) * (spear ? 0.61f : 1f);
                float tipHeight = lowerFrond ? Range(random, -1.84f, -0.84f)
                    : spear ? Range(random, 1.06f, 1.58f) : Range(random, -0.35f, 0.63f);
                tipHeight *= boards == 2 ? .65f : boards == 4 ? 1.28f : 1f;
                float sweep = Range(random, -.68f, .68f);
                float arch = Range(random, 0.65f, 1.02f);
                Vector3 previousRidge = crown;
                Vector3 previousLeft = crown;
                Vector3 previousRight = crown;
                for (int segment = 1; segment <= frondSegments; segment++)
                {
                    float t = segment / (float)frondSegments;
                    Vector3 ridge = crown + forward * (length * t) + side * (sweep * t * t)
                        + Vector3.up * (arch * Mathf.Sin(Mathf.PI * t) + tipHeight * t);
                    float edge = segment == frondSegments ? 0f
                        : Mathf.Pow(Mathf.Sin(Mathf.PI * t), 0.8f) * (1.18f - 0.36f * t) * width;
                    int gap = boards == 2 ? 6 : boards == 3 ? 4 : 3;
                    float leftEdge = edge * (segment % gap == 0 ? Range(random,.24f,.62f) : 1f);
                    float rightEdge = edge * (segment % gap == 1 ? Range(random,.28f,.72f) : 1f);
                    Vector3 left = ridge - side * leftEdge - Vector3.up * (leftEdge * 0.55f)
                        + forward * (leftEdge * 0.74f);
                    Vector3 right = ridge + side * rightEdge - Vector3.up * (rightEdge * 0.63f)
                        + forward * (rightEdge * 0.67f);
                    float previousT = (segment - 1f) / frondSegments;
                    var previousRidgeUv = new Vector2(previousT, 0f);
                    var previousEdgeUv = new Vector2(previousT, 1f);
                    var ridgeUv = new Vector2(t, 0f);
                    var edgeUv = new Vector2(t, 1f);
                    leaves.Quad(previousRidge, previousLeft, left, ridge,
                        previousRidgeUv, previousEdgeUv, edgeUv, ridgeUv);
                    leafShadows.Quad(previousRight, previousRidge, ridge, right,
                        previousEdgeUv, previousRidgeUv, ridgeUv, edgeUv);
                    previousRidge = ridge;
                    previousLeft = left;
                    previousRight = right;
                }
            }

            return (cutCenter, cutRadius, crown);
        }

        private static void AddPalmCollider(Vector3 ground, Transform parent)
        {
            var stem = new GameObject("Palm Collision");
            stem.transform.SetParent(parent, false);
            stem.transform.position = ground + Vector3.up * 1.35f;
            var collider = stem.AddComponent<CapsuleCollider>();
            collider.radius = 0.25f;
            collider.height = 2.7f;
        }

        private static void AddRock(Random random, Vector3 ground, float size, FacetedMesh rocks,
            Transform parent)
        {
            const int sides = 6;
            var rings = new Vector3[3, sides];
            float spin = Range(random, 0f, 2f * Mathf.PI);
            float height = Range(random, 0.50f, 0.91f) * size;
            for (int side = 0; side < sides; side++)
            {
                Vector3 offset = Direction(spin + side * (2f * Mathf.PI / sides))
                    * (size * Range(random, 0.74f, 1.10f));
                offset.z *= 0.75f;
                rings[0, side] = ground + offset * 0.78f - Vector3.up * (size * 0.25f);
                rings[1, side] = ground + offset + Vector3.up * (height * Range(random, 0.28f, 0.55f));
                rings[2, side] = ground + offset * Range(random, 0.32f, 0.62f)
                    + Vector3.up * (height * Range(random, 0.80f, 1.02f));
            }
            JoinRings(rings, rocks);
            for (int side = 1; side < sides - 1; side++)
                rocks.Triangle(rings[2, 0], rings[2, side + 1], rings[2, side]);

            if (size >= 0.67f)
            {
                var rock = new GameObject("Rock Collision");
                rock.transform.SetParent(parent, false);
                rock.transform.position = ground + Vector3.up * (height * 0.10f);
                rock.AddComponent<SphereCollider>().radius = size * 0.68f;
            }
        }

        private static void JoinRings(Vector3[,] rings, FacetedMesh geometry)
        {
            int sides = rings.GetLength(1);
            for (int ring = 1; ring < rings.GetLength(0); ring++)
            {
                for (int side = 0; side < sides; side++)
                {
                    int next = (side + 1) % sides;
                    geometry.Quad(rings[ring - 1, side], rings[ring, side],
                        rings[ring, next], rings[ring - 1, next]);
                }
            }
        }

        // Keep the original random sequence before placing the rocks.
        private static void BuildPalmGrass(Transform root, Random random, FacetedMesh plants, FacetedMesh tips)
        {
            foreach (Transform stem in root)
            {
                if (stem.name != "Palm Collision") continue;
                for (int tuft = 0; tuft < 5; tuft++)
                {
                    Vector3 p = stem.position + Direction(Range(random, 0f, 2f * Mathf.PI))
                        * Range(random, 0.55f, 2.4f);
                    AddTuft(random, OnIsland(p.x, p.z), plants, tips);
                }
            }
        }

        private static void RefreshUnderstory(Transform root)
        {
            var plants = new FacetedMesh();
            var tips = new FacetedMesh();
            BuildPalmGrass(root, new Random(28473), plants, tips);
            var random = new Random(5801);
            foreach (Transform anchor in root)
            {
                bool palm = anchor.name == "Palm Collision";
                if (!palm && anchor.name != "Rock Collision") continue;
                float phase = Range(random, 0f, Mathf.PI * 2f);
                for (int i = 0; i < (palm ? 4 : 2); i++)
                {
                    Vector3 p = anchor.position + Direction(phase + i * 1.65f) * Range(random, 0.94f, 1.86f);
                    Vector3 ground = OnIsland(p.x, p.z);
                    if (ground.y < 0.42f) continue;
                    float size = Range(random, 0.55f, palm ? 1.24f : 0.85f);
                    for (int leaf = 0; leaf < 9; leaf++)
                    {
                        Vector3 f = Direction(phase + leaf * 2.40f);
                        Vector3 s = Vector3.Cross(Vector3.up, f);
                        float reach = size * Range(random, 0.45f, 0.88f);
                        float rise = size * Range(random, 0.52f, 1.05f);
                        float width = size * Range(random, 0.078f, 0.163f);
                        Vector3 ridge = ground - Vector3.up * 0.08f;
                        Vector3 left = ridge, right = ridge;
                        for (int j = 1; j <= 4; j++)
                        {
                            float t = j * 0.25f;
                            float w = width * (j == 4 ? 0f : Mathf.Sin(t * Mathf.PI));
                            Vector3 mid = ground + f * (reach * t * t)
                                + Vector3.up * (rise * (1.97f * t - 1.24f * t * t) - 0.08f);
                            Vector3 a = mid - (s + Vector3.up * 0.52f) * w;
                            Vector3 b = mid + (s - Vector3.up * 0.52f) * w;
                            FacetedMesh lit = j >= 3 && leaf % 3 != 0 ? tips : plants;
                            lit.Quad(ridge, left, a, mid);
                            plants.Quad(right, ridge, mid, b);
                            ridge = mid;
                            left = a;
                            right = b;
                        }
                    }
                    for (int tuft = 0; tuft < 3; tuft++)
                    {
                        Vector3 q = ground + Direction(phase + tuft * 2.4f) * size * 0.65f;
                        AddTuft(random, OnIsland(q.x, q.z), plants, tips);
                    }
                }
            }
            UpdateBatch("Beach Grass", plants, Rgb(52, 124, 69));
            UpdateBatch("Golden Grass Tips", tips, Rgb(146, 190, 74));

            void UpdateBatch(string name, FacetedMesh geometry, Color color)
            {
                Transform node = root.Find(name);
                Mesh mesh = node.GetComponent<MeshFilter>().sharedMesh;
                Material material = node.GetComponent<MeshRenderer>().sharedMaterial;
                geometry.WriteTo(mesh);
                material.SetColor("_BaseColor", color);
                EditorUtility.SetDirty(mesh);
                EditorUtility.SetDirty(material);
            }
        }

        private static void AddTuft(Random random, Vector3 ground, FacetedMesh plants, FacetedMesh tips)
        {
            ground -= Vector3.up * 0.05f;
            for (int blade = 0; blade < 7; blade++)
            {
                Vector3 forward = Direction(Range(random, 0f, 2f * Mathf.PI));
                Vector3 side = Vector3.Cross(Vector3.up, forward) * Range(random, 0.036f, 0.084f);
                float height = Range(random, 0.26f, 0.68f);
                Vector3 foot = ground + forward * Range(random, 0.04f, 0.19f);
                Vector3 bend = foot + Vector3.up * (height * 0.73f) + forward * (height * 0.25f);
                Vector3 tip = foot + Vector3.up * height + forward * (height * 0.65f);
                plants.Quad(foot - side * 0.4f, bend - side, bend + side, foot + side * 0.4f);
                tips.Triangle(bend - side, tip, bend + side);
            }
        }

        private static Vector3 Direction(float angle) => new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

        private static float Range(Random random, float min, float max)
        {
            return Mathf.Lerp(min, max, (float)random.NextDouble());
        }

        private sealed class FacetedMesh
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<int> indices = new List<int>();
            private readonly List<Vector2> uv = new List<Vector2>();

            public void Triangle(Vector3 a, Vector3 b, Vector3 c,
                Vector2 uvA = default, Vector2 uvB = default, Vector2 uvC = default)
            {
                if (Vector3.Cross(b - a, c - a).sqrMagnitude < 0.00000001f)
                    return;
                indices.Add(vertices.Count);
                indices.Add(vertices.Count + 1);
                indices.Add(vertices.Count + 2);
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                uv.Add(uvA);
                uv.Add(uvB);
                uv.Add(uvC);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                Vector2 uvA = default, Vector2 uvB = default, Vector2 uvC = default, Vector2 uvD = default)
            {
                Triangle(a, b, c, uvA, uvB, uvC);
                Triangle(a, c, d, uvA, uvC, uvD);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                WriteTo(mesh);
                return mesh;
            }

            public void WriteTo(Mesh mesh)
            {
                mesh.Clear(false);
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals();
            }
        }
    }
}
