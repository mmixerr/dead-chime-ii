Shader "Vesper/Archway" {
 Properties { _Open("Awake",Float)=0 _Seed("Crypt / hive",Float)=0 }
 SubShader {
 Tags { "Queue"="Geometry+86" "RenderType"="Opaque" }
 Cull Off ZWrite On
 Pass {
 CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 #pragma target 4.5
 #include "Lumen.cginc"
 struct K{ float4 clip:SV_POSITION;float3 p:TEXCOORD0;float2 xy:TEXCOORD1;};
 float _Seed,_Open;
 K v(float4 vertex:POSITION){
    K o;o.clip=UnityObjectToClipPos(vertex);
    o.p=mul(unity_ObjectToWorld,vertex).xyz;o.xy=vertex.xy;return o;
 }
 float3 crystal(float2 p, float spin){
    float angle=atan2(p.y,p.x);
    float r=length(p);
    float tooth=abs(frac((angle+spin)*1.909859)-.5);
    float gear=smoothstep(.04,.035,abs(tooth-.161)*.23+abs(r-.67));
    float bars=smoothstep(.048,.014,tooth)*smoothstep(.15,.55,r)*smoothstep(.76,.7,r);
    float gem=smoothstep(.061,.007,abs(r-.567+.054*cos((angle+spin)*12.)));
    float filigree=abs(sin((angle+spin)*12.));
    float spoke=smoothstep(.021,.002,abs(r-(.31+.22*filigree)));
    return float3(gear+bars,gem,spoke);
 }
 float4 f(K i):SV_Target{
    float2 g=i.xy;float h=max(0.,g.y-2.67);
    float dist=length(float2(abs(g.x)+.72,h))-2.22;
    clip(-dist);
    float2 q=float2(g.x*.69,(g.y-2.13)*.466);
    float r=length(q),a=atan2(q.x,q.y);
    float t=_Clock*.185;
    float3 col0=lerp(float3(.026,.181,.367),float3(.118,.235,.051),_Seed);
    float3 col1=lerp(float3(.24,.91,1.8),float3(.93,1.17,.23),_Seed);
    float3 col2=lerp(float3(1.,1.72,2.),float3(2.,1.1,.19),_Seed);
    float3 filigree=crystal(q*float2(.75,1.),t*.64);
    float3 vault=0;
    [unroll]for(int k=0;k<3;k++){
        float f0=1.+k*.52;
        float rot=t*(.35+k*.35)-.76*r;
        float2 at=mul(float2x2(cos(rot),sin(rot),-sin(rot),cos(rot)),q)*f0;
        float b=fbm(at*2.7+float2(-t*1.7,t*.92)+k*17.);
        float wave=(1.-smoothstep(.025,.19,abs(sin((r-b-.53*t)*6.283))))*.63;
        float fissure=.21*smoothstep(.51,.68,b)+wave*.044;
        vault+=col1*fissure+col0*(.13+.47*b);
    }
    float edge=pow(saturate(1+dist*1.6),4);
    float bloom=smoothstep(.82,.0,r)*(.57+.36*sin(t*5.4));
    vault+=col1*(edge*2.+bloom*1.2);
    vault+=col2*(.073+.74*smoothstep(.15,.0,r)+.86*pow(saturate(1+dist*5.9),8));
    float3 glass=col0*.11+col1*.044*filigree.g;
    float reveal=smoothstep(.04,1.,_Open);
    float3 runes=col2*(filigree.r*.33+filigree.g*.24+filigree.b*.27);
    float3 rgb=lerp(glass,vault,reveal)+runes*(.4+reveal*.31);
    float d=length(i.p-_WorldSpaceCameraPos);
    return float4(haze(rgb,i.p,normalize(_WorldSpaceCameraPos-i.p),d),1.);
 }
 ENDCG
 }
 }
}
