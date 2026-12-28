using UnityEngine;

namespace LastConvoy
{
    public sealed partial class ConvoyLayerPreview
    {
        // ReloadKit is a separate, 2x sheet. A reload style selects its
        // cartridge independently of the receiver art in Parts.
        enum LoadPart { Nails, Shells, Rifle, Cell, RightClip, LeftClip, Grenade, Snap }
        readonly Sprite[] reloadArt = new Sprite[8];
        readonly SpriteRenderer[] reloadProps = new SpriteRenderer[2];

        void InitReloadArt()
        {
            var sheet=Resources.Load<Texture2D>(Root+"ReloadKit");
            if (!sheet || sheet.width!=256 || sheet.height!=128)
            {
                Debug.LogError("Check unscaled ReloadKit.png.",this);
                enabled=false;
                return;
            }
            for (int i=0;i<reloadArt.Length;i++)
            {
                var rect=new Rect(i%4*64,64-i/4*64,64,64);
                var sprite=Sprite.Create(sheet,rect,new Vector2(.5f,.5f),Units*2,0,SpriteMeshType.FullRect);
                sprite.name="Reload "+(LoadPart)i;
                reloadArt[i]=sprite;
                arsenalPieces.Add(sprite);
            }
        }

        void Prop(int slot,LoadPart part,int order,Vector2 point,float angle,float flip,float size,float opacity)
        {
            if (opacity<=0 || size<=0) return;
            var view=reloadProps[slot];
            if (!view) view=reloadProps[slot]=EffectLayer("Reload prop "+slot,order);
            view.sortingOrder=order;
            PlaceOverlay(view,reloadArt[(int)part],point,angle,flip*size,size,opacity);
        }

        // Drawing space has positive Y down. A single combat sample determines
        // all targets, even after changing equipment or skipping part of a roll.
        struct ReloadMotion
        {
            public float phase, lift, side, reach, insert, tilt, back;
            float mount;
            public LoadPart part;
            public Vector2 socket, drumOffset;
            public bool active => phase>0 && phase<1;
            public static float Lift(float t) => Tween(t,0,.28f,0,1)-Tween(t,.68f,1,0,1);
            public ReloadMotion(float t) : this()
            {
                phase=t;
                lift=Lift(t);
            }

            public void Raise(WeaponSpec weapon,Vector2 hips,float lookX,ref Vector2 receiver,ref Vector2 dir)
            {
                part=weapon.reloadStyle switch
                {
                    ReloadStyle.Nails => LoadPart.Nails,
                    ReloadStyle.Shells => LoadPart.Shells,
                    ReloadStyle.Rifle => LoadPart.Rifle,
                    ReloadStyle.Cell => LoadPart.Cell,
                    ReloadStyle.Drum => LoadPart.Grenade,
                    _ => throw new System.InvalidOperationException("Invalid reload style for "+weapon.id)
                };
                mount=weapon.reloadMount;
                // Present the side of the weapon to the camera in the two
                // end-on views. Leave the feet and the recorded stride alone.
                side=lookX<-.1f ? -1 : 1;
                float rise=weapon.reloadTilt*Mathf.Deg2Rad;
                float forward=Mathf.Max(0,dir.y);
                back=Mathf.Max(0,-dir.y);
                float angle=-rise + .42f*forward - .16f*back;
                var at=hips+new Vector2(side*(13-17*forward+7*back),-4+3*forward-6*back);
                float lockIn=Tween(phase,.64f,.71f,0,1)-Tween(phase,.71f,.79f,0,1);
                at+=new Vector2(-2.5f*side,-3.6f)*lockIn;
                receiver=Vector2.Lerp(receiver,at,lift);
                var target=new Vector2(side*Mathf.Cos(angle),Mathf.Sin(angle));
                dir=Vector2.Lerp(dir,target,lift).normalized;

                reach=Tween(phase,.20f,.40f,0,1)-Tween(phase,.55f,.71f,0,1);
                insert=Tween(phase,.55f,.71f,0,1);
                if (part==LoadPart.Grenade)
                    drumOffset=new Vector2(3*side,9)*(Tween(phase,.18f,.34f,0,1)-Tween(phase,.68f,.80f,0,1));
            }

            public Vector2 TakeAmmo(Vector2 hips,Vector2 root,Vector2 dir,float length,Vector2 support)
            {
                float drop=part==LoadPart.Grenade ? 6 : 3;
                socket=root+dir*(mount*length)+new Vector2(0,drop)+drumOffset;
                tilt=Mathf.Atan2(dir.y*side,Mathf.Abs(dir.x))*.62f;
                var down=new Vector2(-Mathf.Sin(tilt),Mathf.Cos(tilt));
                // Pick up close to the belt, swing out past the trigger hand
                // and then drive the cartridge up into its socket.
                float sweep=Tween(phase,.36f,.56f,0,1);
                var belt=hips+new Vector2(side*Mathf.Lerp(9+14*back,29+6*back,sweep),13+3*sweep);
                var hand=Vector2.Lerp(socket+down*(12-5*insert),belt,reach);
                hand.y+=3*Mathf.Sin(reach*Mathf.PI);
                float grab=Tween(phase,.09f,.24f,0,1)-Tween(phase,.73f,.87f,0,1);
                return Vector2.Lerp(support,hand,grab);
            }
        }

        void DrawReload(ReloadMotion motion,int order,Vector2 hand)
        {
            float t=motion.phase,side=motion.side;
            // A loose magazine tumbles out. The shell pair and the six-round
            // drum are fed directly, without dropping a spare drum or shells.
            if ((motion.part==LoadPart.Rifle || motion.part==LoadPart.Cell) && t>.21f && t<.47f)
            {
                float q=(t-.21f)/.26f;
                var fall=motion.socket+new Vector2(15*side*q,5+35*q*q);
                Prop(0,motion.part,order,fall,motion.tilt+side*q*1.7f,side,1,
                    Tween(t,.21f,.25f,0,1)-Tween(t,.36f,.47f,0,1));
            }
            if (t>.37f && t<.75f)
            {
                float angle=Mathf.Lerp(side*.74f,motion.tilt,motion.insert);
                var axis=new Vector2(-Mathf.Sin(angle),Mathf.Cos(angle));
                var point=hand-axis*9;
                float alpha=Tween(t,.37f,.43f,0,1)-Tween(t,.68f,.75f,0,1);
                // The drum already occupies the layer just above the receiver.
                int ammoOrder=motion.part==LoadPart.Grenade ? order+2 : order;
                Prop(1,motion.part,ammoOrder,point,angle,side,1.12f,alpha);
            }
            float snap=Tween(t,.68f,.71f,0,1)-Tween(t,.72f,.81f,0,1);
            Prop(0,LoadPart.Snap,order+4,motion.socket+new Vector2(8*side,-4),0,side,snap,1);
        }

        // Seat each pistol onto a fresh magazine at the belt, right first.
        // Wrist rotation and the grip base use the same projection as Arsenal.
        static void FoldPistol(Torso body,int side,float phase,ref Vector2 wrist,ref float yaw)
        {
            float fold=ReloadMotion.Lift(phase);
            float seat=Tween(phase,.46f,.63f,0,1)-Tween(phase,.63f,.74f,0,1);
            bool profile=Mathf.Abs(body.axis.y)<.3f;
            float outwards=profile ? Mathf.Sign(body.axis.x) : -side*Mathf.Sign(body.axis.y);
            bool far=profile && side*outwards<0;
            float angle=far ? -.79f : -.32f;
            var socket=body.hips+new Vector2(outwards*(profile ? (far?32:14) : 25),far?-12:-3);
            socket.y+=seat*9;
            wrist=Vector2.Lerp(wrist,socket,fold);
            float delta=Mathf.Atan2(Mathf.Sin(angle),outwards*Mathf.Cos(angle))-yaw;
            yaw+=fold*Mathf.Atan2(Mathf.Sin(delta),Mathf.Cos(delta));
        }

        void DrawPistolReload(int h,float t,int order,Vector2 wrist,Vector2 barrel,float stretch,float flip)
        {
            var down=Vector2.Perpendicular(barrel)*flip;
            var socket=wrist-barrel*(6*stretch)+down*11.5f;
            var part=h==0?LoadPart.RightClip:LoadPart.LeftClip;
            float angle=Mathf.Atan2(-down.x,down.y);
            if (t>.15f && t<.39f)
            {
                float q=(t-.15f)/.24f;
                var drop=down*(4+8*q)+new Vector2(-flip*q*9,25*q*q);
                Prop(h,part,order,socket+drop,angle-flip*q*1.2f,flip,1,
                    Tween(t,.15f,.19f,0,1)-Tween(t,.29f,.39f,0,1));
            }
            if (t>.39f && t<.65f)
            {
                float feed=Tween(t,.45f,.63f,0,1);
                Prop(h,part,order,socket+down*(8-11*feed),angle,flip,1,
                    Tween(t,.39f,.45f,0,1)-Tween(t,.59f,.65f,0,1));
            }
            float snap=Tween(t,.65f,.69f,0,1)-Tween(t,.70f,.79f,0,1);
            Prop(h,LoadPart.Snap,order+2,socket+new Vector2(6*flip,0),1.3f*flip,flip,snap,1);
        }
    }
}
