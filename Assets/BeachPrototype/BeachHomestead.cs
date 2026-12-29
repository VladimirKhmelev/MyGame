using System.Collections.Generic;
using UnityEngine;

namespace BeachPrototype
{
    // One palette and a single mesh per independently animated section.
    internal sealed class BeachHomestead : System.IDisposable
    {
        private const int Post=0, Timber=1, Pine=2, Cream=3, Sea=4, Blue=5, Tile=6, Coral=7,
            Glass=8, Leaf=9, Lime=10, Earth=11, Gold=12, Shade=13, Gray=14, Moss=15, Rock=16,
            Skin=17, Linen=18;
        private const int TileSize = 64;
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
                new(92,54,38,255), new(153,101,64,255), new(207,151,94,255), new(241,209,152,255),
                new(67,145,128,255), new(27,78,78,255), new(139,62,46,255), new(215,103,63,255),
                new(107,207,225,255), new(48,137,68,255), new(163,205,61,255), new(82,48,35,255),
                new(255,188,42,255), new(33,47,51,255), new(126,113,91,255), new(102,116,54,255),
                new(157,157,150,255), new(204,133,91,255), new(244,239,210,255)
            };
            palette = new Texture2D(colors.Length*TileSize, TileSize, TextureFormat.RGBA32, false);
            var pixels = new Color32[palette.width*TileSize];
            for(int y=0;y<TileSize;y++)
            for(int x=0;x<palette.width;x++)
            {
                int id = x/TileSize;
                float grain = Mathf.PerlinNoise(x*.064f, y*.7f + Mathf.Sin(x*.15f)*.48f);
                float strength = id<=Cream || id==Gray ? .34f : .10f;
                Color c = (Color)colors[id] * (1f + strength*(grain-.5f));
                c.a = 1;
                pixels[y*palette.width+x] = c;
            }
            palette.SetPixels32(pixels);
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
                float u = h>w ? v.y : v.x;
                float t = d>h && h<=w ? v.z : h>w ? v.x : v.y;
                uv.Add(new Vector2((color + .5f + .92f*u)*TileSize / palette.width, .5f+.92f*t));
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

        internal void ScatterStones()
        {
            // Share a faceted pebble mesh, but keep one pickup trigger per stone.
            Vector3 top = new Vector3(.026f,.16f,-.015f);
            Vector3 Ring(int i, bool upper)
            {
                float a = i * Mathf.PI/4;
                float r = upper ? .74f : 1f;
                return new Vector3(Mathf.Cos(a)*.19f*r, upper ? .108f : -.035f, Mathf.Sin(a)*.14f*r);
            }
            void Face(Vector3 a,Vector3 b,Vector3 c,int color)
            {
                int start=vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                for(int j=0;j<3;j++)
                {
                    indices.Add(start+j);
                    uv.Add(new Vector2((color+.5f)*TileSize/palette.width,.5f));
                }
            }
            for(int i=0;i<8;i++)
            {
                int j=(i+1)%8;
                Face(top,Ring(j,true),Ring(i,true),Rock);
                Face(Ring(i,false),Ring(i,true),Ring(j,true),Rock);
                Face(Ring(i,false),Ring(j,true),Ring(j,false),Rock);
                Face(Vector3.down*.065f,Ring(i,false),Ring(j,false),Gray);
            }
            var stone = Bake("Beach stone",Vector3.zero);
            var trigger = stone.gameObject.AddComponent<BoxCollider>();
            trigger.center = Vector3.up*.067f;
            trigger.size = new Vector3(.41f,.21f,.31f);
            trigger.isTrigger = true;
            stone.gameObject.AddComponent<BeachInteractiveLitter>().Configure(BeachResource.Stone);
            int n=0;
            foreach(var center in new[]{new Vector2(9,-20),new Vector2(5,-19),new Vector2(13,-18),
                new Vector2(17,-15),new Vector2(-1,-19),new Vector2(-10,-18)})
            for(int j=0;j<3;j++)
            {
                var item = n==0 ? stone : Object.Instantiate(stone,Root);
                Vector3 p = Ground(center.x+(j-1)*.84f,center.y+Mathf.Sin(n*4f)*.55f);
                item.SetPositionAndRotation(p, Quaternion.Euler(0,n*137,0));
                item.localScale=Vector3.one*(1.15f+.17f*Mathf.Cos(n));
                n++;
            }
        }

        private void Weeds(float x,float y,float z,int seed)
        {
            for(int i=0;i<8;i++)
            {
                float a=seed+i*2.4f;
                Box(i%3==0?Leaf:Moss,x+.16f*Mathf.Sin(a),y+.14f,z+.16f*Mathf.Cos(a),
                    .105f,.45f+.16f*Mathf.Sin(a),.045f,0,a*Mathf.Rad2Deg,32+i*4);
            }
        }

        internal Transform TradingPost()
        {
            Vector3 origin = Ground(10.65f,-17.35f);
            Box(Post,0,-.17f,0,2.52f,.62f,1.58f);
            for(int j=0;j<5;j++)
                Box(j%2==0?Timber:Post,0,.09f-j*.128f,-.814f,2.56f,.117f,.07f);
            for(int i=-5;i<=5;i++)
                Box(i%2==0?Pine:Timber,i*.23f,.16f,0,.224f,.1f,1.63f);
            Box(Blue,0,.61f,-.5f,2.34f,.83f,.5f);
            for(int i=-6;i<=6;i++)
                Box(Sea,i*.176f,.6f,-.76f,.164f,.72f,.06f);
            Box(Pine,0,1.04f,-.5f,2.57f,.115f,.72f);
            Box(Timber,0,.28f,-.8f,2.4f,.12f,.1f);
            // Two opposing arrows on the counter.
            foreach(int s in new[]{-1,1})
            {
                Box(Linen,0,.62f+s*.084f,-.807f,.66f,.055f,.036f);
                for(int j=-1;j<=1;j+=2)
                    Box(Linen,s*.28f,.62f+s*.084f+j*.044f,-.81f,.15f,.052f,.04f,-s*j*40);
                Box(Post,s*1.14f,1.37f,0,.12f,2.5f,.14f);
                Box(Post,s*1.14f,-.14f,-.82f,.13f,.72f,.13f);
                Box(Gold,s*1.14f,1.28f,0,.145f,.12f,.16f);
                Box(Timber,s*1.14f,2.48f,0,.14f,.12f,1.96f,pitch:-10);
                Box(Post,s*1.04f,2.22f,-.79f,.025f,.42f,.025f);
                Box(Gold,s*1.04f,2.02f,-.79f,.17f,.23f,.17f,0,45);
                Box(Tile,s*1.04f,2.16f,-.79f,.21f,.065f,.21f,0,45);
            }
            for(int i=-5;i<=5;i++)
            {
                int col=i%2==0?Coral:Linen;
                Box(col,i*.273f,2.57f,0,.274f,.095f,2.17f,pitch:-10);
                Box(col,i*.273f,2.29f,-1.05f,.274f,.2f,.07f);
            }
            // Salvaged bottles and spools.
            for(int j=0;j<3;j++)
            {
                float x=-1.01f+j*.16f;
                int col=j==1?Glass:Blue;
                Box(col,x,1.23f,-.53f,.122f,.275f,.12f);
                Box(col,x,1.4f,-.53f,.062f,.1f,.062f);
                Box(Cream,x,1.22f,-.54f,.128f,.075f,.13f);
                Box(Timber,.83f,1.132f+j*.105f,-.5f,.37f,.03f,.32f);
                Box(Gold,.83f,1.18f+j*.105f,-.5f,.31f,.078f,.25f);
            }
            // A bearded sailor leaning on the worktop.
            Box(Blue,0,.69f,.22f,.45f,.94f,.32f);
            Box(Sea,0,1.24f,.1f,.56f,.6f,.37f);
            Box(Linen,0,1.37f,-.099f,.19f,.32f,.03f);
            Box(Coral,0,1.54f,.05f,.45f,.084f,.41f);
            Box(Skin,0,1.784f,.04f,.425f,.435f,.404f);
            Box(Post,0,1.934f,.064f,.46f,.15f,.44f);
            Box(Post,0,1.612f,-.088f,.425f,.16f,.246f);
            Box(Skin,0,1.758f,-.185f,.083f,.073f,.083f);
            foreach(int s in new[]{-1,1})
            {
                Box(Sea,s*.326f,1.36f,.023f,.18f,.33f,.24f,s*18);
                Box(Skin,s*.37f,1.19f,-.185f,.15f,.146f,.45f,pitch:9);
                Box(Skin,s*.357f,1.158f,-.45f,.163f,.12f,.18f);
                Box(Skin,s*.22f,1.78f,.035f,.055f,.1f,.085f);
                Box(Shade,s*.095f,1.816f,-.169f,.039f,.055f,.018f);
                Box(Post,s*.09f,1.872f,-.171f,.095f,.023f,.022f,-s*6);
                Box(Cream,s*.032f,1.649f,-.217f,.068f,.014f,.012f,s*12);
                Box(Post,s*.069f,1.706f,-.205f,.15f,.046f,.044f,-s*12);
            }
            Box(Blue,0,1.982f,-.044f,.53f,.055f,.6f);
            Box(Linen,0,2.052f,.017f,.477f,.112f,.445f);
            Box(Gold,0,2.052f,-.215f,.065f,.065f,.02f,45);
            var stall = Bake("Shore trader",origin);
            stall.rotation = Quaternion.Euler(0,49,0);
            Solid(stall,new Vector3(0,.35f,0),new Vector3(2.56f,1.48f,1.61f));
            Solid(stall,new Vector3(0,1.56f,.04f),new Vector3(.84f,1.04f,.56f));
            return stall;
        }

        internal Transform Ruin(Vector3 origin)
        {
            // Broken sill, partial walls, rafters and a collapsed left roof.
            for(int row=0;row<4;row++)
            for(int j=-3;j<=3;j++)
                Box((j+row)%3==0?Rock:Gray,j*.68f,-.16f-row*.33f,0,.66f,.32f,3.8f,j*1.3f);
            for(int i=-5;i<=5;i++)
            {
                Box(Gray,i*.43f,.03f,-.42f,.413f,.13f,4.65f+i*.077f,0,i%3);
                Box(Post,i*.43f,.62f,1.66f,.41f,1.32f,.11f,i*1.1f);
            }
            foreach(int s in new[]{-1,1})
            {
                Box(Post,s*2.12f,1.16f,1.64f,.19f,2.48f,.19f,4*s);
                Box(Gray,s*2.1f,1f,-1.58f,.18f,s<0?2.45f:1.75f,.2f,7*s);
                for(int i=0;i<7;i++)
                    Box(i%2==0?Gray:Timber,s*2.13f,.19f+i*.21f,.2f,.15f,.19f,3.22f,0,0,i%3);
                for(int i=0;i<4;i++)
                    Box(Gray,s*1.4f,.22f+i*.2f,-1.56f,1.44f,.175f,.12f,i*s*4);
                Box(Post,s*1.12f,2.84f,1.68f,2.91f,.16f,.2f,-s*31);
                Box(Gray,s*1.63f,.25f,-2.16f,1.73f,.13f,.37f,s*18,s*24);
                Box(Post,s*2.12f,-.59f,-2.53f,.21f,1.36f,.25f);
                Weeds(s*1.85f,.1f,-2.18f,s);
                Weeds(s*1.36f,-.99f,-3.22f,s+7);
            }
            Box(Post,-1.08f,2.57f,-1.59f,2.84f,.22f,.19f,23);
            Box(Post,.67f,1.42f,-1.55f,.21f,3.47f,.2f,25);
            Box(Post,.03f,3.21f,.05f,.19f,.17f,3.84f,0,0,-8);
            for(int i=0;i<7;i++)
                Box(i%2==0?Tile:Gray,-2.27f+i*.29f,2.32f+i*.154f,.44f,.34f,.13f,
                    i%3==0?2.37f:3.58f,28,0,-7);
            for(int i=0;i<5;i++)
                Box(Gray,.28f*i-.53f,-.5f,-3.37f,.24f,.11f,2.24f,0,i*5-9,-31);
            for(int i=0;i<13;i++)
            {
                float x=(i%2==0?1:-1)*(1.12f+.25f*(i%5));
                Box(i%3==0?Rock:Gray,x,-.97f,-3.36f-.43f*Mathf.Sin(i*2),.49f,.31f,.42f,i*19,i*37);
            }
            Box(Sea,-1.26f,.76f,-1.91f,.68f,1.33f,.08f,-24,0,-12);
            Box(Tile,.98f,.54f,-2.11f,1.56f,.09f,.76f,-23,14);
            Transform ruin=Bake("Storm ruins",origin);
            Solid(ruin,new(0,.35f,-.38f),new(4.62f,3.6f,4.58f));
            return ruin;
        }

        internal Transform Paths(bool broken)
        {
            // Sink each sleeper along the local slope. The existing sand handles walking.
            void Walk(Vector2 a, Vector2 b, int steps, float width)
            {
                Vector2 dir = (b-a).normalized;
                float angle = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                for (int i=0; i<steps; i++)
                {
                    if (broken && i%4==1) continue;
                    Vector2 p = Vector2.Lerp(a,b,(i+.5f)/steps);
                    float slope = Ground(p.x+dir.x*.15f,p.y+dir.y*.15f).y - Ground(p.x-dir.x*.15f,p.y-dir.y*.15f).y;
                    Vector2 edge = new Vector2(dir.y,-dir.x) * (width*.5f);
                    float cross = Ground(p.x+edge.x,p.y+edge.y).y - Ground(p.x-edge.x,p.y-edge.y).y;
                    Box(broken ? Gray : i%4==0 ? Timber : Pine,p.x,Ground(p.x,p.y).y-.037f,p.y,
                        width+(broken?.32f:.085f)*Mathf.Cos(i*4),.18f,.265f,Mathf.Atan(cross/width)*Mathf.Rad2Deg,
                        angle+Mathf.Sin(i*2)*(broken?22:4),-Mathf.Atan(slope/.3f)*Mathf.Rad2Deg);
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
            return Bake(broken?"Broken walk":"Driftwood walk",Vector3.zero,broken);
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
            foreach(int side in new[]{-1,1})
            {
                for(int j=0;j<7;j++)
                    Box(j%2==0?Rock:Gray,side*1.74f,-.27f-j*.16f,-3.09f,1.42f,.15f,.12f);
                for(int j=0;j<3;j++)
                    Box(Post,side*1.63f,.38f+j*.14f,-1.81f,1.12f,.038f,.04f);
                Box(Post,side*.62f,1.1f,-1.87f,.1f,2.2f,.14f);
                Box(Timber,side*1.85f,.2f,-2.61f,.48f,.4f,.48f);
                Weeds(side*1.85f,.45f,-2.61f,side);
                Box(Gold,side*1.85f,.79f,-2.6f,.17f,.17f,.17f,40);
            }
            Box(Post,0,2.18f,-1.87f,1.4f,.13f,.14f);
            Bake("Gables and shutters",origin).SetParent(cabin,true);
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
            // A sagging line of brass lanterns and planted borders appear with the windows.
            for(int j=-7;j<=7;j++)
            {
                float x=j*.31f;
                float y=2.74f+.086f*x*x;
                Box(Post,x,y,-2.28f,.33f,.027f,.026f,Mathf.Atan(.172f*x)*Mathf.Rad2Deg);
                if(j%2==0)
                {
                    Box(Post,x,y-.075f,-2.28f,.022f,.16f,.022f);
                    Box(Gold,x,y-.2f,-2.28f,.143f,.17f,.143f,0,45);
                    Box(Tile,x,y-.115f,-2.28f,.18f,.05f,.18f,0,45);
                }
            }
            foreach(int s in new[]{-1,1})
            {
                for(int i=0;i<7;i++)
                {
                    float xf=s*(1.16f+.28f*i);
                    float zf=-3.68f+.11f*Mathf.Cos(i*2);
                    float yf=Ground(origin.x+xf,origin.z+zf).y-origin.y;
                    Box(i%3==0?Gray:Rock,xf,yf+.05f,zf-.29f,.30f,.22f,.33f,8*i,14*i);
                    Weeds(xf,yf+.04f,zf,i);
                    for(int j=0;j<3;j++)
                    {
                        float yb=yf+.42f+.18f*Mathf.Sin(i+j*3);
                        Box(Leaf,xf+j*.07f,(yb+yf)/2,zf+j*.14f,.041f,yb-yf,.041f);
                        Box(j==0?Gold:Coral,xf+j*.07f,yb,zf+j*.14f,.157f,.135f,.15f,i*32,42);
                    }
                }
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
            cabin.gameObject.SetActive(false);
            return new[]{cabin,porch,Bake("Seaglass windows",origin,false)};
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
            Transform trellis=Bake("Tomato trellis",origin,false);
            for(int i=-3;i<=3;i++) Weeds(i*.32f,.22f,.33f*Mathf.Cos(i*4),i);
            Box(Gray,.28f,.45f,-.23f,1.9f,.12f,.26f,8,19);
            Box(Gray,-.42f,.43f,.12f,1.4f,.11f,.22f,-11,-31);
            return new[]{sprouts,trellis,Bake("Overgrown bed",origin)};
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
                    uv.Add(new Vector2((color+.5f)*TileSize/palette.width,.5f));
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
            Box(Gray,-.48f,.29f,0,1.07f,.09f,.39f,-12);
            Box(Gray,.52f,.22f,0,.93f,.09f,.38f,19);
            Weeds(.3f,0,.1f,11);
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
