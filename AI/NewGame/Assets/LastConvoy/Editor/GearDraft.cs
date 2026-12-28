using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace LastConvoy.Editor
{
    // All edits are local to the draft until the user validates and saves.
    internal static class GearDraft
    {
        static T Copy<T>(T item) => JsonUtility.FromJson<T>(JsonUtility.ToJson(item));

        static string NextId(string stem, Func<string,bool> used)
        {
            for(int n=2;;n++)
            {
                string id=stem+"-"+n;
                if(!used(id)) return id;
            }
        }
        static bool InUse(ConvoyLibrary gear,string id) =>
            gear.weapons.Any(w=>w.id==id) || gear.slots.Any(s=>s.items.Any(i=>i.id==id));

        public static int FreePool(ConvoyLibrary gear)
        {
            int pool=0;
            while(gear.weapons.Any(w=>w.capacity>0 && w.pool==pool)) pool++;
            return pool;
        }

        public static void OwnAction(ConvoyLibrary gear,WeaponSpec w)
        {
            var source=Array.Find(gear.actions,a=>a.id==w.action);
            if(source==null) throw new InvalidDataException("无法复制动作 "+w.action);
            var action=Copy(source);
            action.id=NextId(source.id,id=>gear.actions.Any(a=>a.id==id));
            gear.actions=gear.actions.Append(action).ToArray();
            w.action=action.id;
        }

        public static int Duplicate(ConvoyLibrary gear,int index)
        {
            gear.Validate();
            var src=gear.weapons[index];
            var w=Copy(src);
            w.id=NextId(src.id,id=>InUse(gear,id));
            w.label=src.label+" · 改";
            w.hotkey=0;
            if(src.Melee) OwnAction(gear,w);
            else w.pool=FreePool(gear);
            gear.weapons=gear.weapons.Append(w).ToArray();
            gear.Validate();
            return gear.weapons.Length-1;
        }

        public static void Rename(ConvoyLibrary gear,int index,string newId)
        {
            string id=newId.Trim(), old=gear.weapons[index].id;
            if(id==old) return;
            if(id.Length==0 || InUse(gear,id))
                throw new InvalidDataException("请填写未被装备或武器占用的 ID。");
            gear.weapons[index].id=id;
            if(gear.startWeapon==old) gear.startWeapon=id;
            if(gear.trialWeapon==old) gear.trialWeapon=id;
            for(int i=0;i<gear.rangeWeapons.Length;i++)
                if(gear.rangeWeapons[i]==old) gear.rangeWeapons[i]=id;
        }

        public static void Remove(ConvoyLibrary gear,int index)
        {
            var w=gear.weapons[index];
            if(gear.weapons.Length==1 || gear.startWeapon==w.id || gear.trialWeapon==w.id ||
               gear.rangeWeapons.Contains(w.id))
                throw new InvalidDataException("请先在「开局与靶场」中移除这把武器的引用。");
            gear.weapons=gear.weapons.Where(x=>x!=w).ToArray();
        }
    }
}
