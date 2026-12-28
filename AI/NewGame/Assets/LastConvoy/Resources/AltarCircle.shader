Shader "LastConvoy/AltarCircle"
{
    Properties { _Ritual("Charge, clock, active, warning", Vector)=(0,0,0,0) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Ritual;
            struct Raster { float4 pos:SV_POSITION; float2 local:TEXCOORD0; };
            Raster vert(float4 vertex:POSITION)
            {
                Raster o;
                o.pos=UnityObjectToClipPos(vertex);
                o.local=vertex.xy;
                return o;
            }
            float stroke(float d,float width,float aa)
            {
                return 1-smoothstep(width-aa,width+aa,abs(d));
            }
            fixed4 frag(Raster v):SV_Target
            {
                float2 p=v.local;
                float r=length(p);
                float aa=max(.002,fwidth(r)*.55);
                float progress=_Ritual.x;
                float time=_Ritual.y;
                float active=_Ritual.z;
                float beat=.5+.5*sin(time*(active>.5?6:3));
                float3 ink=float3(.045,.062,.138);
                float3 heat=float3(1,.212,.095);
                float3 straw=float3(1,.747,.12);
                float3 paper=float3(1,.976,.737);
                float3 tint=lerp(straw,heat,active);
                float3 c;
                float a;
                if(_Ritual.w>.5)
                {
                    // Incoming enemies. A contracting white ring converges on a
                    // crossed red mark. No hit is applied by the mark itself.
                    float outer=stroke(r-.89,.097,aa);
                    float cross=stroke(abs(p.x)-abs(p.y),.10,aa)*(1-smoothstep(.40,.48,r));
                    float countdown=stroke(r-lerp(.82,.05,progress),.049,aa);
                    c=lerp(ink,heat,outer);
                    c=lerp(c,paper,max(cross,countdown));
                    a=max(1-smoothstep(1.005,1.08,r),countdown);
                    a*=lerp(.63,1,saturate(cross+outer+countdown+progress*.35));
                }
                else
                {
                    // Top-centred clockwise sweep, a broken inner line and four
                    // diamond indices. The outer stroke matches the tested radius.
                    float turn=frac(atan2(p.x,p.y+.00001)*.159154943+1);
                    float band=stroke(r-.98,.048,aa);
                    float rim=stroke(r-.98,.025,aa);
                    float segment=step(.19,frac(turn*32));
                    float track=stroke(r-.86,.014,aa)*segment;
                    float trace=stroke(r-.86,.034,aa)*segment;
                    float filled=(1-step(progress,turn))*(1-active);
                    float3 charge=lerp(tint,float3(.165,1,.902),filled);
                    float2 q=abs(p);
                    float diamond=min(q.x,q.y)+abs(max(q.x,q.y)-.982);
                    float mark=1-smoothstep(.113-aa,.113+aa,diamond);
                    float jewel=1-smoothstep(.071-aa,.071+aa,diamond);
                    float wave=stroke(r-frac(time*.47),.033,aa)*active;
                    float tintAlpha=(.09+.12*r*r+.045*beat+.12*wave+.11*filled)*(1-smoothstep(.91,1,r));
                    a=max(tintAlpha,max(mark,max(trace*.89,band)));
                    c=lerp(charge,ink,max(mark,max(trace,band)));
                    c=lerp(c,charge,track);
                    c=lerp(c,lerp(charge,paper,beat*.24),rim*(1-mark));
                    c=lerp(c,paper,jewel);
                    c=lerp(c,charge,step(diamond,.044));
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                    c=GammaToLinearSpace(c);
                #endif
                return fixed4(c,a);
            }
            ENDCG
        }
    }
}
