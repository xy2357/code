using UnityEngine;

namespace LastConvoy
{
    // Integrate the travel curve by difference so endpoint and distance are
    // independent of rendering rate. Collision stays with FarmMission / FarmMap.
    internal sealed class TacticalRoll
    {
        readonly RollSpec config;
        public Vector2 Heading { get; private set; }
        public float Cooldown { get; private set; }
        public bool Active => elapsed<config.duration;
        public float Phase => Mathf.Clamp01(elapsed/config.duration);
        public bool Protected => elapsed<config.invulnerable;
        float elapsed;
        public TacticalRoll(RollSpec config)
        {
            this.config=config;
            Reset();
        }
        public void Reset()
        {
            elapsed=config.duration;
            Heading=Vector2.right;
            Cooldown=0;
        }
        public bool Start(Vector2 heading,float overrideCooldown=0)
        {
            if (Active || Cooldown>0) return false;
            Heading=heading==Vector2.zero ? Vector2.right : heading.normalized;
            elapsed=0;
            Cooldown=overrideCooldown>0?overrideCooldown:config.cooldown;
            return true;
        }
        public Vector2 Advance(float dt)
        {
            Cooldown=Mathf.Max(0,Cooldown-dt);
            if(!Active) return Vector2.zero;
            float before=Phase;
            elapsed=Mathf.Min(config.duration,elapsed+dt);
            // A short push off, a fast shoulder roll, then feet plant at the end.
            float distance=Mathf.SmoothStep(0,1,Phase)-Mathf.SmoothStep(0,1,before);
            return Heading*(config.distance*FarmMap.Px*distance);
        }
    }
}
