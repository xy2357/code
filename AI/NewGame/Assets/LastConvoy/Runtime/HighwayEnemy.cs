using UnityEngine;

namespace LastConvoy
{
    public sealed partial class FarmEnemy
    {
        // Use the same animation clips, profile, health, death and hit reactions
        // as the farm. Road positions are relative to the scrolling camera.
        Vector2 roadMotion;
        internal Vector2 RoadVelocity { get; private set; }
        internal Vector2 Chest => Position+Vector2.up*(Spec.aimHeight*Px);

        internal void EnterRoad(float speed)
        {
            roadMotion=Vector2.zero;
            RoadVelocity=Vector2.down*speed;
            visual.Play("walk",facingLeft);
            visual.Tick(phase*.13f);
        }

        internal void Chase(float dt,float scroll,Vector2 vehicle,float chaseSpeed,Vector2 separate)
        {
            var old=Position;
            if(!Alive || state==State.Stagger)
            {
                attackStart.y-=scroll;
                Place(old-Vector2.up*scroll);
                Tick(dt,vehicle,null,true);
                RoadVelocity=(Position-old)/dt;
                return;
            }
            flash-=dt;
            staggerGuard-=dt;
            float speed=chaseSpeed*pace*(kind==Hound?1.32f:kind==1?1.08f:1);
            // Limit changes in forward motion. Cars and ground already scroll fast.
            Vector2 lead=vehicle-old;
            float intercept=Mathf.Min(Mathf.Abs(lead.x)/Mathf.Max(.1f,speed),2.4f);
            lead.y=Mathf.Clamp(lead.y+intercept*scroll/dt,-2.6f,2.6f);
            var desired=lead.normalized*speed+Vector2.ClampMagnitude(separate,1.5f);
            roadMotion=Vector2.MoveTowards(roadMotion,desired,dt*speed*6);
            // Don't flip just because a neighbour nudged us sideways.
            if(Mathf.Abs(lead.x)>.6f && lead.x*roadMotion.x>0) facingLeft=lead.x<0;
            Place(old+roadMotion*dt-Vector2.up*scroll);
            RoadVelocity=(Position-old)/dt;
            visual.Play("walk",facingLeft,false);
            // Bound stride frequency independently of the closing speed on screen.
            float rate=kind==Hound ? Mathf.Clamp(roadMotion.magnitude/5,.65f,1.08f)
                                   : Mathf.Clamp(roadMotion.magnitude/3.1f,.75f,1.5f);
            visual.Tick(dt*rate);
            body.color=Color.Lerp(Color.white,new Color(1,.55f,.38f),flash/.087f);
        }
    }
}
