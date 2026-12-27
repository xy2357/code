using System;
using System.Collections.Generic;
using UnityEngine;
using static LastConvoy.FarmMap;

namespace LastConvoy
{
    // Scene-owned runtime sprites, shared by every spawned actor. No per-frame slicing.
    internal sealed class FarmArt : IDisposable
    {
        [Serializable] sealed class Atlas { public Crop[] entries; }
        [Serializable] sealed class Crop
        {
            public string sheet, name;
            public int[] unityXYWH;
            public float[] pivot;
        }
        [Serializable] sealed class Pieces { public Part[] entries; }
        [Serializable] sealed class Part { public string key; public int x, y, w, h; }

        readonly Dictionary<string, Sprite> catalog = new Dictionary<string, Sprite>();
        readonly Dictionary<string, Rect> icons = new Dictionary<string, Rect>();
        readonly List<UnityEngine.Object> generated = new List<UnityEngine.Object>();
        readonly Sprite disk, rim;
        readonly SpriteRenderer marker, ring, safe, exit;
        readonly SpriteRenderer reloadBorder, reloadTrack, reloadFill;
        const float ReloadWidth=44, ReloadHeight=5, ReloadY=61;
        readonly SpriteRenderer[] streak = new SpriteRenderer[2];
        public readonly Texture2D parts;
        public Sprite this[string name] => catalog[name];
        public Rect Icon(string key) => icons.TryGetValue(key, out var rect) ? rect : default;

        public FarmArt(FarmMission mission)
        {
            var boxes = JsonUtility.FromJson<Atlas>(mission.atlasRects.text);
            foreach (var box in boxes.entries)
            {
                var a = box.unityXYWH;
                var texture = box.sheet == "RoadCrew" ? mission.crew : mission.drops;
                var sprite = Sprite.Create(texture, new Rect(a[0],a[1],a[2],a[3]),
                    new Vector2(box.pivot[0],box.pivot[1]), a[3] * 32f / (box.name == "Pickup07" ? 108 : 28),
                    0, SpriteMeshType.FullRect);
                sprite.name = box.name;
                catalog.Add(box.name, sprite);
                generated.Add(sprite);
            }
            parts = Resources.Load<Texture2D>("ConvoyLayers/Parts");
            var layout = JsonUtility.FromJson<Pieces>(Resources.Load<TextAsset>("ConvoyLayers/Catalog").text);
            foreach (var entry in layout.entries)
                icons.Add(entry.key, new Rect(entry.x, parts.height - entry.y - entry.h, entry.w, entry.h));

            disk = Shape(128, 128, (x,y) => x*x+y*y < 1 ? Color.white : Color.clear);
            rim = Shape(128, 128, (x,y) => x*x+y*y < 1 && x*x+y*y > .78f ? Color.white : Color.clear);
            var pointer = Shape(80, 48, (x,y) => {
                if (Mathf.Abs(x) > (y+1)*.5f) return Color.clear;
                return y < .62f && Mathf.Abs(x) < (y+.52f)*.5f ? Gold : Ink;
            });
            mission.pickup.sprite = this["Pickup07"];
            mission.pickup.sortingOrder = Order(At(134,382));
            Shadow(mission.pickup.transform, 50, -1, 11);
            Shadow(mission.player,17);
            Stamp(mission.player, rim, -10802, Ink, 43, 18);
            ring = Stamp(mission.player, rim, -10801, Gold, 40, 15);
            safe = Stamp(mission.player, rim, -10800, Color.white, 46, 19);
            marker = Stamp(mission.player, pointer, 12400, Color.white, 19, 11);
            // Anchor the magazine gauge to the feet, outside the animated rig.
            // The muzzle, clothes and roll pose can move without shifting the bar.
            var white=Texture2D.whiteTexture;
            var rect=Sprite.Create(white,new Rect(0,0,white.width,white.height),new Vector2(.5f,.5f),
                                   white.width,0,SpriteMeshType.FullRect);
            generated.Add(rect);
            SpriteRenderer Gauge(string name, int order, Color color, float w, float h)
            {
                var sr=Stamp(mission.player,rect,order,color,w,h);
                sr.gameObject.name=name;
                sr.transform.localPosition=Vector2.up*(ReloadY*Px);
                sr.enabled=false;
                return sr;
            }
            reloadBorder=Gauge("Reload border",12401,Ink,ReloadWidth+4,ReloadHeight+4);
            reloadTrack=Gauge("Reload track",12402,new Color32(63,76,99,255),ReloadWidth,ReloadHeight);
            reloadFill=Gauge("Reload fill",12403,Gold,ReloadWidth,ReloadHeight);
            for (int i = 0; i < streak.Length; ++i)
                streak[i] = Stamp(mission.player, disk, -10500, Gold, 47, 3);
            exit = Stamp(mission.transform, rim, -11010, new Color32(67,255,174,255), 90,90);
            exit.transform.position = Exit;
            Stamp(exit.transform, disk, -11011, new Color32(67,255,174,68), 32,32);
        }

        static readonly Color32 Gold = new Color32(255,205,19,255);
        static readonly Color32 Ink = new Color32(16,21,42,255);
        Sprite Shape(int w, int h, Func<float,float,Color> color)
        {
            var texture = new Texture2D(w,h,TextureFormat.RGBA32,false) {wrapMode=TextureWrapMode.Clamp};
            var pixels = new Color32[w*h];
            for (int y = 0; y < h; ++y)
                for (int x = 0; x < w; ++x)
                    pixels[y*w+x] = color((2*x+1f)/w-1,(2*y+1f)/h-1);
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            var sprite = Sprite.Create(texture,new Rect(0,0,w,h),new Vector2(.5f,.5f),w,0,SpriteMeshType.FullRect);
            generated.Add(sprite);
            generated.Add(texture);
            return sprite;
        }

        static SpriteRenderer Stamp(Transform parent, Sprite sprite, int order, Color tint, float w, float h)
        {
            var obj = new GameObject(sprite.name.Length > 0 ? sprite.name : "Mark");
            obj.transform.SetParent(parent,false);
            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingOrder = order;
            obj.transform.localScale = new Vector3(w * Px, h * Px * sprite.rect.width/sprite.rect.height,1);
            return sr;
        }

        public void Shadow(Transform root, float r, float x=0,float y=0)
        {
            Stamp(root,disk,-11000,new Color32(27,32,52,67),r*2.48f,r*.84f).transform.localPosition =
                new Vector2(x+4,y-1)*Px;
            Stamp(root,disk,-10999,new Color32(12,16,43,168),r*1.86f,r*.54f).transform.localPosition =
                new Vector2(x,y)*Px;
        }

        public void SetExit(Vector2 point) => exit.transform.position=point;

        public void Mark(float time, float cd, float invulnerable, Vector2 dash, bool high, bool evacuate, float reload)
        {
            ring.color = Color.Lerp(new Color32(147,108,48,255), Gold, 1 - cd/ConvoyLibrary.Gear.roll.cooldown);
            safe.enabled = invulnerable > 0;
            bool loading=reload>0;
            marker.transform.localPosition = Vector2.up * ((loading ? 75 : high ? 72 : 61) + Mathf.Sin(4*time)) * Px;
            if (reloadBorder.enabled!=loading)
                reloadBorder.enabled=reloadTrack.enabled=reloadFill.enabled=loading;
            if (loading)
            {
                float width=ReloadWidth*Mathf.Clamp01(reload);
                reloadFill.transform.localScale=new Vector3(width*Px,ReloadHeight*Px,1);
                reloadFill.transform.localPosition=new Vector2((width-ReloadWidth)*.5f,ReloadY)*Px;
            }
            exit.gameObject.SetActive(evacuate);
            for (int i = 0; i < streak.Length; ++i)
            {
                var sr = streak[i];
                sr.enabled = dash != Vector2.zero;
                if (!sr.enabled) continue;
                sr.transform.localPosition = (-dash * 22 + Vector2.Perpendicular(dash)*(i==0?4:-4)) * Px;
                sr.transform.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(dash.y,dash.x)*Mathf.Rad2Deg);
            }
        }

        public SpriteRenderer MakeDrop(Transform parent, int type)
        {
            Sprite icon = this[type == 0 ? "Medkit" : type == 1 ? "Discharge" : "RelayCore"];
            var root = new GameObject(icon.name).transform;
            root.SetParent(parent,false);
            var color = type == 2 ? Gold : new Color32(22,244,255,255);
            Stamp(root,rim,-10110,color,34,11).transform.localPosition = -Vector2.up*(15*Px);
            for (int i=-1; i<=1; ++i)
            {
                var beam = Stamp(root,disk,-10111,new Color32(color.r,color.g,color.b,55),9,i==0?56:41);
                beam.transform.localPosition = new Vector2(i*6,8)*Px;
                Stamp(root,disk,-10109,new Color32(color.r,color.g,color.b,136),1.3f,i==0?43:31)
                    .transform.localPosition = new Vector2(i*6,7)*Px;
            }
            var sr = root.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = icon;
            return sr;
        }

        public void Dispose()
        {
            foreach (var item in generated) UnityEngine.Object.Destroy(item);
        }
    }
}
