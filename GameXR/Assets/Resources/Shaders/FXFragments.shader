Shader "Vesper/FXFragments" {
 SubShader {
  Tags { "Queue"="Geometry+30" "DisableBatching"="True" "RenderType"="Opaque" }
  Pass {
   Cull Off ZWrite On
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Lumen.cginc"
   struct vtx {float4 pos:POSITION;float3 normal:NORMAL;float4 tint:COLOR;float2 uv:TEXCOORD0;};
   struct result {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float4 tint:TEXCOORD1;float2 uv:TEXCOORD2;float3 smoothN:TEXCOORD3;};
   result vert(vtx a){
       result o;
       o.pos=UnityObjectToClipPos(a.pos);
       o.w=a.pos.xyz;o.tint=a.tint;o.uv=a.uv;o.smoothN=a.normal;
       return o;
   }
   float4 frag(result i):SV_Target{
       float3 ray=_WorldSpaceCameraPos-i.w;
       float dist=max(.001,length(ray));
       float3 view=ray/dist;
       float3 norm=cross(ddx(i.w),ddy(i.w));
       norm*=rsqrt(max(1.e-22,dot(norm,norm)));
       norm*=dot(view,norm)<0?-1.:1.;
       float kind=floor(.5+i.tint.a*255.);
       float3 c=i.tint.rgb;
       float pulp=(kind==1||kind==4)?1.:0.;
       float shell=(kind==7)?1.:0.;
       float metal=(kind==5||kind>=8)?1.:0.;
       float frost=(kind==6)?1.:0.;
       float wet=saturate(pulp+shell+metal+frost);
       float grain=noise2(i.uv*float2(23.,5.));
       float3 moon=moonDir();
       float3 tint=colorMoon();
       // Thin folds transmit a little warm light. Only a tiny wet highlight
       // reflects the cool key. In particular there is no emissive flesh term.
       [branch] if(pulp>.5&&c.r>2.*c.g){
           float3 n=i.smoothN*rsqrt(max(1.e-16,dot(i.smoothN,i.smoothN)));
           n=dot(n,view)<0?-n:n;
           float fiber=noise2(i.uv*float2(35.,8.)+float2(grain*.88,0.));
           float ridge=smoothstep(.55,.84,fiber);
           float facing=saturate(dot(n,view));
           float scatter=saturate(.28+.72*dot(n,moon));
           float wrap=saturate(1.-facing);
           float fold=saturate(.38*grain+.36*fiber+.28*scatter+.14*wrap);
           float3 vein=lerp(float3(.011,.00018,.00017),float3(.142,.0031,.0013),fold*fold);
           vein*=.74+.64*c.r;
           vein+=float3(.056,.0064,.0025)*ridge*scatter;
           float3 h=normalize(moon+view+float3(.0001,.0,.0));
           float glint=pow(saturate(dot(n,h)),82.)*(.06+.22*ridge);
           vein+=float3(.91,.8,.67)*glint+float3(.011,.0014,.0008)*wrap*wrap;
           vein*=lerp(.42,1.,smoothstep(.0,.062,i.w.y));
           return float4(lerp(vein,haze(vein,i.w,view,dist),.38),1);
       }
       float edge=pow(1.-saturate(dot(view,norm)),3.);
       float sun=saturate(dot(moon,norm));
       float spec=pow(saturate(dot(norm,normalize(moon+view))),lerp(11.,45.,wet));
       float3 lit=c*c*(.16+.63*tint*sun)*(.69+.56*grain);
       lit+=c*(.08+.39*pulp+.36*frost);
       lit+=tint*((.06+.71*wet)*spec+(.046+.21*wet)*edge);
       lit+=shell*edge*lerp(float3(.21,.08,.42),float3(.03,.61,.45),grain)+frost*float3(.02,.16,.37);
       lit+=metal*c*(.17+.54*saturate(dot(norm,view)));
       if(kind==5)lit*=1.-.92*smoothstep(.78,.89,i.uv.y);
       float3 light=_Flash.xyz-i.w;
       lit+=_FlashColor.rgb*c*saturate(.07*_Flash.w/(.14+dot(light,light)));
       lit*=lerp(.46,1.,smoothstep(.0,.046,i.w.y));
       return float4(haze(lit,i.w,view,dist),1);
   }
   ENDCG
  }
 }
}
