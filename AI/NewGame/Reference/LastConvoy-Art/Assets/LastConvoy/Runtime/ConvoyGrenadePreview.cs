using UnityEngine;

namespace LastConvoy
{
    /// Optional local-space FX for the in-place character preview.
    /// The 24-frame explosion atlas can also be reused by a game projectile.
    [RequireComponent(typeof(ConvoyLayerPreview))]
    [DefaultExecutionOrder(100)]
    public sealed class ConvoyGrenadePreview : MonoBehaviour
    {
        [Range(1.4f,5f)] public float distance = 3.2f;
        [Range(.3f,1.8f)] public float blastRadius = .86f;
        [Range(.25f,1.8f)] public float arcHeight = .85f;
        const float Flight = .46f;
        readonly Sprite[] frames = new Sprite[36];
        readonly SpriteRenderer[] layers = new SpriteRenderer[12];
        ConvoyLayerPreview rig;
        Vector2 origin, target;
        float previous = -1f;
        int lastDirection = -1;
        bool initialized;

        void Awake()
        {
            rig = GetComponent<ConvoyLayerPreview>();
            var atlas = Resources.Load<Texture2D>("ConvoyLayers/SweeperFX");
            if (!atlas || atlas.width != 2048 || atlas.height != 1280)
            {
                Debug.LogError("Check SweeperFX texture import dimensions.", this);
                enabled = false;
                return;
            }
            for (int i=0; i<frames.Length; i++)
            {
                var uv = new Rect(i%8*256, (4-i/8)*256, 256, 256);
                Vector2 pivot = i<24 ? new Vector2(.5f,101f/256) :
                    i<32 ? new Vector2(58f/256,.5f) : new Vector2(.5f,.5f);
                float ppu = i<24 ? 65f : i<32 ? 128f : i==32 ? 448f :
                    i==33 ? 109f : i==34 ? 104f : 218f;
                frames[i] = Sprite.Create(atlas, uv, pivot, ppu, 0, SpriteMeshType.FullRect);
            }
            for (int i=0;i<layers.Length;i++)
            {
                var go = new GameObject("Sweeper FX " + i);
                go.layer = gameObject.layer;
                go.transform.SetParent(transform,false);
                layers[i] = go.AddComponent<SpriteRenderer>();
                layers[i].sortingOrder = i < 2 ? -2+i : 64+i;
                layers[i].enabled = false;
            }
            initialized = true;
        }

        void Draw(int layer,int frame,Vector2 at,float angle,float x,float y,float alpha=1)
        {
            var r = layers[layer];
            r.sprite = frames[frame];
            r.color = new Color(1f,1f,1f,alpha);
            r.transform.localPosition = at;
            r.transform.localRotation = Quaternion.Euler(0,0,angle*Mathf.Rad2Deg);
            r.transform.localScale = new Vector3(x,y,1);
            r.enabled = true;
        }

        Vector2 Arc(float u)
        {
            return Vector2.Lerp(origin,target,u) + Vector2.up*(4f*arcHeight*u*(1f-u));
        }

        void LateUpdate()
        {
            if (!initialized) return;
            foreach (var v in layers) v.enabled = false;
            if (!rig || !rig.enabled || rig.weapon != ConvoyLayerPreview.Gun.Sweeper ||
                rig.motion != ConvoyLayerPreview.Motion.RunFire)
            {
                previous = -1;
                return;
            }
            float age = rig.CycleTime;
            float a = -(int)rig.aim * Mathf.PI / 4f;
            if (previous < 0 || previous > age || lastDirection != (int)rig.aim)
            {
                origin = rig.MuzzleLocal;
                target = distance * new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                lastDirection = (int)rig.aim;
            }
            previous = age;
            if (age < Flight)
            {
                float t = age/Flight;
                Draw(0,33,target,-.28f*t,blastRadius,blastRadius);
                if (age < .208f) Draw(2,24+Mathf.Min(7,(int)(age/.026f)),origin,a,1,1);
                for (int i=0;i<8;i++)
                {
                    float u = t - i*.033f;
                    if (u <= 0) break;
                    var b = Arc(u);
                    var v = Arc(Mathf.Max(0,u-.035f));
                    var d = b-v;
                    Draw(i+3,35,(v+b)*.5f,Mathf.Atan2(d.y,d.x),
                        d.magnitude,1f-i*.11f,1f-i*.12f);
                }
                var tangent = target-origin + Vector2.up*(4f*arcHeight*(1f-2f*t));
                Draw(11,32,Arc(t),Mathf.Atan2(tangent.y,tangent.x),1,1);
            }
            else
            {
                float t = age - Flight;
                Draw(1,34,target,0,blastRadius,blastRadius,Mathf.Clamp01((.73f-t)*3));
                int frame = (int)(t/.029f);
                if (frame<24) Draw(3,frame,target,0,blastRadius,blastRadius);
            }
        }

        void OnDisable()
        {
            previous = -1;
            foreach (var v in layers) if (v) v.enabled = false;
        }

        void OnDestroy()
        {
            foreach (var v in layers) if (v) Destroy(v.gameObject);
            foreach (var s in frames) if (s) Destroy(s);
        }
    }
}
