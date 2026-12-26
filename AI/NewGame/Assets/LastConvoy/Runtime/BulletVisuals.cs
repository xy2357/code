using System.Collections.Generic;
using UnityEngine;

namespace LastConvoy
{
    internal sealed partial class FarmWeaponFx
    {
        // Fixed-size art cells. The renderer reuses the existing weapon FX pool.
        readonly Sprite[] ammoSprites = new Sprite[12];
        readonly List<Burst> bursts = new List<Burst>(24);
        int dischargeSerial;
        struct Burst
        {
            public BulletKind kind;
            public Vector2 start, direction;
            public float age, spin;
            public bool impact;
        }

        void PrepareRounds()
        {
            var sheet=Resources.Load<Texture2D>("ConvoyLayers/Cartridges");
            for(int i=0;i<ammoSprites.Length;i++)
            {
                ammoSprites[i]=Cut(sheet,new Rect(i%4*128,(2-i/4)*128,128,128),128,i==6?.11f:.5f);
                ammoSprites[i].name="RoundFX "+i;
            }
        }

        void Stamp(int id, Vector2 at, float angle, float w, float h, int depth, float alpha=1) =>
            Draw(ammoSprites[id], at, angle, w*Pixel, h*Pixel, depth, Color.white, alpha);

        // Direction and position come from the sweep that handles damage.
        // No line to the target. Only a few pixels of air behind this projectile.
        public void Round(Vector2 at, Vector2 direction, BulletKind kind, float traveledPixels)
        {
            if (traveledPixels<1) return;
            bool small=kind==BulletKind.Buckshot, rifle=kind==BulletKind.Rifle;
            float size=small ? 7.4f : rifle ? 19 : 13;
            float height=small ? 7.4f : rifle ? 11 : 10;
            float tail=Mathf.Min(traveledPixels*.6f, small ? 6 : rifle ? 17 : 9);
            float angle=Angle(direction);
            var behind=at-direction*((.45f*size+tail*.5f)*Pixel);
            if (!small) Stamp(11,at+new Vector2(1,-13)*Pixel,0, size*.88f,5,Ground+3,.25f);
            Stamp(3,behind,angle,tail,small ? 4 : 7,Air+4,small?.78f:.96f);
            Stamp((int)kind-1,at,angle,size,height,Air+5);
        }

        public void Discharge(Vector2 muzzle, Vector2 direction, BulletKind kind, int hand)
        {
            var e=new Burst {start=muzzle,direction=direction,kind=kind,
                spin=((++dischargeSerial*7)%11-5)*.096f+(hand==0?.3f:-.3f)};
            bursts.Add(e);
            PaintBurst(e);
        }

        public void HitRound(Vector2 at, Vector2 direction, BulletKind kind)
        {
            var e=new Burst {start=at,direction=direction,kind=kind,impact=true,
                spin=(bursts.Count%5-2)*.28f};
            bursts.Add(e);
            PaintBurst(e);
        }

        void AdvanceBursts(float dt)
        {
            for(int i=bursts.Count-1;i>=0;i--)
            {
                var e=bursts[i];
                e.age+=dt;
                if(e.age>=(e.impact?.18f:.51f)) { bursts.RemoveAt(i); continue; }
                bursts[i]=e;
                PaintBurst(e);
            }
        }

        void PaintBurst(Burst e)
        {
            float t=e.age;
            bool scatter=e.kind==BulletKind.Buckshot;
            bool pistol=e.kind==BulletKind.Pistol;
            var dir=e.direction;
            float angle=Angle(dir);
            if(e.impact)
            {
                float u=t/.18f;
                float pop=scatter?12:pistol?20:25;
                if(t<.094f)
                {
                    float s=pop*(.7f+.43f*Mathf.Sin(33*t));
                    Stamp(7,e.start,angle+e.spin+t*2,s,s,Air+8,Mathf.Clamp01((.094f-t)*20));
                }
                for(int j=0;j<(scatter?2:4);j++)
                {
                    float a=angle+1.5f+1.13f*j+e.spin;
                    float d=(3+u*(j%2==0?25:17))*(scatter?.59f:1);
                    var p=e.start+(Unit(a)*d+Vector2.down*(u*u*6))*Pixel;
                    Stamp(j%3==2?10:9,p,a+u*.4f,10-6*u,6-3*u,Air+9,(1-u)*1.65f);
                }
                return;
            }
            // The dual rig has its own left and right flash sprites.
            if(!pistol && t<.075f)
            {
                float v=t/.075f;
                float s=(scatter?29:23)*(1-.64f*v);
                Stamp(6,e.start,angle,s,scatter?s*.89f:s*.65f,Air+6,1-v*v);
            }
            if(!pistol && t<.19f)
            {
                float v=t/.19f;
                var p=e.start+(dir*(4+13*v)+Vector2.up*(11*v))*Pixel;
                float size=(scatter?16:10)*(1+v*.35f);
                Stamp(8,p,e.spin+.45f*v,size,size,Air+3,.55f*(1-v));
            }

            // A short parabolic ejection and a smaller bounce after landing.
            float side=dir.x>=0?1:-1;
            var port=e.start-dir*((pistol?12:22)*Pixel);
            float run=Mathf.Min(1,t/.35f);
            var drift=new Vector2(-side*(16+9*e.spin),-18+5*e.spin);
            var ground=port+drift*(run*Pixel);
            float lift=t<.24f ? (1-t/.24f)*(17+(52+14*e.spin)*t/.24f)
                : t<.35f ? 4*Mathf.Sin((t-.24f)*Mathf.PI/.11f) : 0;
            var shell=ground+Vector2.up*(lift*Pixel);
            float fade=Mathf.Clamp01((.51f-t)*7);
            Stamp(11,ground,0,7,3,Ground+2,fade*.36f);
            Stamp(scatter?5:4,shell,e.spin+run*(8+e.spin)*side,scatter?9:pistol?6:8,
                  scatter?7:6.4f,lift>1?Air+1:Ground+3,fade);
        }
    }
}
