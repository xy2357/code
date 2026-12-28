using UnityEngine;

namespace LastConvoy
{
    // The standalone animation preview only loads the fixed training yard.
    // Keep the terrain contract available to the shared combat scripts there.
    public abstract class FarmField
    {
        public abstract Vector2 Move(Vector2 from, Vector2 delta, float radius);
        public abstract Vector2 Steer(Vector2 from, Vector2 target, float radius);
        public abstract bool Clear(Vector2 from, Vector2 to, float radius = 0);
        public abstract Vector2 Clip(Vector2 from, Vector2 to, float radius = 0);
    }

    public sealed partial class FarmMission
    {
        public Vector2 ExitPoint => FarmMap.Exit;
        public Vector2 HudPoint(Vector2 p) => FarmMap.ScreenPoint(p);
        public bool MapOpen => false;
        public bool InHighway => false;
        public bool InGarage => false;
        public bool InTactics => false;
        public bool TacticalActive => false;
        internal float TacticalSpeed => 1;
        internal int TacticalArmor => 0;
        internal float EvadeCooldown => 0;
        internal string EvadeName => "翻滚";
        void ResetTactics() { }
        void TacticalKill() { }
        void PrepareTactics(ref bool manual) { }
        void TickTactics(float dt,bool evade,bool fired) { }
        void SyncTacticalGun() { }
        void CancelSkillInput() { }
        bool TacticalMenuInput() => false;
        internal string TacticKey(int i) => "空格";
        void TacticalInputs(bool inside,ref bool manual,ref bool evade) { }
        void DisposeTactics() { }
        public void PlayHighway() { }
        void LeaveHighway() { }
        void DisposeHighway() { }
        void Drive(float dt,Vector2 move,Vector2 cursor,bool manual) { }
        bool HighwayInput(bool pressed,bool inside) => false;
        public void PlayFarm() => Begin(Mode.Hunt);
        bool HandleMapKeys() => false;
        void TickField(float dt) { }
        void FollowField() { }
        void LeaveField() { }
        void DisposeField() { }
    }

    internal sealed partial class FarmHud
    {
        void HighwayHud() { }
        void TacticalStrip() { }
        void ReadyActions()
        {
            Box(328,607,624,53,Ink);
            if (Button(332,611,224,45,"进入农场    ENTER",true,18)) game.PlayFarm();
            if (Button(563,611,183,45,"F3    动作训练",false,17)) game.StartTrial();
            if (Button(753,611,195,45,"F4    实弹靶场",false,17)) game.StartRange();
        }
        void MapSelector() { }
        void MapStatus() { }
        void DrawMap() { }
    }
}
