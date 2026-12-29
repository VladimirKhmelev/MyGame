using System.Collections.Generic;
using UnityEngine;

namespace BeachPrototype
{
    // One palette and a single mesh per independently animated section.
    internal sealed partial class BeachHomestead : System.IDisposable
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
                new(157,157,150,255), new(238,163,111,255), new(255,244,215,255),
                new(67,36,32,255), new(173,76,45,255), new(255,127,99,255), new(255,69,101,255),
                new(255,163,175,255), new(23,92,67,255), new(240,55,33,255), new(255,216,83,255)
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
            Oval(Rock,0,.033f,0,.19f,.123f,.143f,8,0,-6,9,6);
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
            Foliage(new Vector3(x,y,z),.51f,seed);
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
                Lantern(s*1.04f,2.02f,-.79f,.105f);
            }
            for(int i=-5;i<=5;i++)
            {
                int col=i%2==0?Coral:Linen;
                Box(col,i*.273f,2.57f,0,.274f,.095f,2.17f,pitch:-10);
                Box(col,i*.273f,2.32f,-1.05f,.274f,.15f,.07f);
                Oval(col,i*.273f,2.25f,-1.05f,.139f,.096f,.036f);
            }
            MarketGoods();
            Sailor();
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
            Walk(new(6f,-14),new(4.5f,-14),4,.81f);
            Walk(new(7.45f,-11.6f),new(10.6f,-11.65f),9,.81f);
            foreach (var p in new[]{Ground(6.65f,-19.5f),Ground(7.62f,-14.5f),Ground(6,-10),Ground(8.7f,-11)})
            {
                Box(Post,p.x,p.y+.41f,p.z,.115f,1,.115f);
                Box(Cream,p.x,p.y+.78f,p.z,.145f,.09f,.145f);
                Turn(Blue,p.x,p.y+.89f,p.z,(0,.07f),(.045f,.128f),(.05f,0));
                Lantern(p.x,p.y+1.06f,p.z,.103f);
                Turn(Blue,p.x,p.y+1.18f,p.z,(0,.14f),(.065f,.052f),(.07f,0));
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
            Oval(Gold,.32f,1,-1.95f,.068f,.068f,.065f);
            Oval(Blue,0,1.55f,-1.918f,.26f,.26f,.033f,sides:18);
            Oval(Cream,0,1.55f,-1.935f,.224f,.224f,.033f,sides:18);
            Oval(Glass,0,1.55f,-1.95f,.177f,.177f,.036f,sides:18);
            Oval(Linen,-.057f,1.61f,-1.985f,.025f,.073f,.006f,-35);
            for (int j=0;j<12;j++)
                Box(Sea,0,2.52f+j*.106f,0,4.58f-j*.381f,.11f,3.48f);
            Oval(Cream,0,2.95f,-1.77f,.33f,.33f,.075f,sides:18);
            Oval(Blue,0,2.95f,-1.83f,.26f,.26f,.065f,sides:18);
            for(int i=0;i<8;i++)
                Oval(Gold,0,2.95f,-1.9f,.024f,i%2==0?.21f:.14f,.011f,i*45);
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
                Turn(Tile,side*1.85f,0,-2.61f,(0,.158f),(.38f,.243f),(.39f,0));
                Turn(Coral,side*1.85f,.34f,-2.61f,(0,.254f),(.08f,.254f),(.082f,.208f));
                Foliage(new Vector3(side*1.85f,.4f,-2.61f),.44f,side);
                Bloom(new Vector3(side*1.85f,.77f,-2.65f),.159f,side+2);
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
                Box(color,j*.345f,2.11f,-3.38f,.346f,.12f,.08f);
                Oval(color,j*.345f,2.055f,-3.38f,.176f,.117f,.041f);
            }
            Transform porch=Bake("Striped veranda",origin,false);
            // A sagging line of brass lanterns and planted borders appear with the windows.
            for(int j=-7;j<=7;j++)
            {
                float x=j*.31f;
                float y=2.74f+.086f*x*x;
                Box(Post,x,y,-2.28f,.33f,.027f,.026f,Mathf.Atan(.172f*x)*Mathf.Rad2Deg);
                if (Mathf.Abs(j)==7)
                {
                    Box(Post,x,2.77f,-2.28f,.059f,.83f,.059f);
                    Oval(Gold,x,3.185f,-2.28f,.06f,.06f,.06f);
                }
                if(j%2==0)
                {
                    Box(Post,x,y-.075f,-2.28f,.022f,.16f,.022f);
                    Lantern(x,y-.22f,-2.28f,.096f);
                }
            }
            foreach(int s in new[]{-1,1})
            {
                for(int i=0;i<7;i++)
                {
                    float xf=s*(1.16f+.28f*i);
                    float zf=-3.68f+.11f*Mathf.Cos(i*2);
                    float yf=Ground(origin.x+xf,origin.z+zf).y-origin.y;
                    Oval(i%3==0?Gray:Rock,xf,yf+.03f,zf-.29f,.185f,.134f,.17f,8*i,14*i);
                    Foliage(new Vector3(xf,yf,zf),.45f,i);
                    for(int j=0;j<3;j++)
                    {
                        float yb=yf+.42f+.18f*Mathf.Sin(i+j*3);
                        float xx=xf+.11f*(j-1);
                        Box(Leaf,xx,(yb+yf)/2,zf+j*.12f,.016f,yb-yf,.016f);
                        Bloom(new Vector3(xx,yb,zf+j*.12f),.114f+.021f*j,3*i+j+2*s+2);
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
                    Foliage(new Vector3(x+j*.19f,.775f,-2),.207f,j);
                    Bloom(new Vector3(x+j*.19f,.95f+.046f*Mathf.Cos(4*j),-2.084f),.113f,j+3);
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
                Foliage(new Vector3(x,.23f,z),.38f,i+j*2);
            }
            Transform sprouts=Bake("Seedlings",origin,false);
            for(int i=-2;i<=2;i++)
            {
                Box(Pine,i*.49f,.87f,.52f,.05f,1.32f,.05f);
                Box(Fern,i*.49f,.84f,.47f,.025f,1.22f,.026f);
                for(int k=0;k<2;k++)
                    Oval(Cream,i*.49f,.54f+.8f*k,.5f,.054f,.025f,.066f);
                for(int j=0;j<4;j++)
                {
                    float x=i*.49f+(j%2==0?.08f:-.08f);
                    float y=.624f+.19f*j+.04f*Mathf.Sin(3*i+j);
                    Oval(Leaf,(x+i*.49f)*.5f,y+.11f,.428f,.017f,.098f,.018f,j%2==0?-33:33,0,39);
                    Oval(Leaf,i*.49f+(j%2==0?.143f:-.143f),y+.146f,.485f,.12f,.044f,.058f,j%2==0?35:-35);
                    Oval(j%2==0?Leaf:Fern,x,y+.106f,.49f,.178f,.058f,.088f,j%2==0?26:-26);
                    Oval((j+i)%3==0?Gold:Tomato,x,y,.361f,.109f,.099f,.104f);
                    Oval(Fern,x,y+.087f,.361f,.071f,.023f,.061f);
                    Oval(Linen,x-.036f,y+.038f,.276f,.015f,.022f,.009f,-31,sides:6,rows:4);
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
            Turn(Timber,1.22f,-.2f,.22f,(0,.052f),(2.77f,.04f));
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
                Vector3 c = Vector3.Lerp(apex,a,.58f) + Vector3.up*.115f;
                Vector3 d = Vector3.Lerp(apex,b,.58f) + Vector3.up*.115f;
                Panel(apex,c,d,color);
                Panel(c,a,b,color);
                Panel(c,b,d,color);
                Vector3 edge=(a+b)*.5f;
                Oval(color,edge.x,edge.y,edge.z,.338f,.132f,.022f,0,i*30+15,0,14);
                Oval(Gold,a.x,a.y-.035f,a.z,.036f,.069f,.036f);
            }
            Oval(Gold,1.22f,2.57f,.22f,.078f,.105f,.078f);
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
