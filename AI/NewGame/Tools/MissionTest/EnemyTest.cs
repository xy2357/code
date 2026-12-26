using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using LastConvoy;

static class EnemyTest
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly string[] Names = { "Trucker", "Scarecrow", "Hound", "Foreman" };
    static readonly float[] Touch = { .34f,.34f,.63f,1.02f };
    static readonly float[] Duration = { .58f,.58f,1.685f,1.7f };
    static readonly int[] Damage = { 8,8,14,27 };
    static int checks;
    static void Check(bool test, string why)
    {
        checks++;
        if (!test) throw new Exception(why);
    }
    static void Close(float value, float expected, string why,float epsilon=.0005f) =>
        Check(MathF.Abs(value - expected) <= epsilon, $"{why}, got {value}, expected {expected}");
    static FarmEnemy New(int i)
    {
        var actor=new GameObject(Names[i]).AddComponent<FarmEnemy>();
        var child=new GameObject("Visual");
        child.transform.SetParent(actor.transform,false);
        child.AddComponent<SpriteRenderer>();
        actor.kind=i;
        var cel=actor.visual=child.AddComponent<ConvoyCelPlayer>();
        var path=Path.Combine(Resources.Root,"Assets","LastConvoy","Enemies",Names[i]);
        var png=File.ReadAllBytes(path+".png");
        var tex=new Texture2D(BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16,4)),
            BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20,4)));
        var json = new TextAsset { text=File.ReadAllText(path+".json") };
        typeof(ConvoyCelPlayer).GetField("sheet",Hidden).SetValue(cel,tex);
        typeof(ConvoyCelPlayer).GetField("timing",Hidden).SetValue(cel,json);
        actor.ResetActor(Vector2.zero,true,101);
        return actor;
    }
    static int Row(FarmEnemy a)
    {
        var sprite = a.visual.GetComponent<SpriteRenderer>().sprite;
        return (int)((sprite.texture.height - sprite.rect.y) / sprite.rect.height) - 1;
    }
    static SpriteRenderer[] Markers(FarmEnemy a) => a.transform.children.Skip(1)
        .Select(t=>t.gameObject.GetComponent<SpriteRenderer>()).ToArray();

    static void CheckAtlas(FarmEnemy actor)
    {
        var i = actor.kind;
        var cel=actor.visual;
        int contacts=0,finished=0;
        cel.Contact += ()=>contacts++;
        cel.Finished += ()=>finished++;
        Check(cel.Manual,"actor should set Manual");
        Check(cel.Play("walk",true),"walk");
        cel.Tick(.273f);
        var before=cel.Seconds;
        cel.Play("walk",false,false);
        Close(cel.Seconds,before,"phase on direction change");
        cel.Play("attack",true);
        Close(cel.ContactAt,Touch[i],"contact time");
        Close(cel.Duration,Duration[i],"duration");
        Check(Row(actor)==(i==3?11:3),"left row");
        Check(cel.GetComponent<SpriteRenderer>().flipX==(i!=3),"mirroring rule");
        cel.Tick(Touch[i]-.001f);
        Check(contacts==0 && finished==0,"premature event");
        cel.Tick(.002f);
        Check(contacts==1 && finished==0,"contact");
        cel.Tick(Duration[i]);
        cel.Tick(Duration[i]);
        Check(contacts==1 && finished==1,"duplicate contact/finish");
        cel.Play("attack",false);
        Check(Row(actor)==3 && !cel.GetComponent<SpriteRenderer>().flipX,"right row");
        cel.Tick(2);
        Check(contacts==2 && finished==2,"frame crossing two events");
        cel.Play("attack",false);
        cel.Contact += ()=>cel.Play("hit",false);
        cel.Tick(2);
        Check(contacts==3 && finished==2,"stale finished after contact interruption");
        cel.Tick(.25f);
        Check(finished==3,"new clip finished");
    }

    static void Engage(FarmEnemy a,Vector2 offset)
    {
        a.ResetActor(Vector2.zero,offset.x<0,101);
        for(int n=0; !a.Attacking && n<200; n++) a.Tick(.01f,a.Position+offset,null);
        Check(a.Attacking,"attack not engaged");
        Check(Markers(a).All(m=>m.enabled),"missing warning");
        Close(a.visual.Seconds,.01f,"windup clock");
    }
    static void CheckAttack(FarmEnemy a)
    {
        var i=a.kind;
        Vector2 offset=Vector2.left*(i==3 ? 1.7f : i==2 ? 3f : .63f);
        Engage(a,offset);
        var origin=a.Position;
        var player=origin+offset;
        int count=0;
        void Harm(int damage,Vector2 p)
        {
            count++;
            Check(damage==Damage[i],"damage");
            if(i==3) Close((p - origin).magnitude,27f/32,"slam center");
        }
        a.Tick(Touch[i]-.011f,player,Harm);
        Check(count==0,"early damage");
        Check(Markers(a).All(m=>m.enabled),"warning hidden too soon");
        a.Tick(.002f,player,Harm);
        Check(count==(i==2?0:1),"attack contact");
        if(i==2)
        {
            Check(Markers(a).All(m=>!m.enabled),"rush marker");
            a.Tick(.31f,player,Harm);
            Close((a.Position-origin).magnitude,140f/32,"rush travel");
            Check(count==1,"swept bite missed target");
        }
        else if(i==3)
        {
            var visible=Markers(a).Single(m=>m.enabled);
            Check(visible.sprite.name=="Shock","expected post-impact ring");
            a.Tick(.34f,player,Harm);
            Check(Markers(a).All(m=>!m.enabled),"residual ring");
        }
        a.Tick(Duration[i],player,Harm);
        Check(count==1 && !a.Attacking,"repeated attack");
        Check(Markers(a).All(m=>!m.enabled),"warning during idle");
        Engage(a,offset);
        count=0;
        a.Tick(2,a.Position+Vector2.right*6,Harm);
        Check(count==0,"dodged attack hit");
        if(i==3)
        {
            Engage(a,offset);
            a.Tick(1.025f,a.Position+Vector2.left*(27f/32)+new Vector2(1.6f,1.6f),Harm);
            Check(count==0,"octagon clipped corner");
            Engage(a,offset);
            origin=a.Position;
            a.Tick(1.025f,origin+Vector2.left*(27f/32)+new Vector2(2f,.1f),Harm);
            Check(count==1,"octagon edge");
        }
        Engage(a,offset);
        origin=a.Position; count=0;
        a.Damage(23,Vector2.right);
        Check(a.Health==a.MaxHealth-23 && a.Alive,"real damage");
        Check(a.Attacking==(i==3),"boss armor / normal flinch");
        if(i!=3) Check(Markers(a).All(m=>!m.enabled),"interrupted warning lingered");
        a.Tick(1.2f,origin+offset,Harm);
        Check(count==(i==3?1:0),"interrupted attack did damage or armored boss failed");
        Engage(a,offset);
        origin=a.Position; count=0;
        a.Damage(900,Vector2.left*(i==3? .2f : 792/32f));
        Check(!a.Alive&&!a.Attacking&&a.Health==0,"killed state");
        Check(Markers(a).All(m=>!m.enabled),"dead warning");
        Check(Row(a)==(i==3?14:i==2?6:5),"fall animation");
        a.Tick(.35f,origin+offset,Harm);
        Check(a.gameObject.activeSelf,"cut fall");
        a.Tick(i==3?.21f:.03f,origin+offset,Harm);
        Check(!a.gameObject.activeSelf && count==0,"deactivate / postmortem damage");
        Close((a.Position-origin).magnitude,(i==3?6f:121f)/32,"knockback");
        a.ResetActor(Vector2.zero,false,102);
        Check(a.gameObject.activeSelf && a.Health==a.MaxHealth && !a.Attacking && Row(a)==0,"pooled reset");
        Check(a.visual.transform.localPosition.y==0,"pooled visual lift");
    }
    public static void Run()
    {
        for(int i=0;i<4;i++)
        {
            CheckAtlas(New(i));
            CheckAttack(New(i));
            Console.WriteLine($"PASS {Names[i]} | contact {Touch[i]} | duration {Duration[i]} | damage {Damage[i]}");
        }
        Console.WriteLine($"PASS {checks} assertions | actual enemy C# + actual timing files, UnityEngine simulated");
    }
}
