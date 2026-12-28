using System;
using System.IO;
using UnityEngine;
using Mode=LastConvoy.FarmMission.Mode;

namespace LastConvoy.Editor
{
    internal static class VehicleCheck
    {
        const float Dt=1f/60;
        static void Check(bool pass,string reason)
        {
            if(!pass) throw new InvalidOperationException("[Vehicles] "+reason);
        }

        static int CheckParts(VehicleCatalog data,HighwaySettings road)
        {
            string before=JsonUtility.ToJson(road);
            int count=0;
            foreach(var frame in data.frames)
            {
                var kit=new VehicleKit { frame=frame.id,parts=new string[VehicleCatalog.Slots.Length] };
                void Visit(int slot)
                {
                    if(count>=4096) return;
                    if(slot<kit.parts.Length)
                    {
                        foreach(var p in data.parts)
                        {
                            if(!p.Fits(frame.id,(VehicleSlot)slot)) continue;
                            kit.parts[slot]=p.id;
                            Visit(slot+1);
                        }
                        return;
                    }
                    var b=data.Assemble(kit,road);
                    var match=Array.Find(data.presets,p=>p.Matches(kit));
                    Check(b.kit.id==(match?.id ?? "") && b.kit.label==(match?.label ?? "自定义"),"kit identity");
                    var last=b.layers[b.layers.Length-1];
                    Check(b.layers.Length>=4 && b.layers[0].sprite && b.secondTread && b.brakeLights &&
                          last.gun && last.anchor==frame.turret && b.barrel>0,"layer order and mount");
                    Check(b.stats.spawnInterval==road.spawnInterval && b.stats.enemySpeed==road.enemySpeed &&
                          b.stats.pack==road.pack && b.stats.seed==road.seed,"encounter settings changed");
                    count++;
                }
                Visit(0);
            }
            Check(count>0 && JsonUtility.ToJson(road)==before,"source mutation");
            var bad=data.presets[0].Copy();
            bad.parts[0]=bad.parts[1];
            Check(!data.Compatible(bad),"wrong slot accepted");
            var invalid=JsonUtility.FromJson<VehicleCatalog>(JsonUtility.ToJson(data));
            invalid.parts[1].id=invalid.parts[0].id;
            bool rejected=false;
            try { invalid.Validate(); } catch(InvalidDataException) { rejected=true; }
            Check(rejected,"duplicate ID accepted");
            invalid.parts[1].id=data.parts[1].id;
            invalid.parts[1].stats.health=int.MaxValue;
            rejected=false;
            try { invalid.Validate(); } catch(InvalidDataException) { rejected=true; }
            Check(rejected,"unsafe part modifier accepted");
            return count;
        }

        static void CheckBumper(FarmMission game,VehicleCatalog data)
        {
            // Put a target just beyond a bare hood. Only the longer bumper
            // should reach it during the first tick of the same encounter.
            var draft=VehicleCatalog.Parse(JsonUtility.ToJson(data));
            var kit=draft.presets[0];
            foreach(var id in kit.parts) draft.Part(id).extraFront=0;
            float gap=(draft.Frame(kit.frame).front+16)*FarmMap.Px;
            for(int i=0;i<2;i++)
            {
                draft.Part(kit.parts[(int)VehicleSlot.Bumper]).extraFront=i*28;
                game.PreviewVehicle(draft,kit);
                var run=game.Highway;
                var target=game.Enemies[0];
                target.transform.position=run.Car+Vector2.up*(gap+target.Radius);
                int loss=i*run.CopySettings().impactDamage;
                int before=game.Health;
                game.Step(Dt,Vector2.zero,run.Pivot+Vector2.right*6,false,false);
                Check(run.Impacts==i && game.Health==Math.Max(0,before-loss),"bumper reach or impact loss");
            }
        }

        internal static void Verify(FarmMission game)
        {
            var data=VehicleCatalog.Load();
            var road=HighwaySettings.Load();
            int combinations=CheckParts(data,road);
            bool auto=game.autoAttack;
            try
            {
                game.Begin(Mode.Ready);
                game.OpenGarage();
                var kit=game.Garage.Preview.kit.Copy();
                for(int i=0;i<VehicleCatalog.Slots.Length;i++)
                {
                    game.Garage.Press(new Vector2(1224,101+48*i));
                    Check(game.Garage.Slot==i,"next arrow");
                    game.Garage.Press(new Vector2(844,101+48*i));
                    Check(game.Garage.Preview.kit.Matches(kit),"slot did not round trip");
                }
                game.Garage.Press(new Vector2(574,652));
                var preview=game.Garage.Preview;
                game.Garage.Press(new Vector2(853,668));
                Check(!game.InGarage && game.State==Mode.Ready,"equip without launching");
                game.PlayHighway();
                Check(game.Highway.Kit.Matches(preview.kit) && game.Health==preview.stats.health &&
                      game.Highway.Ammo==preview.stats.magazine,"launch equipped kit");
                var run=game.Highway;
                game.Step(Dt,Vector2.right,Vector2.right*9,true,false);
                float distance=run.Distance;
                game.OpenGarage();
                game.Garage.SelectPreset(0);
                game.Step(Dt,Vector2.up,Vector2.down,true,false);
                game.Garage.Press(new Vector2(1193,45));
                Check(!game.InGarage && run==game.Highway && run.Distance==distance && run.Shots==1 &&
                      run.Kit.Matches(preview.kit),"cancel or pause");
                game.OpenGarage();
                game.Garage.SelectPreset(data.presets.Length-1);
                var heavy=game.Garage.Preview;
                game.Garage.Press(new Vector2(1070,661));
                Check(!game.InGarage && game.Highway.Kit.Matches(heavy.kit) &&
                      game.Highway.Speed==heavy.stats.cruiseSpeed && game.Health==heavy.stats.health,"apply + drive");
                game.RetryHighway();
                Check(JsonUtility.ToJson(game.Highway.CopySettings())==JsonUtility.ToJson(heavy.stats),
                      "modifiers applied twice on retry");
                CheckBumper(game,data);
                // Exercise independently mounted barrels and an arbitrary draft,
                // then mutate the source to make sure the shot uses a snapshot.
                var draft=VehicleCatalog.Parse(JsonUtility.ToJson(data));
                var test=draft.presets[0];
                var f=draft.Frame(test.frame);
                f.turret=new Vector2(2,-13);
                var twin=Array.Find(draft.parts,p=>p.Fits(test.frame,VehicleSlot.Gun) && p.spacing>0);
                if(twin!=null)
                {
                    test.parts[(int)VehicleSlot.Gun]=twin.id;
                    var twinStats=draft.Assemble(test,road);
                    game.PreviewVehicle(draft,test);
                    run=game.Highway;
                    f.turret=Vector2.zero;
                    twin.spacing=0;
                    int shots=0;
                    for(int i=0;i<130 && shots<2;i++)
                    {
                        game.Step(Dt,Vector2.zero,run.Pivot+Vector2.right*10,true,false);
                        if(run.Shots==shots) continue;
                        shots++;
                        var dir=run.Aim;
                        var delta=(run.LastMuzzle-run.Pivot)/FarmMap.Px;
                        Check(Mathf.Abs(Vector2.Dot(dir,delta)-twinStats.barrel)<.01f &&
                              Mathf.Abs(Vector2.Dot(Vector2.Perpendicular(dir),delta)-
                              (shots==1?1:-1)*twinStats.halfSpacing)<.01f,"barrel origin");
                        Check(Mathf.Abs((run.Pivot-run.Car).magnitude/FarmMap.Px-twinStats.turret.magnitude)<.01f,
                              "turret socket");
                    }
                    Check(shots==2,"alternating fire");
                }
                game.Begin(Mode.Ready);
                game.OpenGarage();
                Check(game.Garage.Preview.kit.Matches(heavy.kit),"editor draft changed saved kit");
                game.Garage.SelectPreset(0);
                game.CloseGarage(true);
                game.OpenGarage();
                game.Begin(Mode.Practice);
                Check(!game.InGarage && !game.InHighway && game.player.gameObject.activeSelf,"garage cleanup");
                Debug.Log($"[PlayCheck] Garage | {combinations} loadouts, art, equip, launch, pause, cancel, " +
                          "restart, bumper collision, weapon origins, editor draft isolation & cleanup OK");
            }
            finally
            {
                game.Begin(Mode.Ready);
                game.autoAttack=auto;
            }
        }
    }
}
