Shader "Vesper/DepthLight"{
 Properties{
  _TraumaData("Local channels",2D)="black"{}
  _TraumaCount("Channels",Float)=0
  _TraumaLo("Aperture bound low",Vector)=(0,0,0,0)
  _TraumaHi("Aperture bound high",Vector)=(0,0,0,0)
  _HalfSpace("Cross section",Vector)=(0,0,0,0)}
 SubShader{
  Pass{
   Cull Off ZWrite On
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local __ ATELIER_MOTION
   #include "UnityCG.cginc"
   #include "Trauma.cginc"
   #ifdef ATELIER_MOTION
    StructuredBuffer<uint> _PoseBank;
    uint _PoseA,_PoseB;
    float _PoseT;
    float3 deltaAt(uint k){
        uint x=_PoseBank[k],y=_PoseBank[k+1];
        return f16tof32(uint3(x&65535u,x>>16,y&65535u));
    }
   #endif
   float4 _HalfSpace;
   float4 vert(float4 v:POSITION,float bank:TEXCOORD3,out float section:TEXCOORD0,out float3 rest:TEXCOORD1):SV_POSITION{
    rest=v.xyz;
    section=dot(v,_HalfSpace);
    #ifdef ATELIER_MOTION
      uint i=(uint)(bank+.1)*3u;
      v.xyz+=lerp(deltaAt(i+_PoseA),deltaAt(i+_PoseB),_PoseT);
    #endif
    return UnityObjectToClipPos(v);
   }
   float frag(float4 p:SV_POSITION,float section:TEXCOORD0,float3 rest:TEXCOORD1):SV_Target{
    TraumaClip(rest);
    clip(section);
   #if defined(UNITY_REVERSED_Z)
   return 1-p.z;
   #else
   return p.z;
   #endif
   }
   ENDCG
  }
 }
}


