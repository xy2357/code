using UnityEngine;
using Mode=LastConvoy.FarmMission.Mode;

namespace LastConvoy
{
    internal sealed partial class FarmHud
    {
        void MapSelector()
        {
            Box(418,555,444,45,Ink);
            Label(434,555,109,45,"农场规模",16,Paper);
            for(int i=0;i<3;i++)
                if(Button(540+i*105,561,99,33,FarmMission.Sizes[i],i==game.SelectedSize))
                    game.SelectedSize=i;
        }

        Color TargetColor => game.State==Mode.Exit ? Mint : game.State==Mode.Collect ? Gold : Red;
        string ObjectiveText => game.State==Mode.Exit ? "返回皮卡撤离" :
            game.State==Mode.Collect ? "拾取中继芯片" : "击败"+game.Boss.Spec.label;

        void MapStatus()
        {
            var map=game.Layout;
            AltarLabels();
            Box(1015,18,246,75,Panel);
            Box(1256,18,5,75,Gold);
            Label(1029,23,112,25,FarmMission.Sizes[game.SelectedSize]+"农场   /   "+game.Kills+" 击杀",14,Gold);
            Right(1143,23,98,25,"补给  "+game.OpenedCaches+" / "+map.Caches.Count,14,Gray);
            Box(1030,56,9,9,TargetColor);
            Label(1049,46,142,30,ObjectiveText,16,Paper);
            Right(1187,46,54,30,"M 地图",14,Gold);
            Box(1029,79,212,3,Cell);
            Box(1029,79,212f*game.OpenedCaches/map.Caches.Count,3,Mint);

            var target=game.HudPoint(game.Objective);
            var center=new Vector2(640,360);
            var d=target-center;
            if(Mathf.Abs(d.x)>605 || Mathf.Abs(d.y)>300)
            {
                Vector2 pos=center+d/Mathf.Max(Mathf.Abs(d.x)/589,Mathf.Abs(d.y)/252);
                var old=GUI.matrix;
                GUI.matrix=old*Matrix4x4.TRS(pos,Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);
                Box(-16,-16,32,32,Ink);
                Center(-15,-18,32,33,">",24,TargetColor);
                GUI.matrix=old;
            }
            for(int i=0;i<map.Caches.Count;i++)
            {
                if(game.CacheOpen(i)) continue;
                var p=game.HudPoint(map.Caches[i]);
                if(p.x<20 || p.x>1260 || p.y<115 || p.y>640) continue;
                Box(p.x-23,p.y-52,46,20,Panel);
                Center(p.x-23,p.y-52,46,20,"补给",12,Gold);
            }
        }

        static readonly Color AltarColor=new Color32(224,159,255,255);
        void AltarLabels()
        {
            foreach(var altar in game.Altars)
            {
                var p=game.HudPoint(altar.Center);
                if(p.x<30 || p.x>1250 || p.y<24 || p.y>697) continue;
                float x=Mathf.Clamp(p.x-119,16,1026);
                // Move the tag below the ring near the top edge of the screen.
                float y=p.y-Mathf.Max(128,altar.Radius*32+42);
                if(y<98) y=p.y+altar.Radius*32+13;
                Color accent=altar.Completed ? Mint : altar.Active ? Red : Gold;
                Box(x,y,238,30,Panel);
                Box(x,y,4,30,accent);
                Label(x+13,y,79,30,"尸潮祭坛",15,altar.Active ? new Color32(255,122,82,255) : accent);
                string hint;
                if(altar.Completed) hint="已肃清";
                else if(altar.SpawningFinished) hint=$"最后一波    剩余 {altar.AliveCount} 只";
                else if(altar.Active)
                {
                    string countdown=altar.AliveCount>=altar.Limit ? "等待减员" :
                        altar.WarningCount>0 ? "即将出怪" : "下波 "+altar.NextWave.ToString("0.0")+" 秒";
                    hint=$"{altar.WavesSpawned}/{altar.WaveLimit} 波   {countdown}";
                }
                else if(altar.Progress>0)
                {
                    float seconds=(1-altar.Progress)*altar.HoldSeconds;
                    hint=(game.Feet-altar.Center).sqrMagnitude>altar.Radius*altar.Radius ?
                        "进度保留  "+Mathf.FloorToInt(altar.Progress*100)+"%" : "还需站圈  "+seconds.ToString("0.0")+" 秒";
                }
                else hint="站圈 "+altar.HoldSeconds.ToString("0.#")+" 秒引来尸潮";
                Right(x+88,y,139,30,hint,14,altar.Completed ? Mint : Paper);
                if(!altar.Completed && !altar.Active && altar.Progress>0) Box(x,y+29,238*altar.Progress,4,Mint);
            }
        }

        static void MapLine(Vector2 a,Vector2 b,float thickness,Color color)
        {
            var d=b-a;
            var old=GUI.matrix;
            GUI.matrix=old*Matrix4x4.TRS(a,Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);
            Box(-.5f,-thickness*.5f,d.magnitude+1,thickness,color);
            GUI.matrix=old;
        }

        static void Pin(Vector2 p,float radius,Color color)
        {
            Box(p.x-radius-2,p.y-radius-2,2*radius+4,2*radius+4,Ink);
            Box(p.x-radius,p.y-radius,radius*2,radius*2,color);
        }

        void DrawMap()
        {
            var m=game.Layout;
            float k=Mathf.Min(785/m.Width,481/m.Height);
            Vector2 At(Vector2 p) => new Vector2(525+k*p.x,366-k*p.y);
            Box(0,0,1280,720,new Color(.02f,.045f,.09f,.77f));
            Box(75,49,1130,620,Ink);
            Box(75,49,7,60,Gold);
            Label(104,55,540,45,"07    /    密苏里农场     ·     "+FarmMission.Sizes[game.SelectedSize],23,Paper);
            Right(720,59,452,35,"地图种子   "+m.Seed+"        M  关闭地图",16,Gray);
            Box(104,106,844,522,new Color32(23,34,49,255));
            float w=m.Width*k,h=m.Height*k;
            float left=525-w*.5f,top=366-h*.5f;
            Box(left,top,w,h,new Color32(55,80,69,255));
            Color grid=new Color32(77,99,88,255);
            for(int x=1;x<m.Width/36;x++) Box(left+x*k*36,top,1,h,grid);
            for(int y=1;y<m.Height/28;y++) Box(left,top+y*k*28,w,1,grid);
            for(int n=m.Roads.Count-1;n>=0;n--)
            {
                var road=m.Roads[n];
                for(int j=1;j<road.Length;j++)
                    MapLine(At(road[j-1]),At(road[j]),n==0?5:2,n==0?new Color32(219,171,84,255):new Color32(157,151,104,255));
            }
            foreach(var b in m.Blocks)
                if(b.width>2 || b.height>1)
                    Box(525+b.xMin*k,366-b.yMax*k,b.width*k,Mathf.Max(2,b.height*k),new Color32(22,44,49,255));
            for(int i=0;i<m.Caches.Count;i++)
                if(!game.CacheOpen(i)) Pin(At(m.Caches[i]),4,Gold);
            int completed=0;
            // Track only the remaining enemies of exhausted altars. Regular
            // farm packs and unstarted encounters stay undisclosed.
            foreach(var altar in game.Altars)
                if(altar.SpawningFinished)
                    foreach(var enemy in altar.Members)
                        if(enemy.Alive) Pin(At(enemy.Position),2,Red);
            foreach(var altar in game.Altars)
            {
                var p=At(altar.Center);
                var previous=GUI.matrix;
                GUI.matrix=previous*Matrix4x4.TRS(p,Quaternion.Euler(0,0,45),Vector3.one);
                Pin(Vector2.zero,6,altar.Completed ? Mint : AltarColor);
                if(!altar.Completed) Box(-3,-3,6,6,altar.Active ? Red : Ink);
                GUI.matrix=previous;
                if(altar.Completed) completed++;
            }
            Pin(At(m.Exit),6,Mint);
            Pin(At(game.Objective),7,TargetColor);
            Pin(At(game.Feet),6,Paper);
            var v=At(game.lens.transform.position);
            float dx=20*k,dy=11.25f*k;
            Box(v.x-dx,v.y-dy,2*dx,1,Paper); Box(v.x-dx,v.y+dy,2*dx,1,Paper);
            Box(v.x-dx,v.y-dy,1,2*dy,Paper); Box(v.x+dx,v.y-dy,1,2*dy,Paper);
            Label(975,123,188,32,"当前目标",15,Gold);
            Label(975,154,198,35,ObjectiveText,21,Paper);
            Box(975,208,190,2,Cell);
            void KeyRow(int row,Color color,string label)
            {
                Pin(new Vector2(985,247+44*row),5,color);
                Label(1006,231+44*row,170,32,label,16,Paper);
            }
            KeyRow(0,Paper,"当前位置");
            KeyRow(1,Mint,game.State==Mode.Exit?"撤离已开放":"接应皮卡");
            KeyRow(2,Gold,"补给箱   "+game.OpenedCaches+" / "+m.Caches.Count);
            if(game.State!=Mode.Exit) KeyRow(3,TargetColor,game.State==Mode.Collect?"中继芯片":game.Boss.Spec.label);
            if(game.Altars.Count>0)
            {
                var previous=GUI.matrix;
                GUI.matrix=previous*Matrix4x4.TRS(new Vector3(985,423,0),Quaternion.Euler(0,0,45),Vector3.one);
                Pin(Vector2.zero,6,AltarColor);
                Box(-3,-3,6,6,Ink);
                GUI.matrix=previous;
                Label(1006,407,176,32,"已肃清祭坛   "+completed+" / "+game.Altars.Count,15,AltarColor);
                Label(1006,436,180,21,"绿菱形为已肃清祭坛",13,Mint);
                Label(1006,457,180,21,"红点为清场剩余怪物",13,Gray);
            }
            Box(975,483,190,2,Cell);
            Label(975,501,194,33,"击杀    "+game.Kills,16,Gray);
            Label(975,539,194,33,"用时    "+Mathf.FloorToInt(game.Clock)+" 秒",16,Gray);
            Label(975,577,194,33,"查看地图时已暂停",15,Gold);
        }
    }
}
