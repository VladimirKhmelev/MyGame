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
        private const string InteractionMenu = "Tools/Beach Prototype/Update Beach Interactions";
        private const string PalmAssetName = "Beach Palms.asset";
        private const float PalmBaseHeight = -1.35f;

        [MenuItem(InteractionMenu, true)]
        private static bool CanUpdateBeachInteractions() => CanRefreshBeach();

        [MenuItem(InteractionMenu)]
        private static void UpdateBeachInteractions()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.isDirty)
            {
                Debug.LogWarning("Save the active beach scene before updating its interactions.");
                return;
            }

            string folder = Path.GetDirectoryName(scene.path).Replace('\\', '/');
            BuildChoppablePalms(scene, folder);
            BuildBeachLitter(scene, folder + "/Beach Litter.asset", FindShader("Universal Render Pipeline/Simple Lit"));
            AssetDatabase.SaveAssetIfDirty(AssetDatabase.GUIDFromAssetPath(folder + "/" + PalmAssetName));
            AssetDatabase.SaveAssetIfDirty(AssetDatabase.GUIDFromAssetPath(folder + "/Beach Litter.asset"));
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save the beach interactions.");
        }

        private static void BuildChoppablePalms(Scene scene, string folder)
        {
            Transform root = FindRoot(scene, "Island Vegetation and Rocks").transform;
            Transform[] stems = root.Cast<Transform>().Where(child =>
                child.name == "Palm Collision" && child.GetComponent<CapsuleCollider>() != null).ToArray();
            if (stems.Length != 12)
                throw new InvalidOperationException("Expected 12 generated palms before installing chopping.");

            const int first = 0;
            const int second = 4;
            string originalAsset = folder + "/Beach Geometry.asset";
            string palmAsset = folder + "/" + PalmAssetName;
            string[] names = { "Palm Trunks", "Sunlit Palm Fronds", "Palm Frond Undersides" };
            MeshFilter[] filters = names.Select(name => root.Find(name).GetComponent<MeshFilter>()).ToArray();
            foreach (MeshFilter filter in filters)
            {
                string path = AssetDatabase.GetAssetPath(filter.sharedMesh);
                if (path != originalAsset && path != palmAsset)
                    throw new InvalidOperationException("The generated palm renderer uses a shared mesh: " + filter.name);
            }
            Material[] materials = filters.Select(filter => filter.GetComponent<MeshRenderer>().sharedMaterial).ToArray();

            var stored = AssetDatabase.LoadAllAssetsAtPath(palmAsset).OfType<Mesh>()
                .ToDictionary(mesh => mesh.name);
            var trunks = new FacetedMesh();
            var leaves = new FacetedMesh();
            var folded = new FacetedMesh();
            for (int i = 0; i < stems.Length; i++)
                if (i != first && i != second)
                    BuildPalm(new Random(28473 + i), stems[i].localPosition + Vector3.up * PalmBaseHeight,
                        trunks, leaves, folded);
            filters[0].sharedMesh = SaveMesh("Remaining palm trunks", trunks);
            filters[1].sharedMesh = SaveMesh("Remaining palm fronds", leaves);
            filters[2].sharedMesh = SaveMesh("Remaining folded fronds", folded);

            const string cutMaterialName = "Fresh cut wood";
            Material wood = AssetDatabase.LoadAllAssetsAtPath(palmAsset).OfType<Material>()
                .FirstOrDefault(candidate => candidate.name == cutMaterialName);
            if (wood == null)
            {
                wood = CreateMatte(cutMaterialName, materials[0].shader, Rgb(224, 172, 105), palmAsset);
                wood.SetFloat("_Cull", (float)CullMode.Off);
                EditorUtility.SetDirty(wood);
            }

            BuildChoppablePalm(first);
            BuildChoppablePalm(second);
            GameObject player = FindRoot(scene, "First Person Player");
            if (!player.TryGetComponent<BeachPalmChopper>(out _))
                player.AddComponent<BeachPalmChopper>();

            Mesh SaveMesh(string name, FacetedMesh geometry)
            {
                if (stored.TryGetValue(name, out Mesh existing))
                {
                    geometry.WriteTo(existing);
                    EditorUtility.SetDirty(existing);
                    return existing;
                }

                Mesh mesh = geometry.ToMesh(name);
                if (AssetDatabase.LoadMainAssetAtPath(palmAsset) == null)
                    AssetDatabase.CreateAsset(mesh, palmAsset);
                else
                    AssetDatabase.AddObjectToAsset(mesh, palmAsset);
                stored.Add(name, mesh);
                return mesh;
            }

            void BuildChoppablePalm(int index)
            {
                Transform stem = stems[index];
                var trunk = new FacetedMesh();
                var fronds = new FacetedMesh();
                var shadedFronds = new FacetedMesh();
                var stump = new FacetedMesh();
                var cap = new FacetedMesh();
                var cut = BuildPalm(new Random(28473 + index), Vector3.up * PalmBaseHeight,
                    trunk, fronds, shadedFronds, stump, cap);
                string prefix = $"Palm {index + 1:00} ";

                Transform falling = Child(stem, "Falling palm");
                falling.localPosition = cut.center;
                falling.localRotation = Quaternion.identity;
                Surface(falling, "Trunk", SaveMesh(prefix + "trunk", trunk), materials[0], -cut.center);
                Surface(falling, "Fronds", SaveMesh(prefix + "fronds", fronds), materials[1], -cut.center);
                Surface(falling, "Folded fronds", SaveMesh(prefix + "folded fronds", shadedFronds), materials[2], -cut.center);

                Mesh capMesh = SaveMesh(prefix + "cut face", cap);
                Surface(falling, "Felled cut face", capMesh, wood, -cut.center);
                Surface(stem, "Stump", SaveMesh(prefix + "stump", stump), materials[0], Vector3.zero);
                GameObject stumpTop = Surface(stem, "Stump cut face", capMesh, wood, Vector3.zero);
                stumpTop.SetActive(false);

                Transform notch = Child(stem, "Chop marks");
                notch.localPosition = cut.center;
                notch.localRotation = Quaternion.identity;
                GameObject firstNotch = Surface(notch, "First notch",
                    SaveMesh(prefix + "first mark", MakeNotch(cut.radius, 0.036f, 0.62f)), wood, Vector3.zero);
                GameObject secondNotch = Surface(notch, "Second notch",
                    SaveMesh(prefix + "second mark", MakeNotch(cut.radius, 0.087f, 1.04f)), wood, Vector3.zero);
                firstNotch.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                secondNotch.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                firstNotch.SetActive(false);
                secondNotch.SetActive(false);

                BeachChoppablePalm palm = stem.GetComponent<BeachChoppablePalm>();
                if (palm == null)
                    palm = stem.gameObject.AddComponent<BeachChoppablePalm>();
                palm.Configure(falling, notch, firstNotch, secondNotch, stumpTop, PalmBaseHeight);
            }
        }

        private static FacetedMesh MakeNotch(float radius, float height, float halfAngle)
        {
            var mark = new FacetedMesh();
            const int slices = 8;
            for (int i = 0; i < slices; i++)
            {
                float a = i * 2f / slices - 1f;
                float b = (i + 1) * 2f / slices - 1f;
                mark.Quad(Point(a, -0.5f), Point(b, -0.5f), Point(b, 0.5f), Point(a, 0.5f));
            }
            return mark;

            Vector3 Point(float u, float side)
            {
                float angle = u * halfAngle;
                float width = radius + 0.007f;
                float y = u * height * 0.21f + side * height * (1f - 0.90f * Mathf.Abs(u));
                return new Vector3(Mathf.Sin(angle) * width, y, Mathf.Cos(angle) * width);
            }
        }

        private static Transform Child(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null)
                return child;
            child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private static GameObject Surface(Transform parent, string name, Mesh mesh, Material material, Vector3 position)
        {
            Transform child = parent.Find(name);
            GameObject surface = child == null ? CreateSurface(name, mesh, material, parent) : child.gameObject;
            surface.transform.localPosition = position;
            surface.GetComponent<MeshFilter>().sharedMesh = mesh;
            surface.GetComponent<MeshRenderer>().sharedMaterial = material;
            return surface;
        }
    }
}
