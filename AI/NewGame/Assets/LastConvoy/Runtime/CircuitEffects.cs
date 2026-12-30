using System;
using System.Collections.Generic;
using UnityEngine;
using static LastConvoy.FarmMap;
using M = LastConvoy.ModuleId;

namespace LastConvoy
{
    public sealed partial class CircuitCombat
    {
        sealed class Cast
        {
            public CircuitNode skill;
            public Vector2 start,end,direction;
            public float delay,age,next,radius,damage;
            public bool direct,landed,carrier;
            public HashSet<FarmEnemy> shared;
        }
        sealed class Machine
        {
            public CircuitNode skill;
            public Vector2 pos;
            public float age,next;
        }
        readonly Dictionary<FarmEnemy,double> poisonDue=new Dictionary<FarmEnemy,double>();
        readonly Dictionary<FarmEnemy,float> poisonDamage=new Dictionary<FarmEnemy,float>();
        readonly List<FarmEnemy> touched=new List<FarmEnemy>();
        FarmWeaponFx Fx => game.weapons.Effects;
        TacticalArt Art => game.TacticArt;
        bool Visible(Vector2 a,Vector2 b) => game.Field==null || game.Field.Clear(a,b);
        Vector2 Clip(Vector2 a,Vector2 b) => game.Field==null ? FarmMap.Clamp(b,false) : game.Field.Clip(a,b,5*Px);
        static Vector2 Chest(FarmEnemy e) => e.Position+Vector2.up*(Px*e.Spec.aimHeight);
        FarmEnemy Find(Vector2 from,float distance,Vector2 aim,bool exclude=false)
        {
            FarmEnemy best=null;
            float score=float.MaxValue;
            foreach(var foe in game.Enemies)
            {
                if(!foe.Alive || exclude && touched.Contains(foe)) continue;
                float test=(foe.Position-aim).sqrMagnitude;
                if(test>=score || (foe.Position-from).sqrMagnitude>distance*distance*Px*Px || !Visible(from,foe.Position)) continue;
                best=foe; score=test;
            }
            return best;
        }
        void Release(CircuitNode n,Vector2 aim,CircuitNode gate=null,Vector2 incoming=default)
        {
            if(n==null || !n.online || n.IsWeapon || n.Code==M.Slide || Cooldown(gate??n)>.0001f) return;
            bool delivered=incoming!=Vector2.zero;
            Vector2 from=delivered?aim:game.Feet;
            FarmEnemy target=null;
            if(n.Code==M.Arc && !n.IsTower)
            {
                target=Find(from,n.radius,aim);
                if(!target) { FeedbackText("射程内没有目标",true); return; }
            }
            if(Energy+.0001f<n.energy)
            {
                EmptyCount++;
                FeedbackText(n.Name+"   能量不足，需要 "+n.energy,true);
                return;
            }
            Energy=Mathf.Max(0,Energy-n.energy);
            SpentEnergy+=n.energy;
            ready[n.Id]=time+n.cd;
            CastCount++;
            LastOrigin=from;
            if(gate!=null)
            {
                ready[gate.Id]=time+gate.cd;
                TriggerCount++;
                if(gate.plug.stage>0) NestedCount++;
            }
            FeedbackText((gate==null?"":(gate.plug.stage>0?"第 3 段   ":"")+gate.Name+"   →   ")+n.Name+
                (n.extra>0?" ×"+(1+n.extra):""));
            if(n.IsTower)
            {
                machines.RemoveAll(x=>x.skill.Id==n.Id);
                if(machines.Count>=2) machines.RemoveAt(0);
                Vector2 at=n.Follows ? from : Clip(from,from+Vector2.ClampMagnitude(aim-from,430*Px));
                machines.Add(new Machine{skill=n,pos=at});
            }
            else if(n.Code==M.Arc) Arc(n,from,target,gate==null);
            else if(n.Code==M.Shock)
            {
                Shocks++;
                casts.Add(new Cast{skill=n,end=from,radius=n.radius,damage=n.damage,direct=gate==null,direction=incoming});
            }
            else Throw(n,from,aim,gate==null,incoming);
        }
        void Throw(CircuitNode n,Vector2 from,Vector2 aim,bool direct,Vector2 incoming=default)
        {
            // Keep the original direction even if the character turns or moves
            // after the hit. A bottle opens here, a grenade carries on forward.
            bool delivered=incoming!=Vector2.zero;
            Vector2 delta=delivered ? incoming*n.Spec.carry*Px : Vector2.ClampMagnitude(aim-from,600*Px);
            Vector2 axis=delivered ? incoming : delta.sqrMagnitude<.001f ? Vector2.right : delta.normalized;
            Vector2 side=Vector2.Perpendicular(axis);
            var shared=n.extra==0 || n.Code==M.Acid ? null : new HashSet<FarmEnemy>();
            for(int i=0;i<=n.extra;i++)
            {
                float offset=(i-n.extra*.5f)*n.radius*.82f*Px;
                Vector2 end=Clip(from,from+Vector2.ClampMagnitude(delta+side*offset,600*Px));
                if(n.Code==M.Acid) BottleCount++;
                casts.Add(new Cast { skill=n,start=from+17*Px*Vector2.up,end=end,delay=.22f+delta.magnitude*.017f,
                    direction=axis,carrier=i==n.extra/2,
                    shared=shared,direct=direct,radius=n.radius,damage=n.damage });
            }
        }
        void Arc(CircuitNode n,Vector2 from,FarmEnemy first,bool direct)
        {
            touched.Clear();
            var foe=first;
            float damage=n.damage;
            Vector2 impact=first.Position,direction=impact-from;
            for(int i=0;i<=n.jumps && foe;i++)
            {
                touched.Add(foe);
                var pos=foe.Position;
                Fx.Trace(from+Vector2.up*(18*Px),Chest(foe),-1,true);
                Damage(foe,Mathf.RoundToInt(damage),(pos-from).normalized*6*Px,direct);
                ArcHits++;
                damage*=.8f; from=pos;
                foe=Find(pos,155,pos,true);
            }
            Deliver(n,M.OnHit,impact,direction);
        }
        void Machines(float dt)
        {
            for(int i=machines.Count-1;i>=0;i--)
            {
                var m=machines[i];
                var n=m.skill;
                float now=m.age;
                if(now+.0001f>=n.duration) { machines.RemoveAt(i); continue; }
                m.age+=dt;
                if(n.Follows) m.pos=game.Feet+new Vector2(-25,34+Mathf.Sin(m.age*4)*4)*Px;
                Fx.Machine(Art,m.pos,n,now,m.next-now,n.duration-now);
                if(now+.0001f<m.next) continue;
                var foe=Find(m.pos,n.Code==M.Tower || n.Code==M.Arc?n.radius:320,m.pos);
                if(!foe) { m.next=m.age; continue; }
                m.next+=n.interval;
                if(n.Code==M.Arc) Arc(n,m.pos,foe,false);
                else if(n.Code==M.AP || n.Code==M.Tower)
                {
                    if(n.Follows) DroneShots++;
                    game.weapons.MechanicalRound(m.pos,foe,n,Build.weapon.damage,this);
                }
                else Throw(n,m.pos,foe.Position,false);
            }
        }
        void Area(Cast c,bool poison)
        {
            Vector2? contact=null;
            foreach(var foe in game.Enemies)
            {
                Vector2 off=foe.Position-c.end;
                if(!foe.Alive || off.sqrMagnitude>c.radius*c.radius*Px*Px || !Visible(c.end,foe.Position)) continue;
                if(poison)
                {
                    if(poisonDue.TryGetValue(foe,out var due) && time+.0001<due) continue;
                    if(!poisonDamage.TryGetValue(foe,out float current) || current<c.damage)
                        poisonDamage[foe]=c.damage;
                    continue;
                }
                if(c.shared!=null && !c.shared.Add(foe)) continue;
                contact??=foe.Position;
                bool shock=c.skill?.Code==M.Shock;
                if(shock && foe.kind==3) Toughness=Math.Max(0,Toughness-30);
                var impulse=off.normalized*(foe.kind==3?5:shock?340:60)*Px;
                Damage(foe,Mathf.RoundToInt(c.damage),impulse,c.direct);
            }
            if(contact.HasValue && c.skill?.Code==M.Shock)
                Deliver(c.skill,M.OnHit,contact.Value,contact.Value-c.end);
        }
        bool Advance(Cast c,float dt)
        {
            c.age+=dt;
            var n=c.skill;
            bool acid=n?.Code==M.Acid;
            float age=c.age-c.delay,r=c.radius*Px;
            if(age<0)
            {
                float f=c.age/c.delay;
                var p=Vector2.Lerp(c.start,c.end,f)+Vector2.up*(8*f*(1-f));
                Fx.TacticalSprite(Art.skills[n.Spec.icon],p,28*Px,c.age*11);
                Fx.TacticalCircle(Art,c.end,r,acid,.72f,-1);
                return true;
            }
            if(!c.landed)
            {
                c.landed=true;
                if(!acid) Area(c,false);
                if(c.carrier)
                {
                    LastLanding=c.end;
                    Deliver(n,M.OnLand,c.end,c.direction);
                }
            }
            if(acid)
            {
                if(age+.00001f>=n.duration) return false;
                if(age+.00001f>=c.next) { Area(c,true); c.next+=n.Spec.interval; }
                Fx.TacticalCircle(Art,c.end,r,true,Mathf.Min(1,(n.duration-age)*2)*(n.extra>0 ? .68f : .86f),age);
                return true;
            }
            if(n?.Code==M.Shock)
            {
                Fx.Octagon(c.end,r,age);
                return age<.51f;
            }
            Fx.Explosion(c.end,age,r);
            return age<1.8f;
        }
        internal void Tick(float dt,bool dodging)
        {
            time+=dt;
            Energy=Mathf.Min(Capacity,Energy+10*dt);
            if(time>=shieldAt && Build.Has(M.Barrier)) Shield=Mathf.Min(20,Shield+4*dt);
            if(time>=armorUntil) Bone=0;
            if(!dodging)
            {
                for(int key=1;key<4;key++)
                    if((pressKeys & 1<<key)!=0) Release(Build.keys[key],game.CursorPoint);
            }
            else if(Build.keys[4] is CircuitNode move)
            {
                foreach(var foe in game.Enemies)
                {
                    if(!foe.Alive || (foe.Position-game.Feet).sqrMagnitude>move.radius*move.radius*Px*Px ||
                       !Visible(game.Feet,foe.Position) || !slideHits.Add(foe)) continue;
                    Damage(foe,Mathf.RoundToInt(move.damage),Vector2.zero,true);
                    if(slideHits.Count==1) Signal(M.OnMove,move,foe.Position);
                }
            }
            pressKeys=0;
            Machines(dt);
            poisonDamage.Clear();
            for(int i=casts.Count-1;i>=0;i--)
                if(!Advance(casts[i],dt)) casts.RemoveAt(i);
            foreach(var pair in poisonDamage)
            {
                if(!pair.Key.Alive) continue;
                poisonDue[pair.Key]=time+.5;
                ToxicHits++;
                Damage(pair.Key,Mathf.RoundToInt(pair.Value),Vector2.zero);
            }
        }
    }

    public sealed partial class FarmWeapons
    {
        sealed class MachineVolley
        {
            public CircuitNode source;
            public bool fired;
        }
        internal void MechanicalRound(Vector2 at,FarmEnemy target,CircuitNode n,int baseDamage,CircuitCombat combat)
        {
            Vector2 start=at+Lift;
            var dir=(Chest(target)-start).normalized;
            if(dir==Vector2.zero) dir=Vector2.right;
            int damage=Mathf.Max(1,Mathf.RoundToInt(n.damage*(n.Code==M.AP?baseDamage:1)));
            var spec=new WeaponSpec {id=n.Spec.id,damage=damage,bullet=BulletKind.Rifle,knock=7,bossKnock=2};
            var volley=n.next==null ? null : new MachineVolley{source=n};
            for(int i=0;i<=n.extra;i++)
            {
                float a=(i-n.extra*.5f)*.12f;
                var ray=dir*Mathf.Cos(a)+Vector2.Perpendicular(dir)*Mathf.Sin(a);
                bullets.Add(new Bullet {source=spec,shoulder=start,nearEnd=start,muzzle=start,direction=ray,
                    speed=820,damage=damage,pierce=n.pierce,machine=combat,volley=volley});
            }
            fx.Discharge(start,dir,spec.bullet,0);
        }
    }

    internal sealed partial class FarmWeaponFx
    {
        internal void Octagon(Vector2 center,float radius,float age)
        {
            var gold=new Color(1,.71f,.08f);
            float t=Mathf.Clamp01(age*2);
            for(int i=0;i<8;i++)
            {
                float a=(i+.5f)*Mathf.PI/4;
                var u=Unit(a); var v=Unit(a+Mathf.PI/4);
                float r=radius*(1-.7f*(1-t)*(1-t)*(1-t));
                Line(center+u*r,center+v*r,8,Ground+12,Ink,1-t);
                Line(center+u*r,center+v*r,5,Ground+13,gold,1-t*t);
                Line(center+u*r*.88f,center+v*r*.88f,2,Ground+14,Paper,1-t);
                Line(center+u*r,center+u*(r+radius*.3f*t),3,Air+5,gold,1-t);
            }
        }

        internal void Machine(TacticalArt art,Vector2 at,CircuitNode n,float age,float due,float left)
        {
            float k=Mathf.Clamp01((due-n.interval+.1f)*10);
            if(!n.Follows)
            {
                Tower(art,at,9,k);
                Draw(art.controls[20],at,0,1.88f,1.12f,Ground+7,Cyan,.84f);
                if(n.Code==M.Arc)
                {
                    var p=at+Vector2.up*(37*Pixel);
                    for(int i=0;i<3;i++)
                    {
                        float a=age*4+i*Mathf.PI*2/3;
                        Line(p+Unit(a)*.24f,p+Unit(a+Mathf.PI*2/3)*.24f,2,Air+1,Cyan);
                    }
                }
            }
            else
            {
                var p=at+Vector2.up*17*Pixel;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var wing=p+Vector2.right*(sign*16*Pixel);
                    Line(p,wing,7,Air,Ink);
                    Line(wing,wing+Vector2.down*(6+Mathf.Sin(age*35)*3)*Pixel,4,Air+1,Cyan);
                    Line(wing-Vector2.right*.21f,wing+Vector2.right*.21f,3,Air+2,Paper);
                }
                Draw(art.skills[9],p,0,.85f,.85f,Air+3,Color.white);
            }
            Vector2 a0=at+new Vector2(-17,n.Follows?36:50)*Pixel;
            Line(a0,a0+Vector2.right*34*Pixel,4,Air+4,Ink);
            Line(a0,a0+Vector2.right*34*Pixel*(left/n.duration),2,Air+5,Cyan);
        }
    }
}
