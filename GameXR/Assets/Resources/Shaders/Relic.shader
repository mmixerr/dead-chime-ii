Shader "Vesper/Relic" {
 Properties {
  _D ("Pigment",2D)="white"{}
  _N ("Detail",2D)="bump"{}
  _A ("Ambient Occlusion",2D)="white"{}
  _H ("Relief",2D)="black"{}
  _MudD ("Clay",2D)="white"{}
  _MudN ("Silt",2D)="bump"{}
  _Scale ("Frequency",Float)=1
  _Metal ("Metal",Range(0,1))=0
  _Rough ("Roughness",Float)=.6
  _Bump ("Depth",Float)=.5
  _Gray ("Desaturate",Float)=0
  _Amount ("Tint energy",Float)=1
  _Light ("Luminance",Float)=0
  _Relief ("Sculpt",Float)=0
  _Rim ("Contour",Float)=0
  _Style ("Style",Float)=0
  _Heat ("Temperature",Float)=0
  _Obstacle ("Pillar",Vector)=(0,0,0,0)
 }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Cull Off ZWrite On
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local __ FLOODED
   #include "Lumen.cginc"
   sampler2D _D,_N,_A,_H,_MudD,_MudN;
   float _Scale,_Metal,_Rough,_Bump,_Amount,_Light,_Gray,_Rim,_Relief,_Style,_Heat;
   int _Gashes;
   float4 _Obstacle;
   float _Crust;
   float4 _Cuts[8],_CutsX[8],_CutsY[8];
   struct vert_in{float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct interpolator{float4 clip:SV_POSITION;float3 pos:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float4 col:TEXCOORD3;float3 obj:TEXCOORD4;};
   interpolator vert(vert_in i){
    interpolator o;
    o.obj=i.vertex.xyz;
    o.clip=UnityObjectToClipPos(i.vertex);
    o.pos=mul(unity_ObjectToWorld,i.vertex).xyz;o.n=UnityObjectToWorldNormal(i.normal);
    o.uv=i.uv*_Scale;o.col=float4(i.color.rgb*i.color.rgb,i.color.a);
    return o;
   }
   float3 bumped(float3 p,float3 n,float2 uv,float2 v){
    float3 a=ddx(p),b=ddy(p);
    float2 u=ddx(uv),w=ddy(uv);
    float3 ac=cross(b,n),bc=cross(n,a);
    float3 t=ac*u.x+bc*w.x,bi=ac*u.y+bc*w.y;
    float inv=rsqrt(max(1.e-18,max(dot(t,t),dot(bi,bi))));
    return normalize(n+(v.x*t+v.y*bi)*inv);
   }
   float3 brdf(float3 diff,float3 f0,float3 n,float3 v,float nv,float3 l,float r){
    float nl=dot(n,l);
    float3 h=normalize(l+v);
    float nh=saturate(dot(n,h)),vh=saturate(dot(v,h));
    float a=max(.013,r*r);float a2=a*a;
    float t=(nh*a2-nh)*nh+1;
    float d=a2/(t*t+.000006);
    float g=.48/((saturate(nl)*(nv*(1-a)+a)+nv*(saturate(nl)*(1-a)+a))+.002);
    float m=1-vh;float m2=m*m;float3 fres=f0+(1.-f0)*m2*m2*m;
    return (diff+min(66.,d*g)*fres)*saturate(nl);
   }
   float3 pointGlow(float3 p,float3 n,float3 v,float nv,float3 diff,float3 f0,float rough,float4 source,float3 color){
    float3 lit=0;
    [branch]if(source.w>=.00003){
        float3 d=source.xyz-p;
        float d2=dot(d,d)+.04;float atten=source.w/(.42+d2);
        lit=color*atten*brdf(diff,f0,n,v,nv,d*rsqrt(d2),rough);
    }
    return lit;
   }
   float3 env(float3 r,float gloss,float3 p){
    float t=saturate(r.y*.9+.17);
    float3 col=lerp(float3(.014,.019,.022),float3(.053,.108,.182),t);
    float f=pow(saturate(1-abs(r.y-.42)*1.3),2);
    col+=f*(.19+.57*gloss)*pow(saturate(abs(r.z)),7)*float3(.47,.67,.95);
    col+=f*float3(.32,.54,.91)*pow(abs(r.x),5)*(.75+.62*sin(r.z*35+p.z*.8));
    col+=pow(saturate(1-abs(r.y-.07)),22)*float3(.8,.33,.15)*(.5+.45*cos(32*r.z));
    return col;
   }
   float4 frag(interpolator s):SV_Target {
    [branch]if(_Obstacle.w>.01){
        float hidden=occluder(_Obstacle);
        if(hidden>0.)clip(hash(floor(s.clip.xy))-hidden);
    }
    float3 p=s.pos,V=_WorldSpaceCameraPos-p;
    float dist=length(V);float3 v=V/dist;float3 n0=normalize(s.n);
    n0*=dot(n0,v)<0?-1.:1.;
    float2 uv=s.uv;
    if(_Style==8)uv*=float2(.719,2.693);
    float2 tn=tex2D(_N,uv).xy*2-1;
    float3 tex=tex2D(_D,uv).rgb;
    float3 arm=tex2D(_A,uv).rgb;
    float3 al=lerp(tex,dot(tex,float3(.25,.65,.1)).xxx,_Gray);
    al=lerp(al,al+.18,_Relief)*s.col.rgb*_Amount;
    float rough=saturate(_Rough*(.67+.55*arm.g));
    float ao=lerp(.24,1.,arm.r);
    float3 n=bumped(p,n0,uv,tn*_Bump);
    float thread=0.;
    [branch]if(_Style==8){
       float2 c=s.uv;
       float2 coord=(c-float2(.5,.584))*float2(1.,3.732);
       float a=atan2(coord.y,coord.x);
       float r=length(coord);
       float rays=abs(cos(a*6.));
       float rays2=abs(cos(a*2.));
       float lengthRay=.067+.226*pow(rays,7)*(.68+.69*pow(rays2,5));
       float flare=smoothstep(lengthRay+.011,lengthRay-.007,r);
       float inner=smoothstep(.011,.005,abs(r-.106));
       float stars=smoothstep(.906,.965,cos(24.*a))*smoothstep(.017,.01,abs(r-.246));
       float wheel=smoothstep(.014,.007,abs(r-.204))+smoothstep(.009,.002,abs(r-.272));
       float x=min(c.x,1.-c.x);
       float goldEdge=smoothstep(.011,.004,abs(x-.041))+smoothstep(.007,.001,abs(x-.079));
       float stem=smoothstep(.012,.006,abs(c.x-.5))*smoothstep(.133,.4,c.y)*smoothstep(.98,.86,c.y);
       float border=smoothstep(.004,.001,abs(c.y-.933))+smoothstep(.005,.001,abs(c.y-.958));
       float scatter=noise2(c*float2(73.,266.));
       float silk=fbm(c*float2(6.,19.));
       float roughCut=noise2(c*float2(153.,14.))+.53*noise2(c*float2(36.,18.))+.24*scatter;
       clip(c.y-.21*pow(saturate(roughCut-.52),3));
       float worn=smoothstep(.29,.0,c.y)*.71;
       thread=saturate(max(max(flare*(1.-inner),wheel+stars),max(stem,max(border,goldEdge))))*smoothstep(.15,.55,scatter+silk*.4);
       thread*=smoothstep(.004,.172,c.y);
       al*=.72+.57*silk-worn;
       al=lerp(al,float3(.69,.415,.136)*(.49+.48*silk+.29*scatter),thread);
       rough=lerp(rough,.37,thread);
    }
    [branch]if(_Style==6){
       // Draped velvet, accumulated soot and fraying fibrous borders in cloth space.
       float2 c=uv;
       float2 st=c*float2(174.,238.);
       float f=fbm(c*float2(18.,12.));
       float fuzz=noise2(st*.56);
       float grain=noise2(st*2.7);
       float fiber=noise2(st*float2(2.4,.37));
       float warp=(f-.53)*.028+(fuzz-.42)*.008;
       float u=c.x+warp;
       float v=c.y+.012*fiber+.021*warp;
       float border=min(u,1.-u);
       float soot=smoothstep(.57,1.08,v)*(.33+.81*f)+.57*smoothstep(.052,.0,border);
       float autumn=smoothstep(.5,.91,v);
       float cut=border-.002-(pow(fiber,4)*.068+.056*pow(fuzz,5))*autumn;
       cut=min(cut,(1.02-v)-.058*pow(grain,3)-.097*pow(fiber,4));
       cut=min(cut,1.10-v-.235*pow(.5+.5*sin(u*94.+sin(v*15.)+f*.79),5)*fiber);
       if(autumn>.27)cut=min(cut,.81+.28*(1.-autumn)-.0001-fuzz*.83-grain*.15);
       clip(cut);
       float embroidery=1.-smoothstep(.0008,.0028,abs(border-.036));
       embroidery+=.6*(1.-smoothstep(.0003,.0019,abs(border-.0435)));
       float fray=1.-smoothstep(.001,.008,cut);
       float thread=(embroidery*step(.23,grain)*.39+fray*.22)*max(.0,1.-soot*.6);
       al*=float3(.98,.89,.76)*(.29+f*.72+fuzz*.42+fiber*.311)*(1.-saturate(soot)*.73);
       al=lerp(al,float3(.68,.33,.111),saturate(thread)*.68);
       al+=float3(.061,.012,.007)*pow(grain,5)*(.31+f);
       rough=clamp(.967-.157*grain-.14*f+.14*soot,.633,.985);
       float2 twist=float2(grain+fiber-1,noise2(st.yx*2.3)-.48);
       n=normalize(n+bumped(p,n0,c,twist*.833)*.454);
    }
    float transmission=0.;
    [branch]if(_Style==7){
       float2 q=float2(frac(uv.x)/.98,uv.y/2.4);
       float n1=fbm(uv*float2(12.,7.));
       float n2=noise2(uv*float2(125.,69.));
       float bruise=noise2(uv*float2(8.,3.));
       float farEdge=smoothstep(.376,.94,q.y);
       float across=smoothstep(.013,.18,min(q.x,1.-q.x));
       float fray=noise2(uv*float2(63.,12.))*.56+noise2(uv*float2(17.,8.))*.83;
       float tear=saturate(fray+.41*(n2-.64));
       clip(1.46-q.y*.61-across*tear-.29*farEdge+(.35-bruise)*.121);
       float broken=saturate((tear+farEdge-1.11)*2.)*across;
       float veins=sin(uv.x*19.+uv.y*4.4+n1*3.1)+.26*sin(uv.y*15.-uv.x*7.);
       float rib=1.-smoothstep(.0,.13,abs(veins));
       al*=float3(.779,.741,.881)*(.584+n1*.756+bruise*.445);
       al*=1.-rib*.53;
       al+=float3(.047,.004,.002)*farEdge*(n1+n2*.4);
       al+=float3(.132,.031,.009)*smoothstep(.56,.91,broken);
       rough=clamp(rough+n1*.29,.39,.722);
       transmission=across*(.26+farEdge*.76)*(.5+bruise)*(.36+.83*n1)*(1.-rib*.6);
    }
    float water=0.,wet=0.,mud=0.;
    #if defined(FLOODED)
     float2 coord=p.xz;
     float height=tex2D(_H,uv).r;
     float grain=noise2(coord*.38)+.46*noise2(coord*1.14)+.13*noise2(coord*4.12)-.78;
     float level=.614-.25*saturate((abs(p.z)-12.)*.25)-.25*saturate((abs(p.x)-4.5)*.54)+grain*.37;
     mud=smoothstep(.04,.38,1.-length((abs(p.xz)-float2(10.3,1.3))*float2(.26,.17))+grain*.85);
     float2 muv=p.xz*.49;
     float3 soil=tex2D(_MudD,muv).rgb;float2 sn=tex2D(_MudN,muv).xy*2.-1.;
     al=lerp(al,soil*float3(.84,.72,.69),mud);
     n=lerp(n,normalize(float3(sn.x,1.,sn.y)),mud);
     wet=saturate(.6+level*1.25+grain*.42-height*.47);
     water=smoothstep(-.05,.048,level-(.52+(height-.51)*.35))*(1.-mud*.95);
     float2 offset=float2(.032*_Clock,.056*_Clock);
     float2 flow=tex2D(_MudN,p.xz*.18-offset).xy+tex2D(_MudN,p.zx*.081+offset*.55).yx-1;
     float2 ripples=0;float froth=0;
     [unroll]for(int wi=0;wi<16;wi++){
        float4 w=_Wave[wi];
        float2 delta=p.xz-w.xy;
        float len=length(delta)+.001;
        float phase=(len-w.z*2.7)*24.;
        float strength=saturate(1.-abs(phase*.066))*saturate(1-w.z*.69)*w.w;
        ripples+=delta/len*strength*cos(phase);froth+=strength*max(0.,sin(phase))*.095;
     }
     float2 off=flow*.103+ripples*.092;
     n=normalize(lerp(n,float3(off.x,1.,off.y),water));
     rough=lerp(lerp(.41,.236,wet),.105,water);
     al=lerp(al*(1-.38*wet),al*.24+float3(.003,.012,.017),water);
     ao=lerp(ao,1.,water*.7);
    #endif
    float lesion=0,isBone=0,bleeds=0;
    [branch]if(_Gashes>0){
       float3 surface=s.obj;
       [loop]for(int wi=0;wi<_Gashes;wi++){
          float4 cut=_Cuts[wi],dir=_CutsX[wi],patchN=_CutsY[wi];
          float3 proj=surface-cut.xyz;
          float3 bit=cross(dir.xyz,patchN.xyz);
          float d=dot(proj,patchN.xyz);
          float x=dot(proj,dir.xyz)/cut.w;
          float y=dot(proj,bit)/cut.w;
          if(abs(d)<max(.19,cut.w*.69)&&abs(x)<1.5&&abs(y)<1.46){
            float2 cutUV=float2(x,y);
            float detail=fbm(cutUV*float2(6.6,4.2)+cut.y*233.7);
            float sharp=noise2(cutUV*37.);
            float scar=sin(x*14.+dir.w)*.023+(detail-.54)*.28;
            float w=abs(y-scar+.038*sin(6.7*x));
            float depth=smoothstep(.04,0.,w-.122+.14*x*x-(sharp-.5)*.064);
            float spread=1.-smoothstep(.33,.9,length(cutUV*float2(.7,1.6))+(detail-.4)*.69);
            float ridge=1.-smoothstep(.005,.046,abs(w-.086+.1*x*x));
            float drops=smoothstep(.69,.78,noise2(cutUV*float2(42.,38.)))*saturate((1.29-length(cutUV))*1.29);
            float drip=smoothstep(.69,.85,noise2(cutUV*float2(27.,2.46)+scar))*smoothstep(-1.06,0.,y)*smoothstep(.19,.0,y);
            float outX=smoothstep(1.11,.78,abs(x));
            float fres=saturate(dir.w);
            if(patchN.w>.5){
               float fractured=abs(y-scar-.027*sin(31.*x));
               float split=smoothstep(.04,.007,fractured)*outX;
               split=max(split,.73*smoothstep(.04,.004,abs(x-.184-y*.55+.08*sin(10*y)))*spread);
               al=lerp(al,float3(.004,.0003,.0001),split*.95+depth*.46);
               lesion=max(lesion,split*.8);isBone=1;
               if(patchN.w>1.5&&abs(x)<.68&&w<.12-x*x*.17)discard;
            }else{
               float wet=max(max(spread*.96,drops),drip*outX);
               wet=saturate(wet*(.79+.41*detail));
               float3 blood=lerp(float3(.107,.001,.004),float3(.51,.004,.001),sharp);
               float3 flesh=lerp(float3(.19,.002,.001),float3(.945,.093,.053),ridge*sharp);
               al=lerp(al,blood,wet);
               al=lerp(al,flesh,saturate(depth*1.12));
               al=lerp(al,float3(.018,.0001,.001),depth*smoothstep(.078,.002,w)*.946);
               n=normalize(n+UnityObjectToWorldDir(bit)*sign(y-scar)*ridge*.796*outX);
               rough=lerp(rough,.178+detail*.136,max(depth,wet));
               lesion=max(lesion,max(.42*wet,depth));
               bleeds=max(bleeds,.17*wet+ridge*depth);
            }
          }
       }
    }
    [branch]if(_Crust>.001){
      float layer=smoothstep(.36,.665,fbm(s.obj.xz*15.+s.obj.yy*9.));
      al=lerp(al,float3(.117,.056,.031),layer*_Crust);
      rough=lerp(rough,.491,layer*_Crust);
    }
    float nv=saturate(dot(n,v))+.001;
    float3 r=reflect(-v,n);
    float m=lerp(_Metal,.41,thread);
    float3 f0=lerp(float3(.042,.044,.047),al,m);
    if(_Style==6)f0*=.38;
    float3 diff=al*(1.-m*.91);
    float3 ambient=lerp(float3(.072,.048,.036),float3(.17,.26,.38),n.y*.5+.5);
    float sh=shadow(p,n0);
    float3 l=moonDir();
    float3 lit=brdf(diff,f0,n,v,nv,l,rough)*(1.78*sh+.10)*colorMoon();
    float3 side=normalize(float3(-.86,.34,-.53));
    lit+=brdf(diff,f0,n,v,nv,side,rough)*colorMoon()*(.34+_Rim*.75);
    float a=1.-saturate(nv);float a2=a*a;
    float3 envF=f0+(1.-f0)*a2*a2*a;
    lit+=ambient*diff*(.61+sh*.31)*(1.-_Dark*.68+_Lightning);
    lit+=env(r,1-rough,p)*envF*(1.-rough*.77)*(.67+sh*.29)*(1.-_Dark*.55);
    float3 fire=0.;
    [unroll]for(int i=0;i<8;i++){
        float3 delta=_Fire[i].xyz-p;
        float d2=dot(delta,delta)+.16;
        [branch]if(d2>=165.)continue;
        float3 dl=delta*rsqrt(d2);
        float falloff=saturate(1-d2/165);
        float val=falloff*falloff*_Fire[i].w/(d2+.62);
        fire+=brdf(diff,f0,n,v,nv,dl,max(.21,rough))*val;
    }
    lit+=colorTorch()*fire;
    lit+=pointGlow(p,n,v,nv,diff,f0,rough,_Flash,_FlashColor.rgb);
    lit+=pointGlow(p,n,v,nv,diff,f0,rough,_RuneLight,float3(1.,.165,.019));
    lit+=pointGlow(p,n,v,nv,diff,f0,rough,_Lantern,float3(1.,.35,.043));
    lit+=pointGlow(p,n,v,nv,diff,f0,rough,_Plume,float3(.8,.022,.005));
    float rim=pow(saturate(1-dot(n0,v)),3.)*_Rim;
    lit+=rim*(colorMoon()*saturate(dot(n0,l)*.66+.3)*.52+float3(.12,.043,.012));
    #if defined(FLOODED)
      float4 clip=mul(_WetVP,float4(p,1));
      float2 refUV=.5+.5*clip.xy/clip.w;
      refUV.y=1-refUV.y;
      float2 shift=(n.xz+tn*.08)*.046;
      float3 refl=tex2D(_WetImage,saturate(refUV+shift)).rgb;
      float fres=.093+.82*pow(saturate(1.-nv),3.);
      float intensity=water*.84+.32*wet;
      float aoP=spot(p,_Hero,.67),aoB=spot(p,_Monster,2.4);
      lit=lit*(1.-intensity*fres*.77)+refl*fres*intensity;
      lit+=froth*float3(.58,.71,.88)*(water+.25);
      ao*=1-max(aoP*.55,aoB*.77);
      float darken=1.;
      [unroll]for(int ft=0;ft<18;ft++){
        float4 foot=_Feet[ft];
        float footShade=spot(p,foot.xyz,max(.002,foot.w));
        darken*=1.-footShade*footShade*.9;
      }
      ao*=.12+.88*darken;
    #endif
    if(_Style==1||_Style==8) {
      float d=max(.0,dot(n,-v));
      lit+=_Rim*al*float3(.6,.11,.08)*(.24+a2);
    }
    if(_Style==5){
      float ridges=tex2D(_D,s.uv.yx*float2(2.4,.51)).g;
      float detail=saturate(9*ridges);
      float pock=noise2(s.obj.xz*67.+s.obj.yy*23.);
      float pores=fbm(s.obj.yz*13.+s.obj.xx*11.);
      float2 skinUV=s.obj.yx*3.47+s.obj.zz*float2(-2.08,1.237);
      float capillary=1.-smoothstep(.007,.057,abs(noise2(skinUV+pores*.54)-.48));
      float plate=fbm(skinUV*.715+float2(7.5,2.4));
      lit*=.496+detail*.25+pock*.184+pores*.31+plate*.283;
      lit*=lerp(float3(.79,.904,1.071),float3(1.143,1.021,.94),smoothstep(.1,.82,plate));
      lit+=capillary*float3(.012,.002,.006)*saturate(.91-pores);
      lit*=1.-capillary*.137;
      lit+=.047*pow(saturate(1.-nv),3)*float3(.21,.32,.78)*pores;
    }
    if(_Style==7){
      float scattered=max(0.,dot(-n0,moonDir()))*.19+pow(saturate(dot(-v,moonDir())),4)*.43;
      lit+=transmission*(float3(.152,.054,.056)*scattered+float3(.026,.013,.028))*(1.-_Dark*.68);
    }
    if(_Style==2){
      lit+=_Heat*(float3(2,.17,.008)+2.5*s.col.rgb);
    }
    if(_Style==3) {
      float3 w=s.col.rgb*float3(.3,.73,1.38);
      float2 world=float2(p.x+p.z,p.y);
      float2 cell=frac(world*float2(2.2,2.7));
      float lead=1.-.44*smoothstep(.436,.5,max(abs(cell.x-.5),abs(cell.y-.5)));
      float2 skyline=world-float2(v.x+v.z,v.y)*1.13;
      float tower=3.5+3.*noise2(float2(floor(skyline.x*.62),1))+1.8*abs(frac(skyline.x*.62)*2-1);
      float shape=smoothstep(tower-.33,tower+.36,skyline.y);
      float pane=(.45+.55*hash(floor(world*float2(2.2,2.7))))*(.4+fbm(world*.34));
      lit=w*(_Light+.18*fbm(uv))*(1.-_Dark*.62+_Lightning)*pane*lead*(.17+.83*shape);
      return float4(lit,1);
    }
    lit+=float3(.093,.001,.0005)*bleeds;
    lit+=isBone*float3(.22,.017,.0005)*lesion;
    lit*=ao;
    lit+=s.col.rgb*_Light;
    return float4(max(0,haze(lit,p,v,dist)),1);
   }
   ENDCG
  }
  Pass {
   Tags { "LightMode"="ShadowCaster" }
   Cull Off ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 4.5
   #include "Lumen.cginc"
   float4 _Obstacle;
   float4 vert(float4 vertex:POSITION):SV_POSITION{return UnityObjectToClipPos(vertex);}
   float4 frag(float4 clipPos:SV_POSITION):SV_Target{
        if(_Obstacle.w>.01)clip(.67-occluder(_Obstacle));
        return 0;
   }
   ENDCG
  }
 }
}





