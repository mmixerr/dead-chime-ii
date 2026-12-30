Shader "Vesper/Resolve"{
 Properties { _MainTex ("Main",2D)="black"{} }
 SubShader{
  Pass{
   Cull Off ZTest Always ZWrite Off
   CGPROGRAM
   #pragma target 4.5
   #pragma fragment frag
   #pragma vertex vert_img
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _Ratios;
   float4 frag(v2f_img i):SV_Target{
       float2 uv=i.uv;
       float3 center=tex2D(_MainTex,uv).rgb;
       if (_Ratios.x<1.002) return float4(center,1.);
       // Four rotated subpixel taps followed by a mild, contrast-limited detail pass.
       float r=.312*_Ratios.x;
       float2 a=_Ratios.zw*float2(.92388,.382683)*r;
       float2 b=_Ratios.zw*float2(-.382683,.92388)*r;
       float3 p=tex2D(_MainTex,uv+a).rgb,q=tex2D(_MainTex,uv-a).rgb;
       float3 k=tex2D(_MainTex,uv+b).rgb,l=tex2D(_MainTex,uv-b).rgb;
       float3 mean=(p+q+k+l)*.25;
       float3 mix=lerp(center,mean,min(1.,_Ratios.y*1.72+.35));
       float2 rad=_Ratios.zw*1.49;
       float3 far=(tex2D(_MainTex,uv+float2(rad.x,0)).rgb+tex2D(_MainTex,uv-float2(rad.x,0)).rgb+
           tex2D(_MainTex,uv+float2(0,rad.y)).rgb+tex2D(_MainTex,uv-float2(0,rad.y)).rgb)*.25;
       float3 limit=min(mix,1.-mix);
       float3 micro=clamp((mix-far)*.177,-limit*.26,limit*.23);
       return float4(saturate(mix+micro),1);
   }
   ENDCG
  }

  Pass{
   Cull Off ZTest Always ZWrite Off
   CGPROGRAM
   #pragma target 4.5
   #pragma fragment midpoint
   #pragma vertex vert_img
   #include "UnityCG.cginc"
   sampler2D _MainTex,_Prior,_Velocity;
   float2 flow(float2 uv){return tex2Dlod(_Velocity,float4(uv,0,0)).rg*float2(1,-1);}
   float4 midpoint(v2f_img i):SV_Target{
     float2 uv=i.uv;
     float2 v=flow(uv);
     float2 a=uv-v*.5;
     float2 v1=flow(a);
     float2 b=uv-v1*.5;
     float2 v2=flow(b);
     float2 mv=dot(v2-v1,v2-v1)<dot(v1-v,v1-v)?v1:v;
     float2 now=uv-mv*.5,old=uv+mv*.5;
     float3 n=tex2D(_MainTex,now).rgb;
     float3 o=tex2D(_Prior,old).rgb;
     float mismatch=length(n-o);
     float reject=max(smoothstep(.12,.48,mismatch),smoothstep(.002,.016,length(flow(now)-mv)));
     float3 c=lerp(o,n,.5+.5*reject);
     float2 edge=min(min(now,old),1-max(now,old));
     float safe=smoothstep(0,.003,min(edge.x,edge.y))*(1-smoothstep(.06,.16,length(mv)));
     return float4(lerp(tex2D(_MainTex,uv).rgb,c,safe),1);
   }
   ENDCG
  }
 }
}
