using System;
using System.Reflection;
using UnityEngine;
using static LastConvoy.FarmMap;
using Mode = LastConvoy.FarmMission.Mode;

namespace LastConvoy.Editor
{
    internal static class RollCheck
    {
        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Tactical roll / " + message);
        }

        internal static void Verify(FarmMission game)
        {
            var rig=game.rig;
            var outfit=new[] {(int)rig.head,(int)rig.jacket,(int)rig.trousers,
                              (int)rig.pack,(int)rig.scarf,(int)rig.weapon};
            bool automatic=game.autoAttack;
            try
            {
                game.Begin(Mode.Ready);
                game.autoAttack=false;
                game.Wear(5,ConvoyLibrary.Gear.WeaponIndex("twins"));
                foreach(int hz in new[]{30,60,120})
                {
                    // Match Update's subdivision. Only the first substep sees a new press.
                    int steps=Mathf.CeilToInt(60f/hz);
                    float dt=1f/hz/steps;
                    for(int d=0;d<8;d++) Travel(game,dt,steps,d);
                    Obstacles(game,dt);
                    DamageWindow(game,dt);
                    Debug.Log($"[PlayCheck] Roll {hz} Hz | 8 headings, cooldown, cues, wardrobe, damage window, truck and boundary OK");
                }
            }
            finally
            {
                rig.Wear(outfit[0],outfit[1],outfit[2],outfit[3],outfit[4],outfit[5]);
                game.Begin(Mode.Ready);
                game.autoAttack=automatic;
            }
        }

        static void Travel(FarmMission game,float dt,int steps,int d)
        {
            var spec=ConvoyLibrary.Gear.roll;
            game.Begin(Mode.Practice);
            game.Wear(-1,0);
            var origin=game.Feet;
            float a=-d*Mathf.PI/4;
            var dir=new Vector2(Mathf.Round(Mathf.Cos(a)),Mathf.Round(Mathf.Sin(a)));
            int starts=0,ends=0,ammo=game.weapons.Ammo;
            void Cue(ActionCue cue)
            {
                if(cue.source!=spec.id) return;
                if(cue.type==CueType.Roll) starts++;
                if(cue.type==CueType.Recover) ends++;
            }
            game.ActionTriggered+=Cue;
            try
            {
                bool dressed=false;
                int tick=0;
                do
                {
                    // Try to reverse and restart the roll while holding fire.
                    game.Step(dt,tick==0 ? dir : -dir,At(992,420),true,tick%steps==0);
                    tick++;
                    float t=tick*dt;
                    Require(t<spec.duration+dt+.0001f && starts==1,"Re-entry or stuck animation");
                    Require(game.weapons.Ammo==ammo,"Fired during roll");
                    Require(Mathf.Abs(game.Cooldown-(spec.cooldown-t))<.0001f,"Cooldown drift");
                    if(Mathf.Abs(t-spec.invulnerable)>.0001f)
                        Require(game.Protected==(t<spec.invulnerable),"Invulnerability timing");
                    if(!game.Rolling) break;
                    Require((int)game.rig.run==d && !game.rig.Turning,"Forced redirection");
                    if(!dressed && game.RollPhase>=.47f)
                    {
                        CheckWardrobe(game,dt);
                        dressed=true;
                    }
                } while(game.Rolling);
                Require(dressed && ends==1 && game.RollPhase==1 && !game.Protected,"Recovery");
                Require(((game.Feet-origin)/Px-dir.normalized*spec.distance).magnitude<.03f,"Distance " + d);
                while(game.Cooldown>0)
                {
                    game.Step(dt,Vector2.zero,At(992,420),false,tick++%steps==0);
                    Require(!game.Rolling && starts==1 && game.Clock<spec.cooldown+2*dt,"Cooldown bypass");
                }
                // From a standstill, roll along the aim rather than the previous run.
                var cursor=game.Feet+Vector2.left*5+Vector2.up*(17*Px);
                game.Step(dt,Vector2.zero,cursor,false,true);
                Require(starts==2 && ends==1 && game.Rolling && (int)game.rig.run==4,"Aim fallback");
            }
            finally { game.ActionTriggered-=Cue; }
        }

        static void CheckWardrobe(FarmMission game,float dt)
        {
            var parts=Resources.Load<Texture2D>("ConvoyLayers/Parts");
            var views=game.rig.GetComponentsInChildren<SpriteRenderer>(true);
            void Layers(int expected)
            {
                int visible=0;
                foreach(var sr in views)
                {
                    if(!sr.enabled || !sr.gameObject.activeInHierarchy) continue;
                    var x=sr.transform;
                    float sum=x.localPosition.x+x.localPosition.y+x.localRotation.z+x.localScale.x+x.localScale.y;
                    Require(sr.sprite && sr.sprite.texture==parts && !float.IsNaN(sum) && !float.IsInfinity(sum),
                            "Detached weapon, effect or invalid body layer");
                    visible++;
                }
                Require(visible==expected,$"Body layers {visible}/{expected}");
            }
            var anchor=game.Feet;
            float clock=game.Clock, phase=game.RollPhase, cooldown=game.Cooldown;
            Layers(19);
            game.SetDressing(true);
            game.Wear(-1,2);
            Layers(21);
            game.Wear(3,4);
            game.Wear(4,4);
            Layers(18);
            game.Step(dt,Vector2.right,Vector2.zero,true,true);
            Require(game.Rolling && game.Feet==anchor && game.Clock==clock && game.RollPhase==phase &&
                    game.Cooldown==cooldown,"Changing clothes advanced simulation");
            game.SetDressing(false);
        }

        static void Obstacles(FarmMission game,float dt)
        {
            void Blocked(Vector2 start,Vector2 dir,Vector2 stop)
            {
                game.Begin(Mode.Practice);
                game.player.position=start;
                for(int i=0;i<Mathf.CeilToInt(ConvoyLibrary.Gear.roll.duration/dt)+2;i++)
                {
                    game.Step(dt,dir,Vector2.zero,false,i==0);
                    Require(Vector2.Dot(game.Feet-stop,dir)<.02f*Px,"Passed obstacle");
                    if(!game.Rolling) break;
                }
                Require(!game.Rolling && (game.Feet-stop).magnitude<.03f*Px,"Wrong stopping point");
            }
            Blocked(At(1218,400),Vector2.right,At(1238,400));
            // Approach the tilted truck ellipse along the long axis.
            var axis=new Vector2(.74f,-.673f).normalized;
            var rim=At(134,369)+80*Px*axis;
            Blocked(rim+20*Px*axis,-axis,rim);
        }

        static void DamageWindow(FarmMission game,float dt)
        {
            // The training arena is immune. Exercise the real Hunt damage
            // receiver with identical contacts before and after the cutoff.
            game.Begin(Mode.Hunt);
            var receiver=typeof(FarmMission).GetMethod("Hit",BindingFlags.Instance|BindingFlags.NonPublic);
            var hit=(Action<int,Vector2>)receiver.CreateDelegate(typeof(Action<int,Vector2>),game);
            var roll=ConvoyLibrary.Gear.roll;
            game.Step(dt,Vector2.right,Vector2.zero,false,true);
            hit(7,game.Feet);
            Require(game.Health==100 && game.Protected,"Vulnerable during push off");
            for(int i=0;i<Mathf.CeilToInt(roll.invulnerable/dt);i++)
                game.Step(dt,Vector2.zero,Vector2.zero,false,false);
            Require(game.Rolling && !game.Protected,"Recovery should be vulnerable");
            hit(7,game.Feet);
            Require(game.Health==93,"Late hit ignored");
        }
    }
}
