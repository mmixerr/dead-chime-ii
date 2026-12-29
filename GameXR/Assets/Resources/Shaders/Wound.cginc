#ifndef DEAD_CHIME_WOUND_INCLUDED
#define DEAD_CHIME_WOUND_INCLUDED

// Rest-space projectors follow each surface point through its original morph.
// No render-target history, screen-space projection or shared mesh mutation.
Texture2D<float4> _WoundData;
float4 _WoundLo, _WoundHi;
float _WoundNodes, _WoundTime;

bool WoundCull(float3 localPos) {
    return _WoundNodes<.5 || any(localPos<_WoundLo.xyz) || any(localPos>_WoundHi.xyz);
}
int2 WoundAddress(int node) {
    return int2((node & 15)*8,node >> 4);
}
float4 WoundLoad(int2 addr,int column) {
    return _WoundData.Load(int3(addr.x+column,addr.y,0));
}
// Interior nodes use their six otherwise empty texels for nested bounds.
// Prune only when no descendant could beat the existing displacement / score.
// The outermost box always includes the full runnels of every old strike.
bool WoundLeaf(int2 addr,float3 localPos,inout int index,float best,bool vertexStage) {
    float4 lo=WoundLoad(addr,0),hi=WoundLoad(addr,1);
    bool contained=all(localPos>=lo.xyz) && all(localPos<=hi.xyz);
    [branch] if(contained && hi.w<.5 && _WoundNodes>=15. && (vertexStage || best>1.)) {
        if(vertexStage) {
            float4 lower=WoundLoad(addr,2),upper=WoundLoad(addr,3);
            contained=best<lower.w;
            // At aperture radius >= .63 the squared sink is below .616 of
            // its peak. Outside the geometry box only a stain can remain.
            if(best>.616*lower.w){lower=WoundLoad(addr,6);upper=WoundLoad(addr,7);}
            contained=contained && all(localPos>=lower.xyz) && all(localPos<=upper.xyz);
        }else{
            float ceiling=-hi.w;
            contained=best<ceiling;
            // Score > 1 implies radius < 1.24. If the incumbent also beats
            // the maximum at .63 then the small central box is sufficient.
            int rangeIndex=best>1.+.493*(ceiling-1.) ? 6:4;
            float3 lower=WoundLoad(addr,rangeIndex).xyz,upper=WoundLoad(addr,rangeIndex+1).xyz;
            contained=contained && all(localPos>=lower) && all(localPos<=upper);
        }
    }
    index=contained ? index+1 : max(index+1,(int)lo.w);
    return contained && hi.w>.5;
}
struct WoundField {
    float3 q;
    float seed;
    float roundHit;
    float strength;
    float born;
    float4 offset;
};
WoundField WoundRead(int2 addr,float3 localPos) {
    float4 center=WoundLoad(addr,2);
    float4 x=WoundLoad(addr,3),y=WoundLoad(addr,4),z=WoundLoad(addr,5);
    float3 v=localPos-center.xyz;
    WoundField f;
    f.q=float3(dot(x.xyz,v),dot(y.xyz,v),dot(z.xyz,v));
    f.seed=center.w;f.roundHit=x.w;f.strength=z.w;f.born=y.w;
    f.offset=WoundLoad(addr,6);
    return f;
}
float WoundLive(WoundField f) {
    float z=abs(f.q.z)*lerp(1.73,.609,f.roundHit);
    return 1.-smoothstep(.42,1.,z);
}
// Lower bound before evaluating the ragged edge. Use slightly wider limits
// than the actual knots, leaving a margin for float rounding on a posed rig.
float WoundMinimum(WoundField f) {
    float width=f.offset.w;
    float2 xy=abs(f.q.xy);
    float pellet=.884*length(xy)/width-.226;
    float cut=length(float2(xy.x,max(0.,xy.y-.041)/(.19*width)))-.071;
    return max(0.,lerp(cut,pellet,f.roundHit));
}

// Smooth irregular knots along the incision. Keep this inexpensive in the
// vertex stage, and use the exact same profile for the visible cavity.
float WoundKnot(float t) {
    float2 v=frac((floor(t)+float2(0.,1.))*.1031);
    v*=v+33.33;
    v=frac(v*(v+v));
    float x=frac(t);
    return lerp(v.x,v.y,x*x*(3.-2.*x));
}
// Distance in aperture radii. Two different scales of serration break up the
// outer lip and the smaller, bright band of fascia just below it.
float WoundDistance(WoundField f,out float2 profile) {
    float x=f.q.x,y=f.q.y,k=f.seed;
    float width=f.offset.w;
    float dist=0.;
    profile=0.;
    if(f.roundHit>.5){
        float2 h=float2(x*(1.+.115*sin(k)),y*.96)/width;
        float a=WoundKnot(3.1*x+1.6*y+k)+WoundKnot(4.4*y-2.7*x-2.*k)-1.;
        profile=h;
        // Radial distance through the shell, not just a cylinder on the
        // tangent plane. A ridge seen edge-on cannot turn into a long slit.
        float dz=max(0.,abs(f.q.z)-.075)*1.02/width;
        dist=length(float3(h,dz))+.183*a+.083*(WoundKnot(8.7*x+6.*y+k)-.5);
    }else{
        float bow=WoundKnot(x*3.1+k)-.5;
        float fold=WoundKnot(x*10.4-1.6*k)-.5;
        float tear=WoundKnot(x*31.+y*4.2+k)-.5;
        float warp=.054*bow+.019*fold+.008*tear;
        float breadth=.141*width*(1.+.32*fold+.24*bow+.12*tear);
        profile=float2(x,(y+warp)/breadth);
        // Allow a scything blade to follow a gently curved breastplate.
        // Farther folds get the torn margin before the cavity can stretch.
        float arch=saturate(x*x);
        float dz=max(0.,abs(f.q.z)-(.018+.115*arch))*(5.65-3.68*arch);
        dist=length(float3(profile,dz))+.078*tear+.062*(WoundKnot(67.*x-14.*y+k)-.5);
    }
    return max(.001,dist);
}

// Physically lower the original vertices and roll the margins outward. Use the
// deepest incision at intersections. Avoid summing offsets without bound when
// the player keeps striking the same point or two blades cross.
float3 WoundDisplace(float3 localPos,float metalMask) {
    float depth=0.,lip=0.;
    float3 inward=0.,outward=0.;
    int2 deepAddr=0,rimAddr=0;
    float deepGap=0.,rimGap=0.;
    int node=0;
    [loop] while(node<(int)_WoundNodes) {
        int2 addr=WoundAddress(node);
        if(!WoundLeaf(addr,localPos,node,depth,true))continue;
        WoundField f=WoundRead(addr,localPos);
        float3 ext=lerp(float3(1.2,.53,.58),float3(2.35,2.35,1.65),f.roundHit);
        if(any(abs(f.q)>ext))continue;
        float live=WoundLive(f);
        float scale=lerp(.104,.61,f.roundHit)*min(1.73,f.strength);
        float norm2=dot(f.offset.xyz,f.offset.xyz);
        [branch] if(depth>0. && _WoundNodes>=15.) {
            float nearest=WoundMinimum(f);
            float h=saturate(1.-nearest*nearest*nearest);
            float maxSink=live*scale*h*(1.18-.18*h);
            if(depth>maxSink*maxSink*norm2*1.0001)continue;
        }
        float2 profile;
        float d=WoundDistance(f,profile);
        if(d>1.46)continue;
        float hollow=saturate(1.-d*d*d);
        float sink=live*scale*hollow*(1.18-.18*hollow);
        float sink2=sink*sink*norm2;
        if(depth>0. && sink2<=depth)continue;
        float ridge=smoothstep(.78,1.03,d)*(1.-smoothstep(1.03,1.43,d));
        float fray=WoundKnot(dot(f.q.xy,float2(19.,7.)*lerp(1.,.18,f.roundHit))+f.seed);
        float raise=live*ridge*lerp(.024,.116,f.roundHit)*(.44+.92*fray);
        float gap=smoothstep(.2,.82,d)*(1.-smoothstep(.88,1.45,d));
        gap*=live*clamp(profile.y,-1.,1.)*(.018+.016*fray)*(1.-f.roundHit);
        if(sink2>depth){
            depth=sink2;inward=-sink*f.offset.xyz;deepGap=gap;deepAddr=addr;
        }
        if(raise*raise*norm2>lip){
            lip=raise*raise*norm2;outward=raise*f.offset.xyz;rimGap=gap;rimAddr=addr;
        }
    }
    // Reconstruct the transverse axis only once for the winning aperture.
    float3 displacement=depth>0. ? inward:outward;
    float opening=depth>0. ? deepGap:rimGap;
    [branch] if(opening!=0.) {
        int2 selected=depth>0. ? deepAddr:rimAddr;
        float3 side=cross(WoundLoad(selected,5).xyz,WoundLoad(selected,3).xyz);
        float det=dot(side,WoundLoad(selected,4).xyz);
        displacement+=side*(opening*sign(det)/max(1.e-10,abs(det)));
    }
    return displacement*lerp(1.,.69,saturate(metalMask));
}
float3 WoundOffset(float3 localPos,float metalMask) {
    float3 delta=0.;
    [branch] if(!WoundCull(localPos))delta=WoundDisplace(localPos,metalMask);
    return delta;
}
float3 WoundOffset(float3 localPos) {
    return WoundOffset(localPos,0.);
}

float WoundHash(float2 v) {
    float3 p=frac(v.xyx*float3(.1031,.11369,.13787));
    p+=dot(p,p.yzx+19.19);
    return frac((p.x+p.y)*p.z);
}
float WoundNoise(float2 p) {
    float2 baseCell=floor(p),f=frac(p);
    f=f*f*(3.-2.*f);
    return lerp(lerp(WoundHash(baseCell),WoundHash(baseCell+float2(1,0)),f.x),
                lerp(WoundHash(baseCell+float2(0,1)),WoundHash(baseCell+1.),f.x),f.y);
}

// Gravity is measured once at impact and stored in the wound frame. The old
// runnels never rotate over the skin when the victim changes pose.
float WoundDrip(WoundField f,float4 gravity,float age,float px) {
    if(gravity.z<.12)return 0.;
    float2 down=gravity.xy,side=float2(down.y,-down.x);
    float2 xy=f.q.xy;
    float k=f.seed;
    float along,dist,run,width,phase;
    if(f.roundHit>.5){
        along=dot(xy,down);
        if(along<.44 || along>3.64)return 0.;
        phase=k*13.;
        run=.78+gravity.z*(.6+2.17*frac(k*1.83));
        dist=dot(xy,side)+.42*sin(k)+.15*(WoundKnot(1.9*along+phase)-.5);
        width=.078+.039*frac(k);
    }else{
        // Find the closest of a family of parallel streaks. Near vertical cuts
        // feed a single longer stream extending from their lower extremity.
        float slope=side.x;
        float source;
        if(abs(slope)<.22)source=.85*sign(down.x);
        else {
            float cell=floor((dot(xy,side)/slope)*4.35+.5);
            source=(cell+.48*(WoundHash(float2(cell,k))- .5))/4.35;
        }
        if(abs(source)>.95)return 0.;
        float2 rel=xy-float2(source,0.);
        along=dot(rel,down);
        if(along<.025 || along>.81)return 0.;
        phase=k+17.*source;
        run=(.25+.53*WoundHash(float2(source*13.,k+1.)))*gravity.z;
        dist=dot(rel,side)+.018*(WoundKnot(9.*along+phase)-.5)+.011*along;
        width=.008+.008*frac(phase*1.74);
    }
    float grow=saturate(.36+age*(.92+.61*frac(phase)));
    float head=run*grow-along;
    if(head< -2.*width)return 0.;
    float r=width*(1.-.52*saturate(along/run)+.76*(1.-smoothstep(0.,2.65*width,abs(head))));
    float aa=min(width*2.,max(.32*width,px*.52));
    return (1.-smoothstep(r-aa,r+aa,abs(dist)))*smoothstep(-1.6*width,.25*width,head);
}

// Compete by depth, not by submission order. A later splash cannot paint over
// the black core or replace the torn margin of an older wound.
struct WoundPick {
    int2 addr;
    float score;
    float drip;
    float d;
    float coverage;
    float px;
    float2 profile;
    float style;
    float cloth;
};
WoundPick WoundSelect(float3 localPos,float3 dx,float3 dy,float metalMask) {
    WoundPick winner=(WoundPick)0;
    int node=0;
    [loop] while(node<(int)_WoundNodes) {
        int2 addr=WoundAddress(node);
        if(!WoundLeaf(addr,localPos,node,winner.score,false))continue;
        WoundField f=WoundRead(addr,localPos);
        float live=WoundLive(f);
        if(live<.003)continue;
        [branch] if(winner.score>1. && _WoundNodes>=15.) {
            float nearest=WoundMinimum(f);
            float ceiling=live*(1.+max(0.,1.24-nearest)*(1.+f.strength*.22));
            if(winner.score>ceiling*1.0001)continue;
        }
        float2 profile;
        float d=WoundDistance(f,profile);
        float fringe=lerp(1.96,2.11,f.roundHit);
        // Even a fully wet streak cannot exceed this value. Avoid its flow
        // fetch, derivatives and pixel footprint for non-winning candidates.
        float weight=1.+max(0.,1.24-d)*(1.+f.strength*.22);
        if(winner.score>=live*weight)continue;
        float4 flow=WoundLoad(addr,7);
        float cloth=step(8.,flow.w);
        flow.w-=8.*cloth;
        float style=flow.w>4.5 ? flow.w-4. : flow.w;
        if(metalMask>.5 || (metalMask<0. && flow.w>4.5))style=4.;
        float3 x=WoundLoad(addr,3).xyz,y=WoundLoad(addr,4).xyz;
        float2 sx=float2(dot(dx,x),dot(dx,y)),sy=float2(dot(dy,x),dot(dy,y));
        float px=sqrt(max(dot(sx,sx),dot(sy,sy)));
        float age=max(0.,_WoundTime-f.born);
        float drip=0.;
        [branch] if(d>.88 && style<3.5 && winner.score<1.)
            drip=WoundDrip(f,flow,age,px);
        if(d>fringe && drip<=.001)continue;
        float stain=1.-smoothstep(.99,fringe,d);
        if(f.roundHit<.5)stain*=1.-smoothstep(.985,1.13,abs(f.q.x));
        float coverage=max(stain,drip)*live;
        float score=coverage*weight;
        if(score<=winner.score)continue;
        winner.addr=addr;winner.score=score;winner.drip=drip;winner.d=d;
        winner.coverage=coverage;winner.px=px;winner.profile=profile;winner.style=style;
        winner.cloth=cloth;
    }
    return winner;
}

// The geometric depression carries the silhouette and actual depth. Finer
// detail below triangle size uses the same aperture, lit along its sidewalls.
float3 WoundFinish(float3 localPos,float3 worldPos,float3 normalWS,float3 lit,WoundPick pick) {
    WoundField f=WoundRead(pick.addr,localPos);
    float4 x=WoundLoad(pick.addr,3),y=WoundLoad(pick.addr,4);
    float3 V=normalize(_WorldSpaceCameraPos-worldPos);
    float3 N=normalize(normalWS);
    N*=dot(N,V)<0.?-1.:1.;
    float3 U=normalize(mul(x.xyz,(float3x3)unity_WorldToObject));
    float3 B=normalize(mul(y.xyz,(float3x3)unity_WorldToObject));
    float d=pick.d,seed=f.seed,shot=f.roundHit,age=max(0.,_WoundTime-f.born);
    float metal=step(3.5,pick.style);
    float ice=step(1.5,pick.style)*(1.-step(2.5,pick.style));
    float bug=step(2.5,pick.style)*(1.-metal);
    float fresh=exp2(-age*.64);
    float beat=sin(age*9.3+seed)*fresh;
    float2 slope=pick.profile*float2(lerp(.174,1.,shot),1.);
    slope*=rsqrt(max(.002,dot(slope,slope)));
    float2 uv=f.q.xy*lerp(1.,.165,shot);
    float2 gaze=float2(dot(V,U),dot(V,B));
    float wall=smoothstep(.22,.74,d)*(1.-smoothstep(.85,1.02,d));
    float ridge=smoothstep(.93,1.06,d)*(1.-smoothstep(1.06,1.35,d));
    float incision=1.-smoothstep(.86,1.025,d);
    float2 interior=uv-gaze*(.038*incision*f.strength/max(.48,dot(N,V)));
    // Warp the grain of the tissue in broad bundles. Short oblique fibres
    // break up independently on either side of the cavity, with no tile period.
    float pixel=pick.px*lerp(1.,.165,shot);
    float detail=1.-smoothstep(.006,.032,pixel);
    float grain=1.-smoothstep(.0025,.013,pixel);
    float mass=WoundNoise(interior*float2(6.7,10.)+seed);
    float bend=WoundNoise(interior*float2(12.,17.)-seed);
    float2 fibres=interior+float2((mass-.5)*.038+(bend-.5)*.013,(bend-.5)*.024);
    fibres.x+=interior.y*(.12+.35*frac(seed))+.061*abs(interior.y);
    float coarse=WoundNoise(fibres*float2(21.,15.)+seed);
    float small=lerp(.5,WoundNoise(uv*67.+seed*2.),detail);
    float bundle=WoundNoise(fibres*float2(46.,9.)+seed*3.);
    float thread=WoundNoise(fibres*float2(107.,23.)+float2(coarse,seed));
    float muscle=lerp(coarse,bundle,.65*detail);
    float strand=saturate(.49+1.16*(muscle-.5)+.46*(thread-.5)*grain+.24*(mass-.5));
    float bevel=.843+(coarse-.5)*.165+(small-.5)*.056;
    float layer=(1.-smoothstep(.009,.077,abs(d-bevel)))*(.21+.69*strand)*smoothstep(.13,.63,bend);
    float channel=1.-smoothstep(.31,.73,d);
    float3 normalDelta=(slope.x*U+slope.y*B)*(.88*ridge-1.42*wall);
    normalDelta+=(small-.5)*(.18*U-.23*B)+.46*(strand-.5)*U+(coarse-.5)*.29*B;
    float3 n=normalize(N+normalDelta);
    float3 key=normalize(float3(-.32,.81,.62));
    float diffuse=.57+.44*saturate(dot(n,key))+.18*saturate(dot(n,V));
    float fresnel=pow(1.-saturate(dot(n,V)),3.);
    float gloss=pow(saturate(dot(n,normalize(key+V+float3(.0001,0.,0.)))),38.);
    float shine=(.25+.75*strand)*(gloss+.36*fresnel)*(.13+.87*saturate(wall+ridge+pick.drip));
    float pulse=1.+.087*beat+.062*fresh;
    float3 color;

    [branch] if(metal>.5) {
        // Torn, blackened metal with bright broken facets at the cut and a
        // narrow score in the direction in which the burr was pulled.
        float goldTone=saturate((lit.r-lit.b)*4.);
        float3 bare=lerp(float3(.45,.56,.67),float3(.81,.47,.16),goldTone);
        float facet=step(.49,coarse)*.34+step(.61,small)*.28+.28;
        float3 oxide=float3(.006,.007,.012)+bare*(.016+.089*strand)*wall;
        float glint=pow(saturate(dot(n,normalize(V+float3(.74,.58,.34)))),12.);
        float rim=(.4*layer+ridge*.34+wall*.09)*(.58+facet+glint);
        float crack=1.-smoothstep(.008,.064,abs(sin(29.*uv.x+24.*uv.y+1.6*coarse)));
        color=lerp(oxide,lit*.26+bare*.042*facet,smoothstep(.89,1.16,d));
        color+=bare*rim+shine*bare*.52;
        color*=1.-.86*crack*smoothstep(1.02,1.32,d);
        pick.coverage*=1.-.61*smoothstep(1.1,1.65,d)*(1.-facet*.7);
    }else{
        // Inner cavity, exposed muscle bundles, subdermal fibres and a wet
        // meniscus. Cold fractures and chitin use their own fluids and rims.
        float3 heart=float3(.018,.0007,.0025);
        float3 flesh=float3(.36,.012,.019);
        float3 fascia=float3(.67,.128,.083);
        float3 fluid=float3(.152,.0023,.0065);
        if(ice>.5){
            heart=float3(.002,.009,.031);
            flesh=float3(.009,.135,.45);
            fascia=float3(.35,.83,1.38);
            fluid=float3(.016,.192,.51);
            strand=lerp(strand,step(.49,coarse),.54);
        }
        if(bug>.5){
            heart=float3(.008,.015,.001);
            flesh=float3(.184,.254,.017);
            fascia=float3(.79,.60,.073);
            fluid=float3(.153,.263,.008);
        }
        // The lip nearest the key casts a soft shadow down one wall. Narrow
        // glints, small bridges of connective tissue and pooled blood persist
        // even at grazing angles. Keep a readable dark channel at gameplay LOD.
        float rimSide=dot(slope.x*U+slope.y*B,key);
        float occlusion=1.-.66*smoothstep(-.34,.66,rimSide+.31*(mass-.5))*wall;
        float cord=smoothstep(.57,.92,strand)*smoothstep(.16,.51,d)*(1.-smoothstep(.69,.93,d));
        float ridges=wall*(.18+.88*strand)+.24*cord;
        float deep=saturate((f.strength-.84)*1.12);
        float3 cavity=heart*(.44+coarse+.52*strand)*(1.-deep*channel*.49);
        cavity+=(flesh*ridges+fascia*(layer*.91+cord*.14))*pulse*occlusion;
        float blade=(1.-shot)*(1.-.6*pick.cloth);
        float groove=1.-smoothstep(.33,.63,d+.09*(mass-.5));
        cavity*=1.-blade*groove*(.52+.22*deep);
        float3 film=fluid*(.34+.84*mass+.46*coarse)*pulse;
        film+=fascia*ridge*(.017+strand*.073)*(.21+.79*bend);
        film*=1.-.18*blade*smoothstep(.9,1.23,d)*(1.-pick.drip);
        color=lerp(film,cavity,incision)*diffuse;
        float glints=smoothstep(.54,.94,.62*thread+.38*small)*grain;
        float slick=shine*(.35+.59*coarse+glints)+glints*ridge*.17;
        color+=float3(.86,.87,.96)*slick*(.15+.19*fresh+.19*ice)*occlusion;
        color+=ice*(fascia*(.12*wall+.16*layer)+heart*.67);
        color+=bug*fluid*(.082+.09*fresh)*(1.-channel);
        // A broken wet edge follows the exposed fibres. Broaden the highlight
        // at distance without brightening the floor of the cut.
        float bead=1.-smoothstep(.012,.065+.046*(1.-detail),abs(d-(bevel+.074)));
        float wet=bead*(.24+.76*smoothstep(.36,.78,.62*bend+.38*strand))*(.28+.72*occlusion)*blade;
        color+=wet*(fascia*(.17+.12*strand)+float3(.89,.92,.99)*(.035+.055*fresh+.21*fresnel+.30*gloss));
        color*=1.-blade*.29*smoothstep(1.01,1.12,d)*(1.-smoothstep(1.12,1.24,d))*(1.-pick.drip);
        // Smear in the actual direction of blade travel. Longer streaks on the
        // exit side of the stroke catch on the raised lip and mix with the skin.
        float exitSide=smoothstep(-.88,.97,uv.x);
        float2 brush=float2(uv.x*4.8,uv.y*82.+(mass-.5)*1.3+uv.x*1.6);
        float trail=WoundNoise(brush+seed);
        float smear=smoothstep(.34,.79,trail+.14*exitSide)*(.39+.61*exitSide);
        float stain=smoothstep(1.015,1.47,d)*(1.-pick.drip);
        float spatter=smoothstep(.59,.82,.59*small+.41*coarse);
        float deposit=lerp(.13+.78*smear+.19*spatter,.12+.61*spatter+.26*bend,shot);
        pick.coverage*=lerp(1.,saturate(deposit),stain);
        color=lerp(color,lit*.18+fluid*(.35+.56*trail),stain*.65);
        if(bug>.5){
            // Fractured plates retain their source hue outside the torn
            // cuticle. Yellow haemolymph collects inside the broken seam.
            float shard=step(.51,coarse)*.52+step(.55,bend)*.27+.21;
            float3 shell=lit*(.35+.64*shard)+float3(.061,.108,.096)*shard*diffuse;
            float split=smoothstep(.86,1.12,d+.084*(coarse-.5));
            color=lerp(color,shell,split*(.42+.45*shard)*(1.-pick.drip));
            color+=fascia*layer*.18*occlusion;
        }
        if(pick.cloth>.5){
            // Wet fibres at the torn edge catch the colour of the underlying
            // robe. Break the fringe into warp and weft along the stroke.
            float weft=smoothstep(.42,.76,thread*.62+bundle*.38);
            float loose=smoothstep(.7,1.08,d+.17*(weft-.5));
            float3 yarn=lit*(.31+.8*weft)+fascia*(.045+.15*weft)*ridge;
            color=lerp(color,yarn,loose*(.48+.38*weft)*(1.-pick.drip));
            color=lerp(color,heart+fluid*(.08+.21*strand),channel*.39);
        }
        // A drop retains its colour after the pulse stops.
        color=lerp(color,film+float3(.72,.76,.9)*(.16*shine+.024*small*small),pick.drip*step(1.12,d));
    }
    return lerp(lit,max(0.,color),saturate(pick.coverage));
}

float3 WoundShade(float3 localPos,float3 worldPos,float3 normalWS,float3 lit,float metalMask) {
    float3 dx=ddx(localPos),dy=ddy(localPos);
    [branch] if(!WoundCull(localPos)) {
        WoundPick pick=WoundSelect(localPos,dx,dy,metalMask);
        [branch] if(pick.score>.001)lit=WoundFinish(localPos,worldPos,normalWS,lit,pick);
    }
    return lit;
}
float3 WoundShade(float3 localPos,float3 worldPos,float3 normalWS,float3 lit) {
    return WoundShade(localPos,worldPos,normalWS,lit,-1.);
}

#endif
