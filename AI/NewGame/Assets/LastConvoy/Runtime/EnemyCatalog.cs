using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LastConvoy
{
    // kind selects the existing art and behaviour. Each of those templates can
    // have multiple balance profiles. Positions are logical pixels, times seconds.
    [Serializable] public sealed class EnemySpec
    {
        public string id, label;
        public int kind, health, damage;
        public float speed, radius, aimHeight, reach, hitRadius;
        public float firstDelayMin, firstDelayMax, paceMin, paceMax, drift;
        public float windup, recovery, cooldown;
        public float staggerGuard, knockbackScale;
        public bool armoredAttack;
        public float rushDistance, rushDuration, slamOffset;
    }

    [Serializable] public sealed class EnemyCatalog
    {
        public const string ResourcePath="Enemies";
        public const int KindCount=4;
        public string[] activeIds, trainingIds;
        public EnemySpec[] enemies;

        static EnemyCatalog cached;
        public static EnemyCatalog Current
        {
            get
            {
                if(cached!=null) return cached;
                var asset=Resources.Load<TextAsset>(ResourcePath);
                if(!asset) throw new InvalidDataException("缺少 Resources/Enemies.json");
                return cached=Parse(asset.text);
            }
        }

#if UNITY_6000_3_OR_NEWER
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
#endif
        public static void ResetCache() => cached=null;

        public static EnemyCatalog Parse(string json)
        {
            var data=JsonUtility.FromJson<EnemyCatalog>(json);
            if(data==null) throw new InvalidDataException("缺少怪物配置");
            data.Validate();
            return data;
        }

        public EnemySpec Active(int kind) => Resolve(activeIds,kind);
        public EnemySpec Training(int kind) => Resolve(trainingIds,kind);

        // Only called at spawn or edit time. A reused actor holds the selected
        // profile for its entire life, including attack and fall animations.
        EnemySpec Resolve(string[] ids,int kind)
        {
            if(ids==null || ids.Length!=KindCount || kind<0 || kind>=KindCount)
                throw new InvalidDataException("怪物出场配置必须对应四种预制体");
            foreach(var e in enemies)
                if(e.id==ids[kind] && e.kind==kind) return e;
            throw new InvalidDataException("怪物 ID 不存在或与预制体不匹配 / "+ids[kind]);
        }

        static bool Valid(float value,bool positive=false) =>
            !float.IsInfinity(value) && (positive ? value>0 : value>=0);

        public void Validate()
        {
            if(enemies==null || enemies.Length==0) throw new InvalidDataException("请至少保留四类怪物");
            var ids=new HashSet<string>();
            foreach(var e in enemies)
            {
                if(e==null || string.IsNullOrWhiteSpace(e.id) || e.id.Trim()!=e.id || !ids.Add(e.id))
                    throw new InvalidDataException("怪物 ID 为空、重复或含首尾空格 / "+e?.id);
                void Check(bool ok,string message)
                {
                    if(!ok) throw new InvalidDataException(e.label+" ("+e.id+")  "+message);
                }
                Check(e.kind>=0 && e.kind<KindCount && !string.IsNullOrWhiteSpace(e.label),"请检查名称和模板");
                Check(e.health>0 && e.damage>=0,"生命值必须大于 0，伤害不能为负");
                Check(Valid(e.radius,true) && Valid(e.aimHeight),"碰撞半径必须大于 0，瞄准高度不能为负");
                Check(Valid(e.speed) && Valid(e.drift) && Valid(e.paceMin,true) && Valid(e.paceMax,true) &&
                    e.paceMin<=e.paceMax && Valid(e.speed*e.paceMax),"检查移动速度、摆动和随机倍率上下限");
                Check(Valid(e.reach,true) && Valid(e.hitRadius,true),"攻击触发距离和命中半径必须大于 0");
                Check(Valid(e.firstDelayMin) && Valid(e.firstDelayMax) && e.firstDelayMin<=e.firstDelayMax,
                    "首次攻击延迟不能为负，下限不得高于上限");
                Check(Valid(e.windup,true) && Valid(e.recovery,true) && Valid(e.cooldown) &&
                    Valid(e.windup+e.recovery),"攻击前摇、后摇必须大于 0，冷却不能为负");
                Check(Valid(e.staggerGuard) && Valid(e.knockbackScale),"硬直保护和击退倍率不能为负");
                if(e.kind==2)
                    Check(Valid(e.rushDistance,true) && Valid(e.rushDuration,true) && e.rushDuration<=e.recovery,
                        "扑击距离和时长必须大于 0，时长不能超过攻击后摇");
                if(e.kind==3) Check(Valid(e.slamOffset),"砸地中心偏移不能为负");
            }
            for(int kind=0;kind<KindCount;kind++)
            {
                Active(kind);
                Training(kind);
            }
        }
    }
}
