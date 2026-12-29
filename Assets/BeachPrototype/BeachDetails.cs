using UnityEngine;

namespace BeachPrototype
{
    internal sealed partial class BeachHomestead
    {
        private const int Cocoa=19, Brass=20, Peach=21, Rose=22, Blush=23, Fern=24, Tomato=25, Sun=26;

        // Shared rings produce smooth highlights without separate renderers for small details.
        private void Ring(Vector3 center, Vector3 right, Vector3 forward, int color, int sides, bool connect)
        {
            int start = vertices.Count;
            for (int i=0; i<sides; i++)
            {
                float a = i * (2f*Mathf.PI/sides);
                vertices.Add(center + right*Mathf.Cos(a) + forward*Mathf.Sin(a));
                uv.Add(new Vector2((color+.5f)*TileSize/palette.width,.5f));
                if (!connect) continue;
                int x = start+i, y = start+(i+1)%sides;
                indices.Add(x-sides); indices.Add(x); indices.Add(y);
                indices.Add(x-sides); indices.Add(y); indices.Add(y-sides);
            }
        }

        private void Oval(int color, float x, float y, float z, float w, float h, float d,
            float roll=0, float yaw=0, float pitch=0, int sides=10, int rows=6)
        {
            Quaternion rot = Quaternion.Euler(pitch,yaw,roll);
            for (int j=0; j<=rows; j++)
            {
                float a = Mathf.PI*(j/(float)rows-.5f);
                float r = Mathf.Max(.001f,Mathf.Cos(a));
                Ring(new Vector3(x,y,z) + rot*Vector3.up*(h*Mathf.Sin(a)),
                    rot*Vector3.right*(w*r),rot*Vector3.forward*(d*r),color,sides,j>0);
            }
        }

        private void Turn(int color, float x,float y,float z, params (float height,float radius)[] profile)
        {
            for(int j=0; j<profile.Length; j++)
            {
                var p = profile[j];
                Ring(new Vector3(x,y+p.height,z),Vector3.right*p.radius,Vector3.forward*p.radius,color,14,j>0);
            }
        }

        private void MarketGoods()
        {
            for (int i=0;i<3;i++)
            {
                float x=-1.047f+i*.166f, z=i==1 ? -.435f : -.574f;
                float h=i==1 ? .40f : i==0 ? .31f : .25f;
                int c=i==1 ? Sea : i==0 ? Blue : Glass;
                Turn(c,x,1.10f,z,(0,.062f),(.014f,.073f),(h*.59f,.073f),
                    (h*.76f,.032f),(h,.031f),(h+.005f,.001f));
                Turn(Linen,x,1.11f,z,(.032f,.074f),(.105f,.074f));
                Oval(c,x,1.18f,z-.074f,.021f,.024f,.005f);
                Turn(Pine,x,1.10f+h,z,(0,.026f),(.035f,.028f),(.036f,0));
                Turn(Gold,x,1.09f+h,z,(0,.037f),(.016f,.037f));
            }

            // Two spools wrapped in individual coils.
            for(int i=0;i<2;i++)
            {
                float x=.72f+i*.24f, z=-.575f+i*.16f;
                int count=5+i*3;
                for(int j=0;j<count;j++)
                    Oval(j%2==0?Cream:Gold,x,1.142f+.03f*j,z,.116f,.031f,.116f, sides:14,rows:4);
                foreach(float y in new[]{1.1f,1.12f+.03f*count})
                    Turn(Timber,x,y,z,(0,0),(.002f,.136f),(.025f,.136f),(.033f,.12f),(.033f,0));
                Oval(Post,x,1.154f+.03f*count,z,.036f,.003f,.036f);
            }
            for(int j=-5;j<=5;j++)
            {
                Oval(Gold,j*.21f,.949f,-.79f,.016f,.016f,.011f,sides:6,rows:4);
                Oval(Brass,j*.21f,.363f,-.79f,.014f,.014f,.011f,sides:6,rows:4);
            }
        }

        private void Sailor()
        {
            // Sleeves and forearms rest across the counter.
            Oval(Blue,0,.79f,.13f,.285f,.56f,.235f);
            Oval(Sea,0,1.232f,.05f,.355f,.355f,.24f);
            Oval(Linen,0,1.393f,-.127f,.138f,.168f,.071f);
            Oval(Coral,0,1.508f,.022f,.224f,.08f,.208f);
            Oval(Tile,0,1.41f,-.205f,.045f,.118f,.026f,23);
            Oval(Coral,0,1.415f,-.208f,.041f,.111f,.024f,-27);
            Oval(Coral,0,1.475f,-.214f,.06f,.055f,.04f);
            for(int i=0;i<3;i++)
                Oval(Sun,-.175f,1.2f+.081f*i,-.16f,.016f,.016f,.013f);

            Oval(Cocoa,0,1.79f,.076f,.274f,.288f,.257f,sides:18,rows:12);
            Oval(Skin,0,1.784f,.004f,.26f,.267f,.248f,sides:24,rows:16);
            Oval(Cocoa,0,1.614f,-.052f,.235f,.169f,.212f,sides:16,rows:10);
            Oval(Shade,0,1.631f,-.261f,.069f,.038f,.012f);
            Oval(Linen,0,1.645f,-.273f,.054f,.012f,.008f);
            Oval(Peach,0,1.611f,-.268f,.032f,.011f,.006f);

            foreach(int s in new[]{-1,1})
            {
                Oval(Sea,s*.316f,1.344f,.014f,.137f,.183f,.139f,s*26);
                Oval(Cream,s*.365f,1.25f,-.034f,.121f,.049f,.131f,s*24,0,24);
                Oval(Skin,s*.375f,1.193f,-.22f,.093f,.092f,.244f,0,-s*9,8);
                Oval(Skin,s*.34f,1.165f,-.463f,.105f,.08f,.119f);
                Oval(Skin,s*.255f,1.176f,-.467f,.045f,.044f,.086f,0,-s*23);
                for(int f=0;f<3;f++)
                    Oval(Skin,s*(.291f+f*.048f),1.142f,-.531f,.031f,.043f,.07f);
                Oval(Skin,s*.248f,1.754f,.005f,.062f,.083f,.052f);
                Oval(Peach,s*.265f,1.754f,-.036f,.033f,.047f,.018f);
                Oval(Cocoa,s*.219f,1.842f,-.06f,.044f,.104f,.072f,s*14);
                Oval(Cocoa,s*.18f,1.637f,-.093f,.063f,.105f,.083f,-s*21);
                Oval(Peach,s*.158f,1.752f,-.193f,.051f,.027f,.012f,0,-s*36);
                Oval(Shade,s*.101f,1.803f,-.223f,.033f,.048f,.024f);
                Oval(Linen,s*.101f-.009f,1.821f,-.246f,.01f,.012f,.005f);
                Oval(Cocoa,s*.108f,1.885f,-.205f,.066f,.019f,.019f,-s*3,-s*23);
                Oval(Post,s*.078f,1.681f,-.252f,.098f,.045f,.044f,-s*12);
                Oval(Post,s*.151f,1.674f,-.24f,.043f,.026f,.031f,s*24);
            }
            Oval(Skin,0,1.744f,-.251f,.058f,.052f,.061f);
            Oval(Sun,.272f,1.692f,-.039f,.021f,.03f,.016f);

            // Round peaked cap with a two-tone visor and brass anchor.
            Oval(Blue,0,1.984f,-.116f,.285f,.032f,.259f,0,0,-5,20);
            Oval(Gold,0,1.98f,-.114f,.286f,.014f,.262f,0,0,-5,20);
            Turn(Blue,0,1.964f,.005f,(0,.255f),(.061f,.27f));
            Turn(Linen,0,2.018f,.005f,(0,.272f),(.048f,.315f),(.109f,.294f),(.142f,.192f),(.154f,0));
            Oval(Blue,0,2.062f,-.303f,.067f,.068f,.022f);
            Oval(Gold,0,2.069f,-.325f,.008f,.041f,.006f);
            Oval(Gold,0,2.084f,-.325f,.029f,.006f,.006f);
            foreach(int s in new[]{-1,1})
                Oval(Gold,s*.019f,2.04f,-.325f,.027f,.008f,.006f,s*32);
        }

        internal void Grove(BeachChoppablePalm[] palms)
        {
            foreach (var palm in palms)
            {
                var crown = palm.transform.Find("Falling palm/Crown");
                if (!crown) continue;
                int count = palm.Boards + 1;
                for(int j=0;j<count;j++)
                {
                    float a = j * Mathf.PI * 2 / count;
                    float x = Mathf.Cos(a)*.265f, z = Mathf.Sin(a)*.265f;
                    Oval(j%2==0?Pine:Timber,x,-.21f-.075f*(j%2),z,.159f,.206f,.157f,
                        -x*82,0,z*82);
                    Oval(Fern,x,-.058f,z,.13f,.073f,.124f);
                }
                Bake("Coconuts",Vector3.zero).SetParent(crown,false);
            }
            // Cluster the understory separately so a felled palm leaves the flowers intact.
            foreach (var palm in palms)
            {
                Vector3 p = palm.transform.position;
                for(int i=0;i<3;i++)
                {
                    float a = p.x + i*2.4f;
                    Vector3 q = Ground(p.x+1.47f*Mathf.Cos(a),p.z+1.47f*Mathf.Sin(a));
                    if (q.y < .45f) continue;
                    Foliage(q,.53f+.11f*i,i);
                    for(int j=0;j<3;j++)
                    {
                        Vector3 basePoint=q+new Vector3(.14f*(j-1),0,.085f*Mathf.Cos(j+a));
                        float h=.37f+.17f*Mathf.Sin(a+j);
                        Box(Fern,basePoint.x,q.y+h*.5f,basePoint.z,.015f,h,.015f);
                        Bloom(basePoint+Vector3.up*h,.092f+.014f*j,j+i*3);
                    }
                }
            }
            if (vertices.Count > 0) Bake("Wild hibiscus",Vector3.zero);
        }

        private void Foliage(Vector3 p, float size, int seed)
        {
            for(int j=0;j<7;j++)
            {
                float a=j*2.4f+seed;
                float r=size*(.35f+.16f*Mathf.Cos(j+seed));
                float h=size*(.58f+.23f*Mathf.Sin(j*13+seed));
                Oval(j%3==0?Fern:j%2==0?Leaf:Moss,p.x+Mathf.Sin(a)*r,p.y+h*.55f,p.z+Mathf.Cos(a)*r,
                    size*.22f,h*.8f,size*.076f,0,a*Mathf.Rad2Deg,30+j*5,6,4);
            }
        }

        private void Bloom(Vector3 p,float radius,int seed)
        {
            int color = (seed%5) switch { 0=>Linen,1=>Rose,2=>Sun,3=>Blush,_=>Coral };
            Quaternion face=Quaternion.Euler(22+seed%4*10,Mathf.Sin(seed*1.72f)*39,seed*43);
            for(int i=0;i<5;i++)
            {
                Quaternion petal=face*Quaternion.Euler(0,0,i*72);
                Vector3 c=p+petal*new Vector3(0,radius*.53f,-radius*.12f);
                Vector3 angles=(petal*Quaternion.Euler(-20,0,9)).eulerAngles;
                Oval(color,c.x,c.y,c.z,radius*.373f,radius*.558f,radius*.136f,
                    angles.z,angles.y,angles.x,7,4);
            }
            Vector3 center=p-face*Vector3.forward*radius*.22f;
            Oval(color==Sun?Brass:Gold,center.x,center.y,center.z,radius*.257f,radius*.257f,radius*.257f,
                sides:7,rows:4);
        }

        private void Lantern(float x,float y,float z,float r)
        {
            Oval(Sun,x,y,z,r,1.29f*r,r, sides:12,rows:8);
            for(int i=-1;i<=1;i+=2)
                Oval(Brass,x,y+i*r*1.22f,z,r*.68f,.21f*r,r*.68f);
        }

        // Round the four long edges and taper the ends of each plank.
        private void Slat(int color, float height, float depth, float thick, float width, float tilt)
        {
            Quaternion rot = Quaternion.Euler(tilt,0,0);
            const int count = 16;
            int start = vertices.Count;
            for(int i=0;i<4;i++)
            {
                float x = i==0 ? -.93f : i==1 ? -.913f : i==2 ? .913f : .93f;
                float bevel = i==0 || i==3 ? .011f : 0;
                for(int j=0;j<count;j++)
                {
                    float a = (j/4*90+(j%4)*30)*Mathf.Deg2Rad;
                    float z = (j<4 || j>=12 ? 1 : -1)*(width*.5f-.019f) + (.019f-bevel)*Mathf.Cos(a);
                    float y = (j<8 ? 1 : -1)*(thick*.5f-.019f) + (.019f-bevel)*Mathf.Sin(a);
                    vertices.Add(new Vector3(0,height,depth)+rot*new Vector3(x,y,z));
                    uv.Add(new Vector2((color+.5f+x*.48f)*TileSize/palette.width,.5f+.45f*(y/thick+z/width)));
                    if(i==0) continue;
                    int u=start+i*count+j,v=start+i*count+(j+1)%count;
                    indices.Add(u-count); indices.Add(u); indices.Add(v);
                    indices.Add(u-count); indices.Add(v); indices.Add(v-count);
                }
            }
            int end=start+3*count;
            for(int j=1;j<count-1;j++)
            {
                indices.Add(start); indices.Add(start+j); indices.Add(start+j+1);
                indices.Add(end); indices.Add(end+j+1); indices.Add(end+j);
            }
        }

        internal Transform[] BenchParts()
        {
            for(int s=-1;s<=1;s+=2)
            for(int j=-1;j<=1;j+=2)
            {
                Box(Timber,s*.69f,.14f,j*.216f,.115f,.55f,.114f,pitch:-j*6);
                Box(Blue,s*.69f,.30f,j*.199f,.124f,.055f,.124f,pitch:-j*6);
            }
            var legs = Bake("Legs",Vector3.zero,false);
            for(int s=-1;s<=1;s+=2)
            {
                Box(Sea,s*.69f,.397f,0,.14f,.09f,.66f);
                Box(Timber,s*.69f,.70f,.30f,.096f,.73f,.09f,pitch:11);
                Box(Timber,0,.34f,s*.20f,1.48f,.10f,.085f);
            }
            var frame = Bake("Frame",Vector3.zero,false);
            for(int i=0;i<4;i++)
                Slat(i%2==0?Pine:Timber,.477f,-.24f+i*.155f,.068f,.143f,0);
            Slat(Pine,.76f,.235f,.17f,.065f,11);
            Slat(Sea,.95f,.272f,.17f,.065f,11);
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<3;j++)
                    Oval(Cream,s*.69f,.53f+j*.031f,.268f+j*.006f,.079f,.022f,.075f);
                for(int j=0;j<2;j++)
                    Oval(Gold,s*.69f,.76f+j*.19f,.203f+j*.037f,.024f,.024f,.009f);
            }
            Oval(Cream,0,.95f,.239f,.073f,.073f,.014f);
            for(int i=0;i<4;i++)
                Oval(Blue,0,.95f,.224f,.009f,i%2==0?.058f:.034f,.004f,i*45);
            return new[]{legs,frame,Bake("Slats",Vector3.zero,false)};
        }
    }
}
