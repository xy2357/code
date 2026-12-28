using UnityEngine;

namespace LastConvoy
{
    public sealed partial class FarmMission
    {
        public HighwayRun Highway { get; private set; }
        public bool InHighway => Highway!=null;
        internal Font InterfaceFont => hud.LabelFont;
        bool farmAuto;
        VehicleKit equipped;
        VehicleCatalog roadCatalog;
        public VehicleGarage Garage { get; private set; }
        public bool InGarage => Garage!=null;

        public void OpenGarage()
        {
            if(InGarage || Dressing || (State!=Mode.Ready && !InHighway)) return;
            var data=roadCatalog ?? VehicleCatalog.Load();
            var current=InHighway ? Highway.Kit : equipped;
            var kit=data.Compatible(current) ? current : data.presets[0];
            Garage=new VehicleGarage(this,data,kit,InHighway ? Highway.vehicle.basis : HighwaySettings.Load());
        }

        public void CloseGarage(bool apply=false,bool drive=false)
        {
            if(!InGarage) return;
            var session=Garage;
            Garage=null;
            session.Dispose();
            if(!apply) return;
            // Only store IDs that are installed in the actual project (the
            // live editor may be trying an unsaved part).
            if(VehicleCatalog.Load().Compatible(session.Preview.kit))
                equipped=session.Preview.kit.Copy();
            if(drive) Launch(session.Data,session.Preview);
            else if(InHighway) Begin(Mode.Ready);
        }

        public void RetryHighway()
        {
            if(InHighway) Launch(roadCatalog,Highway.vehicle);
        }

        public void PreviewVehicle(VehicleCatalog data,VehicleKit choice,HighwaySettings settings=null)
        {
            var copy=VehicleCatalog.Parse(JsonUtility.ToJson(data));
            Launch(copy,copy.Assemble(choice,settings ?? HighwaySettings.Load()));
        }

        public void PlayHighway() => StartHighway(HighwaySettings.Load());

        public void StartHighway(HighwaySettings settings)
        {
            var data=VehicleCatalog.Load();
            Launch(data,data.Assemble(data.Compatible(equipped)?equipped:data.presets[0],settings));
        }

        void Launch(VehicleCatalog data,VehicleBuild build)
        {
            ResetRun(Mode.Highway,true);
            roadCatalog=data;
            farmAuto=autoAttack;
            autoAttack=false;
            Health=build.stats.health;
            weapons.ResetWeapons();
            if(!originalGround) originalGround=GameObject.Find("Ground").GetComponent<SpriteRenderer>();
            lens.transform.position=new Vector3(0,0,-10);
            // The courier and car use different rigs but share the enemy and FX pools.
            art.Mark(0,0,0,Vector2.zero,false,false,0);
            originalGround.enabled=false;
            pickup.gameObject.SetActive(false);
            player.gameObject.SetActive(false);
            Highway=new HighwayRun(transform,build,weapons.Effects,enemies,Spawn);
            player.position=Highway.Car;
        }

        void DisposeHighway()
        {
            CloseGarage();
            roadCatalog=null;
            Highway?.Dispose();
            Highway=null;
        }

        void LeaveHighway()
        {
            if(!InHighway) { CloseGarage(); return; }
            DisposeHighway();
            autoAttack=farmAuto;
            originalGround.enabled=true;
            pickup.gameObject.SetActive(true);
            player.gameObject.SetActive(true);
            weapons.Effects.Clear();
        }

        void Drive(float dt,Vector2 move,Vector2 cursor,bool manual)
        {
            Manual=manual;
            CursorPoint=cursor;
            Highway.Step(dt,move,cursor,manual,autoAttack);
            player.position=Highway.Car;
            Clock=Highway.Elapsed;
            Kills=Highway.Kills;
            Health=Highway.Health;
            if(Health<=0) State=Mode.Lost;
            else if(Highway.Arrived) State=Mode.Won;
        }

        bool HighwayInput(bool pressed,bool inside)
        {
            if(InGarage)
            {
                if(Key(KeyCode.F6) || Key(KeyCode.Escape)) CloseGarage();
                else if(Key(KeyCode.Return) || Key(KeyCode.KeypadEnter) || Key(KeyCode.F5)) CloseGarage(true,true);
                else Garage.Input(inside);
                return true;
            }
            if(Key(KeyCode.F6) && !Dressing && (InHighway || State==Mode.Ready))
            {
                OpenGarage();
                return true;
            }
            if(Key(KeyCode.F5)) { PlayHighway(); return true; }
            if(!InHighway) return false;
            if(Finished)
            {
                if(Key(KeyCode.Return) || Key(KeyCode.KeypadEnter)) RetryHighway();
                return true;
            }
            if(Key(KeyCode.Escape) || Key(KeyCode.F)) Frozen=!Frozen;
            if(Key(KeyCode.H)) HideHud=!HideHud;
            if(Key(KeyCode.T)) Slow=!Slow;
            if(Key(KeyCode.Tab)) autoAttack=!autoAttack;
            if(Frozen) return true;
            if(Key(KeyCode.R)) Highway.Reload();
            Vector2 move=new Vector2(Held(KeyCode.D,KeyCode.RightArrow)-Held(KeyCode.A,KeyCode.LeftArrow),
                                     Held(KeyCode.W,KeyCode.UpArrow)-Held(KeyCode.S,KeyCode.DownArrow));
            Vector2 pointer=lens.ScreenToWorldPoint(Input.mousePosition);
            float dt=Mathf.Min(Time.deltaTime,.1f)*(Slow?.25f:1);
            int steps=Mathf.Max(1,Mathf.CeilToInt(dt*60));
            for(int i=0;i<steps;i++) Step(dt/steps,move,pointer,inside && pressed,false);
            return true;
        }
    }
}
