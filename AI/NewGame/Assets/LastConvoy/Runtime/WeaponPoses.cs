using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace LastConvoy
{
    // Upper-body solvers work in the same y-down drawing units as Skeleton.bytes.
    // All clocks come from combat. Repainting the wardrobe never advances a pose.
    public sealed partial class ConvoyLayerPreview
    {
        public Vector2 OffMuzzleLocal { get; private set; }
        readonly Sprite[,] pistols = new Sprite[2,16];
        readonly Sprite[] flares = new Sprite[2];
        readonly Dictionary<int,Sprite> weaponIcons = new Dictionary<int,Sprite>();
        readonly List<Sprite> arsenalPieces = new List<Sprite>();
        Sprite hatchet, sweep, glint, burst;
        SpriteRenderer mainHand, offHand, mainFlash, offFlash, bladeArc, bladeSpark;

        public Sprite WeaponIcon(int index) => weaponIcons.TryGetValue(index,out var icon) ? icon : null;

        void InitWeaponPoses()
        {
            InitReloadArt();
            var sheet = Resources.Load<Texture2D>(Root+"Arsenal");
            var catalog = Resources.Load<TextAsset>(Root+"Arsenal");
            var set = catalog ? JsonUtility.FromJson<Atlas>(catalog.text) : null;
            if (!sheet || set?.entries==null || sheet.width!=set.width || sheet.height!=set.height)
            {
                Debug.LogError("Check Arsenal.json and unscaled Arsenal.png.",this);
                enabled=false;
                return;
            }
            foreach (var p in set.entries)
            {
                var r=new Rect(p.x,sheet.height-p.y-p.h,p.w,p.h);
                var origin=new Vector2((float)p.px/p.w,1f-(float)p.py/p.h);
                var sprite=Sprite.Create(sheet,r,origin,Units*set.ratio,0,SpriteMeshType.FullRect);
                sprite.name=p.name+"_"+p.id+"_"+p.i;
                arsenalPieces.Add(sprite);
                switch (p.name)
                {
                    case "icon": weaponIcons.Add(p.id,sprite); break;
                    case "pistol": pistols[p.id,p.i]=sprite; break;
                    case "flash": flares[p.id]=sprite; break;
                    case "axe": hatchet=sprite; break;
                    case "sweep": sweep=sprite; break;
                    case "glint": glint=sprite; break;
                    case "burst": burst=sprite; break;
                }
            }
        }

        void ClearWeaponPoses()
        {
            OffMuzzleLocal=Vector2.zero;
            foreach (var prop in reloadProps) if (prop) prop.enabled=false;
            if (!mainHand) return;
            mainHand.enabled=offHand.enabled=mainFlash.enabled=offFlash.enabled=false;
            bladeArc.enabled=bladeSpark.enabled=false;
        }

        void DisposeWeaponPoses()
        {
            foreach (var prop in reloadProps) if (prop) Destroy(prop.gameObject);
            foreach (var layer in new[]{mainHand,offHand,mainFlash,offFlash,bladeArc,bladeSpark})
                if (layer) Destroy(layer.gameObject);
            foreach (var s in arsenalPieces) if (s) Destroy(s);
        }

        struct Torso
        {
            public Vector2 hips, chest, hood, pack, facing, axis, left, right;
            public float hoodAngle, packAngle, packScale;
            public int hoodImage;
            public void Shift(Vector2 delta,float tilt)
            {
                chest+=delta;
                left+=delta; right+=delta;
                hood+=delta+new Vector2(tilt*10,0);
                pack+=delta*.86f;
                hoodAngle+=tilt;
                packAngle+=tilt*.63f;
            }
        }

        Torso ReadTorso(BinaryReader input,int record)
        {
            input.BaseStream.Position=record*RecordSize+8;
            var t=new Torso();
            t.axis=ReadV(input);
            float kick=input.ReadSingle();
            input.ReadSingle();
            t.hips=ReadV(input);
            t.facing=ReadV(input);
            t.left=ReadV(input); t.right=ReadV(input);
            input.ReadSingle();
            float lookX=input.ReadSingle();
            input.BaseStream.Position+=12*24; // ribbons, tails, both legs
            for(int i=12;i<Channels;i++)
            {
                int type=input.ReadByte();
                input.ReadByte();
                int image=input.ReadByte();
                input.ReadByte();
                if (type>=9) continue; // These sockets are solved here.
                Vector2 point=ReadV(input);
                float angle=input.ReadSingle(),scaleX=input.ReadSingle();
                input.ReadSingle();
                if (type==6) t.chest=point;
                else if (type==7)
                {
                    t.pack=point-Vector2.up*(1.6f*kick);
                    t.packAngle=angle; t.packScale=scaleX;
                }
                else if (type==8)
                {
                    t.hood=point+Vector2.right*(2*lookX*kick);
                    t.hoodImage=image; t.hoodAngle=angle+.081f*lookX*kick;
                }
            }
            // Transfer the authored turn onto the current stride and undo its
            // baked rifle kick before applying each independent hand impulse.
            var look=Turning ? (Direction)(Mathf.RoundToInt(Mathf.Atan2(t.axis.y,t.axis.x)*4/Mathf.PI)&7) : aim;
            DrawLocomotion(look,12,out var hips);
            var offset=hips-t.hips+new Vector2(3*t.facing.x*kick,1.7f*kick);
            t.hips=hips; t.left+=offset; t.right+=offset;
            t.chest+=offset; t.hood+=offset; t.pack+=offset;
            if (!Turning) t.axis=ArsenalDir((int)aim*Mathf.PI/4);
            return t;
        }

        static Vector2 ArsenalDir(float angle) => new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
        static Vector2 DrawAim(Vector2 world,Vector2 fallback) =>
            world.sqrMagnitude>.0001f ? new Vector2(world.x,-world.y).normalized : fallback;

        void DrawWeaponPose(BinaryReader input,int record,ActionPose pose)
        {
            if (trailView) trailView.enabled=false;
            if (contactView) contactView.enabled=false;
            if (!mainHand)
            {
                mainHand=EffectLayer("Right pistol",0);
                offHand=EffectLayer("Left pistol",0);
                mainFlash=EffectLayer("Right flash",48);
                offFlash=EffectLayer("Left flash",49);
                bladeArc=EffectLayer("Axe edge trail",-1);
                bladeSpark=EffectLayer("Axe contact",52);
            }
            var body=ReadTorso(input,record);
            if (pose.weapon.family==WeaponFamily.Dual) DualPose(body,pose);
            else AxePose(body,pose);
            if (muzzleMarker && muzzleMarker.parent==transform)
                muzzleMarker.localPosition=MuzzleLocal;
        }

        static void PlaceOverlay(SpriteRenderer layer,Sprite art,Vector2 at,float angle,
                                 float sx=1,float sy=1,float opacity=1)
        {
            layer.sprite=art;
            layer.transform.localPosition=ToLocal(at);
            layer.transform.localRotation=Quaternion.Euler(0,0,-angle*Mathf.Rad2Deg);
            layer.transform.localScale=new Vector3(sx,sy,1);
            layer.color=new Color(1,1,1,opacity);
            layer.enabled=true;
        }

        void Jacket(ref int n,Torso b)
        {
            var span=b.chest-b.hips;
            DrawLayer(n++,6,1,0,b.chest,Mathf.Atan2(span.x,-span.y),b.facing.x<0?-1:1,
                Mathf.Clamp(-span.y/19.5f,.73f,1.28f));
        }
        void Hood(ref int n,Torso b) => DrawLayer(n++,8,0,b.hoodImage,b.hood,b.hoodAngle,1,1);
        void Pack(ref int n,Torso b) => DrawLayer(n++,7,3,0,b.pack,b.packAngle,b.packScale,1);
        void Reach(ref int n,Torso b,int side,Vector2 hand)
        {
            Vector2 shoulder=side==1?b.right:b.left;
            for(int type=9;type<=10;type++)
            {
                Sleeve(type,side,shoulder,hand,b.facing,0,out var pos,out float a,out float sx);
                DrawLayer(n++,type,1,0,pos,a,sx,1);
            }
        }
        void Glove(ref int n,int side,Vector2 hand,Vector2 axis) =>
            DrawLayer(n++,11,1,0,hand,-side*axis.x*.22f,side,1);

        void PistolArm(ref int n,Torso body,int side,Vector2 dir,float age,float phase)
        {
            bool primary=side==1;
            int h=primary?0:1;
            float kick=Kick(age);
            float yaw=Mathf.Atan2(dir.y,dir.x)-dir.x*(.19f*kick-.054f*Rebound(age));
            var shoulder=primary?body.right:body.left;
            // Separate high/low hands even in strict profile. When firing
            // backward with the other arm, keep each elbow on its own side.
            var lateral=Vector2.Perpendicular(body.facing);
            var wrist=shoulder+dir*(22-7*kick)+
                new Vector2(9*side*lateral.x,6*side*lateral.y+6-3*kick);
            wrist=shoulder+Vector2.ClampMagnitude(wrist-shoulder,33);
            if (phase>0 && phase<1)
                FoldPistol(body,side,phase,ref wrist,ref yaw);
            int index=Mathf.RoundToInt(yaw*8/Mathf.PI)&15;
            float snap=index*Mathf.PI/8,sy=Mathf.Sin(snap);
            float stretch=1-.31f*Mathf.Max(sy,0)+.13f*Mathf.Max(-sy,0);
            float flip=Mathf.Cos(snap)<-.0001f?-1:1;
            var barrel=ArsenalDir(yaw);
            Vector2 tip=wrist+barrel*(34*stretch)-Vector2.Perpendicular(barrel)*(7*flip);
            var gun=primary?mainHand:offHand;
            Reach(ref n,body,side,wrist);
            gun.sortingOrder=2*n-1;
            if (phase>0 && phase<1)
                DrawPistolReload(h,phase,gun.sortingOrder-2,wrist,barrel,stretch,flip);
            PlaceOverlay(gun,pistols[h,index],wrist,yaw-snap);
            Glove(ref n,side,wrist,dir);
            if (primary) MuzzleLocal=ToLocal(tip);
            else OffMuzzleLocal=ToLocal(tip);
            if (age<.067f)
            {
                float pulse=.58f+.45f*Tween(age,0,.017f,0,1)-.6f*Tween(age,.023f,.067f,0,1);
                PlaceOverlay(primary?mainFlash:offFlash,flares[h],tip,yaw,pulse,pulse,
                    1-Tween(age,.025f,.067f,0,1));
            }
        }

        void DualPose(Torso b,ActionPose pose)
        {
            var right=Turning?b.axis:DrawAim(pose.rightAim,b.axis);
            var left=Turning?b.axis:DrawAim(pose.leftAim,right);
            float kr=Kick(pose.rightAge),kl=Kick(pose.leftAge);
            b.Shift(-(right*kr+left*kl)*2.1f-Vector2.up*(kr+kl),.054f*(kl-kr));
            float load=ReloadMotion.Lift(pose.reloadProgress);
            float delay=pose.weapon.handDelay;
            float rightPhase=pose.reloadProgress/(1-delay);
            float leftPhase=(pose.reloadProgress-delay)/(1-delay);
            b.Shift(new Vector2(0,4*load),.16f*b.axis.x*load);
            b.hood.y+=2.7f*load;
            int n=12;
            bool back=b.axis.y<-.29f;
            bool leftFirst=b.facing.x>0;
            bool behindL=left.y<-.29f || (leftFirst && left.y<.62f);
            bool behindR=right.y<-.29f || (!leftFirst && right.y<.62f);
            if (!back) Pack(ref n,b);
            if (behindL) PistolArm(ref n,b,-1,left,pose.leftAge,leftPhase);
            if (behindR) PistolArm(ref n,b,1,right,pose.rightAge,rightPhase);
            Jacket(ref n,b);
            if (back) Pack(ref n,b);
            Hood(ref n,b);
            if (!behindL) PistolArm(ref n,b,-1,left,pose.leftAge,leftPhase);
            if (!behindR) PistolArm(ref n,b,1,right,pose.rightAge,rightPhase);
            views[n].enabled=false; // the two independently ordered gun layers replace the rifle
        }

        void AxePose(Torso b,ActionPose pose)
        {
            // Contact and recovery use combat frames rather than an independent
            // clip timer. A miss jumps past the authored impact hold.
            var d=DrawAim(pose.rightAim,b.axis);
            float m=d.x<-.001f?-1:1;
            float face=Mathf.Atan2(d.y,Mathf.Abs(d.x));
            float charge=Mathf.Clamp01(pose.charge);
            float loaded=pose.charging || pose.swinging ? charge : 0;
            float cut=0,settle=0,returning=0,over=0,sparkAge=0;
            if (pose.swinging && pose.strike!=null)
            {
                float f=pose.swing*(pose.strike.length-1);
                int contact=pose.strike.contact,hold=pose.strike.hold;
                float attack=Mathf.Clamp01(f/Mathf.Max(1,contact));
                float follow=Mathf.Clamp01((f-contact-hold)/Mathf.Max(1,pose.strike.length-1-contact-hold));
                loaded=Mathf.Lerp(loaded,1,Tween(attack,0,.34f,0,1));
                cut=Tween(attack,.31f,1,0,1);
                over=Tween(follow,0,.29f,0,1);
                settle=Tween(follow,.20f,1,0,1);
                returning=Tween(follow,.30f,1,0,1);
                sparkAge=f-contact;
            }
            // The axe draws back over the opposite shoulder, swings to the
            // forward edge, then drags low before the arms recover their grip.
            float wind=loaded*(1-cut);
            float weight=cut*(1-settle);
            float force=.66f+.34f*charge;
            var shift=d*(10*weight*force-6*wind);
            shift.y=shift.y*.5f+5.4f*weight*force+2*wind;
            b.Shift(shift,m*(.17f*weight-.126f*wind));
            float rest=-.91f+face*.25f;
            float raised=-2.14f+face*.35f;
            float contactAngle=face*.82f-.106f;
            float shaft=Mathf.Lerp(rest,raised,loaded);
            shaft=Mathf.Lerp(shaft,contactAngle,cut)+over*.56f;
            shaft=Mathf.Lerp(shaft,rest,returning);
            float yaw=m>0?shaft:Mathf.PI-shaft;
            Vector2 axis=ArsenalDir(yaw);
            var carry=new Vector2(m*(15+4*Mathf.Abs(d.y)),6+5*d.y);
            var lift=new Vector2(m*(12-13*wind),-17-3*charge);
            var thrust=new Vector2(d.x*22,d.y*17+10+over*6);
            var offset=Vector2.Lerp(Vector2.Lerp(carry,lift,loaded),thrust,cut);
            var basePt=b.chest+Vector2.Lerp(offset,carry,returning);
            // When looking north the head of the axe passes behind the hood.
            // The leading hand slides down to meet the rear hand on contact.
            float slide=8+(1-weight)*4;
            var main=basePt-axis*8;
            var support=basePt+axis*slide;
            int near=m>0?1:-1;
            bool back=d.y<-.40f && wind<.5f;
            bool raisedHigh=wind>.34f;
            int n=12;
            if (!back) Pack(ref n,b);
            Reach(ref n,b,-near,near==1?support:main);
            if (!back) Jacket(ref n,b);
            if (!back && !raisedHigh) Hood(ref n,b);
            Reach(ref n,b,near,near==1?main:support);
            PlaceOverlay(views[n++],hatchet,basePt,yaw,1,m);
            Glove(ref n,-1,support,axis);
            Glove(ref n,1,main,axis);
            if (back)
            {
                Jacket(ref n,b);
                Pack(ref n,b);
            }
            if (back || raisedHigh) Hood(ref n,b);
            Vector2 tip=basePt+axis*96+Vector2.Perpendicular(axis)*(32*m);
            MuzzleLocal=ToLocal(tip);
            if (cut>.09f && settle<.82f)
            {
                float trailOpacity=Tween(cut,.09f,.9f,0,1)*(1-Tween(settle,0,.82f,0,1));
                // Lead with the cutting edge rather than the handle.
                float angle=yaw+.322f*m;
                PlaceOverlay(bladeArc,sweep,basePt,angle,1,m,trailOpacity*force);
            }
            if (pose.impact && pose.swinging && sparkAge>=0 && sparkAge<11)
            {
                float k=force*(.63f+.60f*Tween(sparkAge,0,6,0,1));
                PlaceOverlay(bladeSpark,burst,tip,.06f*sparkAge,k,k,1-Tween(sparkAge,3,11,0,1));
            }
            else if (pose.charging && charge>.70f)
            {
                float k=Tween(charge,.7f,1,.04f,.87f);
                PlaceOverlay(bladeSpark,glint,tip,charge*2.4f,k,k);
            }
        }
    }
}
