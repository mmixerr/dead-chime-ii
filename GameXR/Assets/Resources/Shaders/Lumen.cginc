#ifndef CHIME_INCLUDED
#define CHIME_INCLUDED
#include "UnityCG.cginc"
float _Clock,_Dark,_Lightning,_MirrorPass,_Fury,_Pulse,_Energy;
float4 _Flash,_FlashColor,_RuneLight,_Lantern,_Plume;
float4 _Fire[8];
float4 _Wave[16];
float4 _Feet[18];
sampler2D _DepthLight,_WetImage;
float4x4 _DepthVP,_WetVP;
float3 _Hero,_Monster;
float _Wind;
float2 hash22(float2 p){
    float3 h=frac(float3(p.xyx)*float3(.1031,.1030,.0973));
    h+=dot(h,h.yzx+33.33);
    return frac((h.xx+h.yz)*h.zy);
}
float hash(float2 p){
    float3 p3=frac(float3(p.xyx)*.1031);
    p3+=dot(p3,p3.yzx+33.33);
    return frac((p3.x+p3.y)*p3.z);
}
float noise2(float2 x){
    float2 i=floor(x);float2 f=frac(x);
    f=f*f*(3.-2.*f);
    return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1.),f.x),f.y);
}
float fbm(float2 p){
    float a=0;
    float2x2 m=float2x2(1.62,1.22,-1.22,1.62);
    [unroll]for(int j=0;j<4;j++){a+=noise2(p)*(0.53/(1<<j));p=mul(m,p)+13.8;}
    return a;
}
float occluder(float4 blocker){
    // Fade an interior support only while the free camera would intersect it
    // or the support sits between the lens and the knight.
    if(_MirrorPass>.5||blocker.w<.01)return 0.;
    float2 cam=_WorldSpaceCameraPos.xz;
    float2 end=_Hero.xz;
    float2 d=end-cam;
    float t=saturate(dot(blocker.xz-cam,d)/max(.001,dot(d,d)));
    float dist=length(blocker.xz-(cam+d*t));
    float edge=blocker.w+smoothstep(.24,1.,1.-t)*.091;
    float influence=1.-smoothstep(edge-.04,edge+.63,dist);
    float rear=1.-smoothstep(.82,1.,t);
    return influence*max(rear,1.-smoothstep(.42,.91,length(cam-blocker.xz)));
}
float3 moonDir(){return normalize(float3(-.25,.78,.85));}
float3 haze(float3 c,float3 p,float3 v,float dist){
    float lum=saturate(dot(-v,moonDir()));
    float wh=pow(saturate(-v.z),5);
    float h=max(0,p.y);
    float dens=(.009+.016*exp(-h*.53)+.002*min(h,10.)*.19);
    float f=1-exp(-dens*max(0.,dist-2.8));
    float3 sky=lerp(float3(.018,.054,.093),float3(.082,.246,.395),saturate(.31+v.y*.33+wh*.65));
    sky+=pow(lum,8)*float3(.21,.41,.62)+pow(lum,38)*float3(.35,.52,.76);
    sky*=1.-_Dark*.64;
    sky+=_Lightning*float3(.35,.56,.8);
    return lerp(c,sky,f*f*.85+f*.23);
}
float4 _WorldTorch;
float3 colorTorch(){return _WorldTorch.w>.5?_WorldTorch.rgb:float3(1,.26,.043);}
float3 colorMoon(){return float3(.52,.79,1.18)*(1.-_Dark*.68+_Lightning);}
float attenShadow(float2 sc,float z){
    float s=tex2D(_DepthLight,sc).r;
    return saturate((s-z)*2400+1.6);
}
float shadow(float3 p,float3 norm){
    float3 w=mul(_DepthVP,float4(p+norm*.011,1)).xyz;
    float2 uv=w.xy*.5+.5;
    #if UNITY_UV_STARTS_AT_TOP
    uv.y=1.-uv.y;
    #endif
    float z=w.z;
    #if defined(UNITY_REVERSED_Z)
    z=1-z;
    #endif
    float2 a=float2(.7,.35)/2048;float2 b=float2(-a.y,a.x);
    float q=(attenShadow(uv+a,z)+attenShadow(uv-a,z)+attenShadow(uv+b,z)+attenShadow(uv-b,z))*.25;
    return lerp(1.,q,saturate((.5-max(abs(uv.x-.5),abs(uv.y-.5)))*38.));
}
// Soft geometry-based occlusion below the creature and knight.
float spot(float3 p,float3 c,float w){
    float3 d=p-c;
    return saturate(1-dot(d.xz,d.xz)/(w*w))*saturate(1.-abs(d.y)*.86);
}
#endif




