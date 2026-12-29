Shader "Vesper/Gild"{
 Properties{
  _Atlas("Letterpress",2D)="white"{}
  _Flip("Orientation",Float)=1
  _Dims("Dimensions",Vector)=(1920,1080,0,0)
 }
 SubShader{
  Pass{
   Cull Off ZTest Always ZWrite Off Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _Atlas;
   float _Flip;
   float4 _Dims;
   struct app{float4 p:POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;};
   struct vin{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;float2 paper:TEXCOORD1;};
   vin vert(app a){
       vin s;
       s.p=float4(a.p.x*2./_Dims.x-1.,(1.-a.p.y*2./_Dims.y)*_Flip,0,1);
       s.paper=a.p.xy;
       s.uv=a.uv;s.c=float4(GammaToLinearSpace(a.c.rgb),a.c.a);return s;
   }
   float grain(float2 p){
       float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
       q+=dot(q,q.yzx+33.33);
       return frac((q.x+q.y)*q.z);
   }
   float4 frag(vin i):SV_Target{
       float2 v=i.uv;
       float4 dye=i.c;
       // A reserved U interval selects the engraving technique. Plain ink (-1)
       // and type share the mesh with the cast iron and the pools of light.
       if(v.x< -7.){
           float radius=-v.x-8.;
           dye.a*=saturate(radius+.5-abs(v.y))-saturate(.5-radius-abs(v.y));
       }else if(v.x< -3.5){
           float2 d=float2(v.x+5,v.y);
           float k=saturate(1.-dot(d,d));
           dye.a*=k*k*k;
       }else if(v.x< -1.5){
           float n=grain(floor(i.paper));
           float grit=grain(floor(i.paper*float2(.21,1.3)));
           float ridge=1.-abs(v.y*2.-1.);
           dye.rgb*=.64+.51*ridge+.36*n+.22*grit;
           dye.rgb+=.0025*max(0.,n+grit-1.08);
       }else if(v.x>=0.){
           float foil=step(1.5,v.x);
           float glyph=tex2D(_Atlas,v-float2(foil*2.,0.)).r;
           dye.a*=saturate((glyph-.085)*1.30);
           if(foil>.5){
               float n=grain(floor(i.paper));
               float stripe=.5+.5*cos(i.paper.y*.086+i.paper.x*.005);
               dye.rgb*=lerp(float3(.65,.48,.31),float3(1.,.98,.96),stripe*.76+.24*n);
               dye.rgb+=.19*saturate(1.-abs(glyph-.58)*3.);
           }
       }
       return dye;
   }
   ENDCG
  }
 }
}
