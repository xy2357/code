using System;
using System.IO;
using UnityEngine;

namespace LastConvoy
{
    [Serializable]
    public sealed class AltarSettings
    {
        public float radius = 3f, holdSeconds = 3f, interval = 4f;
        public const int DefaultWaves = 4;
        public int batch = 3, aliveCap = 12, waves = DefaultWaves;
        public bool resetOnLeave = true;

        public AltarSettings Copy() => (AltarSettings)MemberwiseClone();

        public void Validate()
        {
            // Inclusive tests reject NaN as well as infinities.
            if (!(radius >= 2 && radius <= 4))
                throw new InvalidDataException("祭坛激活半径须在 2～4 个世界单位之间。");
            if (!(holdSeconds >= .1f && holdSeconds <= 60))
                throw new InvalidDataException("祭坛激活时间须在 0.1～60 秒之间。");
            if (!(interval >= .25f && interval <= 120))
                throw new InvalidDataException("祭坛出怪间隔须在 0.25～120 秒之间。");
            if (waves < 1 || waves > 99)
                throw new InvalidDataException("每座祭坛的总波数须在 1～99 之间。");
            if (batch < 1 || batch > 8)
                throw new InvalidDataException("每座祭坛每批出怪数量须在 1～8 之间。");
            if (aliveCap < batch || aliveCap > 32)
                throw new InvalidDataException("每座祭坛的存活上限须在 1～32 之间，且不得小于每批数量。");
        }
    }

    [Serializable]
    public sealed class FarmScale
    {
        public int columns, rows;
        public int groups, minPack, maxPack;
        public int caches, clutter;
        public int altars;
        public AltarSettings altar = new AltarSettings();

        public void Validate()
        {
            if (columns < 3 || columns > 10 || rows < 3 || rows > 10)
                throw new InvalidDataException("地图列数与行数均须在 3～10 之间。");
            int cells = columns * rows;
            if (groups < 1 || groups > cells * 2)
                throw new InvalidDataException($"怪群数量须在 1～{cells * 2} 之间。");
            if (minPack < 2 || maxPack > 9 || minPack > maxPack)
                throw new InvalidDataException("每群怪物数须在 2～9 之间，最小值不得高于最大值。");
            if (caches < 1 || caches > cells - 2)
                throw new InvalidDataException($"补给箱数量须在 1～{cells - 2} 之间。");
            if (clutter < 0 || clutter > 100)
                throw new InvalidDataException("杂物密度须在 0～100 之间。");
            if (altars < 0 || altars > 5)
                throw new InvalidDataException("祭坛数量须在 0～5 之间，填 0 可关闭。");
            // Older JSON has no altar fields. Keep its layout free of altars and
            // provide editable defaults even if Unity zero-initialized the object.
            if (altars == 0 && (altar == null || (altar.radius == 0 && altar.holdSeconds == 0 &&
                altar.interval == 0 && altar.batch == 0 && altar.aliveCap == 0)))
                altar = new AltarSettings();
            if (altar == null) throw new InvalidDataException("缺少祭坛参数。");
            altar.Validate();
        }
    }

    [Serializable]
    public sealed class FarmSettings
    {
        public int size;
        public bool lockSeed;
        public int seed;
        // Small, medium and large. Preserve this order when editing the JSON.
        public FarmScale[] scales;

        public static FarmSettings Load()
        {
            var asset = Resources.Load<TextAsset>("FarmMaps");
            if (!asset) throw new InvalidDataException("缺少 Resources/FarmMaps.json");
            return Parse(asset.text);
        }

        public static FarmSettings Parse(string json)
        {
            var data = JsonUtility.FromJson<FarmSettings>(json);
            if (data == null) throw new InvalidDataException("缺少农场地图配置。");
            // Maps saved before wave limits had no "waves" field. Keep the
            // editor and gameplay on the same finite default after an upgrade.
            if (data.scales != null && !json.Contains("\"waves\""))
                foreach (var scale in data.scales)
                    if (scale?.altar != null) scale.altar.waves = AltarSettings.DefaultWaves;
            data.Validate();
            return data;
        }

        public int RollSeed() => lockSeed ? seed : Guid.NewGuid().GetHashCode() & int.MaxValue;

        public void Validate()
        {
            if (size < 0 || size > 2 || scales == null || scales.Length != 3)
                throw new InvalidDataException("须依次保留小型、中型、大型三档地图，默认规模为 0、1 或 2。");
            for (int i = 0; i < scales.Length; i++)
            {
                string name = i == 0 ? "小型" : i == 1 ? "中型" : "大型";
                if (scales[i] == null) throw new InvalidDataException($"缺少{name}地图配置。");
                try { scales[i].Validate(); }
                catch (InvalidDataException e) { throw new InvalidDataException(name + "地图  /  " + e.Message, e); }
            }
        }
    }
}
