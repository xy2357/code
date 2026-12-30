using UnityEngine;
using static LastConvoy.FarmMap;

namespace LastConvoy
{
    public sealed partial class FarmMission
    {
        CircuitCatalog catalog;
        CircuitKit[] trialKits;
        int lastPreset,previousWeapon;
        bool holdingSecondary;
        public CircuitCombat Circuit { get; private set; }
        public CircuitDesk Panel { get; private set; }
        public bool CircuitRange => Circuit!=null && InRange;
        internal CircuitCatalog Modules => catalog??=CircuitCatalog.Load();
        static readonly Vector2[] circuitStands={
            At(992,379), At(515,287), At(565,385), At(658,385), At(751,385), At(565,484), At(658,484), At(751,484)
        };
        // Close wings are within one split bottle fan. The two distant targets
        // sit on the rifle's outer rays, beyond the acid radius.
        static readonly Vector2[] sequenceStands={
            At(992,379), At(565,286), At(565,385), At(658,385), At(751,385), At(565,484), At(861,329), At(861,441)
        };
        Vector2[] RangeStands => Circuit==null ? stands : Circuit.Build.kit.InLab?sequenceStands:circuitStands;
        internal CircuitKit Trial(int index)
        {
            trialKits??=new CircuitKit[Modules.presets.Length];
            return trialKits[index]?.Copy()??new CircuitKit(Modules,index);
        }
        public void SelectCircuit(int index) => StartCircuit(Trial(index));
        internal int NextExample(int index) => index>=CircuitKit.Lab && index+1<Modules.presets.Length ? index+1 : CircuitKit.Lab;
        public void StartCircuit(CircuitKit selected)
        {
            var next=selected.Copy();
            if(TacticalActive) DisableTactics();
            if(Circuit==null) previousWeapon=(int)rig.weapon;
            Panel=null;
            Begin(Mode.Practice);
            savedAuto=autoAttack;
            InRange=true;
            autoAttack=false;
            lastPreset=next.preset;
            trialKits??=new CircuitKit[Modules.presets.Length];
            trialKits[lastPreset]=next.Copy();
            player.position=At(next.weapon=="fire-axe"?505:342,385);
            aim=Vector2.right;
            var positions=next.InLab?sequenceStands:circuitStands;
            for(int i=enemies.Count;i<positions.Length;i++) Spawn(0,positions[i]);
            for(int i=0;i<enemies.Count;i++)
            {
                var e=enemies[i];
                var spec=JsonUtility.FromJson<EnemySpec>(JsonUtility.ToJson(e.Spec));
                spec.health=i==0?2200:i==1?1200:420;
                spec.label=i==0?"重甲靶":"训练靶";
                e.ResetActor(positions[i],true,340+i,spec);
            }
            Wear(5,ConvoyLibrary.Gear.WeaponIndex(next.weapon));
            weapons.ResetWeapons();
            Circuit=new CircuitCombat(this,new CircuitBuild(next)){ForceCrit=next.InLab && next.Template.testCrit};
            noticeEnds=0;
            SyncLook();
        }
        internal void OpenLoadout()
        {
            if(TacticalActive) OpenTactics();
            else OpenCircuitPanel();
        }
        public void OpenCircuitPanel()
        {
            if(InGarage || InHighway || Finished || Dressing || MapOpen || InTactics || TacticalActive) return;
            CancelSkillInput();
            weapons.CancelManualCharge();
            Panel=new CircuitDesk(this,Circuit?.Build.kit.Copy()??Trial(lastPreset),Field!=null);
        }
        public void CloseCircuitPanel(bool apply=false)
        {
            var editing=Panel;
            Panel=null;
            if(editing==null || !apply || editing.locked) return;
            StartCircuit(editing.draft);
        }
        internal void OpenRange()
        {
            if(TacticalActive) StartRange();
            else if(Circuit!=null) StartCircuit(Circuit.Build.kit);
            else SelectCircuit(lastPreset);
        }
        void ResetCircuit(bool expedition)
        {
            Panel=null;
            holdingSecondary=false;
            if(Circuit==null) return;
            var kit=Circuit.Build.kit;
            Circuit=null;
            Wear(5,expedition?ConvoyLibrary.Gear.WeaponIndex(kit.weapon):previousWeapon);
            if(expedition) Circuit=new CircuitCombat(this,new CircuitBuild(kit));
        }
        void CircuitControls(bool inside)
        {
            if(Circuit==null) return;
            int down=0,held=0;
            if(inside && Input.GetMouseButtonDown(1)) down|=2;
            if(inside && Input.GetMouseButton(1)) held|=2;
            if(inside && Key(KeyCode.Q)) down|=4;
            if(inside && Input.GetKey(KeyCode.Q)) held|=4;
            if(inside && Key(KeyCode.E)) down|=8;
            if(inside && Input.GetKey(KeyCode.E)) held|=8;
            if(held==0 && holdingSecondary && !inside) weapons.CancelManualCharge();
            holdingSecondary=held!=0;
            Circuit.Queue(held|down,down);
            if(Key(KeyCode.G)) Circuit.UseSerum();
            if(!InRange) return;
            if(Key(KeyCode.B)) TestIncoming();
            if(Key(KeyCode.Y)) Circuit.ForceCrit=!Circuit.ForceCrit;
        }
        public void TestIncoming(int damage=12)
        {
            if(!CircuitRange || Frozen || InTactics || Protected) return;
            Circuit.Incoming(Mathf.Clamp(damage,1,100),Boss.Position);
            invincible=.66f;
        }
        public void TrialSwap()
        {
            if(!CircuitRange) return;
            var original=Circuit.Build.kit.weapon;
            string next=rig.Equipped.id==original ? (original=="fire-axe"?"rifle":"fire-axe") : original;
            Wear(5,ConvoyLibrary.Gear.WeaponIndex(next));
            Tell("试换   "+rig.Equipped.label+"    ·    X 切回    /    I 查看芯片状态");
        }
    }
}
