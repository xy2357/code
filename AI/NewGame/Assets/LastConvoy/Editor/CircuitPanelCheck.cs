using System;
using UnityEditor;
using UnityEngine;

namespace LastConvoy.Editor
{
    // Only the command-line test opens this temporary event host. Unity's
    // EditorWindow.SendEvent supplies an IMGUI context without desktop input.
    internal sealed class CircuitPanelCheck : EditorWindow
    {
        FarmMission mission;
        int received;
        void OnGUI()
        {
            if(!mission) return;
            if(Event.current.type!=EventType.MouseDown && Event.current.type!=EventType.MouseUp) return;
            received++;
            mission.SendMessage("OnGUI");
        }
        void Pointer(EventType type,float x,float y)
        {
            var rect=mission.lens.pixelRect;
            var point=rect.position+new Vector2(x,y)*(rect.width/1280);
            int count=received;
            SendEvent(new Event{type=type,button=0,mousePosition=point});
            if(received==count) throw new InvalidOperationException("Missing panel event "+type);
        }
        void Click(float x,float y)
        {
            Pointer(EventType.MouseDown,x,y);
            Pointer(EventType.MouseUp,x,y);
        }
        void Append(ModuleId code,int slot)
        {
            var panel=mission.Panel;
            int index=panel.bag.IndexOf(panel.draft.Find(code,-1).id);
            for(int i=0;i<4 && index/12!=panel.page;i++) Click(748,410);
            int pageIndex=index%12;
            Pointer(EventType.MouseDown,95+pageIndex%4*186,460+pageIndex/4*66);
            Pointer(EventType.MouseUp,100+207*slot,260);
            if(panel.parts.Count<=slot || panel.draft.Get(panel.parts[slot]).Code!=code)
                throw new InvalidOperationException("Could not add "+code);
        }
        internal static void Verify(FarmMission game)
        {
            if(!Application.isBatchMode) return;
            var host=CreateInstance<CircuitPanelCheck>();
            try
            {
                host.position=new Rect(0,0,Mathf.Max(1280,Screen.width),Mathf.Max(720,Screen.height));
                host.ShowUtility();
                host.mission=game;
                game.StartCircuit(new CircuitKit(CircuitCatalog.Load(),4));
                host.Click(949,41);
                if(game.Panel?.arranging!=true) throw new InvalidOperationException("Open lab panel");
                var panel=game.Panel;
                host.Pointer(EventType.MouseDown,295,260);
                host.Pointer(EventType.MouseUp,509,260);
                if(panel.view.keys[0].extra!=0 || panel.view.gates[0].target.extra!=2)
                    throw new InvalidOperationException("Drag modifier through gate");
                host.Click(68,684);
                if(panel.view.keys[0].extra!=2) throw new InvalidOperationException("Undo drag");
                host.Click(298,257);
                host.Click(977,595);
                if(panel.view.keys[0].extra!=0) throw new InvalidOperationException("Shift selected modifier");
                // Construct an attack that does not exist in the sample table.
                host.Append(ModuleId.OnLand,4);
                host.Append(ModuleId.Shock,5);
                host.Click(1130,685);
                if(game.Panel!=null || game.Circuit.Build.gates[0].target.extra!=2)
                    throw new InvalidOperationException("Apply and test");
                var aim=game.Enemies[2].Position+Vector2.up*game.Enemies[2].Spec.aimHeight*FarmMap.Px;
                for(int i=0;i<150;i++) game.Step(1f/60,Vector2.zero,aim,i==0,false);
                var battle=game.Circuit;
                if(battle.BottleCount!=3 || battle.Shocks!=1 || battle.TriggerCount!=2 ||
                    battle.SpentEnergy!=24 || battle.LastLanding!=battle.LastOrigin)
                    throw new InvalidOperationException("Triple acid must carry a single shock");
                game.StartCircuit(new CircuitKit(CircuitCatalog.Load(),0));
                host.Click(949,41);
                host.Click(83,106);
                host.Click(1158,160);
                if(!game.Panel.arranging || !game.Panel.draft.Ordered(3) || game.Panel.view.keys[0].extra!=0)
                    throw new InvalidOperationException("Enable sequencing in a V3 preset");
                host.Click(1158,160);
                if(game.Panel.draft.Ordered(3) || game.Panel.view.keys[0].extra!=2 || game.Panel.view.gates.Count!=1)
                    throw new InvalidOperationException("Restore shared supports");
                game.StartCircuit(new CircuitKit(CircuitCatalog.Load(),4));
                Debug.Log("[PlayCheck] Sequence UI | open, drag, undo, shift, build 3 acid + shock, apply, restore V3 OK");
            }
            finally
            {
                host.mission=null;
                host.Close();
            }
        }
    }
}
