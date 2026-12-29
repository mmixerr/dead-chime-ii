Shader "Vesper/TraumaLining" {
 Properties {
  _HalfSpace("Cross section",Vector)=(0,0,0,0)
  _BossFade("Veil",Float)=0
  _LiningBores("Bores",Float)=0
  _LiningMap("Intersections",2D)="black"{}
 }
 SubShader {
  Tags { "Queue"="Geometry-48" "RenderType"="Opaque" "DisableBatching"="True" }
  Cull Off ZWrite On
  CGINCLUDE
   #include "Lumen.cginc"
   float4 _HalfSpace;
   float _BossFade,_FlowSlot,_LiningBores;
   Texture2D<float4> _LiningMap;

   struct WallIn {
       float4 vertex:POSITION;
       float3 normal:NORMAL;
       float4 q:TEXCOORD0;
       UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct WallPixel {
       float4 screen:SV_POSITION;
       float3 world:TEXCOORD0;
       float3 normal:TEXCOORD1;
       float4 local:TEXCOORD2;
       float4 q:TEXCOORD3;
       UNITY_VERTEX_OUTPUT_STEREO
   };
   WallPixel wallVertex(WallIn i){
       UNITY_SETUP_INSTANCE_ID(i);
       WallPixel o;
       UNITY_INITIALIZE_OUTPUT(WallPixel,o);
       UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
       o.screen=UnityObjectToClipPos(i.vertex);
       o.world=mul(unity_ObjectToWorld,i.vertex).xyz;
       o.local=i.vertex;
       o.normal=UnityObjectToWorldNormal(i.normal);
       o.q=i.q;
       return o;
   }
   void wallClip(WallPixel i){
       clip(dot(_HalfSpace,i.local));
       if(_BossFade>.005)clip(hash(floor(i.screen.xy))-_BossFade);
       // The narrowest fold stays outside .86 radii. Remove only walls
       // entering a neighbouring bore, keeping the lips of both intact.
       [branch] if(_LiningBores>1.){
           [loop] for(int k=0;k<(int)_LiningBores;k++){
               float t=dot(_LiningMap.Load(int3(2,k,0)),i.local);
               if(t<-.04 || t>1.04)continue;
               float2 xy=float2(dot(_LiningMap.Load(int3(0,k,0)),i.local),
                                dot(_LiningMap.Load(int3(1,k,0)),i.local));
               clip(dot(xy,xy)-.84*.84);
           }
       }
   }
  ENDCG

  Pass {
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex wallVertex
   #pragma fragment wallShade
   #pragma multi_compile_instancing

   float3 tissue(float3 al,float3 n,float3 v,float3 l,float power,float sheen){
       float nl=dot(n,l);
       float3 h=normalize(v+l+float3(0,.00001,0));
       float spec=pow(saturate(dot(n,h)),power)*sheen*saturate(nl*3.);
       return al*(saturate(.81*nl+.19)+float3(.22,.047,.03)*saturate(-nl))+spec;
   }
   float3 nearLight(float4 src,float3 p,float3 al,float3 n,float3 v,float power,float sheen){
       float3 d=src.xyz-p;
       float d2=dot(d,d)+.0001;
       return tissue(al,n,v,d*rsqrt(d2),power,sheen)*(src.w/(.5+d2));
   }
   float4 wallShade(WallPixel i,bool frontFace:SV_IsFrontFace):SV_Target {
       UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
       wallClip(i);
       float3 p=i.world;
       float3 eye=_WorldSpaceCameraPos-p;
       float dist=max(.0001,length(eye));
       float3 v=eye/dist;
       // A smooth rim normal can cross grazing between the two eyes even
       // when both see the same triangle face. Orient the entire face once.
       float3 baseN=normalize(i.normal)*(frontFace?1.:-1.);

       // Coordinates travel with the mesh, including mirrored joints.
       // Suppress subpixel strands and broaden highlights with footprint.
       float3 q=i.q.xyz;
       float footprint=max(length(ddx(q)),length(ddy(q)));
       float detail=1.-smoothstep(.017,.116,footprint);
       float2 field=q.xy+float2(.33,-.57)*q.z;
       float clot=noise2(field*2.7);
       float bundle=noise2(q.xy*6.4+q.z*float2(.8,2.1)+1.4*clot);
       float fibre=noise2(q.xy*22.+float2(2.4,-3.6)*q.z+bundle*2.4);
       float strand=(fibre-.5)*detail;
       float membrane=smoothstep(.71,.96,bundle+.29*strand)*smoothstep(.29,.64,clot);
       float vein=1.-smoothstep(.009,.058,abs(clot+.072*strand-.4));
       float lip=1.-smoothstep(.035,.41,i.q.w);
       float wet=saturate(.12+.68*clot+.39*strand+.24*lip);
       float3 al=lerp(float3(.054,.002,.006),float3(.385,.029,.022),.61*bundle+.39*clot);
       al*=max(.25,.84+.5*strand-.41*vein*detail+.24*lip);
       al+=float3(.235,.103,.071)*membrane;

       float height=.43*bundle+.21*strand-.15*vein+.22*membrane;
       float3 dx=ddx(p),dy=ddy(p);
       float3 rx=cross(dy,baseN),ry=cross(baseN,dx);
       float det=dot(dx,rx);
       float3 grad=ddx(height)*rx+ddy(height)*ry;
       float3 n=normalize(baseN-sign(det)*grad*(.00078*detail/max(abs(det),1.e-10)));
       float3 a=ddx(baseN),b=ddy(baseN);
       float clarity=(1.-saturate(dot(a,a)+dot(b,b)))*(.33+.67*detail);
       float power=lerp(24.,174.,clarity*wet);
       float sheen=(.11+1.15*wet*wet)*(.18+.82*clarity);
       float3 sky=lerp(float3(.166,.09,.078),float3(.281,.339,.461),.5+.5*n.y);
       float3 lit=al*sky*(1.-.52*_Dark+_Lightning);
       lit+=tissue(al,n,v,moonDir(),power,sheen)*colorMoon()*(.13+1.53*shadow(p,baseN));
       lit+=tissue(al,n,v,normalize(float3(.49,.85,-.74)),power,sheen)
            *float3(.48,.54,.62)*(1.-.33*_Dark);
       float3 fire=0.;
       [unroll] for(int j=0;j<8;j++){
           float3 d=_Fire[j].xyz-p;
           float d2=dot(d,d)+.001;
           float fall=saturate(1.-d2/165.);
           fire+=tissue(al,n,v,d*rsqrt(d2),power,sheen)*(_Fire[j].w*fall*fall/(d2+.78));
       }
       lit+=colorTorch()*(.94*fire+nearLight(_Lantern,p,al,n,v,power,sheen));
       lit+=_FlashColor.rgb*nearLight(_Flash,p,al,n,v,power,sheen);
       lit+=float3(1.,.165,.019)*nearLight(_RuneLight,p,al,n,v,power,sheen);
       lit+=float3(.8,.022,.005)*nearLight(_Plume,p,al,n,v,power,sheen);

       float3 r=reflect(-v,n);
       float glint=pow(saturate(1.-abs(r.y-.39)*1.6),9.)*pow(abs(r.z),4.);
       lit+=colorMoon()*sheen*(.009+.166*glint)*(.35+pow(1.-saturate(dot(n,v)),4.));
       // Distance to the nearer mouth, never a disc or alpha-filled centre.
       float cavity=.058+.942*exp2(-2.51*max(0.,i.q.w)*(.88+.21*clot));
       return float4(max(0.,haze(lit*cavity,p,v,dist)),_FlowSlot);
   }
   ENDCG
  }
  Pass {
   Tags { "LightMode"="ShadowCaster" }
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex wallVertex
   #pragma fragment wallDepth
   #pragma multi_compile_instancing
   float4 wallDepth(WallPixel i):SV_Target {
       UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
       wallClip(i);
       return 0.;
   }
   ENDCG
  }
 }
}
