Shader "Vesper/Motes" {
 SubShader {
  Tags { "Queue"="Transparent+9" "RenderType"="Transparent" "DisableBatching"="True" }
  Pass {
   Cull Off ZWrite Off Blend One One
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Lumen.cginc"
   struct app {float4 pos:POSITION;float2 uv:TEXCOORD0;float4 col:COLOR;};
   struct vin {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 col:TEXCOORD1;};
   vin vert(app a){
       vin o;
       float3 p=mul(unity_ObjectToWorld,a.pos).xyz;
       float3 camX=UNITY_MATRIX_V[0].xyz;
       float3 camY=UNITY_MATRIX_V[1].xyz;
       float seed=a.col.x*176;
       float t=_Clock*(.16+.31*a.col.z)+seed;
       float w=.0075+a.col.z*.018;
       if(a.col.y>.5){
           float u=frac(t);
           float sway=2.*t+seed;
           float lift=1.+5.*a.col.z;
           float3 vel=float3(.43*(sin(sway)+2.*cos(sway)*u),lift,.43*(cos(9.*u+seed)-9.*u*sin(9.*u+seed)));
           p+=float3(.43*sin(sway)*u,u*lift,.43*cos(9.*u+seed)*u);
           float2 up=normalize(float2(dot(vel,camX),dot(vel,camY))+.0001);
           float2 offset=up*a.uv.y*1.35+float2(up.y,-up.x)*a.uv.x*.52;
           p+=w*(camX*offset.x+camY*offset.y);
           o.col=colorTorch()*5.32*(1.-smoothstep(.26,1.,u))*smoothstep(0,.14,u)*(1.-_Dark);
       }else{
           p+=float3(sin(t+seed),.79*cos(.65*t),.75*cos(.8*t+seed));
           o.col=lerp(float3(.14,.28,.46),float3(.65,.48,.23),a.col.z)*pow(abs(cos(t*2.61)),5);
           float3 toFlash=p-_Flash.xyz;
           o.col+=_FlashColor.rgb*.073*_Flash.w/(.73+dot(toFlash,toFlash));
           p+=w*(camX*a.uv.x+camY*a.uv.y)*.65;
       }
       float dist=distance(p,_WorldSpaceCameraPos);
       o.col*=smoothstep(.67,2.4,dist)*(1.-smoothstep(14.,33.,dist));
       o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
       o.uv=a.uv;
       return o;
   }
   float4 frag(vin i):SV_Target{
       float r=saturate(1.-dot(i.uv,i.uv));
       return float4(i.col*r*r,0);
   }
   ENDCG
  }
 }
}
