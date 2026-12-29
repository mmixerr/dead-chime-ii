#ifndef DEAD_CHIME_TRAUMA_INCLUDED
#define DEAD_CHIME_TRAUMA_INCLUDED

Texture2D<float4> _TraumaData;
float _TraumaCount;
float4 _TraumaLo, _TraumaHi;

// Return squared distance in aperture radii. Any open channel wins over
// every coloured edge. No screen coordinates, eye offsets or alpha blending.
float TraumaNearest(float3 rest,out float3 rim) {
    rim=0.;
    float best=4.;
    [branch] if(_TraumaCount>.5 && all(rest>=_TraumaLo.xyz) && all(rest<=_TraumaHi.xyz)) {
        int count=(int)_TraumaCount;
        int node=count>1 ? 1:0; // The root box was already tested above.
        [loop] while(node<2*count-1) {
            int3 addr=int3((node & 7)*4,node >> 3,0);
            float4 start=_TraumaData.Load(addr);
            node++;
            [branch] if(start.w<0.) {
                float3 hi=_TraumaData.Load(addr+int3(1,0,0)).xyz;
                if(any(rest<start.xyz) || any(rest>hi))node=(int)(-start.w);
                continue;
            }
            float3 delta=rest-start.xyz;
            float4 axis=_TraumaData.Load(addr+int3(3,0,0));
            float z=dot(delta,axis.xyz);
            if(z<-.02 || z>start.w)continue;
            float2 uv=float2(dot(delta,_TraumaData.Load(addr+int3(1,0,0)).xyz),
                             dot(delta,_TraumaData.Load(addr+int3(2,0,0)).xyz));
            float d2=dot(uv,uv);
            if(d2<best) {
                best=d2;
                if(best<1.)break;
                rim=float3(uv,z*axis.w);
            }
        }
    }
    return best;
}

// Depth / shadow passes. TraumaShade includes the same discard for colour.
void TraumaClip(float3 rest) {
    float3 unused;
    float d2=TraumaNearest(rest,unused);
    clip(d2-1.);
}

float TraumaGrain(float2 p) {
    float2 f=frac(p);
    f=f*f*(3.-2.*f);
    float4 h=frac(dot(floor(p),float2(.1031,.13787))+float4(0.,.1031,.13787,.24097));
    h*=h+33.33;
    h=frac(h*(h+h));
    return lerp(lerp(h.x,h.y,f.x),lerp(h.z,h.w,f.x),f.y);
}

float3 TraumaShade(float3 rest,float3 lit) {
    float3 rim;
    float d2=TraumaNearest(rest,rim);
    clip(d2-1.);
    [branch] if(d2<1.45*1.45) {
        // Break only the outer stain and the wet ridge. The bore stays exactly
        // circular in the impact frame, including where two layers overlap.
        float gap=sqrt(d2)-1.;
        float2 p=rim.xy+float2(.21,-.37)*rim.z;
        float mass=TraumaGrain(p*4.3);
        float grain=TraumaGrain(p*float2(17.,10.)+mass*1.7);
        float fibre=.6*mass+.4*grain;
        float width=.19+.26*fibre;
        float coverage=1.-smoothstep(.055,width,gap);
        float ridge=1.-smoothstep(.012,.085,abs(gap-(.038+.10*mass)));
        float bead=ridge*ridge*smoothstep(.55,.88,grain);
        float pulse=1.+.046*sin(8.7*_Time.y+mass*2.);
        float light=.49+.77*saturate(dot(lit,float3(1.6,2.,.7)));
        float3 tissue=lerp(float3(.056,.001,.003),float3(.42,.012,.017),fibre);
        tissue*=.48+.52*smoothstep(0.,.09,gap);
        tissue+=ridge*float3(.18,.032,.019)*(.38+.62*grain);
        tissue+=bead*float3(.37,.23,.19);
        lit=lerp(lit,tissue*(pulse*light)+lit*float3(.16,.018,.021),coverage);
    }
    return lit;
}

#endif
