Shader "Vesper/DepthCopy"{
 Properties { _MainTex("Scene",2D)="black"{} }
 SubShader{
  Cull Off ZTest Always ZWrite Off
  Pass{
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex vert_img
   #pragma fragment f
   #include "UnityCG.cginc"
   Texture2D<float> _ZInput;
   float f(v2f_img i):SV_Target{return _ZInput.Load(int3(i.pos.xy,0));}
   ENDCG
  }
  Pass{
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex vert_img
   #pragma fragment f
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 f(v2f_img i):SV_Target{
      float d=tex2D(_MainTex,i.uv).r;
      float v=.065/max(.0003,d+.00052);
      return float4(saturate(v/float3(14.,21.,40.)),1.);
   }
   ENDCG
  }
 }
}
