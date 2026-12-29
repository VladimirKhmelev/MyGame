using System.Collections.Generic;
using UnityEngine;

namespace BeachPrototype
{
    // One palette and a single mesh per independently animated section.
    internal sealed class BeachHomestead : System.IDisposable
    {
        private const int Post=0, Timber=1, Pine=2, Cream=3, Sea=4, Blue=5, Tile=6, Coral=7,
            Glass=8, Leaf=9, Lime=10, Earth=11, Gold=12, Shade=13;
        private readonly Texture2D palette;
        private readonly Material material;
        private readonly MeshCollider sand;
        private readonly List<Mesh> meshes = new();
        private readonly List<Vector3> vertices = new();
        private readonly List<int> indices = new();
        private readonly List<Vector2> uv = new();
        private readonly Vector3[] cube;
        private readonly int[] triangles;
        internal readonly Transform Root = new GameObject("Coconut Cove").transform;

        internal BeachHomestead(MeshCollider surface)
        {
            sand = surface;
            var source = GameObject.CreatePrimitive(PrimitiveType.Cube);
            source.SetActive(false);
            Mesh mesh = source.GetComponent<MeshFilter>().sharedMesh;
            cube = mesh.vertices;
            triangles = mesh.triangles;
            Object.Destroy(source);
            Color32[] colors = {
                new(100,55,39,255), new(162,91,51,255), new(224,154,86,255), new(255,230,174,255),
                new(33,155,146,255), new(21,83,92,255), new(182,66,42,255), new(248,115,66,255),
                new(107,207,225,255), new(48,137,68,255), new(163,205,61,255), new(82,48,35,255),
                new(255,188,42,255), new(33,47,51,255)
            };
            palette = new Texture2D(colors.Length, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            palette.SetPixels32(colors);
            palette.Apply(false, true);
            material = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
            material.SetTexture("_BaseMap", palette);
            material.SetColor("_SpecColor", Color.black);
        }

        internal Vector3 Ground(float x, float z)
        {
            if (!sand.Raycast(new Ray(new Vector3(x, 15, z), Vector3.down), out var hit, 30))
                throw new System.InvalidOperationException("Site outside beach mesh");
            return hit.point;
        }

        private void Box(int color, float x, float y, float z, float w, float h, float d,
            float roll = 0, float yaw = 0, float pitch = 0)
        {
            Matrix4x4 matrix = Matrix4x4.TRS(new Vector3(x,y,z), Quaternion.Euler(pitch,yaw,roll), new Vector3(w,h,d));
            int start = vertices.Count;
            foreach (Vector3 v in cube)
            {
                vertices.Add(matrix.MultiplyPoint3x4(v));
                uv.Add(new Vector2((color + .5f) / palette.width, .5f));
            }
            foreach (int i in triangles) indices.Add(start + i);
        }

        private Transform Bake(string name, Vector3 position, bool active = true)
        {
            var mesh = new Mesh { name = name };
            meshes.Add(mesh);
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            vertices.Clear();
            indices.Clear();
            uv.Clear();
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            g.transform.SetParent(Root, false);
            g.transform.position = position;
            g.GetComponent<MeshFilter>().sharedMesh = mesh;
            g.GetComponent<MeshRenderer>().sharedMaterial = material;
            g.SetActive(active);
            return g.transform;
        }

        private static void Solid(Transform parent, Vector3 center, Vector3 size)
        {
            var collider = parent.gameObject.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
        }

        internal void Paths()
        {
            // Sink each sleeper along the local slope. The existing sand handles walking.
            void Walk(Vector2 a, Vector2 b, int steps, float width)
            {
                Vector2 dir = (b-a).normalized;
                float angle = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                for (int i=0; i<steps; i++)
                {
                    Vector2 p = Vector2.Lerp(a,b,(i+.5f)/steps);
                    float slope = Ground(p.x+dir.x*.15f,p.y+dir.y*.15f).y - Ground(p.x-dir.x*.15f,p.y-dir.y*.15f).y;
                    Vector2 edge = new Vector2(dir.y,-dir.x) * (width*.5f);
                    float cross = Ground(p.x+edge.x,p.y+edge.y).y - Ground(p.x-edge.x,p.y-edge.y).y;
                    Box(i%4==0 ? Timber : Pine,p.x,Ground(p.x,p.y).y-.037f,p.y,
                        width+.085f*Mathf.Cos(i*4),.18f,.265f,Mathf.Atan(cross/width)*Mathf.Rad2Deg,
                        angle+Mathf.Sin(i*2)*4,-Mathf.Atan(slope/.3f)*Mathf.Rad2Deg);
                }
            }
            Walk(new(7.7f,-19.9f),new(6.6f,-14),17,1.12f);
            Walk(new(6.6f,-14),new(7,-8.25f),16,1.16f);
            Walk(new(6.55f,-14),new(4.5f,-14),6,.81f);
            Walk(new(7.45f,-11.6f),new(10.6f,-11.65f),9,.81f);
            foreach (var p in new[]{Ground(6.65f,-19.5f),Ground(7.62f,-14.5f),Ground(6,-10),Ground(8.7f,-11)})
            {
                Box(Post,p.x,p.y+.41f,p.z,.115f,1,.115f);
                Box(Cream,p.x,p.y+.78f,p.z,.145f,.09f,.145f);
                Box(Sea,p.x,p.y+.97f,p.z,.37f,.25f,.07f);
                Box(Gold,p.x,p.y+.98f,p.z-.045f,.09f,.09f,.02f,45);
            }
            Bake("Driftwood walk",Vector3.zero);
        }

        internal Transform[] Cottage(Vector3 origin)
        {
            Box(Post,0,-.8f,0,4.52f,1.56f,3.54f);
            Box(Timber,0,1.24f,0,4.48f,2.52f,3.46f);
            for (int i=0;i<14;i++)
                Box(i%3==0 ? Pine : Cream,0,.09f+i*.18f,0,4.54f,.17f,3.51f);
            for (int i=0;i<18;i++)
                Box(i%3==0 ? Timber : Pine,0,-.08f,-1.7f-i*.082f,5.04f,.16f,.079f);
            Box(Post,0,-.79f,-2.36f,4.98f,1.29f,1.44f);
            Transform cabin = Bake("Cove cottage",origin);
            Solid(cabin,new(0,.5f,0),new(4.54f,4,3.55f));
            Solid(cabin,new(0,-.75f,-2.4f),new(5,1.5f,1.5f));
            for (int i=0;i<6;i++)
            {
                float y = -.18f*(i+1), z = -3.27f-i*.28f;
                Box(Timber,0,y-.45f,z,1.86f,.86f,.29f);
                Box(Pine,0,y-.04f,z,1.94f,.08f,.30f);
                Solid(cabin,new(0,y-.45f,z),new(1.94f,.9f,.28f));
            }
            Box(Blue,0,1,-1.8f,1.08f,2.1f,.14f);
            for (int j=-2;j<=2;j++) Box(Sea,j*.18f,.98f,-1.88f,.17f,1.94f,.05f);
            Box(Gold,.32f,1,-1.95f,.095f,.095f,.1f);
            for (int j=0;j<12;j++)
                Box(Sea,0,2.52f+j*.106f,0,4.58f-j*.381f,.11f,3.48f);
            Box(Cream,0,2.95f,-1.77f,.56f,.56f,.09f,45);
            Box(Blue,0,2.95f,-1.83f,.34f,.34f,.06f,45);
            foreach (int s in new[]{-1,1})
            {
                float x=s*1.41f;
                Box(Blue,x,1.37f,-1.8f,1.15f,1.19f,.12f);
                Box(Shade,x,1.37f,-1.88f,.97f,.99f,.06f);
                Box(Sea,x,.77f,-1.91f,1.28f,.1f,.28f);
                foreach(int k in new[]{-1,1}) Box(Post,s*2.24f,1.22f,k*1.74f,.17f,2.61f,.17f);
                for(int j=0;j<9;j++)
                    Box(j%3==0 ? Tile : Coral,s*(.16f+j*.3f),3.84f-j*.174f,0,.39f,.17f,4.37f,-s*30);
                Box(Cream,s*1.35f,3.10f,-2.2f,3.17f,.17f,.15f,-s*30);
            }
            Box(Tile,0,3.99f,0,.3f,.23f,4.56f);
            Bake("Gables and shutters",origin);
            foreach(int s in new[]{-1,1})
            {
                Box(Sea,s*2.28f,1.12f,-2.96f,.15f,2.32f,.15f);
                Box(Cream,s*2.28f,.9f,-2.96f,.18f,.13f,.18f);
                Box(Pine,s*1.7f,.86f,-2.96f,1.33f,.1f,.13f);
                for(int j=0;j<5;j++) Box(Sea,s*(1.1f+.24f*j),.42f,-2.96f,.075f,.84f,.075f);
            }
            for(int j=-7;j<=7;j++)
            {
                int color = j%2==0 ? Sea : Cream;
                Box(color,j*.345f,2.33f,-2.55f,.346f,.085f,1.71f,pitch:-12);
                Box(color,j*.345f,2.08f,-3.38f,.346f,.18f,.08f);
            }
            Transform porch=Bake("Striped veranda",origin,false);
            foreach(int s in new[]{-1,1})
            {
                Solid(porch,new(s*1.73f,.45f,-2.96f),new(1.35f,.9f,.17f));
                float x=s*1.41f;
                Box(Glass,x,1.37f,-1.93f,.96f,.98f,.055f);
                Box(Cream,x,1.37f,-1.97f,.056f,1,.05f);
                Box(Cream,x,1.37f,-1.97f,1,.056f,.05f);
                Box(Cream,x-.26f,1.6f,-1.966f,.047f,.34f,.02f,-34);
                Box(Post,x,.7f,-2,1.15f,.2f,.25f);
                for(int j=-2;j<=2;j++)
                {
                    Box(Leaf,x+j*.19f,.84f,-2,.14f,.22f,.13f,j*14);
                    Box(j%2==0? Coral:Gold,x+j*.19f,.97f,-2,.13f,.12f,.13f,45);
                }
            }
            return new[]{porch,Bake("Seaglass windows",origin,false)};
        }

        internal Transform[] Garden(Vector3 origin)
        {
            Box(Earth,0,.01f,0,2.52f,.47f,1.56f);
            foreach(int s in new[]{-1,1})
            {
                Box(Timber,0,.09f,s*.79f,2.65f,.4f,.09f);
                Box(Pine,0,.29f,s*.79f,2.68f,.06f,.12f);
                Box(Timber,s*1.29f,.09f,0,.1f,.4f,1.6f);
            }
            Transform bed = Bake("Raised bed",origin);
            Solid(bed,new(0,.1f,0),new(2.66f,.45f,1.67f));
            for(int j=-2;j<=2;j++)
            for(int i=-1;i<=1;i++)
            {
                float x=j*.48f,z=i*.46f;
                for(int k=0;k<5;k++)
                {
                    float a=1.257f*k+j;
                    Box(k%2==0?Leaf:Lime,x+.11f*Mathf.Sin(a),.395f,z+.11f*Mathf.Cos(a),
                        .132f,.39f,.08f,0,a*Mathf.Rad2Deg,46);
                }
            }
            Transform sprouts=Bake("Seedlings",origin,false);
            for(int i=-2;i<=2;i++)
            {
                Box(Pine,i*.49f,.87f,.52f,.05f,1.32f,.05f);
                for(int j=0;j<4;j++)
                {
                    float x=i*.49f+(j%2==0?.08f:-.08f);
                    Box(Leaf,x,.69f+.19f*j,.49f,.29f,.13f,.16f,j*32);
                    Box(j%3==0?Gold:Coral,x,.62f+.19f*j,.4f,.15f,.16f,.14f,j*48);
                }
            }
            Box(Timber,0,1.46f,.52f,2.36f,.076f,.07f);
            return new[]{sprouts,Bake("Tomato trellis",origin,false)};
        }

        internal Transform Parasol(Vector3 origin)
        {
            Box(Post,1.22f,1.14f,.22f,.085f,2.65f,.085f);
            Vector3 apex = new Vector3(1.22f,2.55f,.22f);
            Vector3 Rim(int i)
            {
                float a=i*Mathf.PI/6;
                return apex + new Vector3(1.27f*Mathf.Sin(a),-.46f,1.27f*Mathf.Cos(a));
            }
            void Panel(Vector3 a, Vector3 b, Vector3 c, int color)
            {
                int start = vertices.Count;
                for(int face=0; face<2; face++)
                {
                    vertices.Add(a);
                    vertices.Add(face==0 ? b : c);
                    vertices.Add(face==0 ? c : b);
                }
                for(int j=0;j<6;j++)
                {
                    indices.Add(start+j);
                    uv.Add(new Vector2((color+.5f)/palette.width,.5f));
                }
            }
            for(int i=0;i<12;i++)
            {
                var a=Rim(i);
                var b=Rim((i+1)%12);
                int color=i%2==0?Coral:Cream;
                Panel(apex,a,b,color);
                Panel(a,b,(a+b)*.5f-Vector3.up*.13f,color);
            }
            Box(Gold,1.22f,2.57f,.22f,.15f,.16f,.15f);
            return Bake("Sunshade",origin,false);
        }

        internal Transform Stakes(Vector3 origin)
        {
            foreach(int s in new[]{-1,1})
            {
                Box(Timber,s*.91f,.17f,0,.09f,.64f,.09f);
                Box(Sea,s*.91f,.42f,0,.12f,.1f,.12f);
            }
            Box(Cream,0,.36f,0,1.86f,.03f,.03f);
            Box(Sea,0,.37f,0,.47f,.29f,.06f);
            Box(Gold,0,.37f,-.04f,.19f,.05f,.02f);
            Box(Gold,0,.37f,-.04f,.05f,.19f,.02f);
            return Bake("Bench site",origin);
        }

        public void Dispose()
        {
            if (Root) Object.Destroy(Root.gameObject);
            foreach (var mesh in meshes) Object.Destroy(mesh);
            Object.Destroy(palette);
            Object.Destroy(material);
        }
    }
}
