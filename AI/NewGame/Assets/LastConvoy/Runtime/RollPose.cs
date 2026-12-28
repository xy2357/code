using UnityEngine;

namespace LastConvoy
{
    public sealed partial class ConvoyLayerPreview
    {
        // Sagittal poses in the same units as Courier.layout. X is travel, Y is
        // height (negative above ground). Root motion belongs to FarmMission.
        readonly struct RollKey
        {
            public readonly Vector2 hip, chest, head, elbow, hand, knee, ankle;
            public readonly float hoodPitch, bootPitch;

            public RollKey(int hx,int hy, int cx,int cy, int nx,int ny,
                           int ex,int ey, int gx,int gy, int kx,int ky, int ax,int ay,
                           int hood, int boot)
            {
                hip=new Vector2(hx,hy);
                chest=new Vector2(cx,cy);
                head=new Vector2(nx,ny);
                elbow=new Vector2(ex,ey);
                hand=new Vector2(gx,gy);
                knee=new Vector2(kx,ky);
                ankle=new Vector2(ax,ay);
                hoodPitch=hood*Mathf.Deg2Rad;
                bootPitch=boot*Mathf.Deg2Rad;
            }
        }

        // Anticipation, push, palm plant, shoulder contact, hips travelling
        // over the shoulder, heel catch, compression, return to stance.
        static readonly RollKey[] rollKeys = {
            // hips    chest     head      elbow     palm      knee      heel    head/foot
            new RollKey(-3,-32,   1,-51,   3,-75,   3,-36,  16,-40,  10,-19,  -3, -6,    0,  0),
            new RollKey(-9,-24,  -1,-42,   7,-63,   1,-26,  14,-31,   9,-18,  -5, -6,   14,  0),
            new RollKey(-15,-26,  0,-37,  15,-52,  13,-26,  23,-14,   1,-16, -17, -7,   41, 18),
            new RollKey(-20,-35, -1,-35,  18,-37,  11,-23,  19, -7,  -8,-18, -27,-15,   84, 52),
            new RollKey(-17,-47, -1,-35,  17,-30,   5,-20,   3, -7, -22,-28, -36,-41,  130, 79),
            new RollKey( -6,-56,  0,-37,  10,-29,  -9,-24, -16,-12, -23,-47, -29,-65,  177,110),
            new RollKey( 11,-55,  1,-38,  -8,-29, -16,-35, -20,-49,  -7,-64,   5,-79,  224,154),
            new RollKey( 21,-38,  3,-30, -15,-31,  -6,-45,   8,-51,  12,-56,  31,-57,  267,213),
            new RollKey( 17,-20, -2,-23, -21,-36,   2,-39,  16,-42,  22,-39,  38,-32,  304,278),
            new RollKey(  5,-13, -8,-26, -17,-45,   4,-35,  20,-33,  17,-29,  26,-12,  336,330),
            new RollKey( -7,-14, -5,-30,   7,-47,   6,-19,  18,-10,  10,-22,  11, -6,  372,360),
            new RollKey( -8,-23,  0,-41,  10,-61,   6,-26,  20,-23,  10,-20,  -3, -6,  375,360),
            new RollKey( -3,-32,  1,-51,   3,-75,   3,-36,  16,-40,  10,-19,  -3, -6,  360,360)
        };

        // A heel-first slide shares the wardrobe, depth sorting and travel
        // envelope with the dodge, but the head stays above the hips.
        static readonly RollKey[] slideKeys = {
            rollKeys[0],
            new RollKey( -8,-23, -4,-41,  1,-62, -10,-27,  4,-31, 10,-17, 15,-8,  5,-12),
            new RollKey(-10,-11,-19,-25,-16,-46, -21,-12, -8,-17,  8,-12, 25,-7,-10,-44),
            new RollKey( -6, -8,-20,-18,-21,-39, -24, -6,-10,-11, 12,-11, 30,-6,-18,-57),
            new RollKey( -5, -8,-18,-19,-19,-39, -22, -6, -8,-12, 13,-11, 31,-6,-15,-52),
            new RollKey( -4, -9,-13,-23,-10,-45, -16, -8, -3,-12, 13,-13, 29,-6,-10,-42),
            new RollKey( -6,-13, -7,-30,  0,-51,   0,-17, 13,-21, 11,-19, 20,-6,  2,-22),
            new RollKey( -5,-22,  0,-40,  6,-62,   4,-25, 16,-30, 12,-20, 11,-6,  9, -6),
            rollKeys[0]
        };

        // Cubic interpolation keeps the limbs moving through the keyed poses.
        // Angles are unwrapped so the late foot follows a full revolution.
        readonly struct RollCurve
        {
            readonly RollKey a,b,c,d;
            readonly float wa,wb,wc,wd;
            public RollCurve(float phase,RollKey[] keys)
            {
                int end=keys.Length-1;
                float tick=Mathf.Clamp01(phase)*end;
                int i=Mathf.Min(end-1,Mathf.FloorToInt(tick));
                a=keys[Mathf.Max(0,i-1)];
                b=keys[i];
                c=keys[i+1];
                d=keys[Mathf.Min(end,i+2)];
                float t=tick-i, t2=t*t, t3=t*t2;
                wa=-.5f*t+t2-.5f*t3;
                wb=1-2.5f*t2+1.5f*t3;
                wc=.5f*t+2*t2-1.5f*t3;
                wd=-.5f*t2+.5f*t3;
            }
            Vector2 V(Vector2 p,Vector2 q,Vector2 r,Vector2 s) => wa*p+wb*q+wc*r+wd*s;
            public Vector2 Hip => V(a.hip,b.hip,c.hip,d.hip);
            public Vector2 Chest => V(a.chest,b.chest,c.chest,d.chest);
            public Vector2 Head => V(a.head,b.head,c.head,d.head);
            public Vector2 Elbow => V(a.elbow,b.elbow,c.elbow,d.elbow);
            public Vector2 Hand => V(a.hand,b.hand,c.hand,d.hand);
            public Vector2 Knee => V(a.knee,b.knee,c.knee,d.knee);
            public Vector2 Ankle => V(a.ankle,b.ankle,c.ankle,d.ankle);
            public float Hood => wa*a.hoodPitch+wb*b.hoodPitch+wc*c.hoodPitch+wd*d.hoodPitch;
            public float Boot => wa*a.bootPitch+wb*b.bootPitch+wc*c.bootPitch+wd*d.bootPitch;
        }

        enum RollPart { Leg, Arm, Jacket, Pack, Head }
        struct RollGroup
        {
            public RollPart part;
            public Vector2 a,b,c;
            public float depth, angle, side;
        }
        readonly RollGroup[] rollLayers = new RollGroup[7];

        void DrawRoll(Direction direction, float phase,bool slide)
        {
            if (trailView) trailView.enabled=false;
            if (contactView) contactView.enabled=false;
            Turning=false;
            var keys=slide?slideKeys:rollKeys;
            var body=new RollCurve(phase,keys);
            float yaw=(int)direction*Mathf.PI/4;
            var travel=new Vector2(Mathf.Cos(yaw),Mathf.Sin(yaw));
            float tuck=Mathf.Sin(phase*Mathf.PI);
            // A slight diagonal across one shoulder keeps the spine readable
            // when travelling due north/south. The ground path never deviates.
            var across=new Vector2(-travel.y,travel.x*.63f);
            var along=new Vector2(travel.x,travel.y*.64f)+across*(.31f*tuck*Mathf.Abs(travel.y));
            Vector2 Project(Vector2 p,float side=0) => along*p.x+across*side+new Vector2(0,p.y);
            float Depth(Vector2 p,float side=0) => p.x*travel.y + side*travel.x - .42f*p.y;
            float Pitch(float angle) => Mathf.Atan2(along.x*Mathf.Sin(angle),Mathf.Cos(angle)-along.y*Mathf.Sin(angle));
            int Facing(float angle, int count) =>
                Mathf.RoundToInt(Mathf.Atan2(travel.y*Mathf.Cos(angle),travel.x)*count/(2*Mathf.PI)) & (count-1);

            int groups=0, layer=0;
            void Add(RollGroup g)
            {
                int k=groups++;
                while(k>0 && rollLayers[k-1].depth>g.depth)
                {
                    rollLayers[k]=rollLayers[k-1];
                    --k;
                }
                rollLayers[k]=g;
            }
            void Link(int type,int slot,Vector2 a,Vector2 b,float length)
            {
                var delta=b-a;
                DrawLayer(layer++,type,slot,0,a,Mathf.Atan2(delta.y,delta.x),
                    Mathf.Clamp(delta.magnitude/length,.42f,1.45f),1);
            }

            var chest=body.Chest;
            var hips=body.Hip;
            var axis=(chest-hips).normalized;
            var back=new Vector2(axis.y,-axis.x);
            var packPoint=chest+back*(19-5*tuck)-axis*5;
            var spine=Project(chest)-Project(hips);
            float coatAngle=Mathf.Atan2(spine.x,-spine.y);
            var scarfOrigin=chest+back*11+axis*9;
            for(int j=0;j<2;j++)
            {
                float side=j==0?-1:1;
                var start=Project(scarfOrigin,side*5);
                var flutter=Mathf.Sin(phase*11+side)*6;
                var tail=along*(-39-15*tuck)+across*side*(6+10*tuck)
                    +new Vector2(0,14-27*tuck+side*8+flutter);
                DrawLayer(layer++,0,4,j,start,Mathf.Atan2(tail.y,tail.x),tail.magnitude/55,side);
                DrawLayer(layer++,1,1,0,Project(hips+axis*8,side*6),coatAngle-.26f*side,side,1-.33f*tuck);
            }
            Add(new RollGroup {part=RollPart.Jacket, depth=Depth(chest), a=Project(chest), angle=coatAngle});
            Add(new RollGroup {part=RollPart.Pack, depth=Depth(packPoint)-3, a=Project(packPoint), angle=coatAngle});
            Add(new RollGroup {part=RollPart.Head, depth=Depth(body.Head)+3, a=Project(body.Head), angle=body.Hood});
            for(int side=-1;side<=1;side+=2)
            {
                // Stagger the boot and hand clocks. One heel drives the push,
                // one hand receives the dive and the lead foot finds ground first.
                var limbs=new RollCurve(phase+side*.023f*tuck,keys);
                var knee=limbs.Knee+new Vector2(-side*3*(1-tuck),0);
                var heel=limbs.Ankle+new Vector2(-side*8*(1-tuck),0);
                if(slide && side>0)
                {
                    knee+=new Vector2(-7,-10)*tuck;
                    heel+=new Vector2(-26,0)*tuck;
                }
                Add(new RollGroup {part=RollPart.Leg, depth=Depth(knee,side*9),
                    a=Project(hips,side*6), b=Project(knee,side*9), c=Project(heel,side*11),
                    angle=limbs.Boot,side=side});
                Add(new RollGroup {part=RollPart.Arm, depth=Depth(limbs.Elbow,side*14),
                    a=Project(chest+back*2,side*12), b=Project(limbs.Elbow,side*15),
                    c=Project(limbs.Hand,side*11), angle=limbs.Hood,side=side});
            }

            // Reuse the rig's painter slots, leaving their sortingOrder intact.
            for(int i=0;i<groups;i++)
            {
                var g=rollLayers[i];
                switch(g.part)
                {
                    case RollPart.Leg:
                        Link(2,2,g.a,g.b,19);
                        Link(3,2,g.b,g.c,18);
                        DrawLayer(layer++,4,2,0,g.b,Pitch(g.angle),1,1);
                        DrawLayer(layer++,5,2,Facing(g.angle,8),g.c,Pitch(g.angle),1,1);
                        break;
                    case RollPart.Arm:
                        Link(9,1,g.a,g.b,16);
                        Link(10,1,g.b,g.c,14);
                        DrawLayer(layer++,11,1,0,g.c,Pitch(g.angle),g.side,1);
                        break;
                    case RollPart.Jacket:
                        DrawLayer(layer++,6,1,0,g.a,g.angle,travel.x<-.01f?-1:1,1);
                        break;
                    case RollPart.Pack:
                        DrawLayer(layer++,7,3,0,g.a,g.angle+.2f*travel.x,.77f+.23f*Mathf.Abs(travel.y),1);
                        break;
                    case RollPart.Head:
                        DrawLayer(layer++,8,0,Facing(g.angle,16),g.a,Pitch(g.angle),1,1);
                        break;
                }
            }
            for(int i=layer;i<views.Length;i++) views[i].enabled=false;
            MuzzleLocal=ToLocal(Project(chest));
            if (muzzleMarker && muzzleMarker.parent==transform) muzzleMarker.localPosition=MuzzleLocal;
        }
    }
}
