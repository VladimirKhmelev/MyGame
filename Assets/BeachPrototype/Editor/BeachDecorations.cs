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
            var plants = new FacetedMesh();
            var tips = new FacetedMesh();
            var palmPositions = new[]
            {
                new Vector2(1f, -10f), new Vector2(-4f, -7f), new Vector2(-9f, -11f),
                new Vector2(13f, -5f), new Vector2(17f, -9f), new Vector2(20f, -4f),
                new Vector2(-16f, 4f), new Vector2(-19f, 10f), new Vector2(-11f, 11f),
                new Vector2(6f, 12f), new Vector2(12f, 15f), new Vector2(1f, 15f)
            };
            foreach (Vector2 position in palmPositions)
            {
                Vector3 ground = OnIsland(position.x, position.y);
                AddPalm(random, ground - Vector3.up * 0.10f, trunks, leaves, leafShadows, root);
                for (int tuft = 0; tuft < 5; tuft++)
                {
                    Vector3 offset = Direction(Range(random, 0f, 2f * Mathf.PI))
                        * Range(random, 0.55f, 2.4f);
                    AddTuft(random, OnIsland(position.x + offset.x, position.y + offset.z), plants, tips);
                }
            }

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

        private static void AddPalm(Random random, Vector3 ground, FacetedMesh trunks,
            FacetedMesh leaves, FacetedMesh leafShadows, Transform parent)
        {
            float height = Range(random, 4.3f, 6.7f);
            Vector3 lean = Direction(Range(random, 0f, 2f * Mathf.PI)) * Range(random, 0.75f, 1.9f);
            float twist = Range(random, 0f, Mathf.PI);
            const int trunkSides = 7;
            const int trunkRings = 9;
            var rings = new Vector3[trunkRings + 1, trunkSides];
            for (int ring = 0; ring <= trunkRings; ring++)
            {
                float t = ring / (float)trunkRings;
                Vector3 center = ground + Vector3.up * (t * height) + lean * (t * t);
                float radius = Mathf.Lerp(0.26f, 0.115f, t) + (ring % 2 == 0 ? 0.018f : 0f);
                for (int side = 0; side < trunkSides; side++)
                    rings[ring, side] = center + Direction(twist + side * (2f * Mathf.PI / trunkSides)) * radius;
            }
            JoinRings(rings, trunks);

            Vector3 crown = ground + Vector3.up * height + lean;
            const int frondCount = 11;
            const int frondSegments = 16;
            for (int frond = 0; frond < frondCount; frond++)
            {
                Vector3 forward = Direction(twist + frond * (2.40f + Range(random, -0.07f, 0.07f)));
                Vector3 side = Vector3.Cross(Vector3.up, forward);
                float length = Range(random, 1.9f, 3.3f);
                float width = Range(random, 0.34f, 0.53f);
                float tipHeight = frond < 7 ? Range(random, -1.35f, -0.45f) : Range(random, -0.16f, 0.38f);
                float arch = Range(random, 0.48f, 0.85f);
                Vector3 previousRidge = crown;
                Vector3 previousLeft = crown;
                Vector3 previousRight = crown;
                for (int segment = 1; segment <= frondSegments; segment++)
                {
                    float t = segment / (float)frondSegments;
                    Vector3 ridge = crown + forward * (length * t)
                        + Vector3.up * (arch * Mathf.Sin(Mathf.PI * t) + tipHeight * t);
                    float edge = segment == frondSegments ? 0f
                        : Mathf.Sin(Mathf.PI * t) * (1.14f - 0.25f * t) * width
                        * (segment % 2 == 0 ? 0.47f : 1f);
                    Vector3 backward = forward * (edge * 0.53f);
                    Vector3 left = ridge - side * edge - Vector3.up * (edge * 0.42f) - backward;
                    Vector3 right = ridge + side * edge - Vector3.up * (edge * 0.50f) - backward;
                    leaves.Quad(previousRidge, previousLeft, left, ridge);
                    leafShadows.Quad(previousRight, previousRidge, ridge, right);
                    previousRidge = ridge;
                    previousLeft = left;
                    previousRight = right;
                }
            }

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

            public void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                if (Vector3.Cross(b - a, c - a).sqrMagnitude < 0.00000001f)
                    return;
                indices.Add(vertices.Count);
                indices.Add(vertices.Count + 1);
                indices.Add(vertices.Count + 2);
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Triangle(a, b, c);
                Triangle(a, c, d);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals();
                return mesh;
            }
        }
    }
}
