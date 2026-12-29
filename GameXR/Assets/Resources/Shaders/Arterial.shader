Shader "Vesper/Arterial" {
 SubShader {
  Tags { "Queue"="Geometry+31" "DisableBatching"="True" "RenderType"="Opaque" }
  Pass {
   Cull Off ZWrite On
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Lumen.cginc"
   struct vtx {float4 pos:POSITION;float3 n:NORMAL;float4 tint:COLOR;};
   struct result {
       float4 pos:SV_POSITION;
       float3 w:TEXCOORD0;
       float3 normal:TEXCOORD1;
       float3 tint:TEXCOORD2;
       float3 fire:TEXCOORD3;
   };
   result vert(vtx a){
       result o;
       o.pos=UnityObjectToClipPos(a.pos);
       o.w=a.pos.xyz;
       o.normal=a.n;
       o.tint=a.tint.rgb;
       // Weighted direction of the visible firelight, continuous between braziers.
       float3 light=0.;
       [unroll] for(int j=0;j<8;j++){
           float3 d=_Fire[j].xyz-o.w;
           float r=rcp(1.+dot(d,d));
           light+=d*(_Fire[j].w*r*sqrt(r));
       }
       o.fire=light;
       return o;
   }
   float4 frag(result i):SV_Target{
       float3 ray=_WorldSpaceCameraPos-i.w;
       float dist=max(.001,length(ray));
       clip(min(dist-.21,i.w.y-.006));
       float3 v=ray/dist;
       float3 n=i.normal*rsqrt(max(1.e-10,dot(i.normal,i.normal)));
       n=dot(n,v)<0.?-n:n;
       float nv=saturate(dot(n,v));
       float rim=1.-nv;
       float rim2=rim*rim;
       float3 moon=moonDir();
       float3 cold=colorMoon();
       float flux=length(i.fire);
       float3 fire=i.fire/max(.001,flux);
       float power=saturate(.31*flux);
       float3 warm=colorTorch();
       float key=saturate(.46+.54*dot(n,moon));
       float wrap=saturate(.42+.58*dot(n,fire));
       float3 reflected=reflect(-v,n);
       // Broaden tiny specular highlights while conserving the reflected energy.
       float footprint=min(1.,dot(fwidth(n),fwidth(n)));
       float focus=rcp(1.+8.*footprint);
       float pin=pow(saturate(dot(reflected,moon)),lerp(5.,57.,focus));
       float gloss=pow(saturate(dot(reflected,fire)),lerp(4.,38.,focus));
       float3 base=i.tint;
       float blood=step(base.g*2.,base.r);
       float3 translucent=base*base*(.24+.56*key+.18*wrap*power)+base*(.074+.15*rim2);
       // Absorption in the thick centre, red transmission at the thinner edge.
       float3 red=lerp(float3(.016,.00022,.00016),float3(.163,.0042,.0014),
                       saturate(.10+.47*key*key+.48*rim2+.13*power*wrap));
       red*=.51+base.r;
       float3 lit=lerp(translucent,red,blood);
       lit+=(cold*pin*.52+warm*gloss*power*.46)*sqrt(focus);
       lit+=rim2*rim2*(float3(.044,.018,.009)+.026*cold*key+.075*warm*power);
       lit*=lerp(.51,1.,smoothstep(.006,.065,i.w.y));
       return float4(lerp(lit,haze(lit,i.w,v,dist),.47),1.);
   }
   ENDCG
  }
 }
}
