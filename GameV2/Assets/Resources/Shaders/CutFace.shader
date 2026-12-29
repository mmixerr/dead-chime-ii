Shader "Vesper/CutFace" {
 SubShader {
  Tags { "Queue"="Geometry-48" "RenderType"="Opaque" "DisableBatching"="True" }
  Pass {
   Tags { "LightMode"="ForwardBase" }
   Cull Off ZWrite On
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex cutVertex
   #pragma fragment cutFragment
   #include "Lumen.cginc"
   float _FlowSlot;
   struct CutIn {
       float4 vertex:POSITION;
       float3 normal:NORMAL;
       float2 uv:TEXCOORD0;
       float4 tint:COLOR;
   };
   struct CutPixel {
       float4 screen:SV_POSITION;
       float3 world:TEXCOORD0;
       float3 normal:TEXCOORD1;
       float3 local:TEXCOORD2;
       float2 uv:TEXCOORD3;
       float4 tint:TEXCOORD4;
   };
   CutPixel cutVertex(CutIn i) {
       CutPixel o;
       o.screen=UnityObjectToClipPos(i.vertex);
       o.world=mul(unity_ObjectToWorld,i.vertex).xyz;
       o.normal=UnityObjectToWorldNormal(i.normal);
       o.local=i.vertex.xyz;
       o.uv=i.uv;
       o.tint=i.tint;
       return o;
   }
   // The sharp lobe follows the light source. Broaden it on thin strands
   // and at distance, keeping the total brightness bounded.
   float3 tissueLight(float3 al,float3 n,float3 v,float3 l,float power,float wet) {
       float nl=dot(n,l);
       float3 h=normalize(l+v+float3(0,.00001,0));
       float gloss=pow(saturate(dot(n,h)),power);
       float g=gloss*(.13+.012*power)*(.21+.79*wet);
       float3 wrap=al*float3(.27,.071,.047)*saturate(-nl);
       return al*saturate(nl*.87+.13)+wrap+g*saturate(nl*2.7);
   }
   float3 cutLocal(float4 source,float3 p,float3 al,float3 n,float3 v,float power,float wet) {
       float3 l=source.xyz-p;
       float d2=dot(l,l)+.01;
       return source.w/(d2+.49)*tissueLight(al,n,v,l*rsqrt(d2),power,wet);
   }
   float4 cutFragment(CutPixel i):SV_Target {
       float3 p=i.world;
       float3 eye=_WorldSpaceCameraPos-p;
       float dist=max(.0001,length(eye));
       float3 v=eye/dist;
       float3 baseN=normalize(i.normal);
       baseN*=dot(baseN,v)<0?-1.:1.;
       float2 q=i.local.xz+i.local.y*float2(.37,-.69);
       float wet=i.tint.a;
       float pool=smoothstep(.86,.99,wet);
       float bone=1.-smoothstep(.26,.46,wet);
       float meat=1.-pool-bone;
       float texel=max(length(ddx(q)),length(ddy(q)));
       float detail=1.-smoothstep(.005,.029,texel);
       float cloud=noise2(q*6.4);
       float scatter=noise2(q*19.8+cloud);
       float2 along=i.uv;
       along.y+=.039*(cloud-.5)+.011*(scatter-.5);
       float bundle=noise2(along*float2(7.7,62.));
       float fibres=noise2(along*float2(20.3,188.)+2.6*bundle);
       float grain=noise2(q*113.);
       float pore=smoothstep(.62,.85,grain)*detail;
       float streak=(bundle-.5)*.51+(fibres-.5)*.88*detail;
       float membrane=smoothstep(.65,.94,bundle+.39*(cloud-.5))*(.2+.8*detail)*meat;
       float3 al=i.tint.rgb*(.76+.39*cloud+.19*(scatter-.5)+streak*meat);
       al+=float3(.255,.128,.081)*membrane;
       al*=1.-bone*(.73*pore+.35*smoothstep(.67,.92,scatter));
       float vein=1.-smoothstep(.007,.053,abs(scatter-.51));
       al*=1.-.33*vein*detail*meat;
       // Derivatives of the local height field perturb the world normal.
       // The surface detail remains fixed when the two halves tumble.
       float bump=meat*(.56*streak+.17*scatter)+bone*(grain*.27-pore*.49)+pool*.12*scatter;
       float3 tx=ddx(p),ty=ddy(p);
       float3 rx=cross(ty,baseN),ry=cross(baseN,tx);
       float det=dot(tx,rx);
       float3 grad=ddx(bump)*rx+ddy(bump)*ry;
       float3 n=normalize(baseN-sign(det)*grad*(.00069*detail/max(abs(det),1.e-10)));
       float3 dn=ddx(baseN),dm=ddy(baseN);
       float variance=saturate(dot(dn,dn)+dot(dm,dm));
       float power=lerp(17.,lerp(31.,154.,wet*wet),(1.-variance)*(.42+.58*detail));
       float shade=shadow(p,baseN);
       float cavity=lerp(.59,1.,smoothstep(.006,.116,i.local.y));
       float3 sky=lerp(float3(.21,.141,.129),float3(.331,.376,.542),n.y*.5+.5);
       float3 light=al*sky*(1.-.5*_Dark+_Lightning);
       light+=tissueLight(al,n,v,moonDir(),power,wet)*colorMoon()*(.13+1.57*shade);
       light+=tissueLight(al,n,v,normalize(float3(.49,.85,-.74)),power,wet)*float3(.55,.61,.702)*(1.-.34*_Dark);
       light+=tissueLight(al,n,v,normalize(float3(-.94,.37,-.51)),power,wet)*colorMoon()*.61;
       float3 fire=0.;
       [unroll]for(int j=0;j<8;j++){
           float3 delta=_Fire[j].xyz-p;
           float d2=dot(delta,delta)+.16;
           [branch]if(d2<165. && _Fire[j].w>0.){
               float fall=saturate(1.-d2/165.);
               fire+=tissueLight(al,n,v,delta*rsqrt(d2),power,wet)*(fall*fall*_Fire[j].w/(d2+.62));
           }
       }
       light+=colorTorch()*(.94*fire+cutLocal(_Lantern,p,al,n,v,power,wet));
       light+=_FlashColor.rgb*cutLocal(_Flash,p,al,n,v,power,wet);
       light+=float3(1.,.165,.019)*cutLocal(_RuneLight,p,al,n,v,power,wet);
       light+=float3(.8,.022,.005)*cutLocal(_Plume,p,al,n,v,power,wet);
       // Sky and fire reflections stay on the wet meniscus even in shadow.
       float3 r=reflect(-v,n);
       float grazing=pow(1.-saturate(dot(v,n)),4.);
       float window=pow(saturate(1.-abs(r.y-.39)*1.54),6.)*pow(abs(r.z),4.);
       float flame=pow(saturate(1.-abs(r.y-.065)),17.)*(.58+.42*cos(r.x*19.+p.z));
       float3 reflection=colorMoon()*(.038+.35*window+.13*pow(saturate(r.y),9.));
       reflection+=colorTorch()*.19*flame;
       float3 result=light*cavity+reflection*(.12+.88*wet*wet)*(.57+1.44*grazing);
       return float4(max(0.,haze(result,p,v,dist)),_FlowSlot);
   }
   ENDCG
  }
  Pass {
   Tags { "LightMode"="ShadowCaster" }
   Cull Off ZWrite On
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex cutDepth
   #pragma fragment cutShadow
   #include "UnityCG.cginc"
   float4 cutDepth(float4 vertex:POSITION):SV_POSITION{return UnityObjectToClipPos(vertex);}
   float4 cutShadow(float4 p:SV_POSITION):SV_Target{return 0.;}
   ENDCG
  }
 }
}
