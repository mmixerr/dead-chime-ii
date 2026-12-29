Shader "Vesper/Lens"{
 Properties { _MainTex ("Main",2D)="black"{} }
 SubShader{
  Cull Off ZTest Always ZWrite Off
  CGINCLUDE
  #include "Lumen.cginc"
  sampler2D _MainTex, _Veil, _Bloom, _Wide;
  UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
  float4 _MainTex_TexelSize,_StepUV;
  float _Injury,_Impact,_Exposure,_BlurAmount,_Aperture;
  float4 _Crossing;
  float4x4 _Frustum;
  float3 toLinear(float2 uv){return tex2D(_MainTex,uv).rgb;}
  float depthAt(float2 uv){return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));}
  float4 clouds(v2f_img i):SV_Target{
    float2 uv=i.uv;
    float z=depthAt(uv);
    float2 d=_MainTex_TexelSize.xy;
    float occ=0.;
    float rad=min(38.,210./max(.4,z));
    float pivot=hash(i.pos.xy)*6.283;
    float2 t=float2(cos(pivot),sin(pivot));
    [unroll] for(int a=0;a<6;a++){
        float2 offset=t*d*rad*(.16+.14*a);
        float q=z-depthAt(uv+offset),s=z-depthAt(uv-offset);
        float m=saturate(1.-abs(q)*1.75),n=saturate(1.-abs(s)*1.75);
        occ+=saturate((q+s-.012)*7)*m*n;
        occ+=.47*(saturate(q*11)*m*(1.-n)+saturate(s*11)*n*(1.-m));
        t=mul(float2x2(.12,-.992,.992,.12),t);
    }
    float3 ray=lerp(lerp(_Frustum[0].xyz,_Frustum[1].xyz,uv.x),lerp(_Frustum[3].xyz,_Frustum[2].xyz,uv.x),uv.y);
    float3 origin=_WorldSpaceCameraPos;
    float maxDist=min(z,49.);
    float stepLen=maxDist/20.;
    float3 p=origin+ray*stepLen*frac(pivot*4.8);
    float shafts=0;
    [loop]for(int k=0;k<20;k++){
        // The narrow windows to the left rake shafts across the nave.
        float h=p.y+(13.+p.x)*.84;
        float zc=p.z+(13.+p.x)*.49;
        float slot=abs(frac(zc/5.+.5)-.5);
        float mask=smoothstep(.35,.225,slot)*(.38+.55*smoothstep(.13,.08,abs(slot-.135)));
        mask*=smoothstep(4.,6.,h)*smoothstep(15.,10.,h);
        float2 proj=p.xy+float2(-.21,.36)*(24.-p.z)-float2(0,12.);
        float rose=length(proj);
        float gla=1.-smoothstep(4.3,5.75,rose);
        gla*=.67+.27*cos(rose*6.);
        shafts+=mask*.75+gla;
        p+=ray*stepLen;
    }
    float density=shafts*stepLen*.0062*(1.-_Dark*.8+_Lightning);
    float3 beam=float3(.29,.59,.9)*density;
    // Intersect the eye ray with the thin, slowly drifting banks above the water.
    float3 endPt=origin+ray*maxDist;
    float low=1.-smoothstep(.07,1.52,endPt.y);
    float band=smoothstep(3.,16.,maxDist)*low;
    [branch]if(band>.001){
        float2 flow=endPt.xz*.265+float2(-.048,.023)*_Clock;
        float patchiness=fbm(flow+float2(.37*noise2(flow*1.3),.15));
        float wisp=smoothstep(.33,.86,patchiness-.155*max(0.,endPt.y));
        float refracted=smoothstep(.03,1.,abs(ray.z));
        beam+=band*wisp*float3(.029,.063,.105)*(.47+.53*refracted)*(1.-_Dark*.54+_Lightning);
    }
    float oc=1-saturate(occ*.124);
    return float4(beam,oc);
  }
  float4 bright(v2f_img i):SV_Target{
    float2 uv=i.uv;
    float3 c=tex2D(_MainTex,uv).rgb;
    float v=max(c.x,max(c.y,c.z));
    return float4(min(c*max(0.,v-.80)/(v+.32),11.),1);
  }
  float4 blur(v2f_img i):SV_Target{
    float2 d=_StepUV.xy;
    float4 c=tex2D(_MainTex,i.uv)*.227027;
    c+=.316216*(tex2D(_MainTex,i.uv-d*1.384615)+tex2D(_MainTex,i.uv+d*1.384615));
    c+=.07027*(tex2D(_MainTex,i.uv-d*3.230769)+tex2D(_MainTex,i.uv+d*3.230769));
    return c;
  }
  float3 tone(float3 c){
    c=max(c,0);
    c=(c*(2.51*c+.03))/(c*(2.43*c+.59)+.14);
    return saturate(c);
  }
  float4 finish(v2f_img i):SV_Target{
    float2 u=i.uv,rc=u-.5;
    float rsq=dot(rc,rc);
    float2 b=_MainTex_TexelSize.xy;
    float3 col=tex2D(_MainTex,u).rgb;
    float4 veil=tex2D(_Veil,u);
    float2 spread=rc*rsq*(_Impact*.045+_BlurAmount*.05);
    if(_Impact+_BlurAmount>.005) {
        col=.48*col+.22*toLinear(u-spread*.38)+.18*toLinear(u-spread*.69)+.12*toLinear(u-spread);
    }
    col*=lerp(.13,1.,veil.a);
    col+=veil.rgb;
    col+=tex2D(_Bloom,u).rgb*.18+tex2D(_Wide,u).rgb*.29;
    float vig=saturate(1.-rsq*.94);
    col=col*vig+float3(.002,.003,.006);
    float wound=saturate(rsq*rsq*9)*_Injury;
    col=col*(1.-wound*.89)+float3(.55,.008,.001)*wound;
    col=tone(col*_Exposure);
    float lum=dot(col,float3(.21,.72,.07));
    col=lerp(lum.xxx,col,1.08);
    if(_Crossing.a>0.)col=lerp(col,_Crossing.rgb,_Crossing.a);
    return float4(max(0.,col),1);
  }
  // Photographic focus with a distributed disk aperture, in photo mode only.
  float4 portrait(v2f_img i):SV_Target{
    float2 uv=i.uv;
    float focus=max(.21,depthAt(float2(.5,.5)));
    float z=max(.1,depthAt(uv));
    float diff=abs(1.-focus/z);
    float circle=_Aperture*min(1.43,max(0.,diff-.095));
    float3 col=tex2D(_MainTex,uv).rgb;
    if(circle<.025)return float4(col,1);
    float2 a=float2(0.,1.);
    float2 step=float2(abs(_MainTex_TexelSize.x/_MainTex_TexelSize.y),1)*circle*.00592;
    float wt=1.;
    [loop]for(int k=0;k<33;k++){
        a=mul(float2x2(-.73736887,.67549029,-.67549029,-.73736887),a);
        float2 at=uv+step*a*sqrt((k+.5)/33.);
        float sd=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(at,0,0)));
        float3 rgb=tex2Dlod(_MainTex,float4(at,0,0)).rgb;
        float rad=abs(1.-focus/max(sd,.1));
        float w=lerp(.072,1.,smoothstep(.0,.44,rad/diff));
        w*=1.+pow(saturate(max(max(rgb.r,rgb.b),rgb.g)),5.)*.61;
        wt+=w; col+=rgb*w;
    }
    return float4(col/wt,1);
  }
  sampler2D _VrPlate;
  float4 _VrRight,_VrUp,_VrNormal,_VrParams;
  float4 vrOutput(float3 color,float2 uv){
    [branch] if(_VrParams.x>0.){
        float3 ray=lerp(lerp(_Frustum[0].xyz,_Frustum[1].xyz,uv.x),lerp(_Frustum[3].xyz,_Frustum[2].xyz,uv.x),uv.y);
        float denom=dot(ray,_VrNormal.xyz);
        float t=_VrNormal.w/max(.003,denom);
        float2 at=float2(dot(_VrRight.xyz,ray),dot(_VrUp.xyz,ray))*t+float2(_VrRight.w,_VrUp.w);
        float2 tex=.5+at*float2(1.,1536./1080.)*_VrParams.x;
        float vignette=smoothstep(.22,.58,length(uv-.5))*_VrParams.y;
        color*=(1.-vignette*.93)*_VrParams.w;
        [branch] if(denom>0.&&t>0.&&all(tex>.0)&&all(tex<1.)){
            float4 ink=tex2Dlod(_VrPlate,float4(tex,0,0));
            color=ink.rgb+color*(1.-saturate(ink.a));
        }
        color*=1.-saturate(_VrParams.z);
    }
    return float4(color,1);
  }
  float4 aa(v2f_img i):SV_Target{
    float2 uv=i.uv;
    float2 p=abs(_MainTex_TexelSize.xy);
    float3 w=float3(.299,.587,.114);
    float3 mid=toLinear(uv);
    float nw=dot(w,toLinear(uv+float2(-p.x,p.y)));
    float ne=dot(w,toLinear(uv+p));
    float sw=dot(w,toLinear(uv-p));
    float se=dot(w,toLinear(uv+float2(p.x,-p.y)));
    float m=dot(mid,w);
    float low=min(m,min(min(nw,ne),min(sw,se)));
    float high=max(m,max(max(nw,ne),max(sw,se)));
    if(high-low<max(.022,high*.105))return vrOutput(mid,uv);
    float2 dir=float2((nw+ne)-(sw+se),(nw+sw)-(ne+se));
    float red=max((nw+ne+sw+se)*.03125,.0078);
    dir=clamp(dir/(min(abs(dir.x),abs(dir.y))+red),-6.,6.)*p;
    float3 a=.5*(toLinear(uv-dir/6.)+toLinear(uv+dir/6.));
    float3 c=a*.5+.25*(toLinear(uv-dir*.5)+toLinear(uv+dir*.5));
    float l=dot(c,w);
    return vrOutput(lerp(l<low||l>high?a:c,mid,.13),uv);
  }
  sampler2D _PreviousColor;
  float4x4 _OldFrame;
  float4 _SampleShift;
  float _FirstFrame;
  float3 toYCC(float3 c){return float3(dot(c,float3(.25,.5,.25)),.5*(c.r-c.b),.25*(2.*c.g-c.r-c.b));}
  float3 toRGB(float3 c){return float3(c.x+c.y-c.z,c.x+c.z,c.x-c.y-c.z);}
  float4 temporal(v2f_img i):SV_Target{
    float2 uv=i.uv;
    float2 dx=abs(_MainTex_TexelSize.xy);
    float z=SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv);
    float depth=LinearEyeDepth(z);
    float3 mid=toLinear(uv);
    if(_FirstFrame>.5)return float4(mid,depth);
    float4 refClip=mul(_OldFrame,float4(uv*2.-1.,z,1.));
    float2 histUV=refClip.xy/max(.01,refClip.w)*.5+.5;
    float4 history=tex2D(_PreviousColor,histUV);
    float2 velocity=abs((uv-histUV)/dx);
    float motion=max(velocity.x,velocity.y);
    float expected=depth*refClip.w;
    float dz=abs(history.a-expected)/max(.072,expected*.033);
    float fail=smoothstep(.35,1.75,dz);
    float inside=all(abs(histUV-.5)<.499)*step(.071,refClip.w);
    float3 src=toYCC(mid),mu=src,sq=src*src,low=src,high=src;
    float3 alt=0;
    [unroll]for(int k=0;k<8;k++){
        int id=k+(k>=4?1:0);
        float2 offset=float2(id%3-1,id/3-1)*dx;
        float3 v=toYCC(toLinear(uv+offset));
        mu+=v;sq+=v*v;low=min(low,v);high=max(high,v);
        alt+=v*(k==0||k==2||k==5||k==7?.071:.179);
    }
    mu*=.1111111;
    float3 sigma=sqrt(abs(sq*.1111111-mu*mu));
    float spread=1.48-.51*saturate(motion*.064);
    float3 prev=toYCC(history.rgb);
    float3 lo=max(low,mu-sigma*spread),hi=min(high,mu+sigma*spread);
    float3 axis=max(.0006,(hi-lo)*.5);
    float3 center=(hi+lo)*.5;
    float3 d=prev-center,dist=abs(d)/axis;
    float3 clipped=center+d/max(1.,max(dist.x,max(dist.y,dist.z)));
    float novelty=abs(src.x-prev.x)/(max(.064,mu.x)+.086);
    float reactive=smoothstep(.16,1.21,novelty);
    float weight=(.895-.29*saturate(motion*.049))*inside*(1.-.94*fail)*(1.-.77*reactive);
    float variation=max(abs(src.x-alt.x),high.x-low.x);
    float3 filtered=lerp(src,alt,smoothstep(.121,.52,variation)*(.215+.17*fail+.07*reactive));
    return float4(saturate(toRGB(lerp(filtered,clipped,weight))),depth);
  }
  float4 polish(v2f_img i):SV_Target{
    float2 p=abs(_MainTex_TexelSize.xy);
    float2 uv=i.uv;
    float3 c=toLinear(uv);
    float3 a=toLinear(uv+float2(0,p.y));
    float3 b=toLinear(uv-float2(0,p.y));
    float3 d=toLinear(uv+float2(p.x,0));
    float3 e=toLinear(uv-float2(p.x,0));
    float3 lo=min(c,min(min(a,b),min(d,e))),hi=max(c,max(max(a,b),max(d,e)));
    float3 contrast=c-(a+b+d+e)*.25;
    float amount=.28-.136*saturate(dot(hi-lo,float3(.55,1.12,.33)));
    float3 headroom=max(.0004,min(c,1.-c));
    c+=clamp(amount*contrast,-headroom*.196,headroom*.18);
    return float4(saturate(c),1);
  }
  ENDCG
  Pass {
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vert_img
   #pragma fragment clouds
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vert_img
   #pragma fragment bright
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vert_img
   #pragma fragment blur
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vert_img
   #pragma fragment finish
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vert_img
   #pragma fragment aa
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vert_img
   #pragma fragment portrait
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vert_img
   #pragma fragment temporal
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vert_img
   #pragma fragment polish
   ENDCG
  }
 }
}




