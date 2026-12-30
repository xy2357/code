using System;
using System.Collections.Generic;
using UnityEngine;
using static LastConvoy.FarmMap;

namespace LastConvoy
{
    public sealed partial class FarmMission
    {
        public TacticalDesk Desk { get; private set; }
        public TacticalBuild Tactical { get; private set; }
        public bool TacticalActive => Tactical!=null;
        public bool InTactics => Desk!=null || Panel!=null;
        public int SerumKills { get; private set; }
        public int AutoCasts { get; private set; }
        public int TowerShots { get; private set; }
        public int Grenades { get; private set; }
        public int Serum => activeData==null?0:SerumKills/activeData.killsPerDose;
        public float SkillCooldown(int i) => cooldowns[i];
        internal TacticalArt TacticArt => tacticalArt ??= new TacticalArt(art,rig);
        TacticalArt tacticalArt;
        TacticalData activeData;
        TacticalSet activeSet;
        bool draftData;
        bool channeling,throwPending,towerPending;
        int originalWeapon;
        readonly float[] cooldowns=new float[6];
        readonly HashSet<FarmEnemy> slideHits=new HashSet<FarmEnemy>();
        readonly List<Cast> casts=new List<Cast>();
        internal float TacticalSpeed => Circuit?.Movement??Tactical?.move??1;
        internal int TacticalArmor => Tactical?.armor??0;
        CombatSkill Skill(int i) => Tactical?.skills[i]?.Ready==true?Tactical.skills[i]:null;
        internal string EvadeName => Circuit?.Build.keys[4]?.Name??Skill(4)?.chip.label??"翻滚";
        internal float EvadeCooldown => Circuit?.Build.keys[4]?.cd??Skill(4)?.cooldown??0;

        public void OpenTactics(TacticalData preview=null)
        {
            if(Circuit!=null) Begin(Mode.Ready);
            Panel=null;
            if(InHighway || InGarage || MapOpen || Dressing || Finished) return;
            var data=preview==null ? (draftData?activeData:TacticalData.Load()) :
                TacticalData.Parse(JsonUtility.ToJson(preview));
            var set=data.start;
            string issue="";
            if(preview==null && activeSet!=null)
            {
                try { data.ValidateSet(activeSet); set=activeSet; }
                catch(System.IO.InvalidDataException) { issue="配置已更新，使用新的默认搭配"; }
            }
            Desk?.Dispose();
            CancelSkillInput();
            weapons.CancelManualCharge();
            Desk=new TacticalDesk(this,data,set,preview!=null || draftData);
            if(issue!="") Tell(issue);
        }

        public void CloseTactics(bool apply=false,bool range=false)
        {
            var desk=Desk;
            if(desk==null) return;
            Desk=null;
            desk.Dispose();
            if(!apply) return;
            if(!TacticalActive) originalWeapon=(int)rig.weapon;
            activeData=desk.Data;
            activeSet=desk.Draft.Copy();
            draftData=desk.IsPreview;
            Tactical=new TacticalBuild(activeData,activeSet);
            if(range) StartRange();
            int index=ConvoyLibrary.Gear.WeaponIndex(Tactical.weapon.id);
            if(rig.Equipped.id!=Tactical.weapon.id) Wear(5,index);
            else SyncLook();
            Tell("战术配装已应用   ·   I 配装    X 换枪    G 血清");
        }

        public void DisableTactics()
        {
            CloseTactics();
            if(!TacticalActive) return;
            Tactical=null; activeData=null; activeSet=null;
            draftData=false;
            CancelSkillInput();
            casts.Clear();
            weapons.pattern=default;
            Wear(5,originalWeapon);
            Tell("已恢复原操作");
        }
        void SyncTacticalGun()
        {
            if(!TacticalActive || Tactical.weapon==rig.Equipped) return;
            var next=Array.Find(activeData.items,p=>p.slot==GearSite.主手 && p.weapon==rig.Equipped.id);
            if(next!=null)
            {
                string issue=activeSet.Equip(next,0,activeData.capacity);
                if(issue!="") Tell(issue);
            }
            Tactical=new TacticalBuild(activeData,activeSet,rig.Equipped);
        }
        void ResetTactics()
        {
            CloseTactics();
            CancelSkillInput();
            Array.Clear(cooldowns,0,cooldowns.Length);
            slideHits.Clear();
            casts.Clear();
            AutoCasts=TowerShots=Grenades=SerumKills=0;
        }
        void DisposeTactics()
        {
            CloseTactics();
            tacticalArt?.Dispose();
        }
        void CancelSkillInput()
        {
            Circuit?.CancelInput();
            channeling=towerPending=throwPending=false;
            Desk?.StopDrag();
        }
        bool TacticalMenuInput()
        {
            if(Panel!=null) { Panel.Input(); return true; }
            if(Desk!=null) { Desk.InputFrame(); return true; }
            if((Key(KeyCode.F7) || Key(KeyCode.I)) && !InHighway && !InGarage && !Finished && !Dressing && !MapOpen)
            {
                if(Key(KeyCode.I) && Input.GetKey(KeyCode.LeftShift) && Circuit==null) OpenTactics();
                else OpenLoadout();
                return true;
            }
            return false;
        }
        internal string TacticKey(int i) => TacticalDesk.Keys[i==5 || !TacticalActive?i:activeSet.keys[i]];
        void TacticalInputs(bool inside,ref bool manual,ref bool evade)
        {
            if(!TacticalActive) return;
            bool left=manual;
            bool KeyFor(int lane,bool once)
            {
                int binding=activeSet.keys[lane];
                if(binding==0) return left && (!once || Input.GetMouseButtonDown(0));
                if(binding==1) return inside && (once?Input.GetMouseButtonDown(1):Input.GetMouseButton(1));
                var key=binding==2?KeyCode.Q:binding==3?KeyCode.E:KeyCode.Space;
                return (lane==4 || inside) && (once?Input.GetKeyDown(key):Input.GetKey(key));
            }
            manual=KeyFor(0,false);
            evade=KeyFor(4,true);
            QueueSkills(KeyFor(2,false),KeyFor(1,true),KeyFor(3,true));
            if(Key(KeyCode.G))
            {
                if(Serum==0) Tell("血清正在充能，击杀敌人可获得充能");
                else if(Health<100)
                {
                    Health=Mathf.Min(100,Health+activeData.restore);
                    SerumKills-=activeData.killsPerDose;
                }
            }
        }
        public void QueueSkills(bool channel,bool grenade,bool tower)
        {
            if(!TacticalActive || InTactics || State==Mode.Ready || Finished || Frozen || InHighway) return;
            channeling=channel;
            throwPending=grenade;
            towerPending=tower;
        }
        void TacticalKill()
        {
            if(!TacticalActive) return;
            SerumKills=Mathf.Min(3*activeData.killsPerDose,SerumKills+1);
            Health=Mathf.Min(100,Health+Tactical.heal);
        }
        void PrepareTactics(ref bool manual)
        {
            if(!TacticalActive) return;
            var s=channeling?Skill(2):Skill(0);
            if(channeling && s!=null) manual=true;
            weapons.pattern=s==null ? default : new FarmWeapons.ShotPattern {
                extra=s.extra,pierce=s.pierce,damage=s.damage,spread=s.chip.spread,rate=s.rate
            };
        }

        sealed class Cast
        {
            public CombatSkill skill;
            public Vector2 start,end;
            public float age,delay,next;
        }
        void CastAt(int key,Vector2 cursor)
        {
            var s=Skill(key);
            if(s==null || cooldowns[key]>0) return;
            var delta=Vector2.ClampMagnitude(cursor-Feet,(s.chip.range>0?s.chip.range:600)*Px);
            var target=Field==null ? FarmMap.Clamp(Feet+delta,false) : Field.Clip(Feet,Feet+delta,5*Px);
            float travel=key==3?0:.2f+delta.magnitude*.018f;
            casts.Add(new Cast { skill=s,start=Feet+Vector2.up*18*Px,end=target,delay=travel });
            cooldowns[key]=s.cooldown;
            if(key==1) Grenades++;
            if(key==5)
            {
                AutoCasts++;
                cooldowns[5]=Mathf.Max(s.cooldown,Tactical.trigger.cooldown*(1-Tactical.cdr*.01f));
            }
            ForwardCue(new ActionCue(CueType.Fire,s.chip.id,Feet));
        }
        void TickTactics(float dt,bool dodging,bool fired)
        {
            for(int i=0;i<cooldowns.Length;i++) cooldowns[i]=Mathf.Max(0,cooldowns[i]-dt);
            if(!dodging)
            {
                if(throwPending) CastAt(1,CursorPoint);
                if(towerPending) CastAt(3,CursorPoint);
                // Only a committed gun volley can start the secondary skill.
                // No ammo, cancelled fire, poison ticks and turret shots cannot recurse.
                if(fired && channeling && Tactical.trigger!=null) CastAt(5,CursorPoint);
            }
            throwPending=towerPending=false;
            if(!dodging) slideHits.Clear();
            else if(Skill(4) is CombatSkill slide) Area(Feet,slide,slideHits);
            for(int i=casts.Count-1;i>=0;i--)
                if(!AdvanceCast(casts[i],dt)) casts.RemoveAt(i);
        }
        void Area(Vector2 center,CombatSkill s,HashSet<FarmEnemy> once=null)
        {
            float reach=s.radius*Px;
            foreach(var foe in enemies)
            {
                if(!foe.Alive || (foe.Position-center).sqrMagnitude>reach*reach ||
                   (Field!=null && !Field.Clear(center,foe.Position)) || (once!=null && !once.Add(foe))) continue;
                var push=s.chip.effect==ChipEffect.毒区?Vector2.zero:(foe.Position-center).normalized*(foe.kind==3?5:20)*Px;
                foe.Damage(Mathf.Max(1,Mathf.RoundToInt(s.damage)),push);
            }
        }
        bool AdvanceCast(Cast cast,float dt)
        {
            var s=cast.skill;
            var c=s.chip;
            var fx=weapons.Effects;
            cast.age+=dt;
            float t=cast.age-cast.delay;
            float radius=s.radius*Px;
            if(t<0)
            {
                float u=cast.age/cast.delay;
                var p=Vector2.Lerp(cast.start,cast.end,u)+Vector2.up*(u*(1-u)*8);
                fx.TacticalSprite(TacticArt.skills[c.icon],p,28*Px,cast.age*11);
                fx.TacticalCircle(TacticArt,cast.end,radius,c.effect==ChipEffect.毒区,.7f,-1);
                return true;
            }
            if(c.effect==ChipEffect.榴弹)
            {
                if(cast.next==0) { Area(cast.end,s); cast.next=1; }
                fx.Explosion(cast.end,t,radius);
                return t<1.8f;
            }
            if(t>=c.duration) return false;
            if(c.effect==ChipEffect.毒区)
            {
                fx.TacticalCircle(TacticArt,cast.end,radius,true,Mathf.Min(1,(c.duration-t)*3),t);
                if(t>=cast.next) { Area(cast.end,s); cast.next+=c.interval; }
                return true;
            }
            fx.Tower(TacticArt,cast.end,c.icon,Mathf.Clamp01((cast.next-t-c.interval+.1f)*10));
            if(t<cast.next) return true;
            FarmEnemy nearest=null;
            float best=radius*radius;
            foreach(var e in enemies)
            {
                float d=(e.Position-cast.end).sqrMagnitude;
                if(!e.Alive || d>best || (Field!=null && !Field.Clear(cast.end,e.Position))) continue;
                best=d; nearest=e;
            }
            if(nearest)
            {
                weapons.TowerRound(cast.end,nearest,s);
                TowerShots++;
                cast.next=t+c.interval;
            }
            return true;
        }
    }

    public sealed partial class FarmWeapons
    {
        internal void TowerRound(Vector2 point,FarmEnemy target,CombatSkill skill)
        {
            var start=point+Lift;
            var dir=(Chest(target)-start).normalized;
            if(dir==Vector2.zero) dir=Vector2.right;
            var source=new WeaponSpec {id=skill.chip.id,damage=Mathf.Max(1,Mathf.RoundToInt(skill.damage)),
                bullet=BulletKind.Rifle,knock=7,bossKnock=2};
            bullets.Add(new Bullet {source=source,shoulder=start,nearEnd=start,muzzle=start,direction=dir,
                speed=820,damage=source.damage});
            fx.Discharge(start,dir,source.bullet,0);
        }
    }

    internal sealed partial class FarmWeaponFx
    {
        internal void TacticalSprite(Sprite s,Vector2 p,float size,float angle) =>
            Draw(s,p,angle,size,size,Air+13,Color.white);
        internal void Tower(TacticalArt art,Vector2 p,int icon,float recoil)
        {
            Draw(art.controls[23],p,0,1.65f,1,Ground+5,Color.white,.52f);
            float size=47*Pixel;
            Draw(art.skills[icon],p+Vector2.up*(12-recoil*1.5f)*Pixel,0,size,size,
                 FarmMap.Order(p)+1,Color.white);
        }
        internal void TacticalCircle(TacticalArt art,Vector2 p,float radius,bool poison,float alpha,float age)
        {
            var color=poison?new Color(.67f,1,.16f):new Color(1,.61f,.1f);
            float d=radius*2.36f;
            Draw(art.controls[20],p,0,d,d,Ground+6,color,alpha*.9f);
            if(!poison || age<0) return;
            Draw(art.controls[21],p,0,d,d*1.14f,Ground+4,Color.white,alpha*.81f);
            for(int i=0;i<12;i++)
            {
                float t=Mathf.Repeat(age*1.51f+i*.36f,1);
                Vector2 at=p+Unit(i*2.4f)*radius*(.18f+(i%5)*.14f)+Vector2.up*t*radius*.27f;
                float size=(6+i%4*3)*Pixel*(1-t*.5f);
                Draw(art.controls[22],at,0,size,size,Ground+5,Color.white,alpha*(1-t*t));
            }
        }
    }

    internal sealed partial class FarmHud
    {
        void TacticalStrip()
        {
            var b=game.Tactical;
            Box(279,657,758,43,Panel);
            for(int i=0;i<6;i++)
            {
                int x=282+i*125;
                var s=b.skills[i];
                bool on=s?.Ready==true;
                float cd=i==4?game.Cooldown:game.SkillCooldown(i);
                if(s!=null)
                {
                    var sprite=game.TacticArt.skills[s.chip.icon];
                    Tile(sprite.texture,sprite.rect,x+4,665,26,26);
                }
                Label(x+34,657,87,19,game.TacticKey(i),12,on?Gold:Gray);
                string label=on?cd>0?cd.ToString("0.0")+" 秒":s.chip.label:
                    i==0?"普通攻击":i==4?"翻滚":s==null?"空位":"已挂起";
                Label(x+34,674,89,23,label,14,on?cd>0?Gray:Paper:Gray);
            }
            Box(1046,657,215,43,Panel);
            Center(1046,657,215,21,"I 配装    X 换枪    G 血清 "+game.Serum+"/3",13,Paper);
            Center(1046,677,215,20,game.autoAttack?"Tab  自动攻击":"Tab  手动攻击",12,Gray);
        }
    }
}
