Shader "Vesper/VrGuide" {
 SubShader {
  Tags {"Queue"="Transparent+28" "RenderType"="Transparent"}
  Pass {
   Blend SrcAlpha One
   ZWrite Off Cull Off
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct vout {float4 pos:SV_POSITION; float4 c:COLOR0;};
   vout vert(float4 p:POSITION,float4 c:COLOR0){vout o;o.pos=UnityObjectToClipPos(p);o.c=c;return o;}
   float4 frag(vout i):SV_Target{return i.c*float4(2.4,1.9,1.44,.83);}
   ENDCG
  }
 }
}
