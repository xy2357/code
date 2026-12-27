#if CONVOY_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
using static LastConvoy.FarmMap;
using Mode = LastConvoy.FarmMission.Mode;

namespace LastConvoy
{
    // Built only by FarmBuild.Review. Drive the actual scene, wait for IMGUI
    // and read the Player framebuffer. No overlays or compositing are added.
    public sealed class FarmCapture : MonoBehaviour
    {
        FarmMission game;
        string folder;
        int initialWidth, initialHeight;
        bool movie, failed;
        int count;
        const float Dt = 1f/60;
        readonly WaitForEndOfFrame end = new WaitForEndOfFrame();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Attach()
        {
            Application.runInBackground = true;
            var farm = FindFirstObjectByType<FarmMission>();
            farm.Reviewing = true;
            farm.gameObject.AddComponent<FarmCapture>().game = farm;
        }

        void OnLog(string condition, string stack, LogType type)
        {
            if (type==LogType.Exception || type==LogType.Error || type==LogType.Assert) failed = true;
        }

        IEnumerator Start()
        {
            Application.logMessageReceived += OnLog;
            for (int i=0;i<12;i++) yield return null;
            initialWidth=Screen.width;
            initialHeight=Screen.height;
            movie = Array.IndexOf(Environment.GetCommandLineArgs(),"-stills") < 0;
            var args = Environment.GetCommandLineArgs();
            bool legacy=Array.IndexOf(args,"-legacy")>=0, actions=Array.IndexOf(args,"-actions")>=0;
            folder = Path.GetFullPath(Path.Combine(Application.dataPath, legacy || actions ?
                "../../../Logs/ActionCapture" : "../../../Logs/RoundCapture",
                Screen.width+"x"+Screen.height));
            Directory.CreateDirectory(folder);
            Debug.Log($"[Capture] {folder} / {game.lens.pixelRect} / {SystemInfo.graphicsDeviceName}");
            var sequence = legacy ? Take() : actions ? ActionTake() : RoundTake();
            while (!failed)
            {
                try { if (!sequence.MoveNext()) break; }
                catch (Exception ex) { Debug.LogException(ex); failed=true; break; }
                yield return sequence.Current;
            }
            if (Screen.width!=initialWidth || Screen.height!=initialHeight)
            {
                Screen.SetResolution(initialWidth,initialHeight,FullScreenMode.Windowed);
                for (int i=0;i<6;i++) yield return null;
            }
            Debug.Log($"[Capture] {(failed ? "FAIL" : "PASS")} / {count} video frames");
            Application.Quit(failed ? 1 : 0);
        }

        void OnDestroy() => Application.logMessageReceived -= OnLog;

        void CheckViewport()
        {
            Camera lens=game.lens;
            Rect r=lens.pixelRect;
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            if (Mathf.Abs(r.width-1280*scale)>1 || Mathf.Abs(r.height-720*scale)>1 ||
                Vector2.Distance(r.center,new Vector2(Screen.width*.5f,Screen.height*.5f))>1)
                throw new Exception("Unexpected playfield " + r);
            foreach (var pt in new [] { Vector2.zero, game.Feet, Exit, At(1100,150) })
            {
                Vector2 pixel=r.center+pt*(32*scale);
                if (Vector2.Distance(lens.ScreenToWorldPoint(pixel),pt)*32>.05f ||
                    Vector2.Distance(lens.WorldToScreenPoint(pt),pixel)>.05f)
                    throw new Exception("Cursor/aim alignment at " + pt);
            }
            Debug.Log($"[Capture] {Screen.width}x{Screen.height} {r} / cursor mapping OK");
        }

        // A misplaced rotated sprite can leave the center of its cell empty
        // even when every object and atlas reference is valid.
        void CheckIcons(Texture2D tex)
        {
            Rect r=game.lens.pixelRect;
            float scale=r.width/1280f;
            for (int row=0;row<6;row++)
            for (int col=0;col<(row==5?8:4);col++)
            {
                float lo=1,hi=0;
                for (int x=0;x<44;x+=2)
                for (int y=0;y<44;y+=2)
                {
                    var color=tex.GetPixel((int)(r.x+((row==5?766+55*col:775+72*col)+x)*scale),
                        (int)(r.yMax-((row==5?580:132+89*row)+y)*scale));
                    lo=Mathf.Min(lo,color.maxColorComponent);
                    hi=Mathf.Max(hi,color.maxColorComponent);
                }
                if (hi-lo<.14f) throw new Exception($"Missing icon at row {row}, column {col}");
            }
            Debug.Log($"[Capture] {tex.width}x{tex.height} / 28 wardrobe icons OK");
        }

        void Save(string label=null, int repeat=1)
        {
            int w=Screen.width, h=Screen.height;
            var tex = new Texture2D(w,h,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,w,h),0,0,false);
            tex.Apply(false,false);
            if (tex.GetPixel(w/2,h/2).maxColorComponent<.03f &&
                tex.GetPixel(w/3,h/3).maxColorComponent<.03f &&
                tex.GetPixel(w/4,h/4).maxColorComponent<.03f)
                throw new Exception("Empty framebuffer at frame " + Time.frameCount);
            if (label!=null) File.WriteAllBytes(Path.Combine(folder,label+".png"),tex.EncodeToPNG());
            if (game.Dressing) CheckIcons(tex);
            if (movie && repeat>0)
            {
                var bytes = tex.EncodeToJPG(96);
                for (int i=0;i<repeat;i++) File.WriteAllBytes(Path.Combine(folder,(count++).ToString("D4")+".jpg"),bytes);
            }
            Destroy(tex);
        }

        // Record the full framebuffer at 60 Hz. Hold selected moments to show
        // individual projectiles leaving the barrel and crossing the lane.
        IEnumerator RoundTake()
        {
            var m=game;
            yield return end;
            CheckViewport();
            Save("Lobby",0);
            foreach(int selection in new[]{0,1,2,3})
            {
                m.StartRange();
                m.autoAttack=true;
                m.RangeGun(selection);
                int ticks=selection==3 ? 78 : 161;
                string label=new[]{"Pistols","Rifle","Buckshot","Beam"}[selection];
                int hp=m.Boss.Health;
                for(int i=0;i<ticks;i++)
                {
                    m.Step(Dt,Vector2.zero,m.Boss.Position+Vector2.up*(30*Px),false,false);
                    if(selection!=3 && i==14 && (hp!=m.Boss.Health || m.weapons.BulletsInFlight<1))
                        throw new Exception("No flight time / "+label);
                    yield return end;
                    int key=selection==0?49:selection==1?41:selection==2?45:5;
                    Save(i==key?label:i==key+9?label+"Next":null,
                         i>=23 && i<56 && selection!=3 ? 3 : 1);
                }
                if(m.Boss.Health>=hp) throw new Exception("No impact / "+label);
            }
            m.RangeGun(0);
            m.Begin(Mode.Hunt);
            m.autoAttack=true;
            for(int i=0;i<161;i++)
            {
                m.Step(Dt,i<85?Vector2.right:Vector2.down,Vector2.zero,false,i==73);
                yield return end;
                Save(i==60?"Hunt":i==82?"Dodge":null);
            }
            m.StartRange();
            m.autoAttack=true;
            m.RangeGun(2);
            for(int i=0;i<44;i++) m.Step(Dt,Vector2.zero,Vector2.right,false,false);
            foreach(var size in new[]{new Vector2Int(1600,1000),new Vector2Int(1680,720),new Vector2Int(1920,1080)})
            {
                Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);
                for(int j=0;j<10;j++) yield return null;
                yield return end;
                CheckViewport();
                Save($"Range-{Screen.width}x{Screen.height}",0);
            }
        }

        // Capture selected full-speed and slow-motion sections for a readable
        // review of split targets, weapon sockets, axe contact and recovery.
        IEnumerator ActionTake()
        {
            var m=game;
            var gear=ConvoyLibrary.Gear;
            int dual=gear.WeaponIndex("twins"), axe=gear.WeaponIndex("fire-axe");
            if(m.State!=Mode.Ready || m.Enemies.Count!=21) throw new Exception("Initial scene");
            yield return end;
            CheckViewport();
            Save("Lobby",27);
            m.StartTrial();
            m.Step(Dt,Vector2.zero,m.Feet+Vector2.right*4,false,false);
            m.SetDressing(true);
            yield return end;
            Save("GunsKit",27);
            m.SetDressing(false);
            m.autoAttack=true;
            for(int i=0;i<88;i++)
            {
                m.Step(Dt,i<42?Vector2.down:Vector2.left,Vector2.zero,false,false);
                if(i%2==0 || i==7)
                {
                    yield return end;
                    Save(i==7?"Dual":i==18?"Split":null,2);
                }
            }
            m.Begin(Mode.Hunt);
            m.Inspect(true);
            for(int i=0;i<148;i++)
            {
                var cursor=m.Feet+Vector2.up*(17*Px)+Vector2.right*(i<54?9:-9);
                m.Step(Dt,Vector2.right,cursor,true,false);
                if(i%2==0) { yield return end; Save(i==76?"Backshot":null); }
            }

            m.Wear(-1,1);
            m.Wear(5,axe);
            m.StartTrial();
            m.Step(Dt,Vector2.zero,m.Feet+Vector2.right*6,false,false);
            m.SetDressing(true);
            yield return end;
            Save("AxeKit",30);
            m.SetDressing(false);
            int hp=m.Boss.Health;
            for(int i=0;i<42;i++)
            {
                m.Step(Dt,Vector2.zero,m.Feet+Vector2.right*4,i<5,false);
                yield return end;
                Save(i==14?"Chop":null);
            }
            if(m.Boss.Health>=hp) throw new Exception("No quick chop");
            hp=m.Boss.Health;
            for(int i=0;i<118;i++)
            {
                m.Step(Dt,Vector2.zero,m.Feet+Vector2.right*5,i<62,false);
                if(i<62 && i%2==1) continue;
                yield return end;
                Save(i==52?"Charge":i==76?"Impact":i==72?"Sweep":null);
            }
            if(m.Boss.Health>=hp) throw new Exception("No heavy chop");
            m.Wear(-1,2);
            m.StartTrial();
            for(int i=0;i<124;i++)
            {
                var move=i<65?Vector2.left:Vector2.right;
                m.Step(Dt,move,m.Feet+Vector2.right*4,i<38,i==29);
                if(i%2==0 || m.Rolling)
                {
                    yield return end;
                    Save(i==36?"RollStart":i==41?"Roll":i==46?"RollLand":null,m.Rolling?2:1);
                }
            }
            m.Wear(-1,3);
            m.Wear(5,dual);
            m.Begin(Mode.Hunt);
            m.autoAttack=true;
            m.Inspect(true);
            for(int i=0;i<218;i++)
            {
                Vector2 move=i<95?Vector2.right:Vector2.down;
                m.Step(Dt,move,At(1080,430),false,i==39 || i==158);
                if(i%2==0)
                {
                    yield return end;
                    Save(i==50?"GunsRoll":i==176?"Wolf":null);
                }
            }
            m.Wear(-1,0);
            m.Begin(Mode.Ready);
            m.Wear(5,axe);
            foreach(var size in new [] { new Vector2Int(1600,1000), new Vector2Int(1680,720), new Vector2Int(1920,1080) })
            {
                Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);
                for (int j=0;j<10;j++) yield return null;
                yield return end;
                CheckViewport();
                Save($"Farm-{Screen.width}x{Screen.height}",0);
                m.SetDressing(true);
                yield return end;
                Save($"Wardrobe-{Screen.width}x{Screen.height}",0);
                m.SetDressing(false);
            }
        }

        IEnumerator Take()
        {
            var m=game;
            if (m.State!=Mode.Ready || m.Enemies.Count!=21 || !m.rig.enabled) throw new Exception("Startup");
            yield return end;
            CheckViewport();
            Save("Farm",32);
            m.ConsumeHudPress();
            m.Begin(Mode.Hunt);
            if (m.AttackButton(true) || m.AttackButton(true) || m.AttackButton(false) || !m.AttackButton(true))
                throw new Exception("HUD press leaked into attack");
            m.Wear(5,0);
            for(int i=0;i<140;i++)
            {
                var target=m.Feet+Vector2.up*(17*Px)+Vector2.right*(i<45?9:-10);
                m.Step(Dt,Vector2.right,target,true,false);
                if (i==108 || movie && i%2==0) { yield return end; Save(i==108?"Turn":null); }
            }
            m.SetDressing(true);
            for(int j=0;j<4;j++)
            {
                m.Wear(-1,j);
                m.Wear(5,j);
                yield return end;
                Save("Outfit"+j,22);
            }
            m.Wear(0,2);
            m.Wear(1,1);
            m.Wear(3,4);
            m.Wear(4,0);
            m.Wear(5,4);
            yield return end;
            Save("Mix",24);
            m.SetDressing(false);
            m.Wear(-1,0);
            m.Begin(Mode.Hunt);
            for(int i=0;i<156;i++)
            {
                var target=i<42?At(940,380):i<81?At(756,352):i<124?At(611,283):At(363,266);
                m.Step(Dt,i<60?Vector2.left:Vector2.up,target,true,false);
                if (i==56 || movie && i%2==0) { yield return end; Save(i==56?"Sweeper":null); }
            }
            m.Wear(5,5);
            m.Begin(Mode.Practice);
            m.Boss.ResetActor(m.Feet+Vector2.right*1.5f,true,17);
            int hits=0;
            for(int i=0;i<127;i++)
            {
                int before=m.Boss.Health;
                m.Step(Dt,Vector2.zero,m.Feet+Vector2.right*5,true,false);
                if(m.Boss.Health<before) hits++;
                if (movie || i==90) { yield return end; Save(i==90?"Bat":null); }
            }
            if (hits!=3) throw new Exception("Expected three contacts");
            m.Wear(5,4);
            m.Begin(Mode.Hunt);
            m.autoAttack=true;
            bool seen=false;
            for(int i=0;i<1430 && !m.Finished;i++)
            {
                var move=i>=1030 && i<1086?Vector2.left:Vector2.zero;
                bool windup=m.State==Mode.Boss && m.Boss.Attacking;
                if(windup && m.Boss.visual.Seconds<.8f) move=Vector2.left;
                m.Step(Dt,move,windup?m.Boss.Position:Vector2.zero,windup,false);
                bool key=windup && m.Boss.visual.Seconds>.79f && !seen;
                if(key || movie && i>=1230 && i%2==0)
                {
                    yield return end;
                    Save(key?"Foreman":null);
                    seen |= key;
                }
            }
            if(!seen) throw new Exception("Missing foreman windup");
            m.Begin(Mode.Hunt);
            Vector2 chip = Vector2.zero;
            var previous = m.State;
            for(int i=0;i<3600 && !m.Finished;i++)
            {
                Vector2 d = m.State==Mode.Exit ? Exit-m.Feet : m.State==Mode.Collect ? chip-m.Feet : Vector2.zero;
                m.Step(Dt,d.normalized,Vector2.zero,false,false);
                string label=null;
                if (previous!=m.State)
                {
                    Debug.Log($"[Capture] {m.State} at {m.Clock:F2}s / kills {m.Kills} / HP {m.Health}");
                    if(m.State==Mode.Collect) { chip=m.Boss.Position; label="Chip"; }
                    if(m.State==Mode.Exit) label="Exit";
                    if(m.Finished) label="Result";
                    previous=m.State;
                }
                if(label!=null || movie && i>=1350 && i%2==0)
                {
                    yield return end;
                    Save(label,m.Finished?38:1);
                }
            }
            if(m.State!=Mode.Won) throw new Exception("Extraction failed");
            m.Begin(Mode.Ready);
            foreach(var size in new [] { new Vector2Int(1600,1000), new Vector2Int(1680,720), new Vector2Int(1920,1080) })
            {
                Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);
                for (int j=0;j<10;j++) yield return null;
                yield return end;
                CheckViewport();
                Save($"Farm-{Screen.width}x{Screen.height}",0);
                m.SetDressing(true);
                yield return end;
                Save($"Wardrobe-{Screen.width}x{Screen.height}",0);
                m.SetDressing(false);
            }
        }
    }
}
#endif
