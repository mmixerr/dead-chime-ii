using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public class Wing
{
    const int Panels=6,Steps=27,W=19;
    readonly int s;
    readonly Transform tr,upper,lower,tip;
    readonly Sheet[] web=new Sheet[Panels];
    readonly Transform[] phalanx=new Transform[Panels],terminal=new Transform[Panels],hooks=new Transform[Panels];
    readonly Vector3[,] curves=new Vector3[Panels+1,Steps+1];
    readonly float[,] torn=new float[Panels,W+1];
    readonly float[] wrinkle=new float[W+1];
    public Vector3 tipPosition=>tip.position;
    public Vector3 plane=>web[2].tr.TransformPoint(web[2].p[20*(W+1)+W/2]);
    static readonly Vector3[] end={
        V(7.11f,-1.32f,.31f),V(6.16f,-.77f,-1.27f),V(5.11f,-.989f,-1.63f),V(4.278f,-.66f,-1.63f),
        V(3.695f,-1.04f,-1.45f),V(2.49f,-1.34f,-1.32f),V(.83f,-1.354f,-.692f)
    };
    public int ruin{get;private set;}
    public Wing(Transform parent,int sign){
        s=sign;
        tr=Node("Крыло",parent);
        upper=Bone(0);lower=Bone(1);tip=Talon(1);
        for(int i=0;i<Panels;i++){
            int index=i;
            phalanx[i]=Bone(i==0?2:3);
            terminal[i]=Bone(i==0?4:5);
            hooks[i]=Talon(i==0?.58f:.28f);
            var sheet=new Sheet("Перепонка",tr,P.web,W,Steps,(u,v)=>Hole(index,u,v));
            for(int j=0;j<=Steps;j++)for(int k=0;k<=W;k++){
                float u=(float)k/W,t=(float)j/Steps;
                int id=j*(W+1)+k;
                float col=(.58f+.4f*Sin(PI*u))*Lerp(.48f,1,Ease(t*2.15f))*(1-.46f*S(.76f,1,t));
                var shade=Color.Lerp(C(0x8895aa),C(0xe3908f),.24f+.39f*Sin(PI*u)*t);
                shade*=col*rnd(.88f,1);
                sheet.color[id]=shade;
                sheet.uv[id]=new Vector2(i+.98f*u,2.4f*t);
                if(j==0)torn[i,k]=(k==0||k==W)?0:rnd(.025f,.142f)+.51f*Pow(rnd(),6);
                wrinkle[k]=Sin(PI*u);
            }
            sheet.Paint();web[i]=sheet;
        }
    }
    bool Hole(int i,float u,float v){
        int k=i*7+s;
        if(v>.56f&&Abs((u-.26f-.051f*Sin(k+14*v)))<.043f*S(.56f,.76f,v)&&v<.87f)return true;
        if(v>.79f&&Abs(u-.671f)<.096f*Sin(v*33+k))return true;
        if(v>.4f&&v<.66f&&Abs(u-.646f-.021f*Sin(k+v*22))<.061f*Cos(25*v-k))return true;
        if(ruin>0&&(i==1||i==3||i==4)){
            float x=u-.53f-.11f*Sin(v*18+k);
            float y=v-.582f;
            float d=4*x*x+9*y*y;
            if(d<ruin*.291f+.095f*Sin(45*v))return true;
        }
        if(ruin>1&&i==2&&v>.52f+.14f*Sin(12*u))return true;
        return false;
    }
    public void Tear(int count){
        if(count==ruin)return;ruin=count;
        for(int i=0;i<Panels;i++){
            int part=i;
            web[i].Retriangulate((u,v)=>Hole(part,u,v));
        }
    }
    Transform Bone(int type){
        var b=new Carve();
        bool arm=type<=1,strong=type<=2,tipPart=type>=4;
        float r=type==0?.226f:type==1?.163f:type==2?.106f:type==3?.069f:type==4?.067f:.046f;
        b.M(P.skin,strong?0x506075:0x374458);
        b.Tube(14,11,t=>Z(t),t=>r*(1.01f-.376f*t+.39f*Pow(Cos(PI*t),8))*(tipPart?(1-t*.88f):1),U,.86f,.1f);
        b.Ball(O,V(r*1.26f,r*1.18f,r*.741f),12);
        b.M(P.skin,0x8293aa);
        foreach(int d in Both){
            b.Curve(V(d*r*.641f,r*.45f,.008f),V(d*r*.57f,r*.49f,.455f),V(d*r*.38f,r*.39f,.94f),r*.14f,r*.04f,13,6);
        }
        if(strong){
            for(int i=0;i<4;i++){
                float z=i*.25f+.08f;
                b.M(P.skin,0x445063);
                b.Curve(Z(z),V(.03f,1.66f*r,z+.027f),V(.01f,r*2.15f,z+.112f),r*.634f,0,9,7);
                b.M(P.iron,0xa49685);
                b.Curve(V(.021f,1.22f*r,z+.055f),V(.024f,1.825f*r,z+.084f),V(.015f,r*2.176f,z+.124f),r*.249f,.003f,9,7);
            }
        }
        if(arm){
            b.M(P.skin,0x667488);
            b.Tube(16,12,t=>V(0,-.091f*Sin(PI*t),t),t=>r*(.43f+.584f*Sin(PI*t)),U,.948f,.064f);
        }
        return b.Finish(tr,"Луч");
    }
    Transform Talon(float d){
        var b=new Carve();
        b.At(O,I,d);
        b.M(P.skin,0x3e4a5e);
        b.Ball(O,V(.221f,.175f,.184f),14);
        b.Curve(O,V(.163f*s,.38f,.24f),V(.306f*s,.25f,.522f),.147f,0);
        b.M(P.iron,0xa69884);
        b.Curve(V(.126f*s,.162f,.174f),V(.314f*s,.381f,.412f),V(.31f*s,.217f,.56f),.089f,0);
        b.M(P.skin,0x515567).Curve(O,V(.19f*s,.23f,-.087f),V(.41f*s,.213f,-.265f),.124f,0);
        b.Curve(O,V(.093f*s,.157f,-.188f),V(.22f*s,.046f,-.492f),.134f,0);
        return b.Finish(tr,"Шип");
    }
    static void Stretch(Transform bone,Vector3 a,Vector3 b){
        var d=b-a;
        Put(bone,a,Quaternion.LookRotation(d,U));bone.localScale=V(1,1,d.magnitude);
    }
    public void Fly(float t,float fold,float flap,float rear,float air){
        float idle=Sin(t*2.21f+s*.114f);
        float fatigue=ruin*.084f;
        Vector3 root=V(1.047f*s,.316f,-.413f);
        Vector3 elbow=V(s*Lerp(2.48f,1.62f,fold),1.24f+flap*.481f-.28f*fold,-1.01f);
        Vector3 wrist=V(s*Lerp(3.72f,2.35f,fold),2.99f+.132f*idle-.72f*fold+flap*1.23f-.42f*rear-fatigue,-.328f+.316f*idle-fold*.47f);
        Stretch(upper,root,elbow);
        Stretch(lower,elbow,wrist);
        Put(tip,wrist,Q(0,23*s,(-18+flap*19)*s));
        for(int k=0;k<=Panels;k++){
            float f=k/(float)Panels;
            Vector3 rest=end[k];
            Vector3 terminalPoint=V(s*Lerp(rest.x,rest.x*.378f+.62f,fold),
                rest.y+(flap*(3.46f+air*1.094f)+.193f*Sin(2.21f*t-.83f+s*.15f)-.464f*fold+rear*.332f-fatigue)*(1-f*.87f),
                rest.z-fold*(2.36f-1.6f*f)+.44f*Sin(2.21f*t-f*1.85f)+.346f*air-.43f*flap);
            Vector3 m=(wrist+terminalPoint)*.5f+V(s*(.58f-.38f*fold)*(1-f*.47f),1.01f-1.46f*f+.116f*flap,.361f-.64f*f);
            float alt=tr.TransformPoint(terminalPoint).y;
            if(alt<.033f)terminalPoint+=tr.InverseTransformDirection(U)*(.033f-alt);
            if(k<Panels){
                Stretch(phalanx[k],wrist,m);Stretch(terminal[k],m,terminalPoint);
                Put(hooks[k],m,Q(0,0,s*-24));
            }
            for(int j=0;j<=Steps;j++){
                float a=j/(float)Steps;
                curves[k,j]=a<.5f?VL(wrist,m,a*2):VL(m,terminalPoint,a*2-1);
            }
        }
        for(int k=0;k<Panels;k++){
            var sheet=web[k];
            for(int j=0;j<=Steps;j++){
                float v=j/(float)Steps;
                var a=curves[k,j];var d=curves[k+1,j];
                float billow=.125f+.101f*Sin(t*4.86f-6.57f*v+.684f*k)+.121f*flap;
                for(int l=0;l<=W;l++){
                    float u=(float)l/W,w=wrinkle[l];
                    Vector3 p=VL(a,d,u);
                    p+=V(s*.049f,.073f-.06f*flap,billow+.085f*Sin(14*u+1.3f*v+t))*w*v;
                    p+=Y((w*.69f+torn[k,l])*Pow(v,9));
                    p.z+=w*.038f*Sin(28*u+v*5)*v;
                    sheet.p[j*(W+1)+l]=p;
                }
            }
            sheet.Refresh();
        }
    }
}
