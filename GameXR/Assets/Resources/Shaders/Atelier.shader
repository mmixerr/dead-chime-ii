Shader "Vesper/Atelier" {
 Properties {
  _HalfSpace("Cross section",Vector)=(0,0,0,0)
  _ActorType("Actor",Float)=0
  _OrderDye("House colours",Vector)=(1,1,1,0)
  _BossFade("Veil",Float)=0
  _Crust("Clay",Float)=0
  _Heat("Blade",Float)=0
  _Pores("Pores",2D)="gray"{}
  _Bark("Scratches",2D)="bump"{}
  _Carapace("Carapace",2D)="white"{}
  _CarapaceR("Chitin roughness",2D)="white"{}
  _CarapaceN("Chitin surface",2D)="bump"{}
  _TraumaData("Local channels",2D)="black"{}
  _TraumaCount("Channels",Float)=0
  _TraumaLo("Aperture bound low",Vector)=(0,0,0,0)
  _TraumaHi("Aperture bound high",Vector)=(0,0,0,0)
  _WoundData("Wounds",2D)="black"{}
  _WoundNodes("Incisions",Float)=0
  _WoundLo("Minimum",Vector)=(0,0,0,0)
  _WoundHi("Maximum",Vector)=(0,0,0,0)
 }
 SubShader{
  Tags{"RenderType"="Opaque" "Queue"="Geometry-48" "DisableBatching"="True"}
  CGINCLUDE
   #include "Lumen.cginc"
   #include "Wound.cginc"
   #include "Trauma.cginc"
   float _ActorType,_BossFade,_Crust,_Heat,_FlowSlot;
   float4 _HalfSpace,_OrderDye;
   sampler2D _Pores,_Bark,_Carapace,_CarapaceR,_CarapaceN;
   float4 _SconceA,_SconceB,_Weathered,_Spatter,_CutFilm[16];
   float _WeaponFire;
   #if defined(ATELIER_MOTION)
    StructuredBuffer<uint> _PoseBank;
    uint _PoseA,_PoseB;
    float _PoseT;
    void readDelta(uint i,out float3 p,out float3 n){
        uint v0=_PoseBank[i],v1=_PoseBank[i+1],v2=_PoseBank[i+2];
        p=f16tof32(uint3(v0&65535u,v0>>16,v1&65535u));
        n=f16tof32(uint3(v1>>16,v2&65535u,v2>>16));
    }
   #endif
   struct MeshIn {
    float4 vertex:POSITION;
    float3 normal:NORMAL;
    float4 paint:COLOR;
    float2 uv:TEXCOORD0;
    float4 shine:TEXCOORD1;
    float2 kind:TEXCOORD2;
    float bank:TEXCOORD3;
   };
   float isMetal(float kind,float metal){return (abs(kind-1.)<.25||metal>.64)?1.:0.;}
   void bend(inout MeshIn i){
       float3 rest=i.vertex.xyz;
       #if defined(ATELIER_MOTION)
        uint index=(uint)(i.bank+.1)*3u;
        float3 a,b,da,db;
        readDelta(index+_PoseA,a,da);
        readDelta(index+_PoseB,b,db);
        i.vertex.xyz+=lerp(a,b,_PoseT);
        i.normal+=lerp(da,db,_PoseT);
       #endif
       [branch]if(_WoundNodes>.5)i.vertex.xyz+=WoundOffset(rest,isMetal(i.kind.x,i.shine.a));
   }
   void invisible(float2 xy){
    [branch]if(_BossFade>.005)clip(hash(floor(xy))-_BossFade);
   }
  ENDCG
  Pass {
   Tags { "LightMode"="ForwardBase" }
   Cull Off ZWrite On
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex sculpt
   #pragma fragment shade
   #pragma multi_compile_local __ ATELIER_MOTION
   #pragma multi_compile_local __ CHITIN
   struct Inter {
    float4 screen:SV_POSITION;
    float3 p:TEXCOORD0;
    float3 n:TEXCOORD1;
    float4 al:TEXCOORD2;
    float4 shine:TEXCOORD3;
    float4 map:TEXCOORD4;
    float3 rest:TEXCOORD5;
   };
   Inter sculpt(MeshIn i){
    Inter s;
    s.rest=i.vertex.xyz;bend(i);
    s.p=mul(unity_ObjectToWorld,i.vertex).xyz;s.screen=UnityObjectToClipPos(i.vertex);
    s.n=UnityObjectToWorldNormal(i.normal);
    s.al=i.paint;s.shine=i.shine;s.map=float4(i.uv,i.kind);return s;
   }
   float3 bumpedAt(float3 p,float3 n,float2 uv,float2 v){
    float3 a=ddx(p),b=ddy(p);
    float2 u=ddx(uv),w=ddy(uv);
    float3 ac=cross(b,n),bc=cross(n,a);
    float3 t=ac*u.x+bc*w.x,bi=ac*u.y+bc*w.y;
    float inv=rsqrt(max(1.e-18,max(dot(t,t),dot(bi,bi))));
    return normalize(n+(v.x*t+v.y*bi)*inv);
   }
   float3 brdfAt(float3 al,float3 f0,float3 n,float3 v,float nv,float3 l,float r){
    float nl=saturate(dot(n,l));float3 h=normalize(l+v);
    float nh=saturate(dot(n,h)),vh=saturate(dot(v,h));
    float a=max(.014,r*r);float a2=a*a;
    float d=a2/max(1e-6,((nh*a2-nh)*nh+1)*((nh*a2-nh)*nh+1));
    float g=.48/((nl*(nv*(1-a)+a)+nv*(nl*(1-a)+a))+.002);
    float m=1-vh;float m2=m*m;float3 fres=f0+(1.-f0)*m2*m2*m;
    return (al+min(57.,d*g)*fres)*nl;
   }
   float3 pointAt(float3 p,float3 n,float3 v,float nv,float3 al,float3 f0,float rough,float4 source,float3 color){
    float3 lit=0;
    [branch]if(source.w>=.00003){
        float3 d=source.xyz-p;
        float d2=dot(d,d)+.04;float atten=source.w/(.42+d2);
        lit=color*atten*brdfAt(al,f0,n,v,nv,d*rsqrt(d2),rough);
    }
    return lit;
   }
   // High rectangular windows and reflected fire on polished steel, blurred with roughness.
   float3 vault(float3 r,float gloss,float3 p){
    float t=saturate(r.y*.82+.46);
    float3 env=lerp(float3(.083,.077,.082),float3(.39,.55,.785),t);
    float top=smoothstep(.35,.68,r.y);
    float3 accent=colorTorch();
    float center=.76+.24*cos(1.256*p.z+8.8*r.z);
    float windows=abs(cos(r.z*13.+p.z*.63+.344));
    float stripe=smoothstep(.75-gloss*.36,.84,abs(r.x))*smoothstep(.03,.13,r.y)*smoothstep(.92,.49,r.y);
    env+=stripe*(.12+1.24*gloss*gloss)*pow(windows,3.8+12*gloss)*float3(1.46,2.38,3.75);
    float panel=pow(saturate(1-abs(r.y-.31)*1.66),3)*pow(saturate(abs(r.z)),6.);
    env+=panel*(.46+1.38*gloss)*float3(1.22,1.44,1.87)*center;
    env+=top*pow(saturate(r.y),18.)*float3(1.06,1.14,1.26);
    env+=pow(saturate(1-abs(r.y-.055)),24)*accent*(.38+.96*gloss)*(.69+.56*cos(24*r.z+p.z));
    return env;
   }
   float4 shade(Inter s):SV_Target{
    invisible(s.screen.xy);
    float section=dot(float4(s.rest,1.),_HalfSpace);
    clip(section);
    float3 p=s.p,toCamera=_WorldSpaceCameraPos-p;
    float dist=length(toCamera);float3 v=toCamera/max(.0001,dist);
    float3 n0=normalize(s.n);n0*=dot(n0,v)<0?-1.:1.;
    float kind=s.map.z;
    float3 al=s.al.rgb;
    float rough=s.al.a,m=s.shine.a;
    float steel=1.-step(.3,abs(kind-1.)),leather=1.-step(.3,abs(kind-2.));
    float cloth=1.-step(.3,abs(kind-3.)),skin=1.-step(.3,abs(kind-4.)),bone=1.-step(.3,abs(kind-5.));
    float3 n=n0;
    float2 q=float2(s.rest.x+.612*s.rest.z,s.rest.y-.724*s.rest.z);
    float2 plateUV=float2(q.x*1.08+q.y*.072,q.y*.58+q.x*.02);
    float3 metalTex=tex2D(_Bark,plateUV*1.62).rgb;
    float3 grain=tex2D(_Pores,q*1.19).rgb;
    float2 micro=tex2D(_Bark,q*3.94).rg-.5;
    float coat=.6*noise2(q*12)+.28*noise2(q*45)+.12*noise2(q*161);
    float grainScale=saturate(1.-dist*.056);
    float flaws=(coat-.52)*.64+(grain.g-.21)*.15;
    float hairs=sin(s.rest.y*2386.+sin(s.rest.x*173.))*sin((s.rest.z+s.rest.x)*1913.);
    float contact=step(.51,kind);
    float relief=steel*.152+cloth*.232+leather*.288+bone*.125+skin*.174;
    float detail=steel*.53+cloth*.67+skin*.881+leather*.81+bone*.51;
    al*=max(.15,1.+flaws*detail+(micro.x*.21+cloth*.063*hairs)*grainScale*contact);
    [branch]if(_ActorType==7.){
        float3 dye=_OrderDye.xyz;
        float age=_OrderDye.w;
        float fabric=saturate(cloth+leather*.47+steel*.63+(1.-contact)*.78);
        // Uneven wear picks out the folds and lets a little of the original
        // fabric through. Undyed flesh, bone and open wounds stay legible.
        float exposure=smoothstep(.57,.84,coat+grain.r*.11);
        al*=lerp(float3(1.,1.,1.),dye,fabric*(1.-exposure*.31));
        float twill=sin((q.x-q.y*.7)*1384.)*sin((q.x+q.y*.7)*705.);
        al*=1.+grainScale*cloth*(.087*twill+age*.076*flaws);
        rough=lerp(rough,clamp(rough+.056*age-.062,.14,.95),steel);
    }
    // Distinct pigments on each sovereign. Preserve the underlying detail,
    // the chitin normals and the bright edges of the original armour.
    [branch]if(_ActorType>=4.&&_ActorType<7.&&_OrderDye.w>.001){
        float luminance=dot(al,float3(.268,.58,.152));
        float oldWeight=.16+steel*.16+bone*.16;
        float3 dyed=lerp(luminance.xxx,al,oldWeight)*_OrderDye.rgb;
        float reliefEdge=pow(saturate(1.-dot(n0,v)),3.);
        al=lerp(al,dyed,_OrderDye.w*(1.-grainScale*.09*coat));
        al+=_OrderDye.rgb*(.0075+.073*reliefEdge)*_OrderDye.w;
    }
    float patina=saturate((.54-coat)*1.62);
    float2 bump=(metalTex.xy-.5)*2.+micro*1.3;
    n=bumpedAt(p,n0,q,bump*relief*(.37+.79*grainScale));
    rough=clamp(rough+contact*(flaws*.18+micro.y*.102),.102,.984);
    [branch]if(skin>.5){
     float vein=abs(noise2(q*float2(12.,18.)+noise2(q*5.7)*1.44)-.49);
     float wire=1.-smoothstep(.003,.051,vein);
     al*=lerp(float3(.714,.804,.93),float3(1.09,1.046,1.14),saturate(grain.r*2.7+.17+coat*.31));
     al*=1-.179*wire;
     al+=float3(.006,.00032,.003)*wire*.67;
    }
    #if defined(CHITIN)
     float3 cell=tex2D(_Carapace,s.map.xy).rgb;
     float2 tn=tex2D(_CarapaceN,s.map.xy).xy*2.-1.;
     float rr=tex2D(_CarapaceR,s.map.xy).g;
     [branch]if(kind>5.5){
        n=bumpedAt(p,n0,s.map.xy,tn*s.map.w);
        rough=clamp(rough*rr,.18,.9);
        al*=cell;
     }
    #endif
    [branch]if(abs(_Crust)>.001){
     float mud=smoothstep(.365,.66,fbm(q*14)+.035*micro.x);
     al=lerp(al,float3(.122,.061,.024),mud*saturate(_Crust));
     rough=lerp(rough,.428,mud*saturate(_Crust));
    }
    float temper=0;
    [branch]if(_ActorType==2.&&s.rest.z>.187){
       float edge=abs(s.rest.y);
       float taper=lerp(.153,.143,saturate((s.rest.z-.45)*.55));
       taper*=1.-smoothstep(2.166,2.77,s.rest.z);
       float peri=saturate(edge/max(.004,taper));
       float2 wetcoord=float2(s.rest.z*.644,s.rest.y*2.39+sign(s.rest.x)*.44);
       float band=noise2(wetcoord*14.23)+.371*noise2(wetcoord*46.1);
       float idx=clamp(s.rest.z*5.61+band*.493-.37,0.,14.999);
       int j=(int)idx;
       float4 stain=lerp(_CutFilm[j],_CutFilm[j+1],frac(idx));
       float running=smoothstep(.15,.83,peri)*.324;
       float b=saturate(band*.444+running+.564*stain.w+micro.x*.092);
       float mark=smoothstep(.741,.948,b)*smoothstep(.043,.38,stain.w);
       float droplets=smoothstep(.791,.914,noise2(wetcoord*63.1))*stain.w;
       mark=saturate(mark+droplets*.75)*smoothstep(.188,.234,s.rest.z);
       al=lerp(al,stain.rgb*(.42+.41*_Weathered.z+.34*band),mark*.961);
       m=lerp(m,.12,mark);
       rough=lerp(rough,.328-.145*_Weathered.z,mark);
       temper=_WeaponFire*saturate(peri*.763+pow(1.-peri,7.)+.071);
    }
    [branch]if(_ActorType==1.){
        float low=1-smoothstep(.1,.75,p.y-_Hero.y);
        float damp=_Weathered.x*(.10+.75*low);
        float mud=smoothstep(.38,.66,coat+micro.x*.13)*_Weathered.y*low;
        al*=1.-damp*(.31*cloth+.17*leather);
        al=lerp(al,float3(.059,.026,.008)*(.53+coat),mud*.82);
        m*=1.-mud*.87;
        rough=lerp(rough,.27,damp*.84);
        [branch]if(_Spatter.a>.015){
            float spray=noise2(q*22.2)+noise2(q*85.7)*.288+micro.y*.24;
            float stain=smoothstep(1.047,1.148,spray)*_Spatter.a;
            al=lerp(al,_Spatter.rgb*.68,stain*.812);
            m*=1.-stain*.61;
            rough=lerp(rough,.25,stain*.86);
        }
    }
    // Screen-space roughness filtering prevents hairline engravings, chainmail
    // and enamel from sparkling like white pixels as the camera moves.
    float3 ga=ddx(n),gb=ddy(n);
    float variance=min(.155,(dot(ga,ga)+dot(gb,gb))*.128);
    rough=min(.994,sqrt(rough*rough+variance));
    float nv=saturate(dot(n,v))+.001;
    float3 r=reflect(-v,n);
    float3 f0=lerp(float3(.04,.043,.049),al,m);
    float3 diff=al*(1.-m*.911);
    float sh=shadow(p,n0);
    float3 moon=moonDir(),side=normalize(float3(-.94,.37,-.51));
    float3 diffSky=lerp(float3(.076,.056,.046),float3(.242,.356,.488),n.y*.5+.5);
    float3 mainLight=brdfAt(diff,f0,n,v,nv,moon,rough)*(1.61*sh+.137)*colorMoon();
    float3 lit=mainLight+brdfAt(diff,f0,n,v,nv,side,rough)*colorMoon()*.672;
    // Back-facing surfaces remain readable in a moonlit room.
    float3 key=normalize(float3(.49,.85,-.74));
    lit+=brdfAt(diff,f0,n,v,nv,key,max(.22,rough))*float3(.68,.765,.873)*(.81-.26*_Dark);
    float a=1.-saturate(nv),a2=a*a;
    float3 envF=f0+(1.-f0)*a2*a2*a;
    lit+=diffSky*diff*(.813+sh*.26)*(1.-_Dark*.51+_Lightning);
    lit+=vault(r,1-rough,p)*envF*(1.-rough*.782)*(.56+sh*.32)*(1.-_Dark*.47);
    float3 fire=0.;
    [unroll]for(int i=0;i<8;i++){
        float3 delta=_Fire[i].xyz-p;
        float d2=dot(delta,delta)+.16;
        [branch]if(d2>=165.)continue;
        float3 dl=delta*rsqrt(d2);
        float falloff=saturate(1-d2/165);
        float val=falloff*falloff*_Fire[i].w/(d2+.62);
        fire+=brdfAt(diff,f0,n,v,nv,dl,max(.21,rough))*val;
    }
    lit+=colorTorch()*fire*.942;
    lit+=pointAt(p,n,v,nv,diff,f0,rough,_Flash,_FlashColor.rgb);
    lit+=pointAt(p,n,v,nv,diff,f0,rough,_RuneLight,float3(1.,.165,.019));
    lit+=pointAt(p,n,v,nv,diff,f0,rough,_Lantern,colorTorch());
    lit+=pointAt(p,n,v,nv,diff,f0,rough,_Plume,float3(.8,.022,.005));
    if(_ActorType==5.0){
       lit+=pointAt(p,n,v,nv,diff,f0,rough,_SconceA,float3(.064,.624,1.));
       lit+=pointAt(p,n,v,nv,diff,f0,rough,_SconceB,float3(.064,.624,1.));
    }
    float rim=pow(saturate(1-dot(n0,v)),3.);
    lit+=rim*(colorMoon()*saturate(dot(n0,moon)*.66+.36)*.296+float3(.041,.032,.029))*(.32+.51*steel+.42*skin+.22*cloth);
    lit+=al*float3(.43,.076,.041)*pow(saturate(dot(-n0,moon)),3)*skin*.39;
    if(_ActorType==2.)lit+=(_Heat+temper)*(float3(2.22,.241,.006)+.313*al);
    if(_ActorType==2.&&steel>.5){
       // A broad white reflection travels across the fuller as the sword turns.
       float glintBar=smoothstep(.932,.995,abs(sin(3.21*r.y-.864*r.z+.631*p.z)));
       lit+=glintBar*float3(.326,.41,.526)*(.12+.88*sh)*al;
    }
    lit+=s.shine.rgb;
    if(_BossFade>.001)lit+=_BossFade*rim*float3(.1,.81,.94);
    [branch]if(_WoundNodes>.5)lit=WoundShade(s.rest,p,n,lit,isMetal(kind,m));
    [branch]if(abs(_HalfSpace.y)>.05&&section<.104){
      float wet=1.-smoothstep(.004,.052+.032*hash(floor(s.rest.xz*127.)),section);
      lit=lerp(lit,lit*float3(.84,.047,.021)+float3(.114,.004,.002)+float3(.13,.04,.019)*pow(1.-saturate(dot(n,v)),3.),.93*wet);
    }
    [branch] if(_TraumaCount>.5)lit=TraumaShade(s.rest,lit);
    return float4(max(0,haze(lit,p,v,dist)),_FlowSlot);
   }
   ENDCG
  }
  Pass {
   Tags { "LightMode"="ShadowCaster" }
   Cull Off ZWrite On
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex depthVertex
   #pragma fragment depthFragment
   #pragma multi_compile_local __ ATELIER_MOTION
   float4 depthVertex(MeshIn i,out float section:TEXCOORD0,out float3 rest:TEXCOORD1):SV_POSITION{rest=i.vertex.xyz;section=dot(i.vertex,_HalfSpace);bend(i);return UnityObjectToClipPos(i.vertex);}
   float4 depthFragment(float4 p:SV_POSITION,float section:TEXCOORD0,float3 rest:TEXCOORD1):SV_Target{clip(section);TraumaClip(rest);invisible(p.xy);return 0.;}
   ENDCG
  }
 }
}









