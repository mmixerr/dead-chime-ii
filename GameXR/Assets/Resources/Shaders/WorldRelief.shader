Shader "Vesper/WorldRelief" {
 Properties {
  _Stone ("Surface",2D)="white"{}
  _NormalMap ("Relief",2D)="bump"{}
  _Grain ("Inclusions",2D)="white"{}
  _Realm ("Chapter",Float)=1
  _Obstacle ("Pillar",Vector)=(0,0,0,0)
 }
 SubShader {
  Tags { "Queue"="Geometry" "RenderType"="Opaque" }
  CGINCLUDE
  #include "Lumen.cginc"
  float4 _Obstacle;
  #ifdef WORLD_SWAY
  float4x4 _HallPose[16];
  #endif
  float _Realm;
  sampler2D _Stone,_NormalMap,_Grain;
  struct app { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; float4 color:COLOR; };
  struct v2f {
    float4 clip:SV_POSITION;
    float3 world:TEXCOORD0;
    float3 n:TEXCOORD1;
    float2 uv:TEXCOORD2;
    float4 dye:TEXCOORD3;
    float4 lights:TEXCOORD4;
  };
  v2f carveVert(app i){
    v2f o;
    float code=floor(i.color.a*255.+.5);
    float squeeze=0.;
    #ifdef WORLD_SWAY
     int group=(int)floor(code*.0625);
     code-=16.*group;
     [branch]if(group>0){
        float4x4 pose=_HallPose[group];
        i.vertex=mul(pose,i.vertex);
        // Pose columns carry rotation and the local scale of the breathing
        // pods. Divide by the squared scale for the inverse-transpose normal.
        float3x3 rot=(float3x3)pose;
        float3 scales=mul(float3(1.,1.,1.),rot*rot);
        i.normal=mul(rot,i.normal/max(scales,.001));
        squeeze=saturate((1.-scales.y)*5.5);
     }
    #endif
    o.clip=UnityObjectToClipPos(i.vertex);
    o.world=mul(unity_ObjectToWorld,i.vertex).xyz;
    o.n=UnityObjectToWorldNormal(i.normal);
    o.uv=i.uv;
    o.dye=float4(i.color.rgb*i.color.rgb,code);
    float glow=0.;
    // The eight fixed bowls only need a broad irradiance term on scenery.
    [unroll]for(int j=0;j<8;j++){
       float3 ray=_Fire[j].xyz-o.world;
       float d2=dot(ray,ray)+.36;
       float atten=saturate(1.-d2/122.);
       glow+=atten*atten*_Fire[j].w/(d2+1.24)*(.28+.62*abs(dot(ray,o.n))*rsqrt(d2));
    }
    o.lights=float4(glow,squeeze,0,occluder(_Obstacle));
    return o;
  }
  float3 detailWorld(float3 p,float3 n,float2 uv,float2 grain){
    float3 da=ddx(p),db=ddy(p);
    float3 a=cross(db,n), b=cross(n,da);
    float2 x=ddx(uv), y=ddy(uv);
    float3 tx=a*x.x+b*y.x,ty=a*x.y+b*y.y;
    float k=rsqrt(max(1.e-16,max(dot(tx,tx),dot(ty,ty))));
    return normalize(n+(grain.x*tx+grain.y*ty)*k);
  }
  float4 carveFrag(v2f i):SV_Target{
    if(i.lights.a>.001)clip(hash(floor(i.clip.xy))-i.lights.a);
    float3 p=i.world;
    float3 delta=_WorldSpaceCameraPos-p;
    float dist=max(.001,length(delta));
    float3 v=delta/dist;
    float3 baseN=normalize(i.n+1.e-6);
    baseN*=dot(baseN,v)<0?-1.:1.;
    float k=i.dye.a;
    float3 dye=i.dye.rgb;

    float brood=step(2.5,_Realm);
    float winter=step(1.5,_Realm)-brood;
    float3 torch=colorTorch();
    float3 moon=colorMoon();
    float2 uv=i.uv*.63;
    float2 plane=float2(p.x+p.z*.73,p.y+p.z*.51-p.x*.13);
    float2 bump=tex2D(_NormalMap,uv).xy*2.-1.;
    float3 patina=tex2D(_Stone,uv).rgb;
    float3 fleck=tex2D(_Grain,plane*.74+bump*.027).rgb;
    float2 frost=tex2D(_NormalMap,plane*.145).xy;
    float gloss=saturate(.3+fleck.g*.45);
    float3 al=dye*(.37+dot(patina,float3(.47,.91,.46))+.34*fleck.g);
    float3 self=0.;
    float3 sheen=lerp(float3(.45,.66,.85),float3(.54,.42,.39),brood);
    float wet=1.-smoothstep(.02,.59,p.y);
    float3 n=detailWorld(p,baseN,uv,bump*(.72-.41*step(.5,k)));
    float rim=1.-saturate(dot(v,n));
    float rim2=rim*rim;
    float veil=1.-_Dark*.72;
    float phase=dot(p,float3(.51,.28,.11));
    [branch]if(k<.5){
        // A polished waterline and a second oily highlight on the chitin.
        gloss+=.24*wet+.16*brood;
        al*=1.-.18*wet;
        float film=.5+.5*sin(dot(n,v)*7.+phase+fleck.g*5.);
        sheen=lerp(sheen,lerp(float3(.41,.1,.036),float3(.1,.32,.4),film),brood*.71);
        al+=brood*float3(.032,.009,.005)*rim2;
        // Put the weathering on the substrate itself. No additional alpha
        // cards or coplanar decals over the wet stone.
        if(_Realm>1.5){
            float tide=1.-smoothstep(.18,.75,p.y+.32*(fleck.g-.44));
            float bands=abs(frac(plane.y*1.67+frost.x*.64+.22*patina.r)-.5);
            float seam=1.-smoothstep(.006,.069,bands);
            float flake=smoothstep(.22,.62,fleck.g+.18*patina.r);
            float vein=abs(frost.x-frost.y+.19*bump.r);
            float pit=1.-smoothstep(.008,.066,vein);
            al*=lerp(1.,.51+.65*flake,tide);
            al*=1.-winter*seam*(.12+.31*flake)-brood*pit*.37;
            al+=winter*tide*float3(.019,.046,.078)*flake;
            al+=brood*float3(.041,.012,.002)*flake*(.22+pit);
            gloss=saturate(gloss+tide*.14-.18*flake);
        }
    }else if(k<1.5){
        // Two scales of trapped air, a pale crust on ledges, and light from
        // inside the crystal. Facets are opaque, including in the mirror pass.
        float2 par=plane*1.1-v.xy*.126;
        float chip=abs(frost.x-.51+(.5-frost.y)*.4+bump.y*.067);
        float cracks=1.-smoothstep(.001,.009+fwidth(chip)*.19,chip);
        float cloud=noise2(par*1.85+frost.xy*2.);
        float snow=smoothstep(.57,.98,baseN.y+.37*cloud-.12);
        float clarity=saturate(.72-.47*cloud+.15*bump.y);
        float back=saturate(dot(-baseN,moonDir()));
        al=al*(.31+.25*cloud)+snow*float3(.16,.27,.39);
        self=dye*(.019+.077*back+.08*rim2+.045*cloud);
        self+=float3(.062,.164,.36)*(cracks*(.11+.53*cloud)+rim2*clarity);
        sheen=float3(.32,.68,1.15);
        gloss=.71+.23*clarity-.35*snow;
    }else if(k<2.5){
        sheen=dye*1.34+.1;
        gloss=.73+fleck.r*.14;
        al*=.54;
        self=dye*(.021+.074*rim2);
    }else if(k<3.5){
        float rib=abs(frost.r-.5);
        al=dye*(.34+fleck.rgb*.92+.32*patina.r)*(.84+.16*smoothstep(.014,.06,rib));
        gloss=.37+.29*wet;
        sheen=float3(.79,.65,.47);
        self=dye*(.02+.09*rim2);
    }else if(k<5.5){
        float embers=sin(phase*5.+_Clock*7.9)*.09+sin(phase*2.-_Clock*4.3)*.07;
        float wick=step(4.5,k);
        self=dye*lerp(.54+fleck.r*.42,7.6+3.*rim2,wick)*(1.+embers*(.33+.67*wick));
        self*=lerp(1.,lerp(.87,.41,wick),winter);
        al*=.16;
    }else if(k<6.5){
        // Amber sacs carry dark moving silhouettes inside a network of veins.
        float2 q=plane*1.7+.3*frost-v.xy*.115;
        float silk=noise2(q*2.+bump*.17);
        float capillary=1.-smoothstep(.016,.052,abs(silk-.56));
        float body=noise2(q*.77+float2(0,.19*sin(_Clock*.57+phase*2.)));
        float pulse=.79+.1*sin(_Clock*2.7+phase)+.055*sin(_Clock*5.4+phase*2.);
        float heart=smoothstep(.1,.73,body+.31*rim2);
        self=dye*(.21+1.84*heart+.51*rim2)*pulse*(1.-capillary*.64);
        al*=.36+.2*body;
        sheen=float3(.84,.59,.22);
        gloss=.86;
    }else if(k<7.5){
        float2 q=plane*float2(.26,.143)-v.xy*.36;
        float wave=noise2(q+float2(.025*_Clock,0));
        float curtain=noise2(q*float2(5.,.66)+wave*1.43);
        float lint=noise2(q*float2(17.,.46)+wave*.87);
        float lum=.096+.37*wave+.64*curtain*curtain+.16*lint;
        self=dye*lum*(.57+.28*_Lightning)*(.52+.61*smoothstep(1.,8.,p.y));
        self+=float3(.004,.098,.147)*smoothstep(.59,.87,curtain)*lint;
        al=0.;sheen=0.;
    }else{
        // Amber behind a leathery membrane. Axial folds use periodic UVs,
        // pigments and inclusions stay attached in world space across the seam.
        float y=i.uv.y;
        float a=i.uv.x*6.2831853;
        float2 tissue=plane*1.86+frost*.26;
        float wash=noise2(tissue*1.76+bump*.27);
        float pits=noise2(tissue*6.7+wash*.85);
        float mottling=noise2(tissue*.81+float2(.3,.72));
        float bend=.66*sin(a*3.+phase+y*5.7)+.46*sin(13.*y+a*2.);
        float rib=abs(sin(a*5.+y*4.3+bend+.84*wash));
        float pleat=1.-smoothstep(.041,.37,rib);
        float vein=1.-smoothstep(.018,.073,abs(wash+.12*pits-.55));
        float spotMask=smoothstep(.57,.77,pits*.52+wash*.48+.11*(mottling-.5));
        float caps=smoothstep(.035,.38,y+.12*(wash-.5))*
                   (1.-smoothstep(.62,.95,y+.18*(mottling-.5)));
        float thickness=saturate(caps*(.41+.72*mottling+.21*wash)*(1.-.56*rim2));
        float stain=(1.-spotMask*.85)*(1.-pleat*.64)*(1.-vein*.52);
        float core=noise2(plane*.93-v.xy*.19+float2(0.,.11*sin(_Clock*.6+phase)));
        float pulse=.91+.065*sin(_Clock*2.7+phase)+.031*sin(_Clock*5.4+phase*2.);
        float3 oil=lerp(float3(.32,.088,.036),dye,thickness);
        self=oil*(.046+thickness*(.45+1.41*core))*stain*pulse*(1.+.64*i.lights.y);
        al=lerp(float3(.068,.027,.014),dye*.22,thickness)*(.41+.58*stain);
        sheen=float3(.79,.54,.27)*(.42+.52*stain);
        gloss=.64+.24*wash;
    }
    float3 l=moonDir();
    float nl=saturate(dot(l,n));
    float sl=saturate(dot(n,float3(.79,.51,-.33)));
    float3 refl=reflect(-v,n);
    float flash=pow(saturate(dot(refl,l)),12.+gloss*gloss*104.);
    float edge=pow(saturate(.14+.82*abs(refl.x)+.31*refl.y),9.);
    float3 env=lerp(float3(.061,.083,.15),float3(.37,.69,1.),saturate(refl.y));
    float3 lit=al*((.24+.17*n.y+1.07*nl+.46*sl)*moon+.9*torch*i.lights.x);
    lit+=sheen*(.09+gloss*.69)*(moon*(flash*1.34+edge*.38)+env*(.042+rim2*.51)*veil);
    // Bring a local response to muzzle flashes and to the player's lamp without
    // introducing additional Unity lights, passes or shadow maps.
    float3 d=_Flash.xyz-p;
    lit+=al*_FlashColor.rgb*(_Flash.w/(1.+dot(d,d)));
    d=_Lantern.xyz-p;
    lit+=al*float3(1.,.34,.067)*(_Lantern.w/(1.+dot(d,d)));
    lit+=self*veil;
    // Keep the nave unchanged. Carve out the cold underside of the arches,
    // with broad blue penumbrae between ribs and sharper glints on their lips.
    if(winter>.5){
        float high=smoothstep(4.,11.7,p.y);
        float under=saturate(.6-.57*baseN.y);
        float bay=abs(frac(p.z*.2+.5)-.5);
        float shade=high*(.39+.32*under+.22*smoothstep(.03,.29,bay));
        float iceBody=1.-step(3.5,k);
        lit*=lerp(float3(.78,.86,.98),float3(.21,.41,.78),shade*iceBody);
        lit*=1.-.35*shade*iceBody;
        lit+=moon*flash*.052*iceBody;
    }else if(brood>.5){
        // Ochre-brown patina on bone, a cooler oil film and contact shadows
        // inside the attachments. Preserve the bright core of the membrane.
        float shadowBand=smoothstep(3.5,10.8,p.y)*saturate(.59-.41*baseN.y);
        float pores=saturate(.39+fleck.g*.64+patina.g*.85);
        float solid=1.-step(3.5,k);
        float3 patinaTint=lerp(float3(.71,.63,.54),float3(.94,.93,.87),pores);
        lit*=lerp(1.,patinaTint*(1.-shadowBand*.47),solid);
        lit*=1.-.145*shadowBand;
    }
    float3 mist=haze(lit,p,v,dist);
    float upper=smoothstep(3.4,11.,p.y);
    float3 fogScale=lerp(1.,float3(.43,.58,.82),winter*(.34+.66*upper));
    fogScale*=1.-brood*.34*upper;
    return float4(max(0.,lit+(mist-lit)*fogScale),1.);
  }
  ENDCG
  Pass {
   Cull Off ZWrite On
   CGPROGRAM
   #pragma target 4.5
   #pragma multi_compile_local __ WORLD_SWAY
   #pragma vertex carveVert
   #pragma fragment carveFrag
   ENDCG
  }
  Pass {
   Tags { "LightMode"="ShadowCaster" }
   Cull Off ZWrite On
   CGPROGRAM
   #pragma target 4.5
   #pragma multi_compile_local __ WORLD_SWAY
   #pragma vertex depthVert
   #pragma fragment depthFrag
   float4 depthVert(app i):SV_POSITION{
      #ifdef WORLD_SWAY
       int group=(int)floor((i.color.a*255.+.5)*.0625);
       if(group>0)i.vertex=mul(_HallPose[group],i.vertex);
      #endif
      return UnityObjectToClipPos(i.vertex);
   }
   float4 depthFrag():SV_Target{
      if(_Obstacle.w>.01)clip(.67-occluder(_Obstacle));
      return 0.;
   }
   ENDCG
  }
 }
}
