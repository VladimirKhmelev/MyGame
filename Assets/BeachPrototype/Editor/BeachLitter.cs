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

        private enum LitterKind { Bottle, Can, Cup, Carton, Bag, Wrapper, Tray, Cap, GlassBottle }

        private enum LitterColor
        {
            Turquoise, Silver, Red, Cream, Brown, Green, White, Violet, Gold, Blue, Dark, Amber
        }

        private static readonly Color32[] LitterPalette =
        {
            new Color32(49, 191, 181, 255), new Color32(177, 201, 202, 255),
            new Color32(225, 76, 52, 255), new Color32(255, 227, 170, 255),
            new Color32(142, 83, 45, 255), new Color32(101, 175, 70, 255),
            new Color32(255, 246, 216, 255), new Color32(177, 112, 174, 255),
            new Color32(255, 179, 44, 255), new Color32(30, 94, 125, 255),
            new Color32(45, 54, 60, 255), new Color32(199, 110, 30, 255)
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
            GameObject player = FindRoot(scene, "First Person Player");
            Camera camera = player.GetComponentInChildren<Camera>();
            if (camera == null)
                throw new InvalidOperationException("The generated beach has no player camera.");
            Vector3 spawn = player.transform.position;
            Vector3 localSpawn = sand.transform.InverseTransformPoint(spawn);
            IslandCoordinates(localSpawn.x, localSpawn.z, out _, out float spawnAngle);
            int spawnSector = Mathf.FloorToInt(Mathf.Repeat(spawnAngle, 2f * Mathf.PI)
                * LitterSectors / (2f * Mathf.PI));
            int adjacentSector = (spawnSector + LitterSectors - 1) % LitterSectors;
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
                    if (sectors[i] == null || (sectors[i].TryGetComponent(out MeshFilter filter)
                        && filter.sharedMesh != null && AssetDatabase.GetAssetPath(filter.sharedMesh) != assetPath))
                        throw new InvalidOperationException("The existing litter sector cannot be replaced safely.");
                }
            }

            Physics.SyncTransforms();
            var occupied = new List<Vector3>(LitterSectors * ItemsPerSector);
            var placements = new List<(Vector3 position, Quaternion rotation, float scale, LitterKind kind, int sector)>();
            var random = new Random(75321);
            var kinds = new[]
            {
                LitterKind.Bottle, LitterKind.Can, LitterKind.Cup, LitterKind.Carton,
                LitterKind.Bag, LitterKind.Wrapper, LitterKind.Tray, LitterKind.Cap
            };
            Mesh[] templates = kinds.Select(CreateLitterTemplate).ToArray();
            Mesh glassTemplate = CreateLitterTemplate(LitterKind.GlassBottle);
            try
            {
                for (int sector = 0; sector < LitterSectors; sector++)
                {
                    var positions = new (Vector3 position, Quaternion rotation, float scale, LitterKind kind)[ItemsPerSector];
                    for (int item = 0; item < ItemsPerSector; item++)
                    {
                        int templateIndex = (sector * ItemsPerSector + item) % templates.Length;
                        RaycastHit ground = FindLitterGround(sand, decor, occupied, sector, item, random);
                        Quaternion rotation = Quaternion.FromToRotation(Vector3.up, ground.normal)
                            * Quaternion.AngleAxis(Range(random, 0f, 360f), Vector3.up);
                        float scale = Range(random, 1.02f, 1.38f);

                        positions[item] = (ground.point + ground.normal * 0.009f, rotation, scale, kinds[templateIndex]);
                        occupied.Add(ground.point);
                    }

                    int glassIndex = -1;
                    if (sector == spawnSector || sector == adjacentSector)
                    {
                        int[] byDistance = Enumerable.Range(0, ItemsPerSector)
                            .OrderBy(item => (positions[item].position - spawn).sqrMagnitude).ToArray();
                        glassIndex = byDistance.First(item => positions[item].kind == LitterKind.Bottle);
                    }

                    for (int item = 0; item < positions.Length; item++)
                    {
                        var placement = positions[item];
                        placements.Add((placement.position, placement.rotation, placement.scale,
                            item == glassIndex ? LitterKind.GlassBottle : placement.kind, sector));
                    }
                }

                if (material == null)
                {
                    material = new Material(shader) { name = "Litter palette material" };
                    material.SetColor("_SpecColor", Color.black);
                    material.SetFloat("_Smoothness", 0f);
                    AssetDatabase.CreateAsset(material, assetPath);
                }
                UpdateLitterPalette(material, assetPath);
                // Material instancing drops these pickups on the project's PC URP renderer in D3D11.
                material.enableInstancing = false;
                EditorUtility.SetDirty(material);

                if (root == null)
                {
                    root = new GameObject(LitterRootName);
                    for (int i = 0; i < sectors.Length; i++)
                    {
                        sectors[i] = new GameObject(LitterSectorName(i));
                        sectors[i].transform.SetParent(root.transform, false);
                    }
                }

                // Remove the previous decorative render path. Each collectible owns its only renderer.
                foreach (GameObject sector in sectors)
                {
                    if (sector.TryGetComponent(out MeshFilter batchFilter))
                        batchFilter.sharedMesh = null;
                    if (sector.TryGetComponent(out MeshRenderer batchRenderer))
                        batchRenderer.enabled = false;
                }

                CreateInteractiveLitterObjects(sectors, placements, assetPath, material, templates, glassTemplate);
                BeachLitterCollector collector = player.GetComponent<BeachLitterCollector>();
                if (collector == null)
                    collector = player.AddComponent<BeachLitterCollector>();
                var serialized = new SerializedObject(collector);
                serialized.FindProperty("viewCamera").objectReferenceValue = camera;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                string interactiveCounts = string.Join(", ", placements.GroupBy(p => GetRuntimeResource(p.kind))
                    .OrderBy(group => group.Key).Select(group => $"{group.Key}: {group.Count()}"));
                Debug.Log($"Placed {placements.Count} collectible beach litter items ({interactiveCounts}).", root);
            }
            finally
            {
                foreach (Mesh mesh in templates)
                    if (mesh != null && !AssetDatabase.Contains(mesh))
                        UnityEngine.Object.DestroyImmediate(mesh);
                if (glassTemplate != null && !AssetDatabase.Contains(glassTemplate))
                    UnityEngine.Object.DestroyImmediate(glassTemplate);
            }
        }

        private static void UpdateLitterPalette(Material material, string assetPath)
        {
            Texture2D palette = material.GetTexture("_BaseMap") as Texture2D;
            if (palette == null || AssetDatabase.GetAssetPath(palette) != assetPath)
            {
                palette = new Texture2D(LitterPalette.Length, 1, TextureFormat.RGBA32, false)
                {
                    name = "Litter color palette",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                AssetDatabase.AddObjectToAsset(palette, assetPath);
                material.SetTexture("_BaseMap", palette);
                EditorUtility.SetDirty(material);
            }
            else if (palette.width != LitterPalette.Length && !palette.Reinitialize(LitterPalette.Length, 1))
            {
                throw new InvalidOperationException("Could not expand the generated litter palette.");
            }
            palette.SetPixels32(LitterPalette);
            palette.Apply(false);
            EditorUtility.SetDirty(palette);
        }

        private static void CreateInteractiveLitterObjects(GameObject[] sectors,
            List<(Vector3 position, Quaternion rotation, float scale, LitterKind kind, int sector)> placements,
            string assetPath, Material material, Mesh[] templates, Mesh glassTemplate)
        {
            var storedMeshes = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Mesh>().ToArray();
            var kindMeshes = new Dictionary<LitterKind, Mesh>();
            for (int kindIndex = 0; kindIndex < templates.Length; kindIndex++)
            {
                LitterKind kind = (LitterKind)kindIndex;
                kindMeshes[kind] = GetInteractiveMesh(assetPath, storedMeshes, kind.ToString(), templates[kindIndex]);
            }
            kindMeshes[LitterKind.GlassBottle] = GetInteractiveMesh(assetPath, storedMeshes,
                LitterKind.GlassBottle.ToString(), glassTemplate);

            int[] next = new int[sectors.Length];
            foreach (var placement in placements)
            {
                Transform sector = sectors[placement.sector].transform;
                Transform interactiveRoot = sector.Find("Interactive Litter");
                if (interactiveRoot == null)
                {
                    interactiveRoot = new GameObject("Interactive Litter").transform;
                    interactiveRoot.SetParent(sector, false);
                }

                int index = ++next[placement.sector];
                string name = $"Pickup {index:00}";
                Transform node = interactiveRoot.Find(name);
                Mesh mesh = kindMeshes[placement.kind];
                GameObject instance = node == null ? CreateSurface(name, mesh, material, interactiveRoot) : node.gameObject;
                if (node != null && !instance.TryGetComponent<BeachInteractiveLitter>(out _))
                    throw new InvalidOperationException("The generated pickup name is occupied: " + name);
                instance.transform.SetPositionAndRotation(placement.position, placement.rotation);
                instance.transform.localScale = Vector3.one * placement.scale;
                instance.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = instance.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;

                BeachInteractiveLitter litter = instance.GetComponent<BeachInteractiveLitter>();
                if (litter == null)
                    litter = instance.AddComponent<BeachInteractiveLitter>();
                BoxCollider collider = instance.GetComponent<BoxCollider>();
                collider.isTrigger = true;
                collider.center = mesh.bounds.center;
                collider.size = Vector3.Max(mesh.bounds.size + Vector3.one * 0.025f,
                    new Vector3(0.09f, 0.06f, 0.09f));
                litter.Configure(GetRuntimeResource(placement.kind));
            }
        }

        private static Mesh GetInteractiveMesh(string assetPath, Mesh[] storedMeshes,
            string meshName, Mesh source)
        {
            Mesh target = storedMeshes.FirstOrDefault(mesh => mesh.name == meshName);
            if (target != null)
            {
                EditorUtility.CopySerialized(source, target);
                EditorUtility.SetDirty(target);
                return target;
            }

            target = new Mesh { name = meshName };
            EditorUtility.CopySerialized(source, target);
            AssetDatabase.AddObjectToAsset(target, assetPath);
            EditorUtility.SetDirty(target);
            return target;
        }

        private static BeachResource GetRuntimeResource(LitterKind kind)
        {
            switch (kind)
            {
                case LitterKind.GlassBottle:
                    return BeachResource.Glass;
                case LitterKind.Can:
                    return BeachResource.MetalScrap;
                case LitterKind.Cup:
                case LitterKind.Carton:
                    return BeachResource.PaperWaste;
                default:
                    return BeachResource.PlasticWaste;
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
                case LitterKind.GlassBottle:
                case LitterKind.Bottle:
                    bool glass = kind == LitterKind.GlassBottle;
                    var body = glass ? LitterColor.Amber : LitterColor.Turquoise;
                    var trim = glass ? LitterColor.Brown : LitterColor.Blue;
                    AddLitterTube(mesh, 16,
                        new[] {-.17f,-.163f,-.143f,-.126f,-.106f,-.089f,-.077f,.011f,.023f,.057f,.076f,.096f,.141f,.144f,.166f},
                        new[] {.043f,.055f,.055f,.051f,.054f,.054f,.054f,.054f,.054f,.054f,.046f,.022f,.021f,.026f,.026f},
                        new[] {trim,body,body,body,body,trim,LitterColor.Cream,trim,body,body,body,body,trim,
                            glass ? LitterColor.Gold : LitterColor.Red},.055f);
                    Medallion(mesh,.111f,-.034f,.028f,trim);
                    break;
                case LitterKind.Can:
                    AddLitterTube(mesh, 16,
                        new[] { -0.088f, -0.071f, -0.019f, 0.027f, 0.071f, 0.087f },
                        new[] { 0.042f, 0.047f, 0.039f, 0.046f, 0.048f, 0.043f },
                        new[] { LitterColor.Silver, LitterColor.Red, LitterColor.Cream, LitterColor.Red,
                            LitterColor.Silver }, 0.046f, LitterColor.Silver);
                    LitterQuad(mesh, LitterColor.Dark, new Vector3(-0.013f, 0.040f, 0.088f),
                        new Vector3(0.010f, 0.039f, 0.088f), new Vector3(0.015f, 0.057f, 0.088f),
                        new Vector3(-0.013f, 0.061f, 0.088f));
                    AddLitterTube(mesh,16,new[]{-.091f,-.085f},new[]{.044f,.044f},
                        new[]{LitterColor.White},.046f,LitterColor.Silver);
                    Medallion(mesh,.093f,.005f,.023f,LitterColor.Red);
                    break;
                case LitterKind.Cup:
                    AddLitterTube(mesh, 10,
                        new[] { -0.100f, -0.084f, -0.025f, 0.068f, 0.088f, 0.094f },
                        new[] { 0.041f, 0.042f, 0.051f, 0.057f, 0.065f, 0.058f },
                        new[] { LitterColor.Cream, LitterColor.Cream, LitterColor.Brown, LitterColor.Cream,
                            LitterColor.White }, 0.058f, LitterColor.Dark);
                    AddLitterTube(mesh,16,new[]{.094f,.103f,.11f},new[]{.062f,.061f,.05f},
                        new[]{LitterColor.White,LitterColor.Cream},.058f,LitterColor.White);
                    AddLitterTube(mesh,8,new[]{.11f,.141f,.155f,.195f},new[]{.009f,.009f,.009f,.009f},
                        new[]{LitterColor.Red,LitterColor.White,LitterColor.Red},.058f,LitterColor.Dark);
                    Medallion(mesh,.114f,.021f,.029f,LitterColor.Turquoise);
                    break;
                case LitterKind.Carton:
                    AddLitterBox(mesh, new Vector3(-0.062f, 0f, -0.097f), new Vector3(0.062f, 0.09f, 0.071f),
                        LitterColor.Green, LitterColor.Cream);
                    LitterQuad(mesh, LitterColor.Cream, new Vector3(-0.062f, 0.09f, 0.071f),
                        new Vector3(-0.053f, 0.048f, 0.119f), new Vector3(0.063f, 0.050f, 0.119f),
                        new Vector3(0.062f, 0.09f, 0.071f));
                    Medallion(mesh,.092f,.014f,.039f,LitterColor.Green);
                    Medallion(mesh,.092f,-.063f,.018f,LitterColor.Blue);
                    break;
                case LitterKind.Bag:
                    AddLitterSheet(mesh, new Vector2(0.155f, 0.175f), LitterColor.Violet, LitterColor.White);
                    LitterQuad(mesh,LitterColor.Violet,new(-.125f,.028f,.23f),new(-.13f,.028f,.25f),
                        new(.115f,.036f,.247f),new(.11f,.036f,.226f));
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
            Vector3 Point(float u,float v)
            {
                var p = Vector3.Lerp(Vector3.Lerp(a,d,u),Vector3.Lerp(b,c,u),v);
                p.y += size.x*(.32f*Mathf.Sin(u*Mathf.PI)*Mathf.Sin(v*Mathf.PI)
                    + .049f*Mathf.Sin(22*u+5*v)+.033f*Mathf.Cos(15*v-3*u));
                return p;
            }
            for(int j=0;j<8;j++)
            for(int i=0;i<8;i++)
            {
                float u=i/8f,v=j/8f;
                var color=j==1 || j==6 ? stripe : i>=3 && i<=4 && j>=3 && j<=4 ? LitterColor.White : body;
                LitterQuad(mesh,color,Point(u,v),Point(u,v+.125f),Point(u+.125f,v+.125f),Point(u+.125f,v));
            }
        }

        private static void Medallion(FacetedMesh mesh,float y,float z,float radius,LitterColor rim)
        {
            Vector3 c=new Vector3(0,y,z);
            for(int i=0;i<12;i++)
            {
                Vector3 a=Direction(i*Mathf.PI/6)*radius,b=Direction((i+1)*Mathf.PI/6)*radius;
                LitterQuad(mesh,rim,c+a,c+a*.73f,c+b*.73f,c+b);
                LitterTriangle(mesh,i%2==0?LitterColor.Gold:LitterColor.White,c,c+b*.73f,c+a*.73f);
            }
        }

        private static void AddLitterTray(FacetedMesh mesh)
        {
            const int count = 24;
            var rim = new Vector3[count];
            var bottom = new Vector3[count];
            for (int i=0;i<count;i++)
            {
                float a = -(i/6*90+i%6*18)*Mathf.Deg2Rad;
                float x=i<6 || i>=18 ? .115f : -.115f;
                float z=i<12 ? -.067f : .067f;
                rim[i]=new Vector3(x+.026f*Mathf.Cos(a),.039f,z+.026f*Mathf.Sin(a));
                bottom[i]=Vector3.Scale(rim[i],new Vector3(.82f,.16f,.74f));
            }
            for(int i=0;i<count;i++)
            {
                int j=(i+1)%count;
                LitterTriangle(mesh,LitterColor.Cream,Vector3.up*.006f,bottom[i],bottom[j]);
                LitterQuad(mesh,LitterColor.White,rim[i],rim[j],bottom[j],bottom[i]);
                LitterQuad(mesh,LitterColor.Turquoise,rim[j],rim[i],bottom[i]-Vector3.up*.004f,bottom[j]-Vector3.up*.004f);
            }
            for(int i=-1;i<=1;i++)
                AddLitterBox(mesh,new(-.088f,.006f,i*.03f-.004f),new(.088f,.013f,i*.03f+.004f),
                    LitterColor.Cream,LitterColor.White);
        }

        private static void AddLitterCap(FacetedMesh mesh)
        {
            Medallion(mesh,.030f,0,.033f,LitterColor.White);
            const int sides = 24;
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
