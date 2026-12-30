using UnityEngine;

namespace LastConvoy
{
    internal sealed partial class FarmHud
    {
        void CircuitBar()
        {
            var kit=game.Circuit.Build.kit;
            Box(288,18,740,53,Ink);
            for(int i=0;i<4;i++)
            {
                if(TabButton(295+119*i,25,114,(i+1)+"  "+kit.catalog.presets[i].title,kit.preset==i))
                { game.SelectCircuit(i); return; }
            }
            if(TabButton(771,25,127,"F8  编排试验",kit.InLab)) { game.SelectCircuit(CircuitKit.Lab); return; }
            if(TabButton(903,25,118,kit.InLab?"I   改编排":"I   战术配装",false)) game.OpenCircuitPanel();
            Box(288,74,740,32,Panel);
            Center(296,74,724,31,game.Circuit.Build.weapon.id!=kit.weapon?
                "已临时换枪    ·    X 切回预设武器    /    I 查看停用芯片":
                kit.InLab?(kit.edited?"自定义":kit.Template.title)+"    /    "+game.Circuit.Build.Preview(3)+"    ·    N  下一组":kit.Template.hint,15,Paper);
            if(kit.InLab)
            {
                int count=kit.catalog.presets.Length-CircuitKit.Lab;
                int width=728/count;
                Box(288,107,740,40,Ink);
                for(int i=0;i<count;i++)
                {
                    int index=i+CircuitKit.Lab;
                    if(Button(294+width*i,111,width-4,30,kit.catalog.presets[index].title,index==kit.preset,14))
                    { game.SelectCircuit(index); return; }
                }
            }
        }
        void CircuitHud(CircuitCombat battle)
        {
            var b=battle.Build;
            var set=b.kit;
            if(!game.Inspecting)
            {
                Box(19,96,255,70,Panel);
                Box(19,96,5,70,Sky);
                Label(31,98,133,24,"战术能量    "+Mathf.FloorToInt(battle.Energy)+" / "+battle.Capacity,14,Sky);
                Right(162,98,100,24,"保留 "+b.Reserved,13,Gray);
                Box(31,123,230,6,Cell);
                Box(31,123,2.3f*b.Reserved,6,Iris);
                Box(31+2.3f*b.Reserved,123,2.3f*battle.Energy,6,Sky);
                Label(31,132,150,30,b.Spent+" / "+b.Supply+" W"+(b.Demand>b.Supply?"  超载":""),14,b.Demand>b.Supply?Amber:Mint);
                Right(146,132,115,30,"盾 "+(int)battle.Shield+"   骨甲 "+battle.Bone,13,Paper);
            }
            if(game.CircuitRange)
            {
                if(!game.Inspecting)
                {
                    Box(1044,86,217,108,Panel);
                    Right(1055,90,191,26,battle.TotalDamage+"  总伤害     "+battle.TriggerCount+"  触发",14,Paper);
                    string stat=set.preset switch {
                        0 => "暴击 "+battle.CriticalHits+"    酸瓶 "+battle.BottleCount,
                        1 => "电弧命中 "+battle.ArcHits+"    伴飞 "+battle.DroneShots,
                        2 => "血刃 "+battle.Paid+"    震地 "+battle.Shocks,
                        _ => "投瓶 "+battle.BottleCount+"    震地 "+battle.Shocks
                    };
                    Right(1055,116,191,24,stat,14,Mint);
                    Right(1055,142,191,22,"B   模拟受击     X   试换武器",13,Gray);
                    Right(1055,165,191,22,battle.ForceCrit?"Y   必暴测试已开启":"Y   必暴测试    /    正常暴击 "+Mathf.RoundToInt(b.Crit*100)+"%",13,battle.ForceCrit?Gold:Gray);
                    if(set.InLab)
                    {
                        Box(1044,198,217,60,Panel);
                        Right(1055,202,191,24,"末轮弹数 "+battle.LastRounds+"    第三段 "+battle.NestedCount,14,Sky);
                        Right(1055,226,191,25,"电弧命中 "+battle.ArcHits+"    耗能 "+battle.SpentEnergy,14,Paper);
                    }
                }
                foreach(var foe in game.Enemies)
                {
                    if(!foe.Alive) continue;
                    var p=game.HudPoint(foe.Position);
                    if(foe==game.Boss)
                    {
                        Box(p.x-42,p.y-84,84,4,Ink);
                        Box(p.x-41,p.y-83,.82f*battle.Toughness,2,Gold);
                        continue;
                    }
                    Box(p.x-23,p.y-64,46,5,Ink);
                    Box(p.x-22,p.y-63,44f*foe.Health/foe.MaxHealth,3,Mint);
                }
            }
            Box(278,648,763,54,Panel);
            for(int i=0;i<5;i++)
            {
                int x=285+151*i;
                var skill=b.keys[i];
                bool fallback=i==0 || i==4;
                float cd=i==4?game.Cooldown:battle.Cooldown(skill);
                if(skill!=null) Swatch(skill.plug,x+4,657,33);
                Label(x+41,650,104,20,TacticalDesk.Keys[i]+(cd>0?"    "+cd.ToString("0.0")+"s":
                    skill?.energy>0?"    "+skill.energy+" 能量":""),13,cd>0?Gray:Gold);
                Label(x+41,668,105,27,skill?.Name??(i==0?"普通攻击":i==4?"翻滚":"空位"),15,skill!=null || fallback?Paper:Gray);
                Box(x+3,695,142*(cd<=0?1:Mathf.Clamp01(1-cd/Mathf.Max(.1f,skill?.cd??1.4f))),3,
                    skill!=null || fallback?cd>0?Gold:Mint:Cell);
            }
            int offset=285;
            foreach(var gate in b.gates)
            {
                var cd=battle.Cooldown(gate);
                Box(offset,614,224,30,Panel);
                Center(offset,614,224,30,gate.Name+" → "+gate.target.Name+"   "+(cd>0?cd.ToString("0.0")+" 秒":"就绪"),13,cd>0?Gray:Iris);
                offset+=229;
                if(offset>815) break;
            }
            if(battle.FeedbackLife>0)
            {
                Box(461,567,358,34,Panel);
                Center(461,567,358,34,battle.Feedback,16,battle.FeedbackColor);
            }
            Box(1048,648,213,54,Panel);
            Center(1048,650,213,25,"G  急救 "+battle.Doses+"/3     I  配装",14,Paper);
            Center(1048,673,213,23,game.autoAttack?"Tab  自动攻击    R  装填":"Tab  手动攻击    R  装填",13,Gray);
        }
    }
}
