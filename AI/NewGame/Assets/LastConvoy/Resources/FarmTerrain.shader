Shader "LastConvoy/Missouri"
{
    Properties { _Field("Bounds and seed", Vector)=(108,70,0,0) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Field;
            struct v2f { float4 pos : SV_POSITION; float2 ground : TEXCOORD0; float4 road : TEXCOORD1; };
            v2f vert(float4 vertex : POSITION, float4 uv : TEXCOORD0)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(vertex);
                o.road=uv;
                o.ground=vertex.xy;
                return o;
            }
            float hash(float2 p)
            {
                float3 q=frac(float3(p.xyx)*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float noise(float2 p)
            {
                float2 cell=floor(p), t=frac(p);
                t=t*t*(3-2*t);
                return lerp(lerp(hash(cell),hash(cell+float2(1,0)),t.x),
                            lerp(hash(cell+float2(0,1)),hash(cell+1),t.x),t.y);
            }
            // Broken dry-brush marks. Keep high frequency ink around the verges.
            float fleck(float2 p,float amount)
            {
                float2 tile=floor(p);
                float h=hash(tile);
                float2 d=frac(p)-float2(.35+frac(h*7)*.28,.32+frac(h*19)*.38);
                return step(1-amount,h)*step(abs(d.x)+abs(d.y+d.x*.27),.1+frac(h*5)*.21);
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 world=i.ground;
                float2 p=world+_Field.zw;
                float2 z=p*float2(1,1.55);
                float large=noise(z*.12);
                float patch=noise(z*.58);
                float brush=noise(z*float2(2.1,4.6));
                float grain=hash(floor(p*15));
                float n=large*.56+patch*.29+brush*.11+grain*.04;
                float chips=fleck(z*float2(2.7,4),.16);
                float3 c;
                float opacity=1;
                if(i.road.z<.5)
                {
                    // Muted prairie, sun-bleached grass and bare clay.
                    c=lerp(float3(.36,.423,.241),float3(.64,.625,.286),smoothstep(.14,.81,n));
                    c+=step(.46,n)*float3(.028,.023,.005);
                    c-=step(n,.31)*float3(.025,.035,.008);
                    float clay=smoothstep(.63,.69,n);
                    c=lerp(c,float3(.697,.531,.326)+.091*(patch-.5),clay);
                    c+=(brush-.5)*.026+(grain-.5)*.025;
                    c-=chips*float3(.12,.104,.071);
                    c+=fleck(z*float2(1.4,2.65),.27)*float3(.128,.106,.063);
                    float2 tuft=z*float2(1,1.45);
                    float2 f=frac(tuft)-.5;
                    float h=hash(floor(tuft));
                    f.y+=.15*sin(80*h); f.x+=.17*cos(30*h);
                    float blade=abs(f.x-.52*f.y);
                    float sprig=step(0,f.y)*step(f.y,.18)*
                        step(min(blade,abs(f.x+.086+f.y*.28)),.045-.21*f.y);
                    c-=sprig*step(.55,h)*.186;
                }
                else if(i.road.z<1.5)
                {
                    float d=abs(i.road.x);
                    float edge=d+(patch-.5)*1.41+(brush-.5)*.61+(grain-.5)*.28;
                    opacity=(1-smoothstep(1.65,2.33,edge))*smoothstep(0,1.12,i.road.w+(patch-.5)*.38);
                    float rut=abs(d-.9+(patch-.5)*.19);
                    c=lerp(float3(.66,.46,.276),float3(.854,.706,.42),n);
                    c-=.08*(1-smoothstep(.13,.22,rut));
                    c+=.056*(1-smoothstep(.05,.1,abs(rut-.26)));
                    c-=.128*chips;
                    c+=.081*fleck(z*float2(1.3,3),.4);
                    c+=(grain-.5)*.024;
                }
                else
                {
                    float d=abs(i.road.x);
                    float edge=d+.16*(brush-.5)+.31*(patch-.5)+.105*(grain-.5);
                    opacity=1-smoothstep(5.12,5.62,edge+(patch-.5)*.45);
                    float road=1-smoothstep(4.62,4.71,edge);
                    float3 dirt=float3(.766,.569,.323)+.139*(patch-.5)-.18*chips;
                    float3 asphalt=float3(.462,.469,.537)+.035*(patch-.5)+.09*(large-.5)+.015*(grain-.5);
                    float worn=abs(d-2.1);
                    asphalt-=.034*(1-smoothstep(.18,.39,abs(worn-.82)));
                    // Meandering seams and occasional fragments of chipped paint.
                    float crack=abs(noise(z*.78+brush*.09)-.485);
                    asphalt-=.153*(1-smoothstep(.002,.018,crack))*smoothstep(.69,.78,large);
                    asphalt-=.045*chips;
                    float white=1-smoothstep(.046,.079,abs(d-4.17));
                    asphalt=lerp(asphalt,float3(.844,.773,.588),white*step(.17,grain+brush*.18)*.76);
                    float paint=1-smoothstep(.081,.111,abs(d-.185));
                    float damage=step(.25,grain*.45+brush*.52+patch*.24);
                    float3 ochre=lerp(float3(.91,.55,.105),float3(1,.803,.20),patch);
                    asphalt=lerp(asphalt,ochre,paint*damage);
                    c=lerp(dirt,asphalt,road);
                    c-=(1-smoothstep(.048,.125,abs(edge-4.72)))*float3(.33,.259,.158);
                }
                float2 side=_Field.xy-abs(world);
                float border=min(side.x,side.y);
                float shadow=1-smoothstep(-2.2,.2,border+(brush-.5)*.31);
                c=lerp(c,float3(.069,.092,.149),.84*shadow);
                if(border<0 && border>-.14) c=float3(.92,.63,.11);
                #ifndef UNITY_COLORSPACE_GAMMA
                    c=GammaToLinearSpace(c);
                #endif
                return fixed4(c,opacity);
            }
            ENDCG
        }
    }
}
