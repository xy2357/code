using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastConvoy
{
    // Reusable one-shot proximity interaction. The caller owns the simulation
    // clock, so inspecting a map, pausing or changing time scale works naturally.
    internal sealed class HoldZone
    {
        public readonly Vector2 Center;
        public readonly float Radius, Seconds;
        public bool Active { get; private set; }
        public float Progress => Active ? 1 : (float)(elapsed/Seconds);
        readonly bool resetOnLeave;
        double elapsed;

        public HoldZone(Vector2 center,float radius,float seconds,bool reset)
        {
            Center=center;
            Radius=radius;
            Seconds=seconds;
            resetOnLeave=reset;
        }

        // True only on the tick that completes the interaction.
        public bool Advance(float dt,Vector2 feet)
        {
            if(Active || dt<=0) return false;
            if((feet-Center).sqrMagnitude > Radius*Radius)
            {
                if(resetOnLeave) elapsed=0;
                return false;
            }
            elapsed+=dt;
            if(elapsed+.000001<Seconds) return false;
            Active=true;
            return true;
        }
    }

    public sealed class FarmAltar
    {
        readonly HoldZone zone;
        readonly AltarSettings rules;
        readonly FarmField field;
        readonly System.Random random;
        readonly Func<int,Vector2,FarmEnemy> spawn;
        readonly IReadOnlyList<FarmEnemy> actors;
        readonly List<FarmEnemy> members;
        readonly float warning;
        readonly int[] kinds;
        readonly Vector2[] positions;
        int queued;
        float remaining;
        public Vector2 Center => zone.Center;
        public float Radius => zone.Radius;
        public float Progress => zone.Progress;
        public int WavesSpawned { get; private set; }
        public int WaveLimit => rules.waves;
        public bool SpawningFinished => WavesSpawned >= WaveLimit;
        public bool Completed => SpawningFinished && AliveCount == 0;
        public bool Active => zone.Active && !Completed;
        public int Spawned { get; private set; }
        public int AliveCount => members.Count;
        public IReadOnlyList<FarmEnemy> Members => members;
        internal float HoldSeconds => zone.Seconds;
        internal int Limit => rules.aliveCap;
        internal float NextWave => Mathf.Max(remaining,0);
        internal float WarningProgress => Mathf.Clamp01(1-remaining/warning);
        internal int WarningCount => queued;
        internal Vector2 WarningPoint(int i) => positions[i];
        internal int Batch => positions.Length;

        internal FarmAltar(Vector2 center,AltarSettings config,System.Random random,FarmField field,
                           IReadOnlyList<FarmEnemy> actors,Func<int,Vector2,FarmEnemy> spawn)
        {
            rules=config.Copy();
            this.random=random;
            this.field=field;
            this.actors=actors;
            this.spawn=spawn;
            zone=new HoldZone(center,rules.radius,rules.holdSeconds,rules.resetOnLeave);
            warning=Mathf.Min(.8f,rules.interval*.5f);
            members=new List<FarmEnemy>(rules.aliveCap);
            kinds=new int[rules.batch];
            positions=new Vector2[rules.batch];
        }

        // Run before the pool can reassign a fallen actor to any new encounter.
        internal bool ReleaseFallen()
        {
            if(members.Count==0) return false;
            for(int i=members.Count-1;i>=0;i--)
                if(!members[i].Alive) members.RemoveAt(i);
            return Completed;
        }

        internal bool Tick(float dt,Vector2 player)
        {
            // An exhausted shrine can never schedule another warning, even
            // when its last enemies die or the player enters its circle again.
            if(SpawningFinished) return false;
            bool triggered=zone.Advance(dt,player);
            if(!Active) return false;
            if(triggered) remaining=warning;
            else remaining-=dt;

            // No accumulated debt at the cap. Freed slots get a full warning.
            if(queued==0)
            {
                int slots=Math.Min(rules.batch,rules.aliveCap-AliveCount);
                if(slots<=0) { remaining=Mathf.Max(remaining,warning); return triggered; }
                if(remaining>warning+.00001f) return triggered;
                PlanWave(slots,player);
                if(queued==0) { remaining=warning+.25f; return triggered; }
            }
            if(remaining>.00001f) return triggered;
            int before=Spawned;
            for(int i=0;i<queued;i++)
            {
                // If a player walked onto the warning or an actor occupied it,
                // skip this spot. Never silently relocate a telegraphed spawn.
                if(!Vacant(positions[i],player,RadiusOf(kinds[i]))) continue;
                members.Add(spawn(kinds[i],positions[i]));
                Spawned++;
            }
            queued=0;
            // A partial wave counts once. A fully obstructed warning retries
            // without consuming a wave, at a new set of telegraphed positions.
            if(Spawned==before) remaining=warning+.25f;
            else
            {
                WavesSpawned++;
                remaining=SpawningFinished ? 0 : remaining+rules.interval;
            }
            return triggered;
        }

        static float RadiusOf(int kind) => EnemyCatalog.Current.Active(kind).radius*FarmMap.Px;

        bool Vacant(Vector2 point,Vector2 player,float radius)
        {
            float safe=radius+3;
            if((player-point).sqrMagnitude<safe*safe) return false;
            for(int i=0;i<actors.Count;i++)
            {
                var actor=actors[i];
                if(!actor.Alive) continue;
                float spacing=radius+actor.Radius+.2f;
                if((actor.Position-point).sqrMagnitude<spacing*spacing) return false;
            }
            return true;
        }

        void PlanWave(int count,Vector2 player)
        {
            float offset=(float)random.NextDouble()*2*Mathf.PI;
            for(int i=0;i<count;i++)
            {
                int kind=random.Next(100)<19 ? 2 : random.Next(4)==0 ? 1 : 0;
                float radius=RadiusOf(kind);
                for(int trial=0;trial<36;trial++)
                {
                    float angle=offset+2*Mathf.PI*i/count+trial*2.3999632f;
                    Vector2 direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                    var p=Center+direction*(Radius+3+(float)random.NextDouble()*2.5f);
                    // A clear radial approach from the rim ensures each spawn
                    // has a route into the arena, including near farm boundaries.
                    if(!field.Clear(Center+direction*Radius,p,Mathf.Max(.6f,radius)) ||
                       !Vacant(p,player,radius)) continue;
                    bool overlaps=false;
                    for(int j=0;j<queued;j++)
                    {
                        float spacing=Mathf.Max(1.6f,radius+RadiusOf(kinds[j])+.2f);
                        if((positions[j]-p).sqrMagnitude<spacing*spacing) { overlaps=true; break; }
                    }
                    if(overlaps) continue;
                    kinds[queued]=kind;
                    positions[queued++]=p;
                    break;
                }
            }
        }
    }
}
