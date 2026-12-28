using System;
using System.IO;
using UnityEngine;
using static LastConvoy.FarmMap;

namespace LastConvoy.Editor
{
    internal static class EnemyConfigCheck
    {
        static void Check(bool ok,string reason)
        {
            if(!ok) throw new InvalidOperationException("[Enemies] "+reason);
        }

        static void DraftChecks()
        {
            string saved=JsonUtility.ToJson(EnemyCatalog.Current);
            void Reject(Action<EnemyCatalog> edit,string reason)
            {
                var invalid=EnemyCatalog.Parse(saved);
                edit(invalid);
                try { invalid.Validate(); }
                catch(InvalidDataException) { return; }
                throw new InvalidOperationException("[Enemies] Accepted "+reason);
            }
            Reject(c=>c.Active(0).health=0,"zero health");
            Reject(c=>c.Active(1).windup=-1,"negative windup");
            Reject(c=>c.Active(2).rushDuration=c.Active(2).recovery+1,"dash beyond recovery");
            Reject(c=>c.enemies[0].id=c.enemies[1].id,"duplicate ID");
            Reject(c=>c.trainingIds[0]=c.activeIds[3],"wrong prefab slot");
            Reject(c=>c.Active(1).paceMax=c.Active(1).paceMin*.5f,"reversed speed range");
            Reject(c=>c.Active(3).firstDelayMax=-1,"negative initial delay");

            var draft=EnemyCatalog.Parse(saved);
            var source=draft.Active(2);
            int health=source.health;
            int index=EnemyDraft.Duplicate(draft,Array.IndexOf(draft.enemies,source));
            var copy=draft.enemies[index];
            Check(copy.id!=source.id && copy.kind==2 && copy.health==health,"copy defaults");
            copy.health=health==110 ? 111 : 110;
            draft.activeIds[2]=draft.trainingIds[2]=copy.id;
            string renamed=copy.id+"-test";
            EnemyDraft.Rename(draft,index,renamed);
            draft.Validate();
            Check(source.health==health && copy.id==renamed && draft.Active(2)==copy && draft.Training(2)==copy,
                  "isolated copy and rename references");
            bool held=false;
            try { EnemyDraft.Remove(draft,index); }
            catch(InvalidDataException) { held=true; }
            Check(held,"removed an assigned variant");
            draft.activeIds[2]=draft.trainingIds[2]=source.id;
            EnemyDraft.Remove(draft,index);
            draft.Validate();
            Check(draft.enemies.Length==EnemyCatalog.Current.enemies.Length,"removing a spare");
        }

        static void Exercise(FarmEnemy actor)
        {
            var original=actor.Spec;
            var spec=JsonUtility.FromJson<EnemySpec>(JsonUtility.ToJson(original));
            spec.health=157;
            spec.damage=19;
            spec.speed=48;
            spec.paceMin=spec.paceMax=1;
            spec.drift=spec.firstDelayMin=spec.firstDelayMax=0;
            spec.radius=12;
            spec.reach=80;
            spec.hitRadius=34;
            spec.slamOffset=19;
            spec.windup=.2f;
            spec.recovery=.36f;
            spec.cooldown=.68f;
            spec.rushDuration=.18f;
            spec.rushDistance=91;
            spec.armoredAttack=true;
            bool rush=actor.kind==2, slam=actor.kind==3;
            Vector2 aim=Vector2.right*(40*Px);
            int hits=0;
            void Harm(int damage,Vector2 point)
            {
                hits++;
                Check(damage==spec.damage && hits==1,"damage or repeat hit / "+spec.id);
                if(slam) Check(Mathf.Abs(point.x/Px-spec.slamOffset)<.01f,"slam offset");
            }
            // Lock the aim straight ahead. Move the player one pixel inside
            // or outside the actual bite lane, slam edge or claw radius.
            Vector2 Edge(float delta) => rush
                ? aim+Vector2.up*((spec.hitRadius+delta)*Px)
                : Vector2.right*(((slam?spec.slamOffset:0)+spec.hitRadius+delta)*Px);
            try
            {
                actor.ResetActor(Vector2.zero,false,101,spec);
                actor.Tick(.125f,Vector2.right*7,null);
                Check(actor.Health==157 && actor.MaxHealth==157 && actor.Radius==12*Px &&
                      Mathf.Abs(actor.Position.x/Px-6)<.01f,"stats and movement / "+spec.id);

                actor.ResetActor(Vector2.zero,false,101);
                actor.Tick(.19f,aim,Harm);
                var zone=actor.transform.Find(rush?"Pounce":slam?"Slam":"Claw").GetComponent<SpriteRenderer>();
                float width=zone.transform.localScale.y;
                Check(zone.enabled && width>0,"missing warning / "+spec.id);
                actor.Damage(1,Vector2.zero);
                Check(actor.Attacking && actor.Health==156 && hits==0,"windup and armor / "+spec.id);
                actor.Tick(.02f,Edge(-1),Harm);
                Check(hits==(rush?0:1),"contact time / "+spec.id);
                actor.Tick(.08f,Edge(-1),Harm);
                if(rush) Check(Mathf.Abs(actor.Position.x/Px-45.5f)<.02f,"dash midpoint");
                actor.Tick(.10f,Edge(-1),Harm);
                if(rush) Check(Mathf.Abs(actor.Position.x/Px-91)<.02f,"dash endpoint");
                actor.Tick(.16f,Edge(-1),Harm);
                Check(actor.Attacking && hits==1,"inside boundary and recovery / "+spec.id);
                actor.Tick(.02f,Edge(-1),Harm);
                Check(!actor.Attacking,"recovery end / "+spec.id);
                actor.Tick(.25f,actor.Position+aim,null);
                Check(!actor.Attacking,"cooldown shortened / "+spec.id);
                actor.Tick(.10f,actor.Position+aim,null);
                Check(actor.Attacking,"cooldown did not expire / "+spec.id);

                hits=0;
                actor.ResetActor(Vector2.zero,false,101);
                actor.Tick(.19f,aim,Harm);
                actor.Tick(.40f,Edge(1),Harm);
                Check(hits==0,"outside boundary / "+spec.id);
                spec.armoredAttack=false;
                spec.hitRadius*=.5f;
                actor.ResetActor(Vector2.zero,false,101,spec);
                actor.Tick(.19f,aim,null);
                Check(actor.Attacking && zone.enabled && Mathf.Abs(zone.transform.localScale.y*2-width)<.001f,
                      "warning did not resize / "+spec.id);
                actor.Damage(1,Vector2.zero);
                Check(!actor.Attacking && !zone.enabled,"interruptible attack / "+spec.id);

                spec.speed=0;
                spec.knockbackScale=0;
                spec.staggerGuard=2;
                actor.ResetActor(Vector2.zero,false,101,spec);
                actor.Damage(1,Vector2.right*5);
                actor.Tick(.6f,Vector2.right*7,null);
                actor.Tick(.1f,Vector2.right*7,null);
                Check(actor.Position==Vector2.zero,"stationary profile or zero knockback / "+spec.id);
                actor.Tick(.05f,aim,null);
                actor.Damage(1,Vector2.zero);
                Check(actor.Attacking && actor.Health==155,"stagger guard / "+spec.id);
            }
            finally { actor.ResetActor(Vector2.zero,false,101,original); }
        }

        internal static void Verify(FarmMission game)
        {
            DraftChecks();
            game.Begin(FarmMission.Mode.Practice);
            try
            {
                int mask=0;
                foreach(var actor in game.Enemies)
                {
                    Check(actor.Spec==EnemyCatalog.Current.Training(actor.kind),"training selection");
                    Exercise(actor);
                    mask|=1<<actor.kind;
                }
                Check(mask==15,"missing training actor");
                game.StartRange();
                var target=game.Enemies[3];
                var training=EnemyCatalog.Current.Training(target.kind);
                target.Damage(target.MaxHealth,Vector2.zero);
                for(int i=0;i<120 && !target.Alive;i++)
                    game.Step(1f/60,Vector2.zero,game.Feet+Vector2.right*6,false,false);
                Check(target.Alive && target.Health==training.health && target.Spec==training,"range respawn");
            }
            finally { game.Begin(FarmMission.Mode.Ready); }
            foreach(var actor in game.Enemies)
                Check(actor.Spec==EnemyCatalog.Current.Active(actor.kind) && actor.Health==actor.MaxHealth &&
                      !actor.Attacking,"pooled actor reset");
            Debug.Log("[PlayCheck] Enemy config | draft validation, copy, rename, 4 profiles, movement, armor, timing, hit edges, dash and reuse OK");
        }
    }
}
