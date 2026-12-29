Shader "Vesper/Matter" {
 SubShader {
  Tags { "Queue"="Transparent+17" "RenderType"="Transparent" "DisableBatching"="True" }
  Pass {
   Cull Off ZWrite Off Blend One OneMinusSrcAlpha Offset -1,-1
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Lumen.cginc"
   UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
   struct app {float4 pos:POSITION;float2 uv:TEXCOORD0;float4 data:TEXCOORD1;float4 col:COLOR;};
   struct vin {
       float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 col:TEXCOORD1;
       nointerpolation float4 data:TEXCOORD2;float3 w:TEXCOORD3;
   };
   vin vert(app a){
       vin s;
       s.pos=UnityObjectToClipPos(a.pos);
       s.data=a.data;s.uv=a.uv;s.w=a.pos.xyz;s.col=a.col;
       if(a.data.x==19.){
           // The physics blocker is sometimes in front of the carved stone.
           // Limit projection to a narrow volume around the static collision face.
           float3 n=float3(sin(a.data.w),0.,cos(a.data.w));
           float3 right=UNITY_MATRIX_V[0].xyz,up=UNITY_MATRIX_V[1].xyz;
           float3 centre=a.pos.xyz-.242*n;
           float2 extent=1.73*a.data.y+.028+.319*abs(float2(dot(right,n),dot(up,n)));
           s.uv=a.uv*extent;
           float3 proxy=centre+right*s.uv.x+up*s.uv.y;
           float inset=(.37+1.79*a.data.y)/max(.01,distance(centre,_WorldSpaceCameraPos));
           s.pos=mul(UNITY_MATRIX_VP,float4(lerp(proxy,_WorldSpaceCameraPos,min(.88,inset)),1.));
       }
       return s;
   }
   float4 ink(float3 pigment,float a){return float4(pigment*a,a);}
   float4 lightFx(float3 pigment,float a){return float4(pigment*a,0);}
   float2 beadUV(float2 p){
       return float2(p.x*(1.17-.42*p.y),p.y)*1.063;
   }
   float4 droplet(float2 p,float3 color,float strength,float alpha,float seed,float water,float footprint){
       float4 result=float4(0.,0.,0.,0.);
       [branch] if(water<.5&&color.r>2.*color.g){
           // An absorbing core and a warmer translucent thin edge. The highlight
           // is elongated by the bead, with small deviations in the meniscus.
           float2 phase=hash22(float2(seed,4.7))-.5;
           float2 a=p;
           a.x+=phase.x*(.12-.32*p.y*p.y);
           a.x*=1.22-(.22+.24*phase.y)*p.y;
           a.y*=1.09;
           float m=dot(a,a);
           float coverage=1.-smoothstep(.785,1.,m);
           float z=sqrt(saturate(1.-m));
           float3 n=float3(a,z);
           float3 l=normalize(float3(-.25+phase.x*.37,.39+.26*phase.y,.91));
           float edge=saturate(.94-z);
           float back=saturate(-.71*a.y+.49*a.x+.16);
           float3 c=lerp(float3(.019,.00019,.00013),float3(.168,.0044,.0016),
                         saturate(.17+.75*back*back+.63*edge));
           c*=clamp(strength*4.4,.51,1.35)*(.85+.38*color.r);
           float spec=pow(saturate(dot(n,l)),lerp(178.,18.,footprint));
           float arc=pow(saturate(dot(n,float3(.51,-.39,.76))),36.);
           c+=float3(1.,.84,.7)*spec*(.28+.26*phase.x)+float3(.045,.007,.003)*arc;
           result=ink(c,alpha*coverage);
       }else{
           float2 q=beadUV(p);
           float m=dot(q,q);
           float a=alpha*(1.-smoothstep(.59,1.,m));
           float3 normal=float3(q,sqrt(saturate(1.-m)));
           float3 lamp=normalize(float3(-.32,.42,.88));
           // Widen the specular lobe when a highlight would be smaller than a pixel.
           float focus=rcp(1.+4.*footprint*footprint);
           float pin=pow(saturate(dot(normal,lamp)),max(9.,68.*focus))*sqrt(focus);
           float rim=pow(saturate(1.-normal.z),2.1);
           float back=smoothstep(.04,.71,-q.y+.22*q.x);
           float3 body=color*strength*(.66+.48*normal.z+1.02*back);
           // Clear water transmits the background. Keep its narrow specular
           // highlight bright when several spray layers overlap at a footstep.
           body*=1.-.62*water;
           float3 shine=lerp(float3(1.,.79,.67),float3(.76,.91,1.),water);
           float glint=1.1+1.37*frac(seed*.173);
           body+=shine*(glint*pin+(.37+.72*water)*rim);
           body+=color*back*.14;
           result=float4(body*a,a*lerp(1.,.57,water));
       }
       return result;
   }
   float4 stain(vin i,float3 tint,float gain,float alpha,float age,float seed,bool wet,bool wall,float dist){
       float2 p=i.uv;
       float2 c=p;
       float2 flow=0;
       [branch] if(wet){
           float2 drift=i.w.xz*4.3+float2(.094,-.073)*_Clock;
           flow=float2(noise2(drift),noise2(drift.yx-2.67))-.5;
           float diffusion=smoothstep(.0,.29,age);
           c+=flow*(.063+.17*diffusion+.27*age)+float2(.062,-.228)*age;
           c+=float2(-p.y,p.x)*(.13*diffusion*flow.x);
       }
       if(wall)c.y+=.23;
       c.x+=.12*c.y*c.y*sin(seed);
       float f=noise2(c*4.17+seed);
       float speck=noise2(c*21.31+seed);
       float r=length(c*float2(1.,wall?1.62:1.04));
       float edge=r+.47*(f-.5)+.113*(speck-.5);
       float pool=1.-smoothstep(.44,.522+(wet?.134*age:0),edge);
       float drops=smoothstep(.69,.814,speck)*(1.-smoothstep(.49,.89,r));
       if(wet){
           float diffusion=smoothstep(.0,.36,age);
           float veil=1.-smoothstep(.16,.88,r+.24*(f-.5));
           pool=lerp(pool,veil,.68*diffusion);
           drops*=1.-.85*diffusion;
       }
       float strand=0;
       if(wall){
           // Gravity-fed runs have a thick advancing meniscus and a thin neck.
           float progress=smoothstep(0,.034,age);
           float end=.75*progress;
           float x=p.x+.055*sin(9.*p.y+seed)+.12*sin(seed);
           float bulb=length(float2(x,p.y-end));
           strand=(1.-smoothstep(.024,.052,abs(x)))*step(.0,p.y)*step(p.y,end);
           strand+=1.-smoothstep(.042,.083,bulb);
           strand+=(1.-smoothstep(.012,.036,abs(x-.24)))*step(.0,p.y)*step(p.y,end*.48);
       }
       float shape=saturate(pool+drops+strand)*(1.-smoothstep(.86,1.,max(abs(p.x),abs(p.y))));
       float3 lit=tint*gain*(.56+.83*f+.32*drops);
       float border=1.-smoothstep(.005,.046,abs(edge-.466));
       float fresnel=pow(1.-saturate(_WorldSpaceCameraPos.y/max(dist,.01)),3.);
       lit+=float3(.077,.086,.102)*border*smoothstep(.31,.77,speck)*(1.-age);
       [branch] if(wet){
           float4 plane=mul(_WetVP,float4(i.w,1));
           float2 uv=.5+.5*plane.xy/max(plane.w,.02);
           uv.y=1.-uv.y;
           float3 reflected=tex2Dlod(_WetImage,float4(saturate(uv+flow*.019),0,0)).rgb;
           lit+=min(reflected,3.)*(.053+.131*fresnel+.066*border);
           alpha*=1.-smoothstep(.14,1.,age)*(.84+.19*flow.y);
       }else{
           lit*=1.-.46*age;
           lit+=float3(.096,.109,.147)*smoothstep(.63,.82,speck)*pool*(1.-age);
       }
       return ink(lit,shape*alpha);
   }
   float4 frag(vin i):SV_Target{
       float2 p=i.uv;
       float r=length(p);
       float k=i.data.x,strength=i.data.y,age=i.data.z,t=i.data.w;
       float3 color=i.col.rgb;
       float d=distance(i.w,_WorldSpaceCameraPos);
       float alpha=saturate(i.col.a)*smoothstep(.23,.89,d);
       float aa=clamp(fwidth(r),.001,.051);
       float footprint=min(1.,fwidth(p.x));
       [branch] if(k<.5){
           return lightFx(color*strength,alpha*pow(saturate(1.-r),2.65));
       }
       [branch] if(k<1.5){
           float f=fbm(p*2.7+t+float2(0,-age*.8));
           float shape=(1.-smoothstep(.126,.91,r-.52*(f-.5)))*f;
           return ink(color*strength,alpha*shape*(1.-age));
       }
       [branch] if(k<3.5)return droplet(p,color,strength,alpha,t,step(2.5,k),footprint);
       [branch] if(k==4||k==13)return stain(i,color,strength,alpha,age,t,k==4,false,d);
       [branch] if(k==19){
           float3 n=float3(sin(t),0.,cos(t));
           float3 ray=i.w-.242*n+UNITY_MATRIX_V[0].xyz*p.x+UNITY_MATRIX_V[1].xyz*p.y-_WorldSpaceCameraPos;
           float2 uv=i.pos.xy/_ScreenParams.xy;
           float z=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv,0,0)));
           float3 world=_WorldSpaceCameraPos+ray*(z/max(.001,-dot(ray,UNITY_MATRIX_V[2].xyz)));
           float3 delta=world-i.w;
           float depth=dot(n,delta);
           float2 local=float2(dot(delta,float3(-n.z,0.,n.x)),-delta.y*.69)/max(.001,strength);
           clip(min(min(depth+.56,.049-depth),min(world.y-.012,1.-max(abs(local.x),abs(local.y)))));
           vin wall=i;
           wall.uv=local;
           float strengthWall=color.r>2.*color.g?.126:.221;
           return stain(wall,color,strengthWall,alpha,age,hash(i.w.xy+i.w.z)*67.,false,true,d);
       }
       [branch] if(k==5){
           // Static floor strokes are used by the boss warning seals.
           if(age==0&&t==0){
               float w=1.-smoothstep(.14,1.,abs(p.y));
               return lightFx(color*strength,alpha*(.24*w+.76*w*w));
           }
           float v=lerp(age,t,.5+.5*p.y);
           float f=noise2(float2(p.x*11.,v*9.));
           float w=smoothstep(-1.,1.,p.x)*(.114+.33*f)+.52*pow(saturate(p.x),22.);
           return lightFx(color*strength,alpha*w);
       }
       [branch] if(k==6){
           float delta=abs(r-.912);
           float edge=saturate(1.-delta*14.);
           float rim=1.-smoothstep(.004,.009+aa,delta);
           float f=smoothstep(.74,.906,r)*(1.-smoothstep(.904,.992,r));
           float a=atan2(p.y,p.x);
           float tile=smoothstep(.85,1.,cos(a*32+_Clock*1.54))*saturate(1.-abs(r-.789)*71.);
           float shape=.131*edge+.844*rim+.113*f+.41*tile;
           return lightFx(color*strength,alpha*shape);
       }
       [branch] if(k==7){
           float f=noise2(p*float2(4.4,2.4)+float2(t,-age*2));
           float shape=1.-smoothstep(.29,.83,r+.47*f-.23);
           return ink(color*strength,alpha*shape*(1.-age)*(.38+.6*f));
       }
       [branch] if(k==8){
           float f=noise2(p*float2(19.,11.)+t);
           float toe=length((p-float2(0,-.33))*float2(1.19,1.58));
           float heel=length((p-float2(0,.59))*float2(1.44,2.87));
           float sole=1.-smoothstep(.71,.99,min(toe,heel)+.31*(f-.5));
           return ink(color*strength*(.47+f),alpha*sole);
       }
       [branch] if(k==9){
           float f=fbm(p*2.32+t);
           float m=abs(p.x+.16*(f-.5))*(1.+p.y*.41);
           float scar=(1.-smoothstep(.009,.034,m))*(1.-smoothstep(.52,.99,abs(p.y)));
           float shard=smoothstep(.7,.82,noise2(p*float2(22,51)))*(1.-smoothstep(.27,.5,r));
           float crack=saturate(1.-abs(p.x+.22*sin(14*p.y+f))*62)*(1.-smoothstep(.19,.46,r));
           return ink(color*strength,alpha*saturate(scar+.5*shard+.68*crack+(1.-smoothstep(.024,.59,r))*.41*f));
       }
       if(k==10){
           float ring=abs(r-.846);
           float shape=(1.-smoothstep(.002,.012+aa,ring))+.19*(1.-smoothstep(.0,.11,ring));
           return lightFx(color*strength,alpha*shape);
       }
       [branch] if(k==11){
           float f=fbm(p*2.12+float2(t,-_Clock*1.69));
           float m=r+.594*(f-.5);
           float shape=1.-smoothstep(.201,.836,m);
           return lightFx(color*strength,alpha*shape*shape);
       }
       if(k==12){
           float band=1.-smoothstep(.53,1.,abs(p.x));
           float glint=1.-smoothstep(.018,.21,abs(p.x+.32));
           if(color.r>2.*color.g){
               float3 body=lerp(float3(.027,.00042,.00027),float3(.101,.0024,.00062),abs(p.x));
               return ink(body+glint*float3(.046,.012,.008),band*alpha);
           }
           return ink(color*strength*(.76+.38*p.x)+glint*float3(.27,.21,.18),band*alpha);
       }
       if(k==14){
           float wobble=.024*sin(17.*p.y+t)+.017*sin(22.*p.x-.47*t);
           float m=r+wobble;
           float ring=1.-smoothstep(.009,.027+aa,abs(m-.883));
           float inner=1.-smoothstep(.0,.027+aa,abs(m-.63));
           return lightFx(color*strength,alpha*(ring+.42*inner)*(.66+.32*sin(p.x*9.+t)));
       }
       if(k==15||k==20){
           float y=.5+.5*p.y;
           float lineGlow=pow(saturate(1.-abs(p.x)),2.);
           float endFade=1.-smoothstep(.76,1.,abs(p.y));
           float width=saturate(1.-abs(p.x)*2.77);
           float3 heat=lerp(color,color+.39,y*y);
           return lightFx(heat*strength,alpha*endFade*(lineGlow*.41+width*.73)*(k==20?1.:y));
       }
       [branch] if(k==16){
           float f=noise2(p*float2(3.21,6.17)+t+age*1.74);
           float m=length(float2(p.x*(1.37+.66*p.y),p.y))+.33*(f-.5);
           float inner=1.-smoothstep(.11,.803,m);
           return lightFx(lerp(color,float3(1.,.93,.61),inner)*strength,alpha*inner*(1.-age));
       }
       if(k==17){
           float ring=abs(r-.81);
           float angle=atan2(p.y,p.x);
           float pulse=.51+.36*cos(7.*angle+t)+.11*sin(23.*angle);
           float thin=1.-smoothstep(.009,.039+aa,ring);
           return lightFx(color*strength,alpha*(1.-age)*pulse*(thin+.16*saturate(1.-ring*6.)));
       }
       [branch] if(k==18){
           float f=noise2(p*3.+t);
           float m=length(beadUV(p))+.43*(f-.5);
           float glint=smoothstep(.72,.91,f)*(1.-smoothstep(.12,.59,length(p-float2(-.26,.32))));
           return ink(color*strength*(.61+f)+.29*glint,alpha*(1.-smoothstep(.61,.91,m)));
       }
       [branch] if(k==21){
           float f=noise2(float2(p.x*3.1,p.y*1.51)+t);
           float crest=.32+.67*f;
           float sheet=(1.-smoothstep(.72,1.,abs(p.x)))*(1.-smoothstep(crest-.13,crest,p.y))*smoothstep(-1.,-.41,p.y);
           float rim=1.-smoothstep(.04,.19,abs(p.y-crest+.12));
           return float4(color*strength*alpha*sheet*(.53+rim*1.18),alpha*sheet*.47);
       }
       // Fine leading edge of the sword ribbon.
       return lightFx(color*strength,alpha*(1.-smoothstep(.07,1.,abs(p.x))));
   }
   ENDCG
  }
 }
}

