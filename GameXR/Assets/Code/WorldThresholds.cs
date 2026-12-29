using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public partial class Nave
{
    // Keep the old 34 x 50 m slab, winding, height and metre UVs. Extra vertices
    // carry the static falloff under the side vaults, with no second water pass.
    void AisleGround(Carve c){
        float[] x={0,6.8f,7.8f,8.7f,10.02f,11.84f,12.63f,13.35f,14.68f,15.3f,15.94f,17};
        float[] z={0,1.41f,2.52f,3.83f,4.87f,5.72f,8.91f,10,11.08f,13.87f,15,16,16.87f,17.55f,19.86f,25};
        int stride=x.Length*2-1;
        c.M(P.flags,hall==1?0xe5edff:hall==2?0xa9d7ff:0xd9a79c);
        for(int j=z.Length-1;j>=1-z.Length;j--){
            float v=Sign(j)*z[Abs(j)];
            for(int i=1-x.Length;i<x.Length;i++){
                float u=Sign(i)*x[Abs(i)];
                int k=c.Pt(V(u,-.003f,v),U,u+17,25-v);
                if(i>1-x.Length&&j<z.Length-1)c.Quad(k-stride-1,k-stride,k,k-1);
                if(Abs(u)<=6.8f)continue;
                float aisleEdge=S(6.8f,9.4f,Abs(u));
                float alcove=1-S(3.88f,5.37f,Abs(v));
                float wall=S(11.04f,13.41f,Abs(u)-alcove*2.52f);
                float foot=S(1.15f,0,Abs(Abs(u)-7.8f))*S(1.14f,0,Abs(v-5*Round(v/5)))*(1-alcove);
                float shadow=Clamp01(.34f*aisleEdge+.32f*wall+.25f*alcove+.39f*foot+
                    aisleEdge*(.19f*S(15.85f,17.54f,v)+.13f*S(-17,-20,v)));
                shadow*=S(6.8f,7.72f,Abs(u));
                float cool=hall==3?.29f:.49f;
                Stain(c,k,1-shadow*cool,1-shadow*.38f,1-shadow*(hall==3?.37f:.22f));
            }
        }
    }

    // Cap the four re-entrant corners without bringing the entire side wall
    // into the player's camera boom.
    static void ReturnEdge(Carve c,int s,int k){
        c.Lathe(V(s*13.257f,0,k*5.117f),8,(0,.191f),(.29f,.19f),(.45f,.146f),
            (3.77f,.14f),(3.86f,.179f),(4.05f,.179f),(4.27f,.144f),(7.22f,.13f),(7.35f,0));
    }

    // A continuous low curb shows the southern limit in front of the recessed
    // doors. It begins beyond Z=-19.8 and remains below the lowest camera.
    static void RearSill(Carve c){
        c.Box(V(0,.045f,-21.04f),V(27.4f,.12f,2.38f));
        for(int i=-9;i<=9;i++){
            float lift=.032f+.018f*Cos(i*7.1f);
            c.Box(V(i*1.41f,.105f+lift,-21.22f),V(1.40f,lift*2,2.08f));
        }
    }

    // Static occlusion at wall contacts and under the low cross-vaults. Keep
    // emissive cues (the grates, luminous seams and lamps) readable in shadow.
    static void ShadeRecesses(Carve c,int chapter){
        for(int i=0;i<c.pos.Count;i++){
            var p=c.pos[i];
            float edge=Abs(p.x);
            if(edge<=8.4f||p.y>=12.5f)continue;
            byte surface=c.colors[i].a;
            if(surface==Vein||surface==Light)continue;
            float side=S(8.4f,13.4f,edge);
            float under=S(12.5f,5.6f,p.y);
            float damp=S(1.26f,0,p.y);
            float occlusion=side*(.21f+.53f*under+.22f*damp);
            if(surface==Resin||surface==Membrane)occlusion*=.29f;
            if(surface==Sky)occlusion*=.38f;
            float red=chapter==2?.39f:.28f;
            float blue=chapter==2?.19f:.31f;
            Stain(c,i,1-red*occlusion,1-.34f*occlusion,1-blue*occlusion);
        }
    }

    // The invisible north collision returns used to be separated from their
    // stone faces by more than two metres. Close both ends of the choir screen.
    static void ChoirReturn(Carve c,int s){
        c.M(P.brick,0x72675e);
        c.Box(V(s*10.67f,5.29f,18.897f),V(6.4f,10.65f,2.59f));
        c.M(P.stone,0x827668);
        c.Box(V(s*10.68f,.29f,18.86f),V(6.52f,.58f,2.68f));
        c.Box(V(s*10.68f,5.63f,18.86f),V(6.52f,.19f,2.67f));
        // Blind lancets, deliberately unlit so they cannot read as exits.
        for(int j=-1;j<=1;j++){
            var p=V(s*(10.49f+j*1.77f),.61f,17.567f);
            c.M(P.brick,0x443c38).Rect(p+Y(1.44f),X(.695f),Y(1.44f));
            c.M(P.stone,0x938776);
            Arch(c,p+Y(2.88f),.702f,1.46f,.077f,2.88f,10,6);
            c.Ring(p+Y(3.29f),.327f,.052f,Q(90),16,5);
            c.Rod(p,p+Y(2.99f),.048f,-1,6,false);
            foreach(int k in Both)
                c.Curve(p+X(k*.64f)+Y(2.38f),p+X(k*.596f)+Y(2.88f),p+Y(3),.038f,.04f,6,5);
        }
        foreach(float z in new[]{17.79f,19.81f}){
            var foot=V(7.514f*s,0,z);
            c.M(P.stone,0x8e816e);
            c.Lathe(foot,9,(0,.139f),(.67f,.139f),(.84f,.111f),(5.24f,.122f),(5.56f,.154f));
        }
    }

    // The drowned rise from the mud in front of a sealed grille. The spillway
    // spans all three spawn offsets at each vent, not the whole transept.
    void Spillways(Carve c,Block b=null){
        foreach(var p in vents){
            c.At(p,Q(0,90*Sign(p.x)));
            if(b==null)c.M(P.trim,0x302a23);else b.Paint(hall==2?0x192a3c:0x321f26);
            c.Rect(Y(.001f),X(1.22f),Z(-.399f));
            if(b==null)c.T(0x836641);
            else b.Paint(hall==2?0x6a8bb4:0x906147,hall==2?Alloy:Bone);
            foreach(int s in Both){
                c.Box(V(0,.012f,s*.405f),V(2.49f,.029f,.046f));
                c.Box(V(s*1.215f,.014f,0),V(.059f,.029f,.79f));
            }
            for(int i=-7;i<=7;i++){
                var a=V(i*.152f,.019f,-.393f);
                var d=a+Z(.787f);
                if(hall==3){
                    float bend=.056f*Sin(i*3.4f+p.z);
                    float reach=.22f+.44f*Sqr(Cos(i*1.72f));
                    c.Curve(a,a+V(bend,.039f,.19f),a+Z(reach),.029f,.002f,4,4);
                    c.Rod(d,d-Z(.72f-reach),.026f,.003f,4,false);
                }else if(Abs(i)==5||i==0){
                    c.Beam(a,a+V(.039f,.01f,.27f),.045f,.017f,U);
                    c.Beam(d,d-Z(.163f),.045f,.017f,U);
                }else c.Beam(a,d,.04f,.021f,U);
            }
            // Small, recessed enamel inserts on each end of the broken drain.
            if(b==null)c.T(0xc29a63);else b.Paint(hall==2?0x5586ae:0xc57139,Vein);
            foreach(int s in Both)c.Rect(V(s*1.126f,.036f,-.405f),X(.082f),Z(-.017f));
        }
        c.At();
    }
}
