Shader "Vesper/WorldAir"{
 Properties { _Realm ("Chapter",Float)=1 }
 SubShader {
  Tags {"Queue"="Transparent+6" "RenderType"="Transparent" "DisableBatching"="True"}
  Pass {
   Cull Off ZWrite Off Blend One One
   CGPROGRAM
   #pragma target 4.5
   #pragma multi_compile_local __ WORLD_SWAY
   #pragma vertex airVert
   #pragma fragment airFrag
   #include "Lumen.cginc"
   float _Realm;
   #ifdef WORLD_SWAY
   float4x4 _HallPose[16];
   #endif
   struct app { float4 vertex:POSITION; float3 data:NORMAL; float2 uv:TEXCOORD0; float4 color:COLOR; };
   struct vary {float4 clip:SV_POSITION;float2 uv:TEXCOORD0;float3 col:TEXCOORD1;float2 kind:TEXCOORD2;};
   vary airVert(app a){
       vary o;
       float3 p=mul(unity_ObjectToWorld,a.vertex).xyz;
       float3 right=UNITY_MATRIX_V[0].xyz;
       float3 up=UNITY_MATRIX_V[1].xyz;
       float type=a.data.x,w=a.data.y,seed=a.data.z;
       #ifdef WORLD_SWAY
       int group=(int)floor(type*.0625);
       type-=group*16.;
       if(group>0)p=mul(_HallPose[group],float4(p,1.)).xyz;
       #endif
       float t=_Clock;
       float gain=1.-_Dark*.95;
       float3 center=p;
       float3 col=a.color.rgb*a.color.rgb;
       float2 uv=a.uv;
       if(type==2.){
           float ice=1.-step(2.5,_Realm);
           float speed=.058+.063*frac(seed*3.1);
           float f=frac(p.y/12.+t*speed*(1.-2.*ice));
           p.y=12.*f;
           p.x+=.66*sin(seed+t*.73)+.25*sin(p.y*1.16+seed);
           p.z+=.48*cos(t*1.07+seed*3.31)+.088*p.y;
           float spin=.54+.46*sin(seed+t*2.7);
           gain*=smoothstep(0.,.079,f)*smoothstep(1.,.82,f)*(.19+.89*spin);
           gain*=lerp(1.23,.64,ice);
           p+=w*(right*uv.x*(.52+.45*spin)+up*uv.y);
       }else{
           if(type<1.5&&abs(abs(p.x)-6.32)<.03)gain*=1.-occluder(float4(p,1.04));
           if(_Realm>1.5&&_Realm<2.5)gain*=type<.5?.62:.54;
           if(_Realm>2.5)gain*=.84;
           if(type<.5){
               p+=right*uv.x*w*.81+float3(0.,(uv.y+.42)*w,0.);
           }else{
               p+=(right*uv.x+up*uv.y)*w;
               gain*=.905+.071*sin(t*4.44+seed)+.066*cos(t*7.02+seed);
               if(type==3.)gain*=.63;
               else if(abs(p.x)>10.||p.z>19.)gain*=.43;
           }
       }
       float dist=distance(_WorldSpaceCameraPos,type==2.?p:center);
       gain*=smoothstep(.76,2.38,dist)*(1.-smoothstep(12.,46.,dist)*.75);
       // Completely hidden flames would otherwise shade a large area when
       // the camera approaches a bowl. Collapse all of its corners together.
       o.clip=mul(UNITY_MATRIX_VP,float4((type!=2.&&gain<.003)?center:p,1));
       o.col=col*gain;
       o.uv=uv;
       o.kind=float2(type,seed);
       return o;
   }
   float4 airFrag(vary i):SV_Target{
       float2 q=i.uv;
       float r2=dot(q,q);
       float3 c=i.col;
       [branch]if(i.kind.x<.5){
           float t=_Clock;
           float2 st=q*float2(2.6,2.4)+float2(i.kind.y,-t*1.94);
           float curl=noise2(st)+.41*noise2(st*2.3+t*.42);
           float h=q.y+.98;
           float x=q.x+.084*sin(4.*h-t*3.6+i.kind.y)+.26*(curl-.61);
           float tongues=noise2(st*2.83+curl);
           float f=saturate(1.1-.58*h-abs(x)*(1.36+.73*h)+.85*(tongues-.47)+.52*(curl-.54));
           f*=smoothstep(-1.,-.74,q.y)*smoothstep(1.,.22,q.y)*smoothstep(.94,.54,abs(q.x));
           float core=_Realm<2.5?.105:.29;
           c=lerp(c,c.bgr*core+c,smoothstep(.57,.98,f))*(f*f*10.+.31*f);
       }else if(i.kind.x<1.5||i.kind.x>2.5){
           float ring=saturate(1.-sqrt(r2));
           c*=1.32*ring*ring*ring*ring+.088*ring*ring;
       }else{
           float flake=saturate(1.-r2);
           c*=flake*flake;
       }
       return float4(c,1);
   }
   ENDCG
  }
 }
}
