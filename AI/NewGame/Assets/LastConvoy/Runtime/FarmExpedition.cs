using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastConvoy
{
    public sealed partial class FarmMission
    {
        public FarmLayout Layout { get; private set; }
        public FarmField Field { get; private set; }
        FarmAltar[] altars=Array.Empty<FarmAltar>();
        public IReadOnlyList<FarmAltar> Altars => altars;
        public int OpenedCaches { get; private set; }
        public bool MapOpen { get; private set; }
        public Vector2 ExitPoint => Layout?.Exit ?? FarmMap.Exit;
        public Vector2 HudPoint(Vector2 p) => FarmMap.ScreenPoint(p-(Vector2)lens.transform.position);
        internal Vector2 Objective => State==Mode.Exit ? ExitPoint : State==Mode.Collect ? chip : Boss.Position;
        internal bool CacheOpen(int i) => opened[i];
        internal int SelectedSize { get => Layout!=null ? activeSize : sizeOverride ?? FarmSettingsDefault.size; set => sizeOverride=value; }
        internal static readonly string[] Sizes={"小型","中型","大型"};
        int activeSize;
        int? sizeOverride;
        Vector2 chip;
        bool[] opened,discovered;
        FarmSettings defaults;
        FarmSettings FarmSettingsDefault => defaults ??= FarmSettings.Load();
        SpriteRenderer originalGround;
        FarmScenery scenery;

        public void PlayFarm()
        {
            defaults=FarmSettings.Load();
            if(sizeOverride.HasValue) defaults.size=sizeOverride.Value;
            StartFarm(defaults,defaults.RollSeed());
        }

        public void StartFarm(FarmSettings settings,int seed)
        {
            settings.Validate();
            var scale=settings.scales[settings.size];
            var map=FarmLayout.Generate(scale,seed,out var field);

            ResetRun(Mode.Hunt,true);
            Layout=map;
            Field=weapons.Field=field;
            activeSize=settings.size;
            weapons.ResetWeapons();
            player.position=map.Start;
            if(!originalGround) originalGround=GameObject.Find("Ground").GetComponent<SpriteRenderer>();
            originalGround.enabled=false;
            pickup.transform.position=map.Truck-Vector2.up*39*FarmMap.Px;
            pickup.sortingOrder=FarmMap.Order(map.Truck);
            art.SetExit(map.Exit);
            altars=new FarmAltar[map.Altars.Count];
            for(int i=0;i<altars.Length;i++)
                altars[i]=new FarmAltar(map.Altars[i],scale.altar,map.Stream(80+i),field,enemies,Spawn);
            scenery=new FarmScenery(transform,map,altars);
            opened=new bool[map.Caches.Count];
            discovered=new bool[map.Groups.Count];
            Boss=Spawn(3,map.Boss);
            Discover();
            FollowField();
            SyncLook();
            Tell(Sizes[settings.size]+"农场    /    击败工头，带回芯片    ·    M 地图");
        }

        void DisposeField() => scenery?.Dispose();

        void LeaveField()
        {
            defaults=null;
            MapOpen=false;
            OpenedCaches=0;
            if(Layout==null) return;
            altars=Array.Empty<FarmAltar>();
            Layout=null;
            Field=null;
            if(weapons) weapons.Field=null;
            DisposeField();
            scenery=null;
            if(originalGround) originalGround.enabled=true;
            if(lens) lens.transform.position=new Vector3(0,0,-10);
            if(pickup)
            {
                pickup.transform.position=FarmMap.At(134,408);
                pickup.sortingOrder=FarmMap.Order(FarmMap.At(134,382));
            }
            if(art!=null && player && pickup) art.SetExit(FarmMap.Exit);
        }

        void Discover()
        {
            // Positions and pack composition were fixed at generation, but only nearby
            // packs allocate animated prefabs. Never respawn one after clearing it.
            for(int i=0;i<discovered.Length;i++)
            {
                if(discovered[i] || (Layout.Groups[i]-Feet).sqrMagnitude>28*28) continue;
                discovered[i]=true;
                var pack=Layout.Packs[i];
                for(int j=0;j<pack.kinds.Length;j++) Spawn(pack.kinds[j],pack.feet[j]);
            }
        }

        void TickField(float dt)
        {
            foreach(var altar in altars)
                if(altar.ReleaseFallen()) Tell("尸潮祭坛已肃清    /    本局不再出怪");
            Discover();
            foreach(var altar in altars)
            {
                if(altar.SpawningFinished) continue;
                if(altar.Tick(dt,Feet)) Tell($"尸潮祭坛已激活    /    共 {altar.WaveLimit} 波");
                else if(altar.SpawningFinished && (altar.Center-Feet).sqrMagnitude<20*20)
                    Tell("最后一波已出现    /    清理祭坛剩余怪物");
            }
            scenery.UpdateAltars(Clock);
            if(State==Mode.Hunt && Boss.Alive && ((Boss.Position-Feet).sqrMagnitude<=256 || Boss.Health<Boss.MaxHealth))
            {
                State=Mode.Boss;
                Tell(Boss.Spec.label+"    /    躲开红色八角区");
            }
            if(!Boss.Alive && State!=Mode.Collect && State!=Mode.Exit) chip=Boss.Position;
            for(int i=0;i<opened.Length;i++)
            {
                var p=Layout.Caches[i];
                if(opened[i] || (Feet-p).sqrMagnitude>1.96f || !Field.Clear(Feet,p)) continue;
                opened[i]=true;
                OpenedCaches++;
                scenery.Open(i);
                int type=!weapons.Chain && (i%3==0 || Health==100) ? 1 : 0;
                Drop(p,type);
                Tell(type==1?"补给箱    /    连锁放电":"补给箱    /    急救箱");
            }
        }

        void FollowField()
        {
            // Keep the character and reload marker below the top UI when walking along the boundary.
            float x=Layout.Width*.5f-16.75f,y=Layout.Height*.5f-7.75f;
            lens.transform.position=new Vector3(Mathf.Clamp(Feet.x,-x,x),Mathf.Clamp(Feet.y+1.96f,-y,y+1.9f),-10);
            scenery.Occlude(Feet);
        }

        bool HandleMapKeys()
        {
            if(Layout==null || Dressing || Finished) return false;
            if(Key(KeyCode.M) || (MapOpen && Key(KeyCode.Escape)))
            {
                MapOpen=!MapOpen;
                weapons.CancelManualCharge();
                hudOwnsPress=true;
                return true;
            }
            return MapOpen;
        }
    }
}
