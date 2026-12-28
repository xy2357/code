using System;
using System.IO;
using UnityEngine;

namespace LastConvoy
{
    // Speeds and distances use the same world units as the scrolling road.
    [Serializable]
    public sealed class HighwaySettings
    {
        public float roadHalfWidth = 7.6f, minSpeed = 6f, cruiseSpeed = 11.5f, maxSpeed = 16f;
        public float steerSpeed = 10.5f, distance = 900f;
        public int health = 180;
        public float shotsPerSecond = 15f, bulletSpeed = 51f, reloadSeconds = 1.5f, spread = 2.2f;
        public int damage = 36, magazine = 105, pierceKills = 2;
        public float spawnInterval = 1f, enemySpeed = 4f, impactGuard = .75f;
        public int pack = 9, enemyCap = 88, impactDamage = 3, seed = 707;

        public HighwaySettings Copy() => (HighwaySettings)MemberwiseClone();

        public static HighwaySettings Load()
        {
            var asset = Resources.Load<TextAsset>("Highway");
            if (!asset) throw new InvalidDataException("缺少 Resources/Highway.json");
            return Parse(asset.text);
        }

        public static HighwaySettings Parse(string json)
        {
            var data = JsonUtility.FromJson<HighwaySettings>(json);
            if (data == null) throw new InvalidDataException("缺少公路战配置。");
            data.Validate();
            return data;
        }

        public void Validate()
        {
            // Positive bounds checks also reject non-finite numbers.
            void Range(float value, float min, float max, string label)
            {
                if (!(min <= value && value <= max))
                    throw new InvalidDataException($"{label}须在 {min}～{max} 之间。");
            }
            Range(roadHalfWidth, 6, 9, "公路半宽");
            if (!(1 <= minSpeed && minSpeed <= cruiseSpeed && cruiseSpeed <= maxSpeed && maxSpeed <= 20))
                throw new InvalidDataException("车速须满足 1 ≤ 最低车速 ≤ 巡航车速 ≤ 最高车速 ≤ 20。");
            Range(steerSpeed, 1, 25, "横移速度");
            if (distance != 0) Range(distance, 1, 100000, "通关距离（无尽模式填 0）");
            Range(health, 1, 100000, "车辆耐久");
            Range(shotsPerSecond, 1, 40, "机枪射速");
            Range(bulletSpeed, 5, 120, "子弹速度");
            Range(reloadSeconds, .1f, 30, "换弹时间");
            Range(spread, 0, 45, "散布角度");
            Range(damage, 1, 10000, "单发伤害");
            Range(magazine, 1, 500, "弹匣容量");
            Range(pierceKills, 0, 5, "击杀穿透次数");
            Range(spawnInterval, .2f, 30, "出怪间隔");
            Range(enemySpeed, .1f, 20, "追击速度");
            Range(pack, 1, 12, "每侧出怪数");
            Range(enemyCap, 2 * pack, 200, "场上怪物上限（至少容纳左右各一批）");
            Range(impactDamage, 0, 10000, "碰撞损失");
            Range(impactGuard, .16f, 5, "碰撞保护时间");
        }
    }
}
