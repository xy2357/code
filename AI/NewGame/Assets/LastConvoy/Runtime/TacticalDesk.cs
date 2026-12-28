using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastConvoy
{
    // All hit regions are in the original SVG's 1920 x 1080 coordinate space.
    // The same render pass registers them in painter's order.
    public sealed partial class TacticalDesk : IDisposable
    {
        readonly FarmMission game;
        public TacticalData Data { get; }
        public TacticalSet Draft { get; }
        public TacticalBuild Build { get; private set; }
        public int Row { get; private set; }=5;
        public bool Overview { get; private set; }
        public string Notice { get; private set; }="";
        public bool IsPreview { get; }
        public static readonly string[] Keys={"左键","右键","Q","E","空格","自动"};
        readonly List<string> bag=new List<string>();
        readonly List<Hot> zones=new List<Hot>();
        int page,focus=-1,from=-1,bind=-1;
        string held;
        float until;
        bool dragging;
        Vector2 origin;
        Hot pressed,hover;
        enum Act { None, Gear, Alt, Bag, Slot, Ability, Page, Overview, Pin, Apply, Range, Cancel, Disable, Stow, Info }
        readonly struct Hot
        {
            public readonly Rect rect;
            public readonly Act act;
            public readonly int i,j;
            public readonly string tip;
            public Hot(Rect area,Act action,int a,int b,string text)
            { rect=area; act=action; i=a; j=b; tip=text; }
            public bool Same(Hot other) => act==other.act && i==other.i && j==other.j;
        }

        internal TacticalDesk(FarmMission mission,TacticalData data,TacticalSet current,bool preview)
        {
            game=mission;
            Data=data;
            Draft=current.Copy();
            IsPreview=preview;
            Init();
            Refresh();
        }

        void Refresh(string note="")
        {
            Build=new TacticalBuild(Data,Draft);
            bag.Clear();
            foreach(var id in Draft.bag) if(!bag.Contains(id)) bag.Add(id);
            page=Mathf.Clamp(page,0,Mathf.Max(0,(bag.Count-1)/5));
            ClearSelection();
            Say(note);
        }

        void ClearSelection()
        {
            held=null;
            focus=from=bind=-1;
            hover=default;
        }
        void Say(string text)
        {
            Notice=text;
            until=Time.unscaledTime+2.3f;
            Paint();
        }
        public void Select(int row)
        {
            Row=row;
            Overview=false;
            ClearSelection();
            Say("");
        }
        public void ToggleOverview()
        {
            Overview=!Overview;
            ClearSelection();
            Say("");
        }
        public void Cycle(int direction)
        {
            var all=Data.items;
            int n=all.Length,idx=Array.IndexOf(all,Build.equipment[Row]);
            for(int k=1;k<n;k++)
            {
                var part=all[(idx+n+k*direction)%n];
                if(!part.Fits(Row)) continue;
                string issue=Draft.Equip(part,Row,Data.capacity);
                Refresh(issue==""?"已换上 "+part.label+"，兼容孔位保留芯片":issue);
                return;
            }
            Say("当前部位只有一件可用装备");
        }
        public void Install(string id,int i,int j)
        {
            string error=Draft.Install(id,i,j);
            Row=i;
            Refresh(error==""?"已装入 "+Data.Chip(id).label:error);
        }
        public void Remove(int i,int j)
        {
            string error=Draft.Remove(i,j,Data.capacity);
            Refresh(error==""?"芯片已收回背包":error);
        }
        public void Swap(int i,int j,int a,int b)
        {
            Draft.Swap(i,j,a,b);
            Row=a;
            Refresh("已调整芯片位置");
        }
        public void Pin(int i)
        {
            Draft.priority=Draft.priority==i ? -1 : i;
            Refresh(Draft.priority<0?"已恢复默认供电顺序":Build.equipment[i].label+" 将优先获得供电");
        }
        void BagClick(string id)
        {
            if(Overview) { held=held==id ? null : id; Say(""); return; }
            var plugs=Draft.gear[Row].plugs;
            if(plugs.Length==0) { Say("请先选择带孔的装备"); return; }
            int j=focus>=0 ? focus : Array.FindIndex(plugs,string.IsNullOrEmpty);
            if(j>=0) { Install(id,Row,j); return; }
            held=held==id?null:id;
            Say("");
        }
        void Click(Hot h)
        {
            int i=h.i,j=h.j;
            switch(h.act)
            {
                case Act.Cancel: game.CloseTactics(); break;
                case Act.Disable: game.DisableTactics(); break;
                case Act.Apply: game.CloseTactics(true); break;
                case Act.Range: game.CloseTactics(true,true); break;
                case Act.Overview: ToggleOverview(); break;
                case Act.Gear: Select(i==7 && Row==7 && !Overview?8:i); break;
                case Act.Pin: Pin(i); break;
                case Act.Alt: Cycle(i); break;
                case Act.Page: page=(page+i+(bag.Count+4)/5)%((bag.Count+4)/5); Paint(); break;
                case Act.Bag: BagClick(bag[i]); break;
                case Act.Ability:
                    var s=Build.skills[i];
                    if(s!=null && s.row>=0) { Select(s.row); Say(s.reason??""); }
                    else Say(s==null?"对应技能已卸下":"角色固有技能   "+s.chip.Detail);
                    break;
                case Act.Stow: if(from>=0) Remove(from,focus); break;
                case Act.Slot:
                    if(held!=null) Install(held,i,j);
                    else if(from>=0) Swap(from,focus,i,j);
                    else if(Overview) Select(i);
                    else
                    {
                        focus=focus==j?-1:j;
                        from=focus>=0 && !string.IsNullOrEmpty(Draft.gear[i].plugs[focus]) ? i : -1;
                        Say("");
                    }
                    break;
                default: ClearSelection(); Say(h.tip??""); break;
            }
        }

        Hot Hit(Vector2 point)
        {
            for(int i=zones.Count-1;i>=0;i--) if(zones[i].rect.Contains(point)) return zones[i];
            return default;
        }
        ChipSpec Payload(Hot h) => h.act==Act.Bag?Data.Chip(bag[h.i]):
            h.act==Act.Slot?Data.Chip(Draft.gear[h.i].plugs[h.j]):null;
        public void Pointer(Vector2 p,bool down,bool up,bool right)
        {
            var dest=Hit(p);
            if(right)
            {
                StopDrag();
                if(dest.act==Act.Ability && dest.i<5)
                {
                    int a=bind;
                    ClearSelection();
                    if(a<0) { bind=dest.i; Say("右键点击另一项手动技能来交换按键"); }
                    else { Draft.SwapKeys(a,dest.i); Say(a==dest.i?"已取消":"快捷键已交换，点击应用后生效"); }
                }
                else if(dest.act==Act.Slot && Payload(dest)!=null) Remove(dest.i,dest.j);
                else { ClearSelection(); Say(""); }
                return;
            }
            if(down)
            {
                game.ConsumeHudPress();
                pressed=dest;
                origin=p;
            }
            if(!dragging && pressed.act!=Act.None && (p-origin).sqrMagnitude>49 && Payload(pressed)!=null)
                dragging=true;
            if(up)
            {
                var src=pressed;
                bool moving=dragging;
                StopDrag();
                if(!moving) { if(dest.Same(src)) Click(src); return; }
                if(dest.act==Act.Slot)
                {
                    if(src.act==Act.Bag) Install(bag[src.i],dest.i,dest.j);
                    else Swap(src.i,src.j,dest.i,dest.j);
                }
                else if(src.act==Act.Slot && new Rect(1410,137,505,784).Contains(p)) Remove(src.i,src.j);
                else Paint();
                return;
            }
            bool expired=Notice!="" && Time.unscaledTime>until;
            if(expired) Notice="";
            if(expired || !dest.Same(hover)) { hover=dest; Paint(); }
            if(dragging) Ghost(p,Payload(pressed));
        }
        internal void StopDrag()
        {
            pressed=default; dragging=false;
            if(ghost) ghost.enabled=false;
        }
        internal void InputFrame()
        {
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if(dragging || focus>=0 || held!=null || bind>=0) { StopDrag(); ClearSelection(); Say(""); }
                else if(Overview) ToggleOverview();
                else game.CloseTactics();
                return;
            }
            if(Input.GetKeyDown(KeyCode.I) || Input.GetKeyDown(KeyCode.F7)) { game.CloseTactics(); return; }
            if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { game.CloseTactics(true); return; }
            if(Input.GetKeyDown(KeyCode.F4)) { game.CloseTactics(true,true); return; }
            if(pressed.act==Act.None)
            {
                if(Input.GetKeyDown(KeyCode.Tab)) ToggleOverview();
                if(!Overview && Input.GetKeyDown(KeyCode.LeftArrow)) Cycle(-1);
                if(!Overview && Input.GetKeyDown(KeyCode.RightArrow)) Cycle(1);
                if(Input.GetKeyDown(KeyCode.Delete) && from>=0) Remove(from,focus);
            }
            var r=game.lens.pixelRect;
            var pos=Input.mousePosition;
            var p=new Vector2((pos.x-r.x)*1920/r.width,1080-(pos.y-r.y)*1080/r.height);
            Pointer(p,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0),Input.GetMouseButtonDown(1));
        }
    }
}
