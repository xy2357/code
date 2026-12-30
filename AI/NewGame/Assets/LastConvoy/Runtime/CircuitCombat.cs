using System;
using System.Collections.Generic;
using UnityEngine;
using static LastConvoy.FarmMap;
using M = LastConvoy.ModuleId;
using T = LastConvoy.CircuitTag;

namespace LastConvoy
{
    // All pellets and penetrations hold the same attack until the volley expires.
    // Round the accumulated damage per victim rather than each pellet in isolation.
    internal sealed class CircuitAttack
    {
        readonly CircuitCombat battle;
        readonly CircuitNode origin;
        readonly int native;
        readonly float unit;
        readonly bool critical;
        readonly Dictionary<FarmEnemy,int> hits=new Dictionary<FarmEnemy,int>();
        bool connected;
        public float Reach => origin.reach;
        public float Speed { get; }
        public CircuitAttack(CircuitCombat battle,CircuitNode origin,int native,float damage,bool crit)
        {
            this.battle=battle;
            this.origin=origin;
            this.native=native;
            critical=crit;
            unit=damage*(crit?1.5f:1)/native;
            Speed=battle.Speed(origin);
        }
        public void Fired(Vector2 aim)
        {
            if(origin.Code==M.Barrage) battle.Signal(M.OnChannel,origin,aim);
        }
        int Total(int n) => Mathf.RoundToInt(unit*(Math.Min(n,native)+.35f*Mathf.Clamp(n-native,0,2)));
        public void Contact(FarmEnemy enemy,Vector2 push,Vector2 direction)
        {
            hits.TryGetValue(enemy,out int n);
            if(n>=native+2) return;
            hits[enemy]=n+1;
            int damage=Total(n+1)-Total(n);
            var at=enemy.Position;
            int dealt=battle.Damage(enemy,damage,push,true);
            if(origin.leech>0) battle.Steal(dealt*origin.leech);
            if(!connected)
            {
                if(critical) battle.Signal(M.OnCrit,origin,at,direction);
                battle.Deliver(origin,M.OnHit,at,direction);
            }
            connected=true;
        }
    }

    public sealed partial class FarmMission
    {
        internal void CircuitHealth(int change)
        {
            Health=Mathf.Clamp(Health+change,InRange?1:0,100);
            if(Health==0) State=Mode.Lost;
        }
    }

    public sealed partial class CircuitCombat
    {
        readonly FarmMission game;
        readonly System.Random critRoll=new System.Random(710);
        readonly System.Random procRoll=new System.Random(719);
        readonly Dictionary<int,double> ready=new Dictionary<int,double>();
        readonly HashSet<FarmEnemy> slideHits=new HashSet<FarmEnemy>();
        readonly List<Cast> casts=new List<Cast>();
        readonly List<Machine> machines=new List<Machine>();
        double time,boostUntil,serumAt,serumHitAt,shieldAt,armorUntil,lastImpact=-10,boneAt,glandAt,leechWindow;
        float leechUsed,healing;
        int serumPoints=10,chargeKey=-1;
        int heldKeys,pressKeys;
        bool firing;
        public CircuitBuild Build { get; private set; }
        public float Energy { get; private set; }
        public int Capacity => 100-Build.Reserved;
        public int Doses => serumPoints/10;
        public float Shield { get; private set; }
        public int Bone { get; private set; }
        public int Toughness { get; private set; }=100;
        public int CastCount { get; private set; }
        public int BottleCount { get; private set; }
        public int ToxicHits { get; private set; }
        public int TriggerCount { get; private set; }
        public int NestedCount { get; private set; }
        public Vector2 LastOrigin { get; private set; }
        public Vector2 LastLanding { get; private set; }
        public int LastRounds { get; private set; }
        public float SpentEnergy { get; private set; }
        public int Shocks { get; private set; }
        public int ArcHits { get; private set; }
        public int DroneShots { get; private set; }
        public int TotalDamage { get; private set; }
        public int EmptyCount { get; private set; }
        public int BlockedCount { get; private set; }
        public int MachineCount => machines.Count;
        public int Paid { get; private set; }
        public int CriticalHits { get; private set; }
        public bool ForceCrit { get; set; }
        public bool Continuous { get; private set; }
        public float StepTime { get; private set; }
        public float Movement => time<boostUntil ? 1.15f : 1;
        public string Feedback { get; private set; }="";
        public Color FeedbackColor { get; private set; }
        public float FeedbackLife => Mathf.Clamp01((float)(feedbackEnd-time)*3);
        double feedbackEnd;
        public WeaponSpec ProjectileSource { get; private set; }
        internal CircuitCombat(FarmMission owner,CircuitBuild build)
        {
            game=owner;
            Rebuild(build);
            Energy=Capacity;
            Shield=Build.Has(M.Barrier)?20:0;
        }
        internal void Rebuild(CircuitBuild next)
        {
            Build=next;
            Energy=Mathf.Min(Capacity,Energy);
            if(!Build.Has(M.Barrier)) Shield=0;
            var gun=next.weapon;
            ProjectileSource=null;
            if(gun.family==WeaponFamily.Direct && gun.bullet==BulletKind.None)
            {
                // The single-hand demonstration uses the existing nailer's muzzle,
                // animation, ammo and rate, with swept pistol rounds for piercing.
                ProjectileSource=new WeaponSpec {id=gun.id,damage=gun.damage,knock=gun.knock,bossKnock=gun.bossKnock,
                    pellets=1,bullet=BulletKind.Pistol,bulletSpeed=950};
            }
            CancelInput();
        }
        public float Cooldown(CircuitNode n)
        {
            if(n==null) return 0;
            if(n.Code==M.Slide) return game.Cooldown;
            double end=ready.TryGetValue(n.Id,out var due)?due:0;
            if(n.target!=null && ready.TryGetValue(n.target.Id,out var other)) end=Math.Max(end,other);
            return Mathf.Max(0,(float)(end-time));
        }
        public void Queue(int held,int pressed)
        {
            heldKeys=held;
            pressKeys|=pressed;
        }
        internal void CancelInput()
        {
            heldKeys=pressKeys=0;
            chargeKey=-1;
            Continuous=firing=false;
        }
        public void UseSerum()
        {
            if(Doses==0 || time<serumAt || game.Health==100) { FeedbackText("急救不可用"); return; }
            game.CircuitHealth(32);
            serumPoints-=10;
            serumAt=time+3;
            FeedbackText("急救   +32");
        }
        internal void Killed() => serumPoints=Math.Min(30,serumPoints+1);
        internal float Speed(CircuitNode skill) => skill.rate+(time<boostUntil ? .15f : 0);
        internal void Before(float dt,ref bool manual)
        {
            StepTime=dt;
            Continuous=firing;
            int key=0;
            for(int k=1;k<=3;k++)
                if((heldKeys & 1<<k)!=0 && Build.keys[k]?.IsWeapon==true) { key=k; manual=true; break; }
            if(manual && chargeKey<0 && Build.keys[key]?.Code==M.Chop) chargeKey=key;
            if(chargeKey>=0)
            {
                key=chargeKey;
                if(!manual) chargeKey=-1;
            }
            var s=Build.keys[key];
            if(s?.IsWeapon!=true) s=null;
            firing=manual;
            game.weapons.pattern=new FarmWeapons.ShotPattern {
                circuit=this,skill=s,damage=s?.damage??1,rate=s!=null ? Speed(s) : Movement,
                pierce=s?.pierce??0,extra=s?.extra??0,spread=s?.extra>0 ? 13 : 0
            };
        }
        bool Critical() => game.InRange && ForceCrit || critRoll.NextDouble()<Build.Crit;
        internal CircuitAttack Shot(CircuitNode n,int pellets)
        {
            LastRounds=pellets+(n?.extra??0);
            if(n==null) return null;
            return new CircuitAttack(this,n,pellets,Build.weapon.damage*n.damage,Critical());
        }
        internal CircuitAttack Chop(CircuitNode n,bool heavy,Vector2 point)
        {
            if(n==null || n.Code!=M.Chop) return null;
            float damage=Build.weapon.Action.strikes[0].damage*(heavy?n.Spec.scale:1);
            if(heavy && n.blood>0 && game.Health>=13)
            {
                game.CircuitHealth(-3); Paid++;
                damage*=n.blood;
                FeedbackText("血刃    −3 生命");
                Signal(M.OnBlood,n,point);
            }
            return new CircuitAttack(this,n,1,damage,Critical());
        }
        internal void Steal(float amount)
        {
            if(time>=leechWindow) { leechWindow=time+1; leechUsed=0; }
            amount=Mathf.Min(amount,8-leechUsed);
            leechUsed+=amount; healing+=amount;
            int whole=(int)healing;
            if(whole>0) { game.CircuitHealth(whole); healing-=whole; }
        }
        internal void Evade()
        {
            slideHits.Clear();
            if(Build.Has(M.Fiber)) boostUntil=time+2;
        }
        internal void Incoming(int damage,Vector2 point,bool? block=null)
        {
            if(damage<=0) return;
            bool blocked=Build.Shield && (block??procRoll.NextDouble()<.35);
            if(blocked) damage=(damage+1)/2;
            int absorb=Math.Min(Bone,damage);
            Bone-=absorb; damage-=absorb;
            bool hurt=damage>0;
            absorb=Mathf.Min((int)Shield,damage);
            Shield-=absorb; damage-=absorb;
            if(hurt) shieldAt=time+3;
            if(damage>0) game.CircuitHealth(-damage);
            if(game.Finished) return;
            if(Build.Has(M.Bone) && hurt)
            {
                if(time-lastImpact<=3 && time>=boneAt)
                {
                    Bone=15; armorUntil=time+4; boneAt=time+6;
                    lastImpact=-10;
                }
                else lastImpact=time;
            }
            foreach(var gate in Build.gates)
                if((blocked && gate.Code==M.OnBlock) || (hurt && gate.Code==M.OnHurt)) Release(gate.target,point,gate);
        }
        internal void Signal(M evt,CircuitNode src,Vector2 point,Vector2 direction=default)
        {
            if(evt==M.OnCrit) { CriticalHits++; FeedbackText("暴击"); }
            foreach(var gate in Build.gates)
                if(gate.Code==evt && gate.source==src)
                {
                    if(gate.Sequenced && (evt==M.OnCrit || evt==M.OnMove)) Deliver(src,evt,point,direction);
                    else Release(gate.target,point,gate);
                }
        }
        // Follow just the compiled edge of this particular attack. No scan of
        // matching skills and no general proc event from indirect damage.
        internal void Deliver(CircuitNode source,M evt,Vector2 point,Vector2 direction)
        {
            var gate=source?.next;
            if(gate==null || gate.Code!=evt || Build.Node(source.Id)!=source) return;
            if(direction.sqrMagnitude<.00001f) direction=point-game.Feet;
            if(direction.sqrMagnitude<.00001f) direction=Vector2.right;
            Release(gate.target,point,gate,direction.normalized);
        }
        void FeedbackText(string s,bool failed=false)
        {
            Feedback=s;
            FeedbackColor=failed?new Color(1,.55f,.39f):new Color(.53f,1,.84f);
            feedbackEnd=time+1.05;
        }

        internal int Damage(FarmEnemy foe,int amount,Vector2 push,bool direct=false)
        {
            if(!foe.Alive || amount<=0) return 0;
            int before=foe.Health;
            foe.Damage(amount,push);
            int dealt=before-foe.Health;
            TotalDamage+=dealt;
            if(direct && foe.kind==3 && time>=serumHitAt)
            {
                serumPoints=Math.Min(30,serumPoints+1);
                serumHitAt=time+1;
            }
            if(direct && !foe.Alive && Build.Has(M.Gland) && time>=glandAt && procRoll.NextDouble()<.25)
            {
                var d=Build.ordered.Find(x=>x.online && x.Code==M.Gland).Spec;
                glandAt=time+d.cd;
                casts.Add(new Cast{end=foe.Position,damage=d.damage,radius=d.radius});
            }
            return dealt;
        }
    }
}
