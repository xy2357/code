using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace LastConvoy
{
    // Camera and crosshair stay in the farm's 40 x 22.5 orthographic frame.
    // World distance moves the asphalt, roadside actors and ground effects.
    public sealed class HighwayRun : IDisposable
    {
        const float CarY=-3.86f;
        const float Px=FarmMap.Px;
        internal readonly VehicleBuild vehicle;
        float Barrel => vehicle.barrel*Px;
        public VehicleKit Kit => vehicle.kit.Copy();
        public Vector2 LastMuzzle { get; private set; }
        readonly HighwaySettings spec;
        readonly List<FarmEnemy> enemies;
        readonly Vector2[] separation,positions;
        readonly Func<int,Vector2,FarmEnemy> spawn;
        readonly System.Random traffic,spread;
        readonly Transform root;
        readonly HighwayScenery scenery;
        readonly HighwayVehicle truck;
        readonly FarmWeaponFx fx;
        readonly List<Round> rounds=new List<Round>(24);
        struct Round
        {
            public Vector2 position,direction;
            public float distance;
            public int pierceLeft;
        }

        public float Distance { get; private set; }
        public float Speed { get; private set; }
        public float Elapsed { get; private set; }
        public int Kills { get; private set; }
        public int Health { get; private set; }
        public int LeftSpawns { get; private set; }
        public int RightSpawns { get; private set; }
        public int Ammo { get; private set; }
        public int Shots { get; private set; }
        public int Impacts { get; private set; }
        public int BulletsInFlight => rounds.Count;
        public Vector2 Car { get; private set; }
        public Vector2 Aim { get; private set; }=Vector2.up;
        public Vector2 Pivot => Car+(Vector2)(rotation*(Vector3)(vehicle.turret*Px));
        public bool Arrived => spec.distance>0 && Distance>=spec.distance;
        public bool Reloading => reload>0;
        public float ReloadProgress => reload>0?1-reload/spec.reloadSeconds:0;
        public HighwaySettings CopySettings() => spec.Copy();
        internal HighwaySettings Spec => spec;
        internal float Hurt => Mathf.Clamp01(1-(spec.impactGuard-shield)/.16f);
        internal bool Braking { get; private set; }
        internal Vector2 Sight { get; private set; }
        internal bool Tracking { get; private set; }
        float offset,sideSpeed,yaw,cooldown,reload,spawnIn,shield,shotAge=5;
        Quaternion rotation=Quaternion.identity;

        internal HighwayRun(Transform parent,VehicleBuild build,FarmWeaponFx effects,
                            List<FarmEnemy> enemies,Func<int,Vector2,FarmEnemy> spawn)
        {
            vehicle=build;
            spec=build.stats;
            this.enemies=enemies;
            this.spawn=spawn;
            fx=effects;
            traffic=new System.Random(spec.seed);
            spread=new System.Random(spec.seed^0x506b);
            separation=new Vector2[spec.enemyCap];
            positions=new Vector2[spec.enemyCap];
            root=new GameObject("Route 07 • Highway").transform;
            root.SetParent(parent,false);
            scenery=new HighwayScenery(root,spec,spec.seed);
            truck=new HighwayVehicle(root,fx,build);
            Speed=spec.cruiseSpeed;
            Health=spec.health;
            Ammo=spec.magazine;
            Car=new Vector2(HighwayScenery.Center(CarY),CarY);
            Sight=Pivot+Vector2.up*8;
            fx.BeginFrame(0);
            truck.Draw(this,rotation,shotAge);
            fx.EndFrame();
            SpawnSides(true);
            spawnIn=spec.spawnInterval*.55f;
        }

        internal void Step(float dt,Vector2 input,Vector2 cursor,bool manual,bool automatic)
        {
            if(dt<=0 || Arrived || Health==0) return;
            Elapsed+=dt;
            shield-=dt;
            shotAge+=dt;
            Braking=input.y<0;
            float desired=Braking ? spec.minSpeed : input.y>0 ? spec.maxSpeed : spec.cruiseSpeed;
            Speed=Mathf.MoveTowards(Speed,desired,(Braking?12:7)*dt);
            float scroll=Speed*dt;
            Distance+=scroll;
            if(spec.distance>0) Distance=Mathf.Min(Distance,spec.distance);
            float margin=spec.roadHalfWidth-(vehicle.halfWidth*Px+.65f);
            sideSpeed=Mathf.MoveTowards(sideSpeed,input.x*spec.steerSpeed,dt*spec.steerSpeed*6.4f);
            float priorX=Car.x;
            offset=Mathf.Clamp(offset+sideSpeed*dt,-margin,margin);
            if(Mathf.Abs(offset)>=margin && sideSpeed*offset>0) sideSpeed=0;
            Car=new Vector2(HighwayScenery.Center(Distance+CarY)+offset,CarY);
            float steer=Mathf.Atan2(priorX-Car.x,scroll)*Mathf.Rad2Deg;
            yaw=Mathf.Lerp(yaw,Mathf.Clamp(steer*.53f,-22,22),1-Mathf.Exp(-10*dt));
            rotation=Quaternion.Euler(0,0,yaw);
            scenery.Scroll(Distance);
            fx.ScrollRoad(scroll,Car.x-priorX);
            fx.BeginFrame(dt);
            AdvanceCrowd(dt,scroll);
            if(Health>0)
            {
                Gun(dt,cursor,manual,automatic);
                AdvanceRounds(dt);
                // Measure travel in seconds at cruise speed so accelerating
                // cannot stretch the gaps between groups.
                spawnIn-=scroll/vehicle.basis.cruiseSpeed;
                if(spawnIn<=0)
                {
                    SpawnSides(false);
                    spawnIn+=spec.spawnInterval;
                }
            }
            truck.Draw(this,rotation,shotAge);
            fx.EndFrame();
        }

        void SpawnSides(bool initial)
        {
            // Admit pairs so a full pool cannot permanently starve one shoulder.
            int pairs=Math.Min(spec.pack,(spec.enemyCap-enemies.Count)/2);
            for(int i=0;i<pairs;i++)
            for(int side=-1;side<=1;side+=2)
            {
                int roll=traffic.Next(100);
                int kind=roll<12?2:roll<47?1:0;
                // Loosely stagger groups across the edge lane and shoulder,
                // keeping even the back row near the screen when it starts.
                int row=i/3, column=i%3;
                float y=(initial?4.0f:11.4f)+row*1.55f+column*.34f+(float)traffic.NextDouble()*1.1f;
                float verge=spec.roadHalfWidth+1.65f-column*1.86f
                            -(row%2)*.68f+(float)traffic.NextDouble()*.88f;
                var point=new Vector2(HighwayScenery.Center(Distance+y)+verge*side,y);
                var actor=spawn(kind,point);
                actor.EnterRoad(Speed);
                if(side<0) LeftSpawns++; else RightSpawns++;
            }
        }

        void AdvanceCrowd(float dt,float scroll)
        {
            Array.Clear(separation,0,enemies.Count);
            for(int i=0;i<enemies.Count;i++)
            {
                var a=enemies[i];
                if(!a.Alive) continue;
                Vector2 p=positions[i]=a.Position;
                for(int j=0;j<i;j++)
                {
                    var b=enemies[j];
                    if(!b.Alive) continue;
                    Vector2 d=p-positions[j];
                    if(d.sqrMagnitude>=1.17f) continue;
                    var push=d.sqrMagnitude<.0001f?Vector2.right:d.normalized;
                    push*=Mathf.Max(0,1.08f-d.magnitude)*3.2f;
                    separation[i]+=push;
                    separation[j]-=push;
                }
            }
            var inverse=Quaternion.Inverse(rotation);
            for(int i=enemies.Count-1;i>=0;i--)
            {
                var enemy=enemies[i];
                enemy.Chase(dt,scroll,Car,spec.enemySpeed,separation[i]);
                if(!enemy.gameObject.activeSelf || enemy.Position.y < -13.4f)
                {
                    enemy.gameObject.SetActive(false);
                    enemies.RemoveAt(i);
                    continue;
                }
                if(!enemy.Alive) continue;
                var local=inverse*(enemy.Position-Car);
                if(Mathf.Abs(local.x)>vehicle.halfWidth*Px+enemy.Radius ||
                   local.y>vehicle.front*Px+enemy.Radius || local.y< -vehicle.rear*Px-enemy.Radius)
                    continue;
                var away=(enemy.Position-Car).normalized;
                enemy.Damage(enemy.Health,away*10);
                fx.HitRound(enemy.Chest,away,BulletKind.Rifle);
                Impacts++;
                if(shield>0 || spec.impactDamage==0) continue;
                Health=Math.Max(0,Health-spec.impactDamage);
                shield=spec.impactGuard;
            }
        }

        public void Reload()
        {
            if(!Reloading && Ammo<spec.magazine) reload=spec.reloadSeconds;
        }

        void Gun(float dt,Vector2 cursor,bool manual,bool automatic)
        {
            cooldown=Mathf.Max(-dt,cooldown-dt);
            if(reload>0)
            {
                reload=Mathf.Max(0,reload-dt);
                if(reload==0) Ammo=spec.magazine;
            }
            Vector2 origin=Pivot;
            Sight=cursor;
            Tracking=false;
            if(automatic && !manual)
            {
                float nearest=float.PositiveInfinity;
                foreach(var enemy in enemies)
                {
                    if(!enemy.Alive || enemy.Position.y>10.75f || enemy.Position.y<Car.y-2.7f) continue;
                    Vector2 point=enemy.Chest;
                    float cost=(point-Car).sqrMagnitude;
                    if(cost>=nearest) continue;
                    nearest=cost;
                    Tracking=true;
                    // Predict where the target will be when the round gets there.
                    Sight=point;
                    for(int i=0;i<3;i++)
                    {
                        float flight=Mathf.Max(0,Vector2.Distance(origin,Sight)-Barrel)/spec.bulletSpeed;
                        Sight=point+enemy.RoadVelocity*Mathf.Min(.6f,flight);
                    }
                }
            }
            if((Sight-origin).sqrMagnitude>.001f) Aim=(Sight-origin).normalized;
            if((!manual && !Tracking) || cooldown>0 || reload>0 || Ammo<=0) return;
            cooldown+=1/spec.shotsPerSecond;
            shotAge=0;
            Shots++;
            Ammo--;
            float deviation=((float)spread.NextDouble()*2-1)*spec.spread;
            Vector2 direction=Quaternion.Euler(0,0,deviation)*Aim;
            float side=(Shots%2==1 ? 1 : -1)*vehicle.halfSpacing*Px;
            origin+=Vector2.Perpendicular(Aim)*side;
            var muzzle=LastMuzzle=origin+Aim*Barrel;
            fx.Discharge(muzzle,Aim,BulletKind.Rifle,side<0?1:0);
            // Account for close enemies standing between the pivot and the muzzle.
            var shot=new Round {position=muzzle,direction=direction,pierceLeft=spec.pierceKills};
            if(!Stopped(origin,muzzle,ref shot)) rounds.Add(shot);
            if(Ammo==0) Reload();
        }

        bool Stopped(Vector2 a,Vector2 b,ref Round shot)
        {
            Vector2 segment=b-a;
            float length=segment.magnitude;
            if(length<.00001f) return false;
            var unit=segment/length;
            // Resolve in travel order. Each kill removes that actor from the
            // next search, even if multiple bodies overlap in a single tick.
            while(true)
            {
                var victim=FirstHit(a,unit,length,out float entry);
                if(!victim) return false;
                fx.HitRound(a+unit*entry,shot.direction,BulletKind.Rifle);
                victim.Damage(spec.damage,shot.direction*4.6f);
                if(victim.Alive) return true;
                Kills++;
                if(shot.pierceLeft==0) return true;
                shot.pierceLeft--;
            }
        }

        FarmEnemy FirstHit(Vector2 a,Vector2 unit,float length,out float first)
        {
            FarmEnemy victim=null;
            first=length+.0001f;
            foreach(var enemy in enemies)
            {
                if(!enemy.Alive) continue;
                var delta=enemy.Chest-a;
                float along=Vector2.Dot(delta,unit);
                float radius=enemy.Radius+.38f;
                float inside=radius*radius-delta.sqrMagnitude+along*along;
                if(inside<0) continue;
                float half=Mathf.Sqrt(inside);
                if(along+half<0) continue;
                float entry=Mathf.Max(0,along-half);
                if(entry>=first) continue;
                first=entry;
                victim=enemy;
            }
            return victim;
        }

        void AdvanceRounds(float dt)
        {
            for(int i=rounds.Count-1;i>=0;i--)
            {
                var shot=rounds[i];
                float step=spec.bulletSpeed*dt;
                Vector2 to=shot.position+shot.direction*step;
                if(Stopped(shot.position,to,ref shot) || Mathf.Abs(to.x)>20.5f || Mathf.Abs(to.y)>11.75f)
                {
                    rounds.RemoveAt(i);
                    continue;
                }
                shot.distance+=step;
                shot.position=to;
                rounds[i]=shot;
                fx.Round(to,shot.direction,BulletKind.Rifle,shot.distance*32);
            }
        }

        public void Dispose()
        {
            scenery.Dispose();
            if(root) { root.gameObject.SetActive(false); Object.Destroy(root.gameObject); }
        }
    }
}
