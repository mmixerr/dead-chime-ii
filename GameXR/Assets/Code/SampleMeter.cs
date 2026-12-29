using UnityEngine;
using System;
public sealed class SampleMeter:MonoBehaviour
{
    long count;
    double sum;
    float peak;
    void OnAudioFilterRead(float[] samples,int channels){
        double energy=0;
        for(int i=0;i<samples.Length;i++){
            float v=samples[i];energy+=v*v;peak=Math.Max(peak,Math.Abs(v));
            samples[i]=0;
        }
        sum+=energy;
        count+=samples.Length;
    }
    public string Result()=>$"CHECK MIX sampleValues={count} peak={peak:F4} RMS={Math.Sqrt(sum/Math.Max(1L,count)):F4}";
}

