using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastConvoy
{
    // The combat camera stays at the origin. Every decal, sprite, road marking
    // and steering boundary samples the same longitudinal coordinate.
    internal sealed class HighwayScenery : IDisposable
    {
        static readonly Vector4 Curve = new Vector4(1.62f,.063f,.68f,.130f);
        static readonly int Offset = Shader.PropertyToID("_Distance");
        const float Span = 18, Clearance = 3.55f;
        const int PoolSize = 38;
        readonly Material ground;
        readonly Mesh surface;
        readonly Transform root;
        readonly int seed;
        readonly float halfWidth;
        readonly Dictionary<string,Sprite> art = new Dictionary<string,Sprite>();
        readonly Section[] sections = new Section[6];

        public static float Center(float worldY) =>
            Curve.x*Mathf.Sin(worldY*Curve.y)+Curve.z*Mathf.Sin(worldY*Curve.w);

        public HighwayScenery(Transform parent,HighwaySettings settings,int seed)
        {
            this.seed=seed;
            halfWidth=settings.roadHalfWidth;
            root=new GameObject("Route 07 • open highway").transform;
            root.SetParent(parent,false);
            var shader=Resources.Load<Shader>("HighwayTerrain");
            if(!shader) throw new InvalidOperationException("缺少 HighwayTerrain 着色器");
            ground=new Material(shader);
            ground.SetVector("_Curve",Curve);
            ground.SetVector("_County",new Vector4(halfWidth,(seed&255)*.27f,((seed>>8)&255)*.31f,0));
            surface=new Mesh {
                name="Highway • endless surface",
                vertices=new [] { new Vector3(-23,-14), new Vector3(-23,14),
                                  new Vector3(23,14), new Vector3(23,-14) },
                triangles=new [] {0,1,2,0,2,3}
            };
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=surface;
            var road=root.gameObject.AddComponent<MeshRenderer>();
            road.sortingOrder=-20000;
            road.sharedMaterial=ground;

            foreach(string id in new [] {"barn","silo","pump","tree","fence","hay","bush","grass","rock",
                                           "tractor","sign","drums","wreck","corn","windmill","shed"})
            {
                var sprite=Resources.Load<Sprite>("FarmProps/"+id);
                if(!sprite) throw new InvalidOperationException("缺少公路沿线素材 / "+id);
                art.Add(id,sprite);
            }
            for(int i=0;i<sections.Length;i++) sections[i]=new Section(this,i<3 ? -1 : 1);
            Scroll(0);
        }

        public void Scroll(float distance)
        {
            ground.SetFloat(Offset,distance);
            // Recycle only outside the viewport, even across long frame skips.
            for(int side=0;side<2;side++)
            {
                float shift=side==0 ? 0 : 4.25f;
                int nearest=Mathf.FloorToInt((distance-shift)/Span+.5f);
                for(int n=nearest-1;n<=nearest+1;n++)
                {
                    var section=sections[side*3+(n%3+3)%3];
                    section.Place(n,n*Span+shift,distance);
                }
            }
        }

        public void Dispose()
        {
            if(root) { root.gameObject.SetActive(false); Object.Destroy(root.gameObject); }
            Object.Destroy(surface);
            Object.Destroy(ground);
        }

        sealed class Section
        {
            readonly HighwayScenery owner;
            readonly int side;
            readonly Transform group;
            readonly SpriteRenderer[] pool=new SpriteRenderer[PoolSize];
            int index=int.MinValue,used;
            float origin;
            uint state;

            public Section(HighwayScenery owner,int side)
            {
                this.owner=owner;
                this.side=side;
                group=new GameObject(side<0?"West shoulder":"East shoulder").transform;
                group.SetParent(owner.root,false);
                for(int i=0;i<pool.Length;i++)
                {
                    var child=new GameObject("Roadside");
                    child.transform.SetParent(group,false);
                    var sr=child.AddComponent<SpriteRenderer>();
                    sr.enabled=false;
                    pool[i]=sr;
                }
            }

            // Local stream keyed by side and physical section. Looking back or
            // skipping forwards never changes a previous farm or enemy sequence.
            float Range(float min,float max)
            {
                state ^= state<<13; state ^= state>>17; state ^= state<<5;
                return min+(max-min)*(state&65535)/65536f;
            }

            public void Place(int number,float center,float distance)
            {
                group.localPosition=new Vector3(0,center-distance,0);
                if(number==index) return;
                origin=center;
                index=number;
                state=unchecked((uint)(owner.seed ^ (number*1640531513) ^ (side*851621))) | 1u;
                int previous=used;
                used=0;
                int theme=index==0 ? (side<0?0:1) : (int)Range(0,8);
                // The order is local to this section. Structures stay outside
                // the spawning strip and below all moving actors and shadows.
                float size=Range(.79f,.90f);
                switch(theme)
                {
                    case 0:
                        Prop("barn",8,3.65f,size);
                        Prop("fence",5.95f,.28f,.95f);
                        Prop("fence",10f,.30f,.96f);
                        Prop("tractor",6.65f,-2.12f,.92f);
                        Prop("hay",9.9f,-2.7f,.9f);
                        Prop("tree",9.95f,-5.6f,1.03f);
                        Prop("bush",8,-6.85f,.9f);
                        Prop("sign",5.26f,-5.93f,.98f);
                        break;
                    case 1:
                        Prop("tree",9.65f,5.83f,1.03f);
                        Prop("tree",6.56f,5.22f,.95f);
                        Prop("pump",8.3f,1.85f,.95f);
                        Prop("drums",5.14f,-.43f,.85f);
                        Prop("wreck",8,-2.1f,1);
                        Prop("sign",5.45f,-4.64f,.94f);
                        Prop("bush",9.38f,-5.67f,1.05f);
                        Prop("fence",7.9f,-7.1f,.95f);
                        break;
                    case 2:
                        Prop("windmill",6.65f,5.1f,.95f);
                        Prop("hay",9.64f,3.22f,.95f);
                        Prop("hay",9.25f,1.8f,.87f);
                        CornRows(4,5,.91f);
                        Prop("fence",6,-7.27f,.94f);
                        Prop("fence",9.95f,-7.31f,.94f);
                        break;
                    case 3:
                        Prop("silo",6.27f,5.25f,.9f);
                        Prop("silo",9.7f,4.92f,.84f);
                        Prop("fence",7.02f,1.99f,.95f);
                        Prop("hay",5.57f,.42f,.91f);
                        Prop("hay",7.87f,.25f,.95f);
                        Prop("drums",10.06f,-.96f,.95f);
                        CornRows(4,3,-2.98f);
                        break;
                    case 4:
                        Prop("shed",8.3f,4.99f,size);
                        Prop("tree",10.33f,2.09f,.95f);
                        Prop("fence",6.2f,1.80f,.87f);
                        Prop("wreck",8.21f,-.55f,.95f);
                        Prop("drums",5.18f,-1.3f,.94f);
                        Grove(-5,2);
                        break;
                    case 5:
                        Grove(5.32f,2);
                        Prop("rock",5.31f,1.24f,.8f);
                        Prop("tree",9.59f,.18f,1.05f);
                        Prop("wreck",6.94f,-2.23f,1.11f);
                        Prop("fence",8.05f,-4.25f,.88f);
                        Prop("bush",5.48f,-5.31f,.87f);
                        Prop("bush",6.39f,-5.68f,.79f);
                        Prop("rock",9.72f,-6.45f,1.1f);
                        break;
                    case 6:
                        CornRows(4,4,6.83f);
                        Prop("sign",5.65f,-.03f,.95f);
                        Prop("hay",9.15f,.31f,.89f);
                        Prop("tractor",7.67f,-2.39f,.93f);
                        Grove(-5.52f,2);
                        break;
                    default:
                        Grove(5.55f,2);
                        Grove(.43f,3);
                        Grove(-4.76f,2);
                        break;
                }
                for(int i=0;i<6;i++)
                {
                    // The low grass accent is the only art in the open verge.
                    float y=Range(-8.68f,8.68f);
                    Prop("grass",Range(1.64f,5.23f),y,Range(.55f,.99f),true);
                }
                for(int i=used;i<previous;i++) pool[i].enabled=false;
            }

            void CornRows(int cols,int rows,float start)
            {
                float scale=Range(.86f,.98f);
                for(int y=0;y<rows;y++)
                    for(int x=0;x<cols;x++)
                        Prop("corn",5.14f+x*1.68f+y*.08f,start-y*1.45f+Range(-.08f,.08f),scale);
            }

            void Grove(float y,int count)
            {
                for(int i=0;i<count;i++)
                {
                    float x=5.89f+3.48f*i+Range(-.39f,.39f);
                    float baseline=y+Range(-.38f,.4f);
                    Prop("tree",x,baseline,Range(.79f,1.12f));
                    Prop("bush",x+Range(-1.19f,1.2f),baseline-1.86f,Range(.78f,1.1f));
                }
            }

            // Coordinates refer to the visual centre. The maximum slope of
            // Center(y) is 0.191, so tall props stay clear over their full height.
            void Prop(string id,float setback,float y,float scale,bool grass=false)
            {
                var sr=pool[used++];
                var sprite=owner.art[id];
                var ext=sprite.bounds.extents*scale;
                float margin=grass ? 1.25f : Clearance+ext.x+ext.y*.192f;
                float x=Center(origin+y)+side*(owner.halfWidth+Mathf.Max(margin,setback));
                sr.sprite=sprite;
                sr.transform.localPosition=new Vector3(x,y,0);
                sr.transform.localScale=new Vector3(scale,scale,1);
                sr.sortingOrder=-17000-Mathf.RoundToInt((y-ext.y)*16);
                sr.flipX=(id=="grass" || id=="tree" || id=="bush" || id=="corn" || id=="rock" ||
                          id=="tractor" || id=="wreck" || id=="hay") && Range(0,1)<.5f;
                float tone=Range(.88f,1);
                sr.color=new Color(tone,tone,1-(1-tone)*.52f,1);
                sr.enabled=true;
            }
        }
    }
}
