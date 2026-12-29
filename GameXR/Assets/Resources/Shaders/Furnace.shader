Shader "Vesper/Furnace"{
 Properties{
  _Kind ("Kind",Float)=0
  _Gain ("Gain",Float)=1
 }
 SubShader{
  Tags{"Queue"="Transparent+6" "RenderType"="Transparent" "DisableBatching"="True"}
  Pass{
   Cull Off ZWrite Off Blend One One
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Lumen.cginc"
   float _Kind,_Gain;
   struct app{float4 pos:POSITION;float2 uv:TEXCOORD0;float4 col:COLOR;};
   struct vin{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 col:TEXCOORD1;float seed:TEXCOORD2;float3 world:TEXCOORD3;};
   vin vert(app a){
       vin o;
       float3 p=mul(unity_ObjectToWorld,a.pos).xyz;
       o.seed=p.x*3.13+p.z*.55;
       float3 camX=UNITY_MATRIX_V[0].xyz;
       float3 camY=UNITY_MATRIX_V[1].xyz;
       if (_Kind<.5){
        p+=camX*a.uv.x+float3(0,a.uv.y,0);
       }else{
        p+=camX*a.uv.x+camY*a.uv.y;
       }
       o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
       o.uv=a.uv;
       o.col=a.col;
       float3 center=mul(unity_ObjectToWorld,a.pos).xyz;
       o.col.a=1.-occluder(float4(center,1.04));
       o.world=p;
       return o;
   }
   float4 frag(vin i):SV_Target{
       float t=_Clock+i.seed;
       float3 c=0;
       float fade=1.-_Dark*.95;
       if(_Kind<.5){
           float x=i.uv.x,y=i.uv.y;
           float2 coords=float2(x*3.26+i.seed,y*1.72-_Clock*2.7);
           float whirl=fbm(coords+float2(0,1.67));
           float b=x+.17*sin(y*5-t*4.6)*(y*.91+.16)+.235*(whirl-.52);
           float fire=fbm(coords+float2(.7*whirl,0));
           float mask=y*(.55+.12*sin(5*t))+.94*abs(b)*abs(b)+abs(b)*.68;
           float f=.85+1.6*(fire-.54)-mask;
           f*=smoothstep(-.19,.18,y)*smoothstep(2.23,1.28,y)*smoothstep(.97,.57,abs(x));
           float m=saturate(f);
           c=lerp(float3(1.,.017,.001),float3(1.,.34,.005),saturate(f*3.4));
           c=lerp(c,float3(1.,.92,.47),smoothstep(.36,.85,f));
           c*=m*13.*smoothstep(.02,.128,m);
           c+=.25*float3(1,.15,.003)*exp(-4*dot(float2(x,y*.52),float2(x,y*.52)));
       }else{
           float f=saturate(1.-length(i.uv)*.4);
           c=float3(1,.178,.017)*(pow(f,4)*1.32+pow(f,1.3)*.07)*(.88+.14*sin(t*7.7));
       }
       float dist=distance(_WorldSpaceCameraPos,i.world);
       c*=_Gain*fade*(1.-smoothstep(4.,49.,dist)*.75);
       return float4(c*i.col.a*smoothstep(.57,1.62,dist),1);
   }
   ENDCG
  }
 }
}
