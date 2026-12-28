Shader "LastConvoy/CountyHighway"
{
    Properties
    {
        _Curve("Road amplitude and frequency",Vector)=(1.62,.063,.68,.13)
        _County("Road half-width and seed",Vector)=(7.6,0,0,0)
        _Distance("Travel",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off ZWrite Off Blend Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Curve, _County;
            float _Distance;
            struct Raster { float4 pos:SV_POSITION; float2 ground:TEXCOORD0; };

            Raster vert(float4 vertex:POSITION)
            {
                Raster o;
                o.pos=UnityObjectToClipPos(vertex);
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
            float fleck(float2 p,float amount)
            {
                float h=hash(floor(p));
                float2 d=frac(p)-float2(.35+frac(h*7)*.28,.32+frac(h*19)*.38);
                return step(1-amount,h)*step(abs(d.x)+abs(d.y+d.x*.27),.1+frac(h*5)*.21);
            }
            float stroke(float x,float w)
            {
                return 1-smoothstep(w-.018,w+.018,abs(x));
            }
            float period(float y,float spacing)
            {
                return (frac(y/spacing+.5)-.5)*spacing;
            }

            fixed4 frag(Raster i):SV_Target
            {
                // Keep position in world units. The two sine pairs are passed
                // from the same curve used for vehicle and encounter placement.
                float y=i.ground.y+_Distance;
                float center=_Curve.x*sin(y*_Curve.y)+_Curve.z*sin(y*_Curve.w);
                float lateral=i.ground.x-center;
                float width=_County.x;
                float d=abs(lateral);
                float2 p=float2(i.ground.x,y)+_County.yz;
                float2 z=p*float2(1,1.54);
                float broad=noise(z*.115);
                float patchy=noise(z*.58);
                float brush=noise(z*float2(2.1,4.4));
                float grain=hash(floor(p*15));
                float chips=fleck(z*float2(2.7,4),.16);
                float verge=d-width+.16*(brush-.5)+.27*(patchy-.5)+.093*(grain-.5);
                float3 c;
                if(verge>0)
                {
                    // Brassy, desaturated prairie behind the inked silhouettes.
                    float n=broad*.56+patchy*.29+brush*.11+grain*.04;
                    c=lerp(float3(.36,.423,.241),float3(.64,.625,.286),smoothstep(.14,.81,n));
                    c+=step(.46,n)*float3(.028,.023,.005);
                    c-=step(n,.31)*float3(.025,.035,.008);
                    c=lerp(c,float3(.697,.531,.326)+.091*(patchy-.5),smoothstep(.63,.69,n));
                    c+=(brush-.5)*.026+(grain-.5)*.025;
                    c-=chips*float3(.12,.104,.071);
                    c+=fleck(z*float2(1.4,2.65),.27)*float3(.128,.106,.063);

                    // Packed dirt, broken gravel and tyre ruts on the shoulder.
                    float reach=verge+.72*(patchy-.5)+.43*(brush-.5)+.29*(grain-.5);
                    float3 clay=lerp(float3(.599,.399,.24),float3(.876,.723,.457),n);
                    clay+=.097*fleck(z*float2(3.6,4.4),.52)-.187*chips;
                    clay-=.057*stroke(d-width-.71+.18*(patchy-.5),.095);
                    clay-=.043*stroke(d-width-1.21+.18*(patchy-.5),.096);
                    clay+=.027*(grain-.5);
                    c=lerp(clay,c,smoothstep(1.19,1.88,reach));
                    c-=float3(.347,.28,.192)*(1-smoothstep(.015,.145,verge));
                }
                else
                {
                    // Route 07 grey-violet asphalt. Wear runs lengthwise with
                    // each pair of tyre tracks, independently of the scenery.
                    float laneWidth=width*.478;
                    float lane=abs(period(d-laneWidth*.5,laneWidth));
                    float rut=abs(lane-.223*laneWidth);
                    c=float3(.459,.466,.536)+.069*(broad-.5)+.033*(patchy-.5)+.019*(grain-.5);
                    c-=.039*(1-smoothstep(.07,.42,rut));
                    c-=.018*(1-smoothstep(.02,.155,rut));
                    c-=.04*chips;
                    c-=.053*smoothstep(width-.94,width,d);

                    // Patched rectangles and slightly lighter edges beneath paint.
                    float2 q=float2(lateral*.177,y*.123)+_County.yz;
                    float cell=hash(floor(q));
                    float2 b=abs(frac(q)-.5)-float2(.19+cell*.13,.13+.16*frac(cell*71));
                    float seam=max(b.x,b.y)+.036*(brush-.5);
                    c+=step(.84,cell)*(.025*stroke(seam,.015)-.082*(1-smoothstep(-.01,.007,seam)));
                    float split=abs(noise(z*.73+brush*.073)-.485);
                    c-=.177*(1-smoothstep(.002,.022,split))*smoothstep(.6,.8,broad);

                    // Two occasional, broken skid marks that bend into one lane.
                    float sector=floor((y+13.0)/33.5);
                    float s=hash(float2(sector,2.6));
                    float t=period(y-3.75,33.5);
                    float brake=lateral+(s>.5 ? -1:1)*laneWidth*1.4+.042*t*t;
                    float tyre=abs(abs(brake)-.93);
                    float wear=1-smoothstep(2.2,5.3,abs(t));
                    float tread=stroke(tyre,.141)-.47*stroke(tyre,.035);
                    c-=wear*tread*(.097+.035*step(.5,frac(y*5.7)))*step(.24,s);

                    // Weathered paint. The outside rumble grooves provide near
                    // motion references without putting visual clutter in lanes.
                    float damage=smoothstep(.196,.26,grain*.45+brush*.54+patchy*.2);
                    float shoulder=width-d;
                    float cuts=stroke(shoulder-.235,.116);
                    c-=cuts*stroke(period(y,.47),.112)*.145;
                    c+=cuts*stroke(period(y+.114,.47),.028)*.083;
                    float outer=stroke(shoulder-.554,.069);
                    float dash=stroke(d-laneWidth,.072)*stroke(period(y,5.21),1.14);
                    float3 ivory=lerp(float3(.772,.742,.63),float3(1,.949,.783),patchy);
                    c=lerp(c,ivory,(outer+dash)*damage*.88);

                    float yellow=stroke(d-.176,.081);
                    float3 ochre=lerp(float3(.939,.576,.103),float3(1,.829,.189),patchy);
                    c-=.102*stroke(d-.176,.106);
                    c=lerp(c,ochre,yellow*damage);
                    float stud=stroke(d,.065)*stroke(period(y,4.6),.126);
                    c=lerp(c,float3(.146,.142,.181),stud);
                    c+=float3(.8,.6,.12)*stud*stroke(period(y+.045,4.6),.041);
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                    c=GammaToLinearSpace(c);
                #endif
                return fixed4(c,1);
            }
            ENDCG
        }
    }
}
