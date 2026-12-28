using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace LastConvoy
{
    // Editor preview and simulation both consume this immutable-at-play seed plan.
    // All positions refer to feet, in world units. No sprites or scene state needed.
    public sealed class FarmLayout
    {
        public readonly float Width, Height;
        public readonly int Seed;
        public Vector2 Start { get; private set; }
        public Vector2 Boss { get; private set; }
        public Vector2 Exit => Start + new Vector2(-2.2f,-.95f);
        public Vector2 Truck => Start + new Vector2(-5.15f,.35f);
        public readonly List<Vector2[]> Roads = new List<Vector2[]>(); // first is the highway
        public readonly List<Rect> Blocks = new List<Rect>();
        public readonly List<Vector2> Landmarks = new List<Vector2>();
        public readonly List<Vector2> Caches = new List<Vector2>();
        public readonly List<Vector2> Altars = new List<Vector2>();
        public readonly List<Vector2> Groups = new List<Vector2>();
        internal readonly List<Prop> Props = new List<Prop>();
        internal readonly List<Pack> Packs = new List<Pack>();
        internal struct Pack { public Vector2[] feet; public int[] kinds; }
        internal struct Prop { public string id; public Vector2 foot; public float scale, lift; }

        // Width, depth and contact centre from the bottom of the drawing, in logical pixels.
        static readonly Dictionary<string,Vector3> Footprints = new Dictionary<string,Vector3> {
            {"sign",new Vector3(24,14,11)}, {"tractor",new Vector3(112,55,33)},
            {"drums",new Vector3(55,26,17)}, {"barn",new Vector3(282,116,66)}, {"silo",new Vector3(92,58,35)},
            {"shed",new Vector3(224,90,53)}, {"pump",new Vector3(190,70,43)},
            {"windmill",new Vector3(66,34,22)}, {"tree",new Vector3(30,22,17)},
            {"fence",new Vector3(121,12,10)}, {"hay",new Vector3(76,38,23)},
            {"wreck",new Vector3(118,44,27)}, {"corn",new Vector3(54,20,14)},
            {"bush",new Vector3(52,17,13)}, {"rock",new Vector3(46,22,15)}
        };
        readonly Random rng;
        FarmLayout(FarmScale scale,int seed,int attempt)
        {
            Seed=seed;
            rng=Stream(1+attempt*11);
            Width=scale.columns*36;
            Height=scale.rows*28;
        }

        // Layout, caches and packs don't depend on combat RNG or discovery order.
        internal Random Stream(int channel) => new Random(unchecked(Seed*1664525+channel*1013904223));
        float Jitter(float max) => (float)(rng.NextDouble()*2-1)*max;

        public static FarmLayout Generate(FarmScale scale,int seed) => Generate(scale,seed,out _);

        internal static FarmLayout Generate(FarmScale scale,int seed,out FarmField field)
        {
            scale.Validate();
            // Editor and gameplay must both choose the same retry when a candidate fails.
            for(int attempt=0;attempt<4;attempt++)
            {
                var map=new FarmLayout(scale,seed,attempt);
                try { map.Build(scale); }
                catch (PlacementException) { continue; }
                field=new FarmField(map);
                if(map.AllReachable(field)) return map;
            }
            throw new InvalidOperationException("无法生成通路完整的农场，请检查配置。种子 "+seed);
        }

        sealed class PlacementException : Exception { }
        bool AllReachable(FarmField field)
        {
            if(!field.Connected(Start,Boss) || !field.Connected(Start,Exit)) return false;
            foreach(var p in Caches) if(!field.Connected(Start,p)) return false;
            // Check the approach, not the centre of the solid plinth.
            foreach(var p in Altars) if(!field.Connected(Start,p+Vector2.down*1.55f)) return false;
            foreach(var p in Groups) if(!field.Connected(Start,p)) return false;
            return true;
        }

        void Build(FarmScale scale)
        {
            int w=scale.columns,h=scale.rows;
            var nodes=new Vector2[w,h];
            var main=new Vector2[w+2];
            var route=new int[w];
            int row=rng.Next(1,h-1);
            for(int x=0;x<w;x++)
            {
                if(x>0 && rng.Next(3)!=0) row=Mathf.Clamp(row+(rng.Next(2)==0?-1:1),0,h-1);
                route[x]=row;
                for(int y=0;y<h;y++)
                    nodes[x,y]=new Vector2((x+.5f)*36-Width*.5f+Jitter(4),(y+.5f)*28-Height*.5f+Jitter(3));
                main[1+x]=nodes[x,row];
            }
            main[0]=new Vector2(-Width*.5f-5,main[1].y+Jitter(7));
            main[w+1]=new Vector2(Width*.5f+5,main[w].y+Jitter(7));
            Roads.Add(Curve(main));
            // Spur roads connect the yards, with additional links forming occasional loops.
            int entry=rng.Next(2)==0?0:w-1;
            Start=main[entry+1];
            Boss=nodes[entry==0?w-1:0,rng.Next(h)];
            for(int x=0;x<w;x++)
            {
                var track=new Vector2[h];
                for(int y=0;y<h;y++)
                {
                    track[y]=nodes[x,y];
                    if(x>0 && y!=route[x] && y!=route[x-1] && rng.Next(100)<36)
                        Roads.Add(Curve(new []{nodes[x-1,y],Vector2.Lerp(nodes[x-1,y],nodes[x,y],.5f)+new Vector2(0,Jitter(5)),nodes[x,y]}));
                }
                Roads.Add(Curve(track));
            }
            Blocks.Add(Centered(Truck,3.12f,1.95f));
            // Two composed yards frame the beginning and the foreman fight.
            Yard(Start,true);
            Yard(Boss,false);
            string[] sites={"shed","silo","pump","windmill","barn","tree","tree","hay"};
            foreach(Vector2 p in nodes)
            {
                if(p==Start || p==Boss) continue;
                string site=sites[rng.Next(sites.Length)];
                if(site=="tree" || site=="hay") Crops(p+new Vector2(Jitter(6),Jitter(6)));
                else
                {
                    float sign=rng.Next(2)==0?-1:1;
                    for(int i=0;i<8;i++)
                    {
                        var a=p+new Vector2(sign*(6+Jitter(3)),(i<4?1:-1)*(7+Jitter(2)));
                        if(!Place(site,a)) continue;
                        Landmarks.Add(a);
                        Place(site=="barn"?"hay":"tree",a+new Vector2(7*sign,Jitter(2)));
                        Place("fence",a-new Vector2(6*sign,1));
                        break;
                    }
                }
            }
            string[] clutter={"tree","tree","tree","hay","wreck","fence","rock","hay","bush","drums","tractor","fence"};
            for(int i=0;i<w*h*scale.clutter/6;i++)
            {
                string id=clutter[rng.Next(clutter.Length)];
                var p=new Vector2(Jitter(Width*.5f-2),Jitter(Height*.5f-2));
                if(!Place(id,p,1+Jitter(.16f))) continue;
                if(id=="tree" || id=="bush")
                    for(int n=0;n<3;n++) Place("bush",p+new Vector2(Jitter(2),Jitter(1.5f)),.8f+Jitter(.22f),false);
                if(id=="fence") Place("fence",p+new Vector2(4.5f,0),1,true,true);
            }
            for(int i=0;i<w*h*3;i++)
                Place("bush",new Vector2(Jitter(Width*.5f),Jitter(Height*.5f)),.45f+Jitter(.2f),false);
            Populate(scale);
            PlaceAltars(scale);
        }

        // A separate stream preserves roads, packs and supplies when an altar is
        // disabled or its gameplay settings change. Place one near the entry lane.
        void PlaceAltars(FarmScale scale)
        {
            var random=Stream(7);
            float sign=Start.x<0 ? 1 : -1;
            for(int i=0;i<scale.altars;i++)
            {
                float radius=scale.altar.radius;
                bool placed=false;
                for(int attempt=0;attempt<1800;attempt++)
                {
                    float u=(float)random.NextDouble(),v=(float)random.NextDouble();
                    Vector2 point;
                    if(i==0 && attempt<240)
                    {
                        // First try the near verge, then the adjacent fields.
                        float reach=attempt<100?6:17;
                        point=Start+new Vector2(sign*(9+reach*u),(v-.5f)*reach*1.7f);
                    }
                    else point=new Vector2((u-.5f)*Width,(v-.5f)*Height);

                    float gap=radius+.65f;
                    if(!Free(Centered(point,2*gap,2*gap),0) ||
                       (point-Start).sqrMagnitude<81 || (point-Exit).sqrMagnitude<81 ||
                       (point-Boss).sqrMagnitude<18*18 ||
                       Near(point,Altars,attempt<700?26:18) ||
                       Near(point,Caches,radius+1.6f) || Near(point,Groups,radius+2.8f)) continue;
                    // Keep the highway markings readable and the activation circle clear.
                    if(Near(point,Roads[0],2.5f)) continue;
                    Altars.Add(point);
                    Blocks.Add(Centered(point,70*FarmMap.Px,23*FarmMap.Px));
                    Props.RemoveAll(prop => (prop.foot-point).sqrMagnitude<gap*gap);
                    placed=true;
                    break;
                }
                if(!placed) throw new PlacementException();
            }
        }

        static bool Near(Vector2 p,IReadOnlyList<Vector2> points,float distance)
        {
            for(int i=0;i<points.Count;i++)
                if((points[i]-p).sqrMagnitude<distance*distance) return true;
            return false;
        }

        void Yard(Vector2 p,bool entrance)
        {
            var a=p+new Vector2(entrance?1:0,8.35f);
            Place(entrance?"barn":"shed",a,1,true,false,true);
            Landmarks.Add(a);
            Place(entrance?"silo":"windmill",a+new Vector2(6.25f,-.5f),1,true,false,true);
            Place("fence",a+new Vector2(-7,-1.2f),1,true,false,true);
            Place(entrance?"hay":"drums",a+new Vector2(-5.8f,.45f),.92f,true,false,true);
            Place("tree",a+new Vector2(-9.8f,.5f),1.15f);
            Place(entrance?"pump":"silo",p+new Vector2(-12.7f,6.5f),.95f);
            Place(entrance?"tractor":"wreck",p+new Vector2(10.7f,-6.2f));
            if(entrance) Place("sign",p+new Vector2(6.4f,-5.7f),1,true,false,true);
            else Place("wreck",p+new Vector2(-9.6f,-3.8f),1,true,false,true);
            Place("drums",p+new Vector2(-8,-6.7f));
            Crops(p+new Vector2(12.75f,7.4f));
        }

        void Crops(Vector2 p)
        {
            int rows=rng.Next(3,6),count=rng.Next(4,8);
            for(int i=0;i<rows;i++)
            for(int j=0;j<count;j++)
                Place("corn",p+new Vector2((j-count*.5f)*1.9f+.26f*i,(i-rows*.5f)*1.6f+Jitter(.12f)),1+Jitter(.1f),false);
        }

        static Rect Centered(Vector2 center,float w,float h) => new Rect(center.x-w*.5f,center.y-h*.5f,w,h);
        bool Free(Rect r,float gap)
        {
            r.xMin-=gap; r.yMin-=gap; r.xMax+=gap; r.yMax+=gap;
            if(r.xMin<-Width*.5f || r.xMax>Width*.5f || r.yMin<-Height*.5f || r.yMax>Height*.5f) return false;
            foreach(var obstacle in Blocks) if(r.Overlaps(obstacle)) return false;
            return true;
        }

        bool Place(string id,Vector2 p,float scale=1,bool solid=true,bool tandem=false,bool fixedSite=false)
        {
            Vector3 dims=Footprints[id]*scale*FarmMap.Px;
            Rect bounds=Centered(p,dims.x,dims.y);
            if(!fixedSite)
            {
                if(!Free(bounds,solid && !tandem?1.65f:.04f) ||
                    (p-Start).sqrMagnitude<32 || (p-Boss).sqrMagnitude<46) return false;
                var road=Roads[0];
                float radius=4.95f+Mathf.Max(dims.x,dims.y)*.43f;
                for(int i=1;i<road.Length;i++)
                {
                    Vector2 a=road[i-1],d=road[i]-a;
                    if(Mathf.Abs(p.x-a.x)>radius+5) continue;
                    if((a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude)-p).sqrMagnitude < radius*radius)
                        return false;
                }
            }
            if(solid) Blocks.Add(bounds);
            Props.Add(new Prop{id=id,foot=p,lift=dims.z,scale=scale});
            return true;
        }

        void Populate(FarmScale scale)
        {
            int count=scale.columns*scale.rows;
            var spots=new List<Vector2>();
            for(int i=0;i<count;i++)
                spots.Add(new Vector2((i%scale.columns+.5f)*36-Width*.5f,(i/scale.columns+.5f)*28-Height*.5f));
            var loot=Stream(2);
            Shuffle(spots,loot);
            for(int i=0;i<scale.caches;i++) Caches.Add(Find(spots[i],loot,1.25f,6,Caches));
            var foes=Stream(3);
            for(int i=0;i<scale.groups;i++)
            {
                if(i%count==0) Shuffle(spots,foes);
                Vector2 p=Find(spots[i%count],foes,2.55f,14,Groups);
                Groups.Add(p);
                int n=foes.Next(scale.minPack,scale.maxPack+1);
                var pack=new Pack {feet=new Vector2[n],kinds=new int[n]};
                for(int j=0;j<n;j++)
                {
                    float angle=2*Mathf.PI*j/n;
                    pack.feet[j]=p+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(1.18f+.5f*(float)foes.NextDouble());
                    pack.kinds[j]=foes.Next(100)<19?2:foes.Next(4)==0?1:0;
                }
                Packs.Add(pack);
            }
        }

        Vector2 Find(Vector2 center,Random r,float radius,float distance,List<Vector2> previous)
        {
            for(int attempt=0;attempt<2048;attempt++)
            {
                Vector2 p=new Vector2((float)r.NextDouble()-.5f,(float)r.NextDouble()-.5f);
                p=attempt<80?center+Vector2.Scale(p,new Vector2(31,24)):Vector2.Scale(p,new Vector2(Width,Height));
                if((p-Start).sqrMagnitude<distance*distance || (p-Boss).sqrMagnitude<32 ||
                   !Free(Centered(p,2*radius,2*radius),.35f)) continue;
                bool far=true;
                foreach(var other in previous) if((p-other).sqrMagnitude<64) {far=false;break;}
                if(far) return p;
            }
            throw new PlacementException();
        }

        static void Shuffle(List<Vector2> spots,Random r)
        {
            for(int i=spots.Count-1;i>0;i--)
            {
                int other=r.Next(i+1);
                (spots[i],spots[other])=(spots[other],spots[i]);
            }
        }

        static Vector2[] Curve(Vector2[] points)
        {
            var path=new List<Vector2>();
            for(int i=1;i<points.Length;i++)
            {
                Vector2 a=points[Math.Max(i-2,0)],b=points[i-1],c=points[i],d=points[Math.Min(i+1,points.Length-1)];
                int n=Mathf.CeilToInt(Vector2.Distance(b,c)/2);
                for(int j=0;j<n;j++)
                {
                    float t=(float)j/n;
                    path.Add(.5f*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t*t*t));
                }
            }
            path.Add(points[points.Length-1]);
            return path.ToArray();
        }
    }
}
