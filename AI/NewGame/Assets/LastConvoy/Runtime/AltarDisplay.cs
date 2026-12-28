using UnityEngine;

namespace LastConvoy
{
    // A shared quad/material draws both the charge arc and the temporary spawn
    // marks. All animation uses the simulation clock, including slow motion.
    internal sealed class AltarDisplay
    {
        readonly FarmAltar altar;
        readonly SpriteRenderer idol;
        readonly Sprite lit,cleared;
        readonly MeshRenderer circle;
        readonly MeshRenderer[] markers;
        readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();
        static readonly int Params=Shader.PropertyToID("_Ritual");

        public AltarDisplay(Transform parent,SpriteRenderer idol,Sprite lit,Sprite cleared,FarmAltar altar,Mesh quad,Material material)
        {
            this.idol=idol;
            this.lit=lit;
            this.cleared=cleared;
            this.altar=altar;

            MeshRenderer Ring(string name,float radius)
            {
                var go=new GameObject(name);
                go.transform.SetParent(parent,false);
                go.transform.localScale=Vector3.one*radius;
                go.AddComponent<MeshFilter>().sharedMesh=quad;
                var renderer=go.AddComponent<MeshRenderer>();
                renderer.sortingOrder=-12500;
                renderer.sharedMaterial=material;
                return renderer;
            }
            circle=Ring("Altar • hold",altar.Radius);
            circle.transform.position=altar.Center;
            markers=new MeshRenderer[altar.Batch];
            for(int i=0;i<markers.Length;i++) markers[i]=Ring("Altar • incoming",.77f);
            Update(0);
        }

        public static Mesh Quad()
        {
            // Local coordinates in units of the trigger radius. Leave a margin
            // for the ink outline and the four compass marks.
            const float d=1.24f;
            return new Mesh {
                name="Altar circle",
                vertices=new []{new Vector3(-d,-d),new Vector3(-d,d),new Vector3(d,d),new Vector3(d,-d)},
                triangles=new []{0,1,2,0,2,3}
            };
        }

        public void Update(float time)
        {
            if(altar.Completed)
            {
                if(!circle.enabled) return;
                circle.enabled=false;
                foreach(var marker in markers) marker.enabled=false;
                idol.sprite=cleared;
                return;
            }
            if(altar.Active && idol.sprite!=lit) idol.sprite=lit;
            properties.SetVector(Params,new Vector4(altar.Progress,time,altar.Active?1:0,0));
            circle.SetPropertyBlock(properties);
            for(int i=0;i<markers.Length;i++)
            {
                bool visible=i<altar.WarningCount;
                if(markers[i].enabled!=visible) markers[i].enabled=visible;
                if(!visible) continue;
                markers[i].transform.position=altar.WarningPoint(i);
                properties.SetVector(Params,new Vector4(altar.WarningProgress,time,1,1));
                markers[i].SetPropertyBlock(properties);
            }
        }
    }
}
