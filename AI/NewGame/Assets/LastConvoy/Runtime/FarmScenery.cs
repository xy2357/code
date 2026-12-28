using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace LastConvoy
{
    internal sealed class FarmScenery : IDisposable
    {
        readonly Transform root;
        readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        readonly List<SpriteRenderer> canopy=new List<SpriteRenderer>();
        readonly SpriteRenderer[] crates;
        readonly Material material;
        readonly Mesh mesh;
        readonly AltarDisplay[] altars;
        readonly Material altarMaterial;
        readonly Mesh altarQuad;
        Vector2 last=new Vector2(float.PositiveInfinity,0);

        public FarmScenery(Transform parent,FarmLayout map,IReadOnlyList<FarmAltar> encounters)
        {
            root=new GameObject("Route 07 • "+map.Seed).transform;
            root.SetParent(parent,false);
            material=new Material(Resources.Load<Shader>("FarmTerrain"));
            material.SetVector("_Field",new Vector4(map.Width*.5f,map.Height*.5f,
                (map.Seed&255)*.717f,((map.Seed>>8)&255)*.36f));
            mesh=Ground(map);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var floor=root.gameObject.AddComponent<MeshRenderer>();
            floor.sharedMaterial=material;
            floor.sortingOrder=-20000;

            var rand=map.Stream(6);
            foreach(var prop in map.Props)
            {
                var sr=Draw(prop.id,prop.foot,prop.scale,prop.lift);
                if(prop.id=="tree" || prop.id=="bush" || prop.id=="hay" || prop.id=="rock" || prop.id=="corn")
                {
                    sr.flipX=rand.Next(2)==0;
                    float shade=.89f+.11f*(float)rand.NextDouble();
                    sr.color=new Color(shade,shade,.89f+.11f*(float)rand.NextDouble(),1);
                }
                if(sr.sprite.bounds.size.y*prop.scale>1.45f) canopy.Add(sr);
                if(prop.id=="corn" || rand.Next(3)==0) continue;
                var offset=new Vector2((float)rand.NextDouble()-.5f,-.2f)*sr.sprite.bounds.size.x;
                var grass=Draw("grass",prop.foot+offset,.6f+.6f*(float)rand.NextDouble(),4*FarmMap.Px);
                grass.flipX=rand.Next(2)==0;
            }
            for(float x=-map.Width*.5f+2;x<map.Width*.5f;x+=4)
            {
                Draw("fence",new Vector2(x,map.Height*.5f+.16f),1.04f,.28f);
                Draw("fence",new Vector2(x,-map.Height*.5f-.6f),1.04f,.28f);
            }
            crates=new SpriteRenderer[map.Caches.Count];
            for(int i=0;i<crates.Length;i++) crates[i]=Draw("crate",map.Caches[i],1,17*FarmMap.Px);

            altars=new AltarDisplay[encounters.Count];
            if(altars.Length==0) return;
            altarMaterial=new Material(Resources.Load<Shader>("AltarCircle"));
            altarQuad=AltarDisplay.Quad();
            var active=Resources.Load<Sprite>("FarmProps/altarActive");
            var cleared=Resources.Load<Sprite>("FarmProps/altarCleared");
            if(!active || !cleared) throw new InvalidOperationException("缺少祭坛激活或完成精灵");
            for(int i=0;i<altars.Length;i++)
            {
                var encounter=encounters[i];
                var idol=Draw("altar",encounter.Center,1,16*FarmMap.Px);
                canopy.Add(idol);
                altars[i]=new AltarDisplay(root,idol,active,cleared,encounter,altarQuad,altarMaterial);
            }
        }

        public void UpdateAltars(float clock)
        {
            foreach(var altar in altars) altar.Update(clock);
        }

        SpriteRenderer Draw(string id,Vector2 foot,float scale,float lift)
        {
            if(!sprites.TryGetValue(id,out var sprite))
            {
                sprite=Resources.Load<Sprite>("FarmProps/"+id);
                if(!sprite) throw new InvalidOperationException("缺少农场素材 "+id);
                sprites.Add(id,sprite);
            }
            var obj=new GameObject(id);
            obj.transform.SetParent(root,false);
            obj.transform.position=foot+Vector2.up*(sprite.bounds.extents.y*scale-lift);
            obj.transform.localScale=new Vector3(scale,scale,1);
            var sr=obj.AddComponent<SpriteRenderer>();
            sr.sprite=sprite;
            sr.sortingOrder=FarmMap.Order(foot);
            return sr;
        }

        public void Occlude(Vector2 feet)
        {
            if((feet-last).sqrMagnitude<.001f) return;
            last=feet;
            for(int i=0;i<canopy.Count;i++)
            {
                var sprite=canopy[i];
                var b=sprite.bounds;
                bool fade=sprite.sortingOrder>FarmMap.Order(feet) &&
                    Mathf.Abs(b.center.x-feet.x)<b.extents.x+.4f && feet.y<b.max.y && feet.y+1.2f>b.min.y;
                Color color=sprite.color;
                float alpha=fade ? .32f : 1;
                if(Mathf.Abs(color.a-alpha)<.005f) continue;
                color.a=alpha;
                sprite.color=color;
            }
        }

        public void Open(int i) => crates[i].enabled=false;

        // The verge and lane markings run along the sampled spline, so joins never
        // show a tile edge. UV.x is signed distance to the centreline in world units.
        static Mesh Ground(FarmLayout map)
        {
            var vertices=new List<Vector3>();
            var uv=new List<Vector4>();
            var triangles=new List<int>();
            void Point(Vector2 p,float u,float v,int surface,float cap=1)
            {
                vertices.Add(p);
                uv.Add(new Vector4(u,v,surface,cap));
            }
            void Quad()
            {
                int i=vertices.Count-4;
                triangles.Add(i); triangles.Add(i+1); triangles.Add(i+2);
                triangles.Add(i+2); triangles.Add(i+1); triangles.Add(i+3);
            }
            float x=map.Width*.5f+6,y=map.Height*.5f+6;
            Point(new Vector2(-x,-y),0,0,0); Point(new Vector2(-x,y),0,0,0);
            Point(new Vector2(x,-y),0,0,0); Point(new Vector2(x,y),0,0,0);
            Quad();
            for(int n=map.Roads.Count-1;n>=0;n--)
            {
                var road=map.Roads[n];
                float length=0, radius=n==0?6.2f:3.4f;
                for(int i=0;i<road.Length;i++)
                {
                    var tangent=(road[Math.Min(i+1,road.Length-1)]-road[Math.Max(0,i-1)]).normalized;
                    var side=Vector2.Perpendicular(tangent)*radius;
                    if(i>0) length+=Vector2.Distance(road[i-1],road[i]);
                    float cap=Mathf.Min(i,road.Length-1-i)*.5f;
                    Point(road[i]-side,-radius,length,n==0?2:1,cap);
                    Point(road[i]+side,radius,length,n==0?2:1,cap);
                    if(i>0) Quad();
                }
            }
            var result=new Mesh{name="Missouri • ground and road ribbons"};
            result.SetVertices(vertices);
            result.SetUVs(0,uv);
            result.SetTriangles(triangles,0);
            return result;
        }

        public void Dispose()
        {
            if(root) { root.gameObject.SetActive(false); Object.Destroy(root.gameObject); }
            if(altarMaterial) Object.Destroy(altarMaterial);
            if(altarQuad) Object.Destroy(altarQuad);
            Object.Destroy(mesh);
            Object.Destroy(material);
        }
    }
}
