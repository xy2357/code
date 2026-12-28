using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace LastConvoy.Editor
{
    internal static class EnemyDraft
    {
        public static int Duplicate(EnemyCatalog draft,int index)
        {
            var original=draft.enemies[index];
            var copy=JsonUtility.FromJson<EnemySpec>(JsonUtility.ToJson(original));
            int n=2;
            while(draft.enemies.Any(e=>e.id==original.id+"-"+n)) n++;
            copy.id=original.id+"-"+n;
            copy.label=original.label+" · "+n;
            draft.enemies=draft.enemies.Append(copy).ToArray();
            return draft.enemies.Length-1;
        }

        public static void Rename(EnemyCatalog draft,int index,string newId)
        {
            string id=newId.Trim();
            var entry=draft.enemies[index];
            if(entry.id==id) return;
            if(id.Length==0 || draft.enemies.Any(e=>e.id==id))
                throw new InvalidDataException("请填写未被其他怪物使用的 ID。");
            int slot=entry.kind;
            if(draft.activeIds[slot]==entry.id) draft.activeIds[slot]=id;
            if(draft.trainingIds[slot]==entry.id) draft.trainingIds[slot]=id;
            entry.id=id;
        }

        public static void Remove(EnemyCatalog draft,int index)
        {
            var entry=draft.enemies[index];
            if(draft.activeIds.Contains(entry.id) || draft.trainingIds.Contains(entry.id))
                throw new InvalidDataException("请先在「出场配置」里替换正在使用的怪物。");
            draft.enemies=draft.enemies.Where(e=>e!=entry).ToArray();
        }
    }
}
