using System;
using UnityEngine;
using static LastConvoy.FarmMap;
using M = LastConvoy.ModuleId;

namespace LastConvoy.Editor
{
    // Runs after the legacy fixture, in a real Play session with the original
    // farm rig, colliders, pooled enemies, ammo, swept rounds and axe timeline.
    internal static partial class CircuitCheck
    {
        static void Require(bool ok,string message)
        {
            if(!ok) throw new InvalidOperationException("[Circuits] "+message);
        }
        static void Loadouts(CircuitCatalog data)
        {
            int[] totals={280,295,295,105};
            int[] counts={13,15,14,6};
            for(int i=0;i<4;i++)
            {
                var build=new CircuitBuild(new CircuitKit(data,i));
                foreach(var node in build.ordered)
                    Require(node.online,build.kit.Template.title+" "+node.Name+" "+node.reason);
                Require(build.Demand==totals[i] && build.Spent==totals[i] && build.Supply==(i==3?120:320) &&
                    build.ordered.Count==counts[i],"preset "+i+" "+build.Demand+"/"+build.Spent+"/"+build.Supply);
            }
            var kit=new CircuitKit(data,0);
            CircuitBuild Resolve() => new CircuitBuild(kit);
            var gate=kit.Find(M.OnCrit,3);
            var acid=kit.Get(gate.target);
            var source=kit.Get(gate.source);
            var b=Resolve();
            Require(b.keys[0].extra==2 && b.Node(acid.id).extra==2 && b.Node(acid.id).radius==102 &&
                b.keys[1].extra==0 && b.Node(acid.id).gate.Id==gate.id,"tag scope");
            kit.Move(acid.id,3,4);
            Require(Resolve().gates.Count==1,"reorder broke link");
            kit.Move(acid.id,2,1);
            b=Resolve();
            Require(b.gates.Count==0 && !b.Node(acid.id).online && !b.Node(gate.id).online &&
                b.keys[0]?.online==true,"missing target");
            kit.Move(acid.id,3,4);
            var swap=kit.Find(M.Acid,-1);
            kit.Move(swap.id,3,acid.hole);
            Require(Resolve().gates.Count==0,"same template stole connection");
            kit.Move(acid.id,3,swap.hole);
            Require(Resolve().gates.Count==1 && !kit.Bind(gate.id,acid.id,source.id),"restore original / cycle");
            var other=kit.Find(M.OnCrit,-1);
            kit.Move(other.id,3,5);
            Require(!kit.Bind(other.id,source.id,acid.id) && gate.target==acid.id,"duplicate target");
            var extra=kit.Find(M.Shock,-1);
            kit.Move(extra.id,3,2);
            Require(kit.Bind(other.id,source.id,extra.id) && Resolve().gates.Count==2,"two gates on one source");
            kit=new CircuitKit(data,3);
            kit.Move(kit.Find(M.Scan,-1).id,0,2);
            kit.core=85;
            b=Resolve();
            Require(b.Has(M.Scan) && b.keys[1].radius==88 && b.Spent==105,"aura before optional amplifier");
            kit=new CircuitKit(data,1);
            var n=Resolve().keys[2];
            Require(n.IsTower && n.jumps==3 && Mathf.Abs(n.damage-26.25f)<.001f && n.duration==12.5f,"shape");
            Require(kit.Move(kit.Find(M.Follow,-1).id,3,5)!="" && Resolve().keys[2].IsTower,"second shape accepted");
            kit=new CircuitKit(data,3);
            kit.Move(kit.Find(M.AP,-1).id,4,0);
            kit.Move(kit.Find(M.Deploy,-1).id,4,1);
            kit.core=140;
            Require(Resolve().keys[0]==null && Resolve().keys[3]?.IsTower==true,"deployed attack stole basic key");
            kit=new CircuitKit(data,0);
            kit.Move(kit.Find(M.Slide,5).id,-1);
            kit.Move(kit.Find(M.AP,3).id,-1);
            Require(Resolve().keys[4]==null && Resolve().keys[0]==null,"roll / gun fallback");
        }

        static void Boundaries(FarmMission g)
        {
            // Start with 25 usable energy; a paid grenade leaves 10. The first
            // critical round reaches the dummy before regeneration reaches 12.
            var catalog=CircuitCatalog.Load();
            Array.Find(catalog.chips,x=>x.code==M.Scan).reserve=75;
            Array.Find(catalog.chips,x=>x.code==M.Grenade).energy=15;
            g.StartCircuit(new CircuitKit(catalog,0));
            var c=g.Circuit;
            var target=g.Enemies[2];
            var aim=target.Position+Vector2.up*target.Spec.aimHeight*Px;
            c.ForceCrit=true;
            c.Queue(0,2);
            for(int i=0;i<26;i++) g.Step(1f/60,Vector2.zero,aim,i==0,false);
            Require(c.CriticalHits==1 && c.EmptyCount==1 && c.TriggerCount==0 &&
                    c.Cooldown(c.Build.gates[0])==0 && c.Energy>14,"failed cast consumed or buffered");
            for(int i=0;i<26;i++) g.Step(1f/60,Vector2.zero,aim,i==0,false);
            Require(c.TriggerCount==1 && c.BottleCount==3,"new event should spend once");

            // The two wing targets are outside the middle puddle. Each must be
            // reached by one side bottle, with no duplicate tick in the overlap.
            g.StartCircuit(new CircuitKit(CircuitCatalog.Load(),0));
            c=g.Circuit;
            c.ForceCrit=true;
            var mid=g.Enemies[2].Position;
            for(int j=0;j<g.Enemies.Count;j++)
                if(j!=2) g.Enemies[j].transform.position=At(1080,248+41*j);
            g.Enemies[4].transform.position=mid+Vector2.up*150*Px;
            g.Enemies[5].transform.position=mid-Vector2.up*150*Px;
            for(int j=0;j<240;j++) g.Step(1f/60,Vector2.zero,aim,j==0,false);
            Require(c.ToxicHits==18 && g.Enemies[4].Health<420 && g.Enemies[5].Health<420,
                "bottle fan range or overlap "+c.ToxicHits);

            foreach(int hp in new[]{13,12})
            {
                var kit=new CircuitKit(catalog,2);
                kit.Move(kit.Find(M.Barrier,2).id,-1);
                g.StartCircuit(kit);
                g.TestIncoming(100-hp);
                for(int i=0;i<61;i++) g.Step(1f/60,Vector2.zero,g.Feet+Vector2.left,i<60,false);
                Require(g.Health==(hp==13?10:12) && g.Circuit.Paid==(hp==13?1:0) &&
                    g.Circuit.Shocks==(hp==13?1:0),"blood threshold "+hp);
            }
            var fallback=new CircuitKit(catalog,0);
            fallback.Move(fallback.Find(M.AP,3).id,-1);
            fallback.Move(fallback.Find(M.Slide,5).id,-1);
            g.StartCircuit(fallback);
            g.Step(1f/60,Vector2.zero,aim,true,false);
            g.Step(1f/60,Vector2.up,aim,false,true);
            Require(g.Rolling && g.weapons.ShotsFired==1 && g.Circuit.TriggerCount==0,"fallback shot and roll");
            Debug.Log("[PlayCheck] Circuits | low energy, retry, 13/12 HP, default attack and roll OK");
        }

        static void CheckEffects(FarmMission game)
        {
            var lens=game.lens;
            var original=lens.targetTexture;
            var viewport=lens.rect;
            var previous=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(1280,720,24);
            var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try
            {
                lens.targetTexture=rt;
                lens.rect=new Rect(0,0,1,1);
                for(int k=0;k<3;k++)
                {
                    game.StartCircuit(new CircuitKit(CircuitCatalog.Load(),k));
                    var enemy=game.Enemies[2];
                    var aim=enemy.Position+Vector2.up*enemy.Spec.aimHeight*Px;
                    if(k==1) game.Circuit.Queue(0,12);
                    if(k==0) game.Circuit.ForceCrit=true;
                    int duration=k==0?62:k==1?64:76;
                    for(int i=0;i<duration;i++) game.Step(1f/60,Vector2.zero,aim,k==0 || k==2 && i<63,false);
                    Require(k==0?game.Circuit.ToxicHits>0:k==1?game.Circuit.ArcHits>0:game.Circuit.Shocks>0,"missing range effect");
                    lens.Render();
                    RenderTexture.active=rt;
                    tex.ReadPixels(new Rect(0,0,1280,720),0,0);
                    tex.Apply();
                    System.IO.File.WriteAllBytes("Logs/CircuitWorld"+(k+1)+".png",tex.EncodeToPNG());
                }
                foreach(int index in new[]{4,5,6,7,8,9})
                {
                    game.StartCircuit(new CircuitKit(CircuitCatalog.Load(),index));
                    var aim=TrialAim(game);
                    if(index==8) game.Circuit.Queue(0,4);
                    int duration=index switch { 6=>21, 7=>34, 8=>52, 9=>23, _=>40 };
                    for(int j=0;j<duration;j++)
                        game.Step(1f/60,Vector2.zero,aim,index!=8 && j==0,false);
                    lens.Render();
                    RenderTexture.active=rt;
                    tex.ReadPixels(new Rect(0,0,1280,720),0,0);
                    tex.Apply();
                    System.IO.File.WriteAllBytes("Logs/Sequence"+(index-3)+".png",tex.EncodeToPNG());
                }
            }
            finally
            {
                lens.targetTexture=original;
                lens.rect=viewport;
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        internal static void Verify(FarmMission g)
        {
            bool auto=g.autoAttack;
            var data=CircuitCatalog.Load();
            try
            {
                Loadouts(data);
                SequenceChecks(g,data);
                g.SelectCircuit(3);
                g.OpenCircuitPanel();
                var d=g.Panel;
                d.Lesson();
                Require(d.view.Demand==125 && d.view.Spent==105 && d.view.keys[3]==null,"5W shortage");
                d.Lesson();
                Require(d.view.keys[3]?.Code==M.Shock && d.view.keys[4]!=null && d.view.Spent==105 &&
                        d.view.keys[1].radius==88,"priority");
                d.Core();
                Require(d.view.Spent==125 && d.view.Supply==140 && d.view.keys[1].radius>118,"core");
                g.CloseCircuitPanel();
                Require(g.Circuit.Build.Supply==120 && g.Circuit.Build.Demand==105,"cancel committed changes");
                g.Circuit.Queue(4,4);
                for(int i=0;i<45;i++) g.Step(1f/60,Vector2.zero,g.Enemies[2].Position,false,false);
                Require(g.Circuit.BottleCount==1 && g.weapons.ShotsFired>1,"channel");
                g.TrialSwap();
                Require(g.Circuit.Build.keys[2]==null && g.Circuit.Build.keys[1]!=null && g.Circuit.Build.gates.Count==0,"axe suspension");
                g.TrialSwap();
                Require(g.Circuit.Build.gates.Count==1,"rifle recovery");

                int baselineDamage=0;
                foreach(int hz in new[]{30,60,120})
                {
                    float dt=1f/hz;
                    g.StartCircuit(new CircuitKit(data,0));
                    var a=g.Circuit;
                    var point=g.Enemies[2].Position+Vector2.up*g.Enemies[2].Spec.aimHeight*Px;
                    a.ForceCrit=true;
                    int hp=g.Enemies[2].Health;
                    // Isolate the middle dummy for the six-tick overlap check.
                    for(int i=0;i<g.Enemies.Count;i++)
                        if(i!=2) g.Enemies[i].transform.position=At(1100,235+40*i);
                    g.Step(dt,Vector2.zero,point,true,false);
                    Require(g.weapons.BulletsInFlight==3 && g.weapons.Ammo==15,"3 projectiles / 1 round");
                    for(int j=0;j<4*hz;j++) g.Step(dt,Vector2.zero,point,false,false);
                    Require(a.BottleCount==3 && a.TriggerCount==1 && a.ToxicHits==6 && a.CriticalHits==1 &&
                        g.Enemies[2].Health<hp && a.Energy==75,"crit / poison "+hz+"Hz bottles="+a.BottleCount+
                        " triggers="+a.TriggerCount+" hits="+a.ToxicHits+" critical="+a.CriticalHits);
                    int damage=a.TotalDamage;
                    if(hz==30) baselineDamage=damage;
                    Require(damage==baselineDamage,"frame-dependent damage "+damage);
                    g.StartCircuit(new CircuitKit(data,1));
                    var b=g.Circuit;
                    b.Queue(0,12);
                    for(int j=0;j<2*hz;j++) g.Step(dt,Vector2.zero,g.Enemies[2].Position,false,false);
                    Require(b.MachineCount==2 && b.ArcHits==8 && b.DroneShots==8 && b.TriggerCount==0 &&
                            b.TotalDamage>0,"construct "+hz+" hits="+b.ArcHits+" shots="+b.DroneShots);
                    g.StartCircuit(new CircuitKit(data,2));
                    var c=g.Circuit;
                    point=g.Enemies[2].Position;
                    for(int j=0;j<hz;j++) g.Step(dt,Vector2.zero,point,true,false);
                    g.Step(dt,Vector2.zero,point,false,false);
                    Require(c.Paid==1 && c.Shocks==1 && c.TriggerCount==1 && g.Health==97 && c.ArcHits==0,
                        "blood charge "+hz+" hp="+g.Health+" paid="+c.Paid+" trigger="+c.TriggerCount);
                    for(int j=0;j<hz;j++) g.Step(dt,Vector2.zero,point,false,false);
                    Require(c.TotalDamage>100 && g.Health==100,"chop contact / leech");
                    g.TestIncoming();
                    Require(c.ArcHits>0 && c.TriggerCount==2 && c.Shield==8,"enemy hit distinct from self damage");
                    Debug.Log($"[PlayCheck] Circuits {hz}Hz | A {damage} damage / {a.ToxicHits} ticks, B {b.ArcHits} arcs / {b.DroneShots} rounds, C {c.Shocks} shock / {c.TriggerCount} triggers");
                }
                g.SelectCircuit(2);
                for(int i=0;i<45;i++) g.Step(1f/60,Vector2.zero,g.Boss.Position,true,false);
                g.Step(1f/60,Vector2.left,g.Boss.Position,true,true);
                Require(g.Circuit.Paid==0 && g.Rolling,"cancel charge");
                Boundaries(g);
                g.StartCircuit(new CircuitKit(data,0));
                g.PlayFarm();
                g.OpenCircuitPanel();
                Require(g.Panel.locked && g.Circuit!=null,"farm lock");
                g.CloseCircuitPanel();
                g.Step(1f/60,Vector2.right,g.Boss.Position,true,false);
                Require(g.Clock>0 && g.Field!=null && g.Circuit!=null,"farm entry");
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-circuitScreens")>=0)
                {
                    CircuitPanelCheck.Verify(g);
                    CheckEffects(g);
                }
                Debug.Log("[PlayCheck] Circuits | V3 presets, identity, power order, forms, triggers, range and farm OK");
            }
            finally { g.Begin(FarmMission.Mode.Ready); g.autoAttack=auto; }
        }
    }
}
