using System;
using System.IO;
using UnityEngine;

namespace LastConvoy.Editor
{
    internal static class TacticalCheck
    {
        const float Dt=1f/60;
        static void Check(bool ok,string what)
        {
            if(!ok) throw new InvalidOperationException("[Tactical] "+what);
        }

        // Exercise the shipped definitions even after the starting gear has
        // been customized. All changes below belong to a private copy.
        static TacticalData Fixture(TacticalData d)
        {
            string[] ids={"rifle","riot","helmet","exo","gloves","boots","charm","band","band","cell"};
            string[][] plugs={new[]{"grenade","blast"},null,null,new[]{"barrage","link","acid","cloud"},null,
                new[]{"ap","multi","pierce"},null,null,null,null};
            int[] counts={3,3,4,6,4,4,0,0,0,0};
            d.start.priority=-1;
            for(int i=0;i<10;i++)
            {
                var item=d.Item(ids[i]);
                item.holes=counts[i];
                item.supply=i==9?180:0;
                item.fullCooldown=i==5?5:0;
                var piece=d.start.gear[i];
                piece.item=item.id;
                piece.plugs=new string[counts[i]];
                if(plugs[i]!=null) plugs[i].CopyTo(piece.plugs,0);
            }
            d.capacity=13;
            d.start.innate=new[]{"tower","slide"};
            d.start.bag=new System.Collections.Generic.List<string>{"boost","reserve","haste","haste","line","line","heal","heal"};
            string[] active={"grenade","blast","barrage","link","acid","cloud","ap","multi","pierce","haste"};
            int[] costs={29,11,30,12,23,10,25,18,12,15};
            for(int i=0;i<active.Length;i++) d.Chip(active[i]).watts=costs[i];
            d.Chip("link").source="barrage";
            d.Chip("link").target="acid";
            d.Chip("multi").extra=2;
            d.Chip("pierce").pierce=1;
            d.Chip("reserve").supply=30;
            d.Item("rifle").weapon="rifle";
            d.Validate();
            return d;
        }

        static void Logic(TacticalData data)
        {
            var kit=data.start.Copy();
            TacticalBuild Resolve() => new TacticalBuild(data,kit);
            var b=Resolve();
            Check(b.holes==24 && b.used==9 && b.load==170 && b.supply==180 && b.skills[0].row==5 &&
                b.skills[0].extra==2 && b.skills[0].pierce==1 && b.trigger!=null && b.cdr==0,"default projection");
            kit.Swap(3,2,3,5);
            Check(Resolve().trigger!=null,"nonadjacent links");
            kit.Swap(3,0,2,0);
            Check(Resolve().trigger==null && !Resolve().skills[5].Ready,"missing source");
            kit.Swap(3,0,2,0);
            kit.Swap(3,1,1,0);
            Check(Resolve().trigger==null,"missing trigger");
            kit.Swap(3,1,1,0);
            kit.Install("haste",5,3);
            b=Resolve();
            Check(b.load==185 && !b.powered[5,3] && b.cdr==0 && b.reason[5,3]!=null,"end loses power");
            kit.priority=5;
            b=Resolve();
            Check(b.powered[5,3] && b.cdr==5 && !b.powered[3,5],"priority and affix");
            kit.priority=-1;
            kit.Install("reserve",1,1);
            Check(Resolve().supply==210 && Resolve().cdr==5,"restore power");
            kit.Install("haste",1,0);
            kit.Swap(1,0,5,2);
            Check(Resolve().reason[5,3]!=null,"duplicate support");
            var gun=ConvoyLibrary.Gear;
            var axe=Array.Find(gun.weapons,w=>w.Melee);
            Check(!new TacticalBuild(data,kit,axe).skills[0].Ready && kit.gear[5].plugs[0]=="ap","suspended firearm");
            string before=JsonUtility.ToJson(kit);
            Check(kit.Remove(5,0,kit.bag.Count)!="" && JsonUtility.ToJson(kit)==before,"bag overflow");
            var tiny=new TacticalItem {id="test",slot=GearSite.足部,holes=1};
            Check(kit.Equip(tiny,5,kit.bag.Count)!="" && JsonUtility.ToJson(kit)==before,"equipment overflow");
            var bad=TacticalData.Parse(JsonUtility.ToJson(data));
            bad.Chip("link").source="acid";
            bool rejected=false;
            try { bad.Validate(); } catch(InvalidDataException) { rejected=true; }
            Check(rejected,"recursive link accepted");
        }

        internal static void Verify(FarmMission game)
        {
            var live=TacticalData.Load();
            var saved=new TacticalBuild(live,live.start);
            Check(saved.holes>=6 && saved.supply>0,"saved equipment");
            var d=Fixture(TacticalData.Parse(JsonUtility.ToJson(live)));
            Logic(d);
            bool prior=game.autoAttack;
            try
            {
                game.Begin(FarmMission.Mode.Practice);
                game.OpenTactics(d);
                var desk=game.Desk;
                void Click(float x,float y)
                {
                    desk.Pointer(new Vector2(x,y),true,false,false);
                    desk.Pointer(new Vector2(x,y),false,true,false);
                }
                Click(1550,470);
                Check(desk.Build.used==10 && desk.Build.load==185,"backpack click");
                Click(1254,580);
                Check(desk.Overview,"overview");
                desk.Pointer(new Vector2(1032,755),true,false,false);
                desk.Pointer(new Vector2(1127,563),false,false,false);
                desk.Pointer(new Vector2(1127,563),false,true,false);
                Check(desk.Draft.gear[3].plugs[4]=="haste","cross-gear drag");
                desk.Pointer(new Vector2(1127,563),false,false,true);
                Click(270,1006);
                Check(!desk.Overview && desk.Row==5 && desk.Build.load==170,"unplug and navigate");
                var primary=new Vector2(270,1006);
                var alt=new Vector2(550,1006);
                int first=desk.Draft.keys[0];
                desk.Pointer(primary,false,false,true);
                desk.Pointer(alt,false,false,true);
                Check(desk.Draft.keys[1]==first && desk.Draft.keys[0]!=first,"key swap");
                desk.Pointer(alt,false,false,true);
                desk.Pointer(primary,false,false,true);
                game.Step(Dt,Vector2.one,Vector2.right,true,true);
                Check(game.Clock==0 && !game.Rolling,"menu did not pause");
                d.Chip("multi").extra=6;
                Click(725,57);
                Check(game.InRange && !game.InTactics && game.Tactical.skills[0].extra==2 &&
                    game.rig.Equipped.id=="rifle","launch or editor isolation");
                var target=game.Feet+Vector2.right*13+Vector2.up*17*FarmMap.Px;
                for(int i=0;i<25 && game.weapons.ShotsFired==0;i++) game.Step(Dt,Vector2.zero,target,true,false);
                Check(game.weapons.BulletsInFlight==3 && game.weapons.Ammo==game.weapons.Capacity-1,"volley or ammo");
                game.OpenTactics();
                game.Desk.Remove(5,1);
                game.CloseTactics();
                Check(game.Tactical.skills[0].extra==2,"cancel lost modifications");
                game.Wear(5,ConvoyLibrary.Gear.WeaponIndex("fire-axe"));
                Check(!game.Tactical.skills[0].Ready && game.Tactical.trigger==null,"melee suspension");
                game.Wear(5,ConvoyLibrary.Gear.WeaponIndex("rifle"));
                Check(game.Tactical.skills[0].Ready,"restore rifle");
                // Remove the two extra projectiles. One rifle round should
                // hit exactly two actors and cannot hit either actor twice.
                game.OpenTactics();
                game.Desk.Remove(5,1);
                game.CloseTactics(true,true);
                var hpBefore=new int[3];
                var rayStart=game.Feet+Vector2.up*17*FarmMap.Px;
                for(int i=0;i<3;i++)
                {
                    var e=game.Enemies[i];
                    e.transform.position=rayStart+Vector2.right*(5+3*i)-Vector2.up*e.Spec.aimHeight*FarmMap.Px;
                    hpBefore[i]=e.Health;
                }
                target=rayStart+Vector2.right*14;
                game.Step(Dt,Vector2.zero,target,true,false);
                for(int i=0;i<40;i++) game.Step(Dt,Vector2.zero,target,false,false);
                int singleDamage=Mathf.RoundToInt(game.rig.Equipped.damage*game.Tactical.skills[0].damage);
                for(int i=0;i<3;i++)
                    Check(game.Enemies[i].Health==Mathf.Max(0,hpBefore[i]-(i<2?singleDamage:0)),"pierce target "+i);
                game.StartRange();
                target=game.Enemies[0].Position;
                game.QueueSkills(true,true,true);
                for(int i=0;i<60;i++) game.Step(Dt,Vector2.zero,target,false,false);
                Check(game.Grenades==1 && game.AutoCasts==1 && game.TowerShots>0 && game.weapons.ShotsFired>1,
                    $"grenades {game.Grenades} auto {game.AutoCasts} tower {game.TowerShots} shots {game.weapons.ShotsFired}");
                int shots=game.weapons.ShotsFired;
                game.QueueSkills(false,false,false);
                for(int i=0;i<170;i++) game.Step(Dt,Vector2.zero,target,false,false);
                Check(game.AutoCasts==1 && game.weapons.ShotsFired==shots,"effect recursion");
                game.StartRange();
                game.QueueSkills(true,false,false);
                for(int i=0;i<10;i++) game.Step(Dt,Vector2.right,target,false,i==0);
                Check(game.AutoCasts==0 && game.weapons.ShotsFired==0,"dodge triggered channel");
                game.StartRange();
                var enemy=game.Enemies[0];
                int hp=enemy.Health;
                enemy.transform.position=game.Feet+Vector2.right*1.1f;
                game.Step(Dt,Vector2.right,target,false,true);
                Check(game.Rolling && enemy.Health<hp,"slide contact");
                game.OpenTactics();
                game.Desk.Select(9);
                game.Desk.Cycle(1);
                game.CloseTactics(true);
                game.PlayFarm();
                Check(game.Field!=null && game.TacticalActive && game.Tactical.supply>0,"farm entry");
                for(int i=0;i<30;i++) game.Step(Dt,Vector2.right,game.Feet+Vector2.right*4,true,false);
                game.OpenTactics();
                float clock=game.Clock;
                game.Step(Dt,Vector2.right,target,true,true);
                game.CloseTactics();
                Check(game.Clock==clock && !game.InTactics && game.weapons.ShotsFired>0,"field pause or fire");
                Debug.Log("[PlayCheck] Tactical | V2 interaction, power, links, draft isolation, pierce, skills, slide, farm OK");
            }
            finally
            {
                game.DisableTactics();
                game.Begin(FarmMission.Mode.Ready);
                game.autoAttack=prior;
            }
        }
    }
}
