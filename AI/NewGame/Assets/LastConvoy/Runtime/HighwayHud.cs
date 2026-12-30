using UnityEngine;
using Mode=LastConvoy.FarmMission.Mode;

namespace LastConvoy
{
    internal sealed partial class FarmHud
    {
        void ReadyActions()
        {
            Box(66,607,1148,53,Ink);
            if(Button(70,611,168,45,"进入农场    ENTER",true,17)) game.PlayFarm();
            if(Button(245,611,140,45,"F5   公路战",false,17)) game.PlayHighway();
            if(Button(392,611,153,45,"F6   车辆改装",false,17)) game.OpenGarage();
            if(Button(552,611,153,45,"F7   战术配装",game.TacticalActive,17)) game.OpenLoadout();
            if(Button(712,611,153,45,"F3   动作训练",false,17)) game.StartTrial();
            if(Button(872,611,153,45,"F4   流派靶场",false,17)) game.OpenRange();
            if(Button(1032,611,178,45,"F8   技能编排",false,17)) game.SelectCircuit(CircuitKit.Lab);
        }

        void HighwayHud()
        {
            var run=game.Highway;
            if(game.Finished)
            {
                bool won=game.State==Mode.Won;
                Box(0,0,1280,720,new Color(.03f,.04f,.09f,.53f));
                Box(397,219,486,246,Panel);
                Box(397,219,486,5,won?Gold:Red);
                Center(397,239,486,54,won?"抵达安全区":"车辆损毁",34,won?Gold:Red);
                Center(405,306,470,30,$"行驶  {run.Distance:0} m     用时  {run.Elapsed:0.0} 秒     耐久  {run.Health}",18,Paper);
                Center(405,343,470,25,$"机枪击杀  {run.Kills}     碰撞  {run.Impacts}     耗弹  {run.Shots}",16,Gray);
                if(Button(421,393,214,49,"ENTER    重新出发",true)) game.RetryHighway();
                if(Button(645,393,214,49,"F1    返回开场")) game.Begin(Mode.Ready);
                return;
            }
            if(game.HideHud) return;
            if(run.Hurt>0)
            {
                var red=Red;
                red.a=run.Hurt*.4f;
                Box(0,0,1280,6,red); Box(0,714,1280,6,red);
                Box(0,6,6,708,red); Box(1274,6,6,708,red);
            }

            var spec=run.Spec;
            float hp=(float)run.Health/spec.health;
            Box(18,18,220,85,Panel);
            Box(18,18,6,85,hp>.3f?Gold:Red);
            Label(37,24,99,25,run.vehicle.chassis,16,Gold);
            Right(136,22,88,28,$"{run.Speed*3.6f:0} km/h",17,Paper);
            Label(37,52,88,24,"车身耐久",15,Gray);
            Right(101,50,123,26,run.Health+" / "+spec.health,17,Paper);
            Box(37,82,187,8,Cell);
            Box(37,82,187*hp,8,hp>.3f?Mint:Red);

            Box(488,18,304,51,Panel);
            Label(504,22,85,35,spec.distance>0?"公路突围":"无尽公路",17,Gold);
            Right(590,22,186,35,spec.distance>0?$"{Mathf.FloorToInt(run.Distance)} / {spec.distance:0.#} m":$"{run.Distance:0} m",18,Paper);
            if(spec.distance>0) Box(488,64,304*run.Distance/spec.distance,5,Gold);

            Box(1042,18,220,85,Panel);
            Label(1056,24,100,26,run.vehicle.gunName,16,Gold);
            Right(1145,23,103,27,"击杀  "+run.Kills,16,Paper);
            Label(1056,51,106,24,run.Reloading?"换弹中":game.autoAttack?"自动追踪":"手动射击",15,Gray);
            Right(1144,50,104,26,run.Ammo+" / "+spec.magazine,17,Paper);
            Box(1056,82,192,8,Cell);
            Box(1056,82,192*(run.Reloading?run.ReloadProgress:(float)run.Ammo/spec.magazine),8,Gold);
            if(run.Reloading)
            {
                var p=game.HudPoint(run.Car);
                Box(p.x-54,p.y-121,108,24,Panel);
                Center(p.x-54,p.y-121,108,20,$"换弹  {(1-run.ReloadProgress)*spec.reloadSeconds:0.0} s",13,Paper);
                Box(p.x-54,p.y-101,108*run.ReloadProgress,4,Gold);
            }
            if(game.Slow || game.Frozen)
            {
                Box(488,78,304,33,Panel);
                Center(488,78,304,33,game.Frozen?"已暂停     F  继续":"慢放  0.25 ×     T  恢复",16,Paper);
            }
            Box(190,665,900,37,Panel);
            Center(194,665,892,37,"A / D  变道    W / S  加减速    鼠标瞄准    左键  扫射    R  换弹    TAB  自动    F6  改装    F  暂停    F1  返回",15,Paper);

            Vector2 q=game.HudPoint(run.Sight);
            if(q.x<0 || q.x>1280 || q.y<0 || q.y>720) return;
            Color color=run.Tracking?Mint:Gold;
            for(int side=-1;side<=1;side+=2)
            {
                Box(q.x+side*10-5,q.y-2,10,4,Ink);
                Box(q.x-2,q.y+side*10-5,4,10,Ink);
                Box(q.x+side*10-4,q.y-1,8,2,color);
                Box(q.x-1,q.y+side*10-4,2,8,color);
            }
            Box(q.x-1,q.y-1,2,2,color);
        }
    }
}
