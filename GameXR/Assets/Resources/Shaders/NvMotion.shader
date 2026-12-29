Shader "DeadChime/NvMotion"{
 SubShader{Cull Off ZTest Always ZWrite Off
  Pass{
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex vert_img
   #pragma fragment velocity
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   Texture2D<float4> _ActorImage;
   StructuredBuffer<float4> _FlowMatrices;
   float _FlowCount;
   float4x4 _OldFrame,_InverseCurrent,_LastCamera;
   float4 _SampleShift;
   float2 velocity(v2f_img i):SV_Target {
      float2 uv=i.uv-_SampleShift.xy;
      float z=tex2D(_MainTex,i.uv).r;
      float4 src=float4(uv*2.-1.,z,1.);
      float4 clip=mul(_OldFrame,src);
      float id=-_ActorImage.Load(int3(i.pos.xy,0)).a;
      [branch] if(id>=1.&&id<=_FlowCount&&frac(id)==0.){
        uint row=3u*((uint)id-1u);
        float4 p=mul(_InverseCurrent,src);
        float4 prev=float4(dot(_FlowMatrices[row],p),dot(_FlowMatrices[row+1],p),dot(_FlowMatrices[row+2],p),p.w);
        clip=mul(_LastCamera,prev);
      }
      float2 old=clip.xy/max(1e-5,clip.w)*.5+.5;
      return clamp((old-uv)*float2(1,-1),-1.,1.);
   }
   ENDCG
  }
 }
}
