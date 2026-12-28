using UnityEngine;

namespace LastConvoy
{
    // Truck sprites share a pivot and turn together. The gun is on a separate
    // world-space pivot so steering never changes the player's firing angle.
    internal sealed class HighwayVehicle
    {
        readonly Transform chassis;
        readonly SpriteRenderer[] stack;
        readonly SpriteRenderer brakes;
        readonly VehicleBuild build;
        readonly FarmWeaponFx fx;
        const float Pixel=FarmMap.Px;

        public HighwayVehicle(Transform root,FarmWeaponFx effects,VehicleBuild build)
        {
            fx=effects;
            this.build=build;
            chassis=new GameObject(build.chassis).transform;
            chassis.SetParent(root,false);
            stack=CreateLayers(chassis,build,1000);
            brakes=Layer(chassis,build.brakeLights,1010);
        }

        static SpriteRenderer Layer(Transform parent,Sprite art,int order)
        {
            var sprite=new GameObject(art.name).AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(parent,false);
            sprite.sprite=art;
            sprite.sortingOrder=order;
            return sprite;
        }

        public static SpriteRenderer[] CreateLayers(Transform parent,VehicleBuild build,int order)
        {
            var views=new SpriteRenderer[build.layers.Length];
            for(int i=0;i<views.Length;i++)
            {
                var layer=build.layers[i];
                views[i]=Layer(parent,layer.sprite,order+i);
                views[i].transform.localPosition=layer.anchor*Pixel;
            }
            return views;
        }

        public void Draw(HighwayRun run,Quaternion rotation,float shotAge)
        {
            chassis.SetPositionAndRotation(run.Car,rotation);
            stack[0].sprite=(Mathf.FloorToInt(run.Distance*8)&1)==0?build.layers[0].sprite:build.secondTread;
            brakes.enabled=run.Braking;
            var tint=Color.Lerp(Color.white,new Color(1,.68f,.55f),run.Hurt);
            for(int i=1;i<stack.Length-1;i++) stack[i].color=tint;
            float recoil=Mathf.Clamp01(1-shotAge/.074f)*2.3f*Pixel;
            float angle=Mathf.Atan2(run.Aim.y,run.Aim.x)*Mathf.Rad2Deg;
            stack[stack.Length-1].transform.SetPositionAndRotation(run.Pivot-run.Aim*recoil,Quaternion.Euler(0,0,angle));
            fx.DriveTrails(run.Car,rotation,run.Distance,run.Health<run.Spec.health*.3f,build.exhaust);
        }
    }

    internal sealed partial class FarmWeaponFx
    {
        public void ScrollRoad(float scroll,float shift)
        {
            for(int i=0;i<bursts.Count;i++)
            {
                var e=bursts[i];
                if(!e.impact && e.age<.075f) e.start.x+=shift;
                else e.start.y-=scroll;
                bursts[i]=e;
            }
        }

        public void DriveTrails(Vector2 car,Quaternion angle,float distance,bool damaged,Vector2 outlet)
        {
            Stamp(11,car+new Vector2(5,-6)*Pixel,angle.eulerAngles.z*Mathf.Deg2Rad,131,187,Ground,.62f);
            for(int side=-1;side<=1;side+=2)
            {
                var exhaust=car+(Vector2)(angle*new Vector3(side*outlet.x,outlet.y))*Pixel;
                for(int j=0;j<4;j++)
                {
                    float t=Mathf.Repeat(distance*.39f+j*.25f+side*.07f,1);
                    float diameter=11+t*23;
                    var p=exhaust+new Vector2(side*t*8,-t*70)*Pixel;
                    Stamp(8,p,side*(t+j),diameter,diameter*1.25f,Ground+1,.42f*(1-t));
                }
            }
            if(!damaged) return;
            var hood=car+(Vector2)(angle*new Vector3(-28,61))*Pixel;
            for(int j=0;j<5;j++)
            {
                float t=Mathf.Repeat(distance*.36f+j*.2f,1);
                float size=(14+24*t)*Pixel;
                Draw(ammoSprites[8],hood+new Vector2(-t*16,-t*61)*Pixel,t+j,size,size,1011,Ink,.9f*(1-t));
            }
        }
    }
}
