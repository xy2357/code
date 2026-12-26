using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LastConvoy
{
    public sealed partial class ConvoyLayerPreview
    {
        // Editor save and build share the exact descriptors the rig loads.
        public static void CheckArt(ConvoyLibrary gear)
        {
            var keys=new HashSet<string>();
            Atlas Read(string json,string image)
            {
                var text=Resources.Load<TextAsset>(Root+json);
                var texture=Resources.Load<Texture2D>(Root+image);
                var atlas=text ? JsonUtility.FromJson<Atlas>(text.text) : null;
                if (atlas?.entries==null || !texture || atlas.width!=texture.width ||
                    atlas.height!=texture.height || atlas.ratio!=2)
                    throw new InvalidDataException("图集尺寸或配置无效 / "+json);
                foreach(var p in atlas.entries)
                {
                    string key=p.name+"_"+p.id+"_"+p.i;
                    if(p.x<0 || p.y<0 || p.w<=0 || p.h<=0 || p.x+p.w>atlas.width ||
                        p.y+p.h>atlas.height || p.id<0 || p.id>=65535 || p.i<0 || p.i>=16 ||
                        !keys.Add(key) || (p.name=="pistol" && p.id>1) ||
                        (p.name=="flash" && (p.id>1 || p.i!=0)) || (p.name=="icon" && p.i!=0))
                        throw new InvalidDataException("图集条目重复或越界 / "+json+" / "+key);
                }
                return atlas;
            }
            void Require(string name,int id,int count=1)
            {
                for (int i=0;i<count;i++)
                {
                    string key=name+"_"+id+"_"+i;
                    if (!keys.Contains(key)) throw new InvalidDataException("缺少图块 / "+key);
                }
            }
            var parts=Read("Catalog","Parts");
            Read("Arsenal","Arsenal");
            var ammo=Resources.Load<Texture2D>(Root+"Cartridges");
            if (!ammo || ammo.width!=512 || ammo.height!=384)
                throw new InvalidDataException("实弹图集应为 512 × 384 / Cartridges");
            for(int slot=0;slot<gear.slots.Length;slot++)
            foreach(var item in gear.slots[slot].items)
            {
                int art=item.art;
                if (art==-1 && slot>=3) continue;
                switch(slot)
                {
                    case 0: Require("head",art,16); break;
                    case 1: Require("coat",art); Require("arm",art); Require("cuff",art); Require("glove",art); break;
                    case 2: Require("thigh",art); Require("knee",art); Require("shin",art); Require("shoe",art,8); break;
                    case 3: Require("bag",art); break;
                    case 4: Require("scarf",art,2); break;
                }
            }
            foreach(var w in gear.weapons)
            {
                switch(w.family)
                {
                    case WeaponFamily.Dual:
                        Require("icon",w.art);
                        for(int hand=0;hand<2;hand++) { Require("pistol",hand,16); Require("flash",hand); }
                        break;
                    case WeaponFamily.Axe:
                        Require("icon",w.art);
                        Require("axe",0); Require("burst",0); Require("glint",0); Require("sweep",0);
                        break;
                    case WeaponFamily.Bat:
                        Require("gun",w.art);
                        break;
                    default:
                        Require("gun",w.art,16);
                        if (parts.guns==null || w.art>=parts.guns.Length || parts.guns[w.art]==null || parts.guns[w.art].len<=0)
                            throw new InvalidDataException("缺少握持参数 / "+w.id);
                        if(w.family==WeaponFamily.Launcher) Require("drum",w.art);
                        break;
                }
            }
            if (gear.weapons[gear.WeaponIndex("twins")].family!=WeaponFamily.Dual ||
                gear.weapons[gear.WeaponIndex("fire-axe")].family!=WeaponFamily.Axe)
                throw new InvalidDataException("请保留训练场使用的双枪与消防斧");
            foreach (var id in FarmMission.RangeWeapons) gear.WeaponIndex(id);
        }
    }
}
