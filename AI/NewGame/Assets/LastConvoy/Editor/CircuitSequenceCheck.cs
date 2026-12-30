using System;
using UnityEngine;
using static LastConvoy.FarmMap;
using M = LastConvoy.ModuleId;

namespace LastConvoy.Editor
{
    internal static partial class CircuitCheck
    {
        static Vector2 TrialAim(FarmMission g) => g.Enemies[2].Position+Vector2.up*g.Enemies[2].Spec.aimHeight*Px;

        static void SequenceChecks(FarmMission g,CircuitCatalog data)
        {
            int[] expected={110,110,90,130,140,145};
            for(int j=0;j<expected.Length;j++)
            {
                var kit=new CircuitKit(data,CircuitKit.Lab+j);
                var b=new CircuitBuild(kit);
                foreach(var n in b.ordered)
                    Require(n.online,kit.Template.title+" "+n.Name+" "+n.reason);
                Require(b.Spent==expected[j] && b.Demand==b.Spent && b.gates.Count==(j<3?1:2),
                    kit.Template.title+" power "+b.Spent);
            }
            g.SelectCircuit(4);
            g.OpenCircuitPanel();
            var d=g.Panel;
            var multi=d.draft.Find(M.Multi,3);
            Require(d.arranging && d.view.keys[0].extra==2 && d.view.gates[0].target.extra==0,"gun stage");
            d.Place(multi.id,2);
            Require(d.view.keys[0].extra==0 && d.view.keys[0].damage==1 && d.view.gates[0].target.extra==2 &&
                d.view.gates[0].target.damage==9.75f && d.view.Spent==110 && g.Circuit.Build.keys[0].extra==2,"move across trigger");
            d.Undo();
            Require(d.view.keys[0].extra==2 && d.view.keys[0].damage==.75f,"undo stage");
            d.Move(multi.id,3,5);
            Require(d.view.keys[0].extra==2 && d.view.gates[0].target.extra==0,"ordinary socket moved a stage");
            d.Shift(1);
            Require(d.view.gates[0].target.extra==2,"one-key shift");
            d.Place(d.draft.Find(M.Multi,-1).id,-1);
            d.Place(d.selected,0);
            Require(d.view.keys[0].extra==2 && d.view.gates[0].target.extra==2 && d.view.Spent==140,"two scoped modifiers");
            d.Preset(7);
            d.Place(d.draft.Find(M.OnCrit,-1).id,5);
            Require(d.view.gates.Count==2 && d.view.Spent==130,"third gate accepted");
            d.Place(d.draft.Find(M.OnLand,3).id,2);
            Require(d.draft.Fault(3)!=null && d.view.gates.Count==0 && d.view.keys[0]==null,"malformed order");
            d.Undo();
            d.Place(d.draft.Find(M.Shock,3).id,2);
            Require(d.view.gates.Count==1 && !d.view.Node(d.draft.Find(M.OnLand,3).id).online,"invalid landing");
            d.Undo();
            d.Move(d.draft.Find(M.Grenade,3).id,-1,0);
            Require(d.draft.Fault(3)!=null && d.view.gates.Count==0,"lost carrier");
            d.Undo();
            g.CloseCircuitPanel(true);
            Require(g.Circuit.Build.gates.Count==2 && !g.Circuit.ForceCrit,"apply order");
            g.TrialSwap();
            Require(g.Circuit.Build.gates.Count==0,"suspended source");
            g.TrialSwap();
            Require(g.Circuit.Build.gates.Count==2,"restored source");
            var low=d.draft.Copy();
            low.core=20;
            var blocked=new CircuitBuild(low);
            Require(blocked.gates.Count==1 && !blocked.Node(low.Find(M.Shock,3).id).online && blocked.Spent==65,"power cutoff");
            foreach(int hz in new[]{30,60,120}) CheckFire(g,data,hz);
            g.StartCircuit(new CircuitKit(data,7));
            for(int i=0;i<60;i++) g.Step(1f/60,Vector2.zero,g.Feet+Vector2.left,i==0,false);
            Require(g.Circuit.TriggerCount==0 && g.Circuit.SpentEnergy==0,"miss spawned payload");
            // Spend the last 20 usable energy on the first child. The landing
            // still occurs, but a dry second child must not retry after recovery.
            var dry=CircuitCatalog.Load();
            Array.Find(dry.chips,x=>x.code==M.Scan).reserve=75;
            var scarce=new CircuitKit(dry,7);
            scarce.Move(scarce.Find(M.Scan,-1).id,2,0);
            g.StartCircuit(scarce);
            for(int i=0;i<120;i++) g.Step(1f/60,Vector2.zero,TrialAim(g),i==0,false);
            Require(g.Circuit.EmptyCount==1 && g.Circuit.TriggerCount==1 && g.Circuit.SpentEnergy==20 &&
                g.Circuit.Shocks==0 && g.Circuit.Energy>12 && g.Circuit.Cooldown(g.Circuit.Build.gates[1])==0,"dry landing");
            g.PlayFarm();
            g.OpenCircuitPanel();
            var locked=g.Panel;
            locked.Place(locked.parts[0],3);
            locked.ToggleOrder();
            Require(locked.locked && locked.draft.Ordered(3) && locked.view.gates.Count==2 && !g.Circuit.ForceCrit,"expedition lock");
            g.CloseCircuitPanel();
            g.Begin(FarmMission.Mode.Ready);
            Debug.Log("[PlayCheck] Sequence | reorder, duplicate, power, invalid carrier, undo, dry landing, farm OK");
        }

        static void CheckFire(FarmMission g,CircuitCatalog data,int hz)
        {
            float dt=1f/hz;
            for(int index=4;index<10;index++)
            {
                g.StartCircuit(new CircuitKit(data,index));
                var c=g.Circuit;
                var aim=TrialAim(g);
                var at=g.Enemies[2].Position;
                if(index==8) c.Queue(0,4);
                for(int i=0;i<hz;i++)
                {
                    g.Step(dt,Vector2.zero,i<hz/4 || index==9?aim:g.Feet+Vector2.up,index!=8 && i==0,false);
                    if(i==hz/4 && index==7)
                        Require(c.TriggerCount==1 && c.Shocks==0 && c.SpentEnergy==20,"landed too early");
                }
                string status=index+" @ "+hz+"Hz, "+c.TriggerCount+" events, "+c.SpentEnergy+" energy, "+c.TotalDamage+" damage";
                if(index<=5)
                {
                    bool outer=index==4;
                    Require(c.ForceCrit && g.weapons.Ammo==15 && c.CriticalHits==1 && c.TriggerCount==1 &&
                        c.LastRounds==(outer?3:1) && c.BottleCount==(outer?1:3) && c.SpentEnergy==12 &&
                        Vector2.Distance(c.LastOrigin,at)<Px,"split "+status);
                    bool Wounded(int i) => g.Enemies[i].Health<g.Enemies[i].MaxHealth;
                    Require(Wounded(1)==!outer && Wounded(5)==!outer &&
                        Wounded(6)==outer && Wounded(7)==outer,"wing targets "+status+
                        " health "+g.Enemies[1].Health+"/"+g.Enemies[5].Health+"/"+g.Enemies[6].Health+"/"+g.Enemies[7].Health);
                }
                else if(index==6)
                    Require(c.Shocks==1 && Vector2.Distance(c.LastOrigin,at)<Px && g.Enemies[1].Health<g.Enemies[1].MaxHealth &&
                        c.SpentEnergy==12 && c.TriggerCount==1,"remote shock "+status);
                else
                {
                    Require(c.TriggerCount==2 && c.NestedCount==1,"nested "+status);
                    if(index==7)
                        Require(g.weapons.Ammo==15 && c.Shocks==1 && c.SpentEnergy==32 &&
                            Vector2.Distance(c.LastOrigin,at+92*Px*Vector2.right)<5*Px &&
                            c.LastOrigin==c.LastLanding && g.Enemies[4].Health<420,"moving origin "+status);
                    if(index==8) Require(c.MachineCount==1 && c.BottleCount==3 && c.SpentEnergy==56,"tower "+status);
                    if(index==9) Require(c.Shocks==1 && c.ArcHits>0 && c.SpentEnergy==22,"melee "+status);
                }
            }
            Debug.Log("[PlayCheck] Sequence "+hz+"Hz | 3+1, 1+3, remote shock, grenade, machine, axe OK");
        }
    }
}
