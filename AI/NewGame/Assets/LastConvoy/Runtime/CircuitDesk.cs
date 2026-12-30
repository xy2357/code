using System;
using System.Collections.Generic;
using UnityEngine;
using M = LastConvoy.ModuleId;
using K = LastConvoy.ModuleKind;

namespace LastConvoy
{
    // Selection, undo and pointer operations only affect a copy. Applying a kit
    // at the range deliberately resets the dummies, projectiles and combat clock.
    public sealed class CircuitDesk
    {
        readonly FarmMission game;
        readonly Stack<CircuitKit> history=new Stack<CircuitKit>();
        public readonly bool locked;
        public CircuitKit draft { get; private set; }
        public CircuitBuild view { get; private set; }
        public int selected=-1,page;
        public string notice="";
        public int gate=-1,source=-1;
        public readonly List<int> bag=new List<int>();
        public int drag=-1,dragRow=-1;
        public bool arranging;
        public int row=3;
        public readonly List<int> parts=new List<int>();
        public Vector2 start;
        public CircuitPlug Choice => draft.Get(selected);
        public bool TestWeapon => game.CircuitRange && game.Circuit.Build.kit.preset==draft.preset &&
                                  game.rig.Equipped.id!=draft.weapon;
        internal CircuitDesk(FarmMission game,CircuitKit kit,bool readOnly)
        {
            this.game=game; locked=readOnly; draft=kit;
            arranging=kit.InLab;
            if(!kit.Ordered(row))
                foreach(int r in kit.priority) if(kit.Ordered(r)) { row=r; break; }
            Refresh();
            SelectDefault();
        }
        void SelectDefault()
        {
            selected=arranging ? parts.Count==0?-1:parts[0] : draft.preset==3 ?
                draft.Find(M.Shock,-1)?.id??-1 : draft.At(3,0)?.id??-1;
            page=Math.Max(0,bag.IndexOf(selected))/12;
        }
        void Refresh()
        {
            view=new CircuitBuild(draft,TestWeapon ? game.rig.Equipped:null);
            parts.Clear();
            foreach(var p in draft.Sequence(row)) parts.Add(p.id);
            bag.Clear();
            foreach(var p in draft.items)
                if(!p.Installed && (!arranging || p.spec.InSequence && !p.spec.CharacterEvent)) bag.Add(p.id);
            page=Mathf.Clamp(page,0,Math.Max(0,(bag.Count-1)/12));
        }
        void Change(Func<CircuitKit,string> action,string text)
        {
            if(locked) return;
            var copy=draft.Copy();
            string issue=action(copy);
            if(!string.IsNullOrEmpty(issue)) { notice=issue; return; }
            history.Push(draft);
            copy.edited=true;
            draft=copy;
            Refresh();
            gate=source=-1;
            notice=text;
        }
        public void Preset(int i,bool factory=false)
        {
            if(locked) return;
            history.Push(draft);
            draft=factory?new CircuitKit(game.Modules,i):game.Trial(i);
            row=3;
            arranging=draft.InLab;
            gate=source=-1; notice="";
            Refresh(); SelectDefault();
        }
        public void Undo()
        {
            if(locked || history.Count==0) return;
            draft=history.Pop(); gate=source=selected=-1;
            if(draft.Holes(row)==0) row=3;
            notice="已撤销上一步"; Refresh();
        }
        public void Move(int id,int row,int hole)
        {
            selected=id;
            Change(k=>k.Move(id,row,hole),row<0?"已收回芯片":"已调整芯片，连线跟随实例");
            if(row<0) page=Math.Max(0,bag.IndexOf(id))/12;
        }
        public void ShowOrder(bool show,int part=-1)
        {
            int keep=selected;
            if(part>=0) row=part;
            else if(!arranging && Choice?.Installed==true) row=Choice.row;
            arranging=show;
            gate=source=drag=dragRow=-1;
            notice="";
            Refresh(); SelectDefault();
            if(draft.Get(keep)?.row==row && (!show || parts.Contains(keep))) selected=keep;
        }
        public void ToggleOrder()
        {
            bool on=!draft.Ordered(row);
            Change(k=>k.SetOrdered(row,on),on?"已按孔位生成编排，拖动芯片改变顺序":"已恢复同件共享增幅，请检查触发连线");
        }
        public void Place(int id,int index)
        {
            if(locked || !draft.Ordered(row)) return;
            var part=draft.Get(id);
            if(part==null || !part.spec.InSequence) return;
            selected=id;
            if(part.Installed)
            {
                if(part.row!=row || index<0) return;
                index=Math.Min(index,parts.Count-1);
                if(index==part.step) return;
                bool swap=part.spec.type==K.Active && draft.Get(parts[index]).spec.type==K.Active;
                Change(k=>k.Arrange(id,index,swap),"已调整编排");
            }
            else
            {
                int hole=0;
                if(index>=0 && index<parts.Count) hole=draft.Get(parts[index]).hole;
                else while(hole<draft.Holes(row) && draft.At(row,hole)!=null) hole++;
                if(hole>=draft.Holes(row)) { notice="当前孔位已满，请先卸下或拖到已有芯片上替换"; return; }
                Change(k=>k.Move(id,row,hole),"已装入 "+part.spec.label);
            }
        }
        public void Shift(int direction)
        {
            if(Choice?.row==row && Choice.step+direction>=0 && Choice.step+direction<parts.Count)
                Place(selected,Choice.step+direction);
        }
        public void Pin(int row,int pos)
        {
            Change(k=>{ k.Reorder(row,pos); return ""; },"供电顺序已更新");
        }
        public void BindKey(int key)
        {
            Change(k=>k.SetKey(selected,key)?"":"该键不适用，或技能仍由触发器控制","键位已更新");
        }
        public void Toggle()
        {
            Change(k=>{ var p=k.Get(selected); p.enabled=!p.enabled; return ""; },"已切换启用状态");
        }
        public void Link(bool unlink)
        {
            if(locked) return;
            if(Choice!=null && draft.Ordered(Choice.row)) { ShowOrder(true,Choice.row); return; }
            if(unlink)
            {
                Change(k=>{ k.Unbind(selected); return ""; },"已解除绑定，可以为目标分配手动键");
                return;
            }
            gate=selected; source=-1;
            notice=Choice.spec.CharacterEvent?"点击同件的自动目标":"点击同件的手动来源";
        }
        public void Choose(int id)
        {
            if(locked || gate<0) { selected=selected==id?-1:id; notice=""; return; }
            var g=draft.Get(gate);
            var p=draft.Get(id);
            if(p==null || !p.Installed || p.row!=g.row || p.spec.type!=K.Active)
            { notice="请选择同一部位的主动芯片"; return; }
            if(source<0 && !g.spec.CharacterEvent)
            {
                if(!g.spec.Accepts(p.spec.mask) || p.key<0) { notice="来源标签不符或尚未分配按键"; return; }
                source=id; notice="来源为 "+p.spec.label+"，点击要自动施放的装置";
            }
            else Change(k=>k.Bind(gate,source,id)?"":"目标不可用或已被其他门占用，Esc 取消","已连接来源与目标");
        }
        public void Core()
        {
            Change(k=>{
                k.core=k.preset==3 ? (k.core==100?120:100) : k.core==250?180:k.core==180?280:250;
                return "";
            },"已换动力核心，供电重新分配");
        }
        public void Lesson()
        {
            if(draft.preset!=3 || locked) return;
            var shock=draft.Find(M.Shock,-1);
            if(shock!=null)
            {
                int h=draft.At(4,0)==null?0:1;
                selected=shock.id;
                Change(k=>{ var err=k.Move(shock.id,4,h); k.SetKey(shock.id,3); return err; },"还差 5 W。试试置顶手部或升级核心");
            }
            else Pin(4,0);
        }
        public void Input()
        {
            if(UnityEngine.Input.GetKeyDown(KeyCode.Escape))
            {
                if(gate>=0 || drag>=0 || dragRow>=0) { gate=source=drag=dragRow=-1; notice=""; }
                else game.CloseCircuitPanel();
                return;
            }
            bool Key(KeyCode k)=>UnityEngine.Input.GetKeyDown(k);
            if(Key(KeyCode.I) || Key(KeyCode.F7)) { game.CloseCircuitPanel(); return; }
            if(Key(KeyCode.Return) || Key(KeyCode.KeypadEnter) || Key(KeyCode.F4))
            { game.CloseCircuitPanel(true); return; }
            if(Key(KeyCode.Tab)) { ShowOrder(!arranging); return; }
            if(locked || drag>=0 || dragRow>=0) return;
            if(Key(KeyCode.F8)) Preset(CircuitKit.Lab);
            if(Key(KeyCode.N)) Preset(game.NextExample(draft.preset));
            if(arranging && Key(KeyCode.LeftArrow)) Shift(-1);
            if(arranging && Key(KeyCode.RightArrow)) Shift(1);
            if(Key(KeyCode.Z)) Undo();
            if(Key(KeyCode.Delete) && Choice?.Installed==true) Move(selected,-1,0);
            for(int i=0;i<4;i++) if(Key(KeyCode.Alpha1+i)) Preset(i);
        }
    }
}
