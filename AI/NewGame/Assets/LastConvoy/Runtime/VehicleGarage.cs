using System;
using UnityEngine;

namespace LastConvoy
{
    // A fitting session is a draft. Only the Apply / Drive actions commit it.
    public sealed class VehicleGarage : IDisposable
    {
        readonly FarmMission game;
        readonly HighwaySettings basis;
        readonly GarageView view;
        readonly VehicleKit original;
        public VehicleCatalog Data { get; }
        public VehicleBuild Preview { get; private set; }
        public int Slot { get; private set; }
        public int Preset { get; private set; }
        public string KitName => Preset<0 ? "自定义" : Data.presets[Preset].label;
        public int ChoiceIndex { get; private set; }
        public int Choices { get; private set; }
        float angle=12;
        bool turning;
        Vector2 last;
        int hover=-1;

        internal VehicleGarage(FarmMission mission,VehicleCatalog data,VehicleKit current,HighwaySettings settings)
        {
            game=mission;
            Data=data;
            basis=settings.Copy();
            original=current.Copy();
            view=new GarageView(game.lens,game.InterfaceFont);
            Fit(current);
        }

        void Fit(VehicleKit kit)
        {
            Preview=Data.Assemble(kit,basis);
            Preset=Array.FindIndex(Data.presets,p=>p.id==Preview.kit.id);
            view.Assemble(Preview,angle);
            Refresh();
        }

        void Refresh()
        {
            Choices=0;
            foreach(var p in Data.parts)
                if(p.Fits(Preview.kit.frame,(VehicleSlot)Slot))
                {
                    if(p.id==Preview.kit.parts[Slot]) ChoiceIndex=Choices;
                    Choices++;
                }
            view.Paint(this,game.InHighway,hover);
        }

        public void SelectPreset(int index)
        {
            if(index<0 || index>=Data.presets.Length) throw new ArgumentOutOfRangeException(nameof(index));
            Fit(Data.presets[index]);
        }

        public void Cycle(int slot,int step)
        {
            if(slot<0 || slot>=VehicleCatalog.Slots.Length) throw new ArgumentOutOfRangeException(nameof(slot));
            Slot=slot;
            var kit=Preview.kit.Copy();
            int n=Data.parts.Length;
            int start=Array.FindIndex(Data.parts,p=>p.id==kit.parts[slot]);
            for(int i=1;i<=n;i++)
            {
                var next=Data.parts[(start+n+i*Math.Sign(step))%n];
                if(!next.Fits(kit.frame,(VehicleSlot)slot)) continue;
                kit.parts[slot]=next.id;
                Fit(kit);
                return;
            }
        }

        void ChangePreset(int step)
        {
            int n=Data.presets.Length;
            SelectPreset(Preset<0 ? (step>0?0:n-1) : (Preset+step+n)%n);
        }

        public void Turn(float degrees)
        {
            angle=Mathf.Repeat(angle+degrees,360);
            view.Rotate(angle);
        }

        internal void Input(bool inside)
        {
            if(UnityEngine.Input.GetKeyDown(KeyCode.R)) Fit(original);
            if(UnityEngine.Input.GetKeyDown(KeyCode.UpArrow) || UnityEngine.Input.GetKeyDown(KeyCode.W))
            { Slot=(Slot+VehicleCatalog.Slots.Length-1)%VehicleCatalog.Slots.Length; Refresh(); }
            if(UnityEngine.Input.GetKeyDown(KeyCode.DownArrow) || UnityEngine.Input.GetKeyDown(KeyCode.S))
            { Slot=(Slot+1)%VehicleCatalog.Slots.Length; Refresh(); }
            if(UnityEngine.Input.GetKeyDown(KeyCode.LeftArrow) || UnityEngine.Input.GetKeyDown(KeyCode.A)) Cycle(Slot,-1);
            if(UnityEngine.Input.GetKeyDown(KeyCode.RightArrow) || UnityEngine.Input.GetKeyDown(KeyCode.D)) Cycle(Slot,1);
            for(int i=0;i<Math.Min(9,Data.presets.Length);i++)
                if(UnityEngine.Input.GetKeyDown(KeyCode.Alpha1+i)) SelectPreset(i);

            var point=FarmMap.ScreenPoint(game.lens.ScreenToWorldPoint(UnityEngine.Input.mousePosition));
            if(!UnityEngine.Input.GetMouseButton(0)) turning=false;
            if(!inside) return;
            if(UnityEngine.Input.GetMouseButtonDown(0))
            {
                game.ConsumeHudPress();
                Press(point);
                return;
            }
            if(turning)
            {
                Turn(last.x-point.x);
                last=point;
                return;
            }
            int hit=GarageView.Hit(point);
            if(hover!=hit) { hover=hit; Refresh(); }
        }

        public void Press(Vector2 point)
        {
            int hit=GarageView.Hit(point);
            if(hit>=0 && hit<12) Cycle(hit/2,(hit&1)==0?-1:1);
            else if(hit==12 || hit==13) ChangePreset(hit==12?-1:1);
            else if(hit==14) game.CloseGarage();
            else if(hit==15) Fit(original);
            else if(hit==16) game.CloseGarage(true);
            else if(hit==17) game.CloseGarage(true,true);
            else if(point.x<638 && point.y>86 && point.y<590)
            { last=point; turning=true; }
        }

        public void Dispose() => view.Dispose();
    }
}
