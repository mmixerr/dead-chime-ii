using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public partial class Nave
{
    // One world-space transform per group, shared by the visible pass, depth,
    // reflected geometry and the candle halos. Index zero is always stationary.
    const string MotionKeyword="WORLD_SWAY";
    const int MotionSlots=16;
    static readonly int PoseId=Shader.PropertyToID("_HallPose");
    sealed class MotionSet {
        public readonly Vector3[] anchor=new Vector3[MotionSlots];
        public readonly Matrix4x4[] pose=new Matrix4x4[MotionSlots];
        public readonly float[] proximity=new float[MotionSlots];
        public int count;
        public float lastTime;
        public MotionSet(){pose[0]=Matrix4x4.identity;}
    }
    MotionSet motion;
    Material kinetic;

    void InitMotion(){
        // -worldmotion 0 leaves the original static environment, weather, lighting,
        // encounters and reflection quality in place for an A/B comparison.
        kinetic=relief;
        if(Chime.Arg("worldmotion")=="0")return;
        motion=new MotionSet();
        kinetic=P.Keep(new Material(relief){name="WorldRelief • подвес"});
        kinetic.EnableKeyword(MotionKeyword);
    }
    int Hang(Vector3 pivot){
        if(motion==null)return 0;
        int id=++motion.count;
        motion.anchor[id]=pivot;
        return id;
    }
    void Swing(float t){
        if(motion==null||motion.count==0)return;
        float dt=Clamp(t-motion.lastTime,0,.1f);
        motion.lastTime=t;
        float chase=Dmp(3.2f,dt);
        // Darkening follows the boss's phase change, but short blackouts during
        // hero skills should also disturb the hanging objects.
        float fury=S(.03f,hall==1?.59f:hall==2?.2f:.36f,Fresco.dark);
        Vector3 hero=Fresco.player;
        for(int j=1;j<=motion.count;j++){
            Vector3 p=motion.anchor[j];
            float close=1-S(5f,123f,XZ(p-hero).sqrMagnitude);
            float near=motion.proximity[j]=Lerp(motion.proximity[j],close,chase);
            float phase=t+p.z*.117f+p.x*.173f;
            Vector3 offset=O,scale=Vector3.one;
            Quaternion angle;
            if(hall==1){
                // Small-angle pendulum around the actual chain attachment.
                float length=p.y-(Abs(p.z)<1?10.26f:8.47f);
                float beat=phase*Sqrt(9.81f/length);
                float strength=1.08f+1.18f*near+1.41f*fury;
                angle=Q(strength*Sin(beat),2.7f*Sin(.64f*beat),.73f*strength*Sin(beat+.98f));
            }else if(hall==2){
                // Counter-rotating inner and outer gimbals share a pivot.
                bool outer=(j&1)==1;
                float tide=phase*1.13f;
                float side=Sign(p.x);
                float twist=(outer?19:-33)*t+side*p.z*9+Sin(tide)*(6+19*near+14*fury);
                angle=Q((outer?26:-37)*Sin(.58f*tide),side*(outer?33:61)+twist,
                    (outer?46:68)+14*Cos(tide*.76f));
                offset=Y((.084f+.092f*near+.079f*fury)*Sin(tide));
            }else{
                // Stagger the double beat along the spine. Stretch away from
                // the cord knot so the top stays attached during each pulse.
                float beat=Repeat(.43f*t-.019f*p.z+.012f*p.x,1);
                float pulse=Bump(.015f,.103f,.31f,beat)+.58f*Bump(.32f,.423f,.76f,beat);
                float power=.38f+.46f*near+.38f*fury;
                float breath=pulse*power;
                scale=V(1+.121f*breath,1-.084f*breath,1+.121f*breath);
                angle=Q((4+6*power)*Sin(1.63f*phase),0,(3+4*power)*Cos(1.28f*phase));
            }
            motion.pose[j]=Matrix4x4.TRS(p+offset,angle,scale)*Matrix4x4.Translate(-p);
        }
        Shader.SetGlobalMatrixArray(PoseId,motion.pose);
    }

    // One mesh for six brass astrolabes. Both rings are built in the XZ plane
    // and tilted by the animation, keeping every silhouette inside a 1.29 m ball.
    void Astrolabes(){
        if(motion==null)return;
        var b=new Block(kinetic);
        var c=b.c;
        foreach(int s in Both)for(int j=-1;j<=1;j++){
            var p=V(s*(j==0?12.42f:10.72f),5.41f,j*7.5f);
            b.Group(Hang(p));
            b.Paint(0xdac199,Alloy).Ring(p,1.08f,.041f,I,40,6);
            b.Paint(0x54a9da,Vein).Ring(p,1.027f,.016f,I,40,4);
            for(int i=0;i<24;i++){
                var n=Rad(i*Tau/24);
                bool main=i%6==0;
                b.Paint(main?0xb7eaff:0xbc9d66,main?Ice:Alloy);
                c.Rod(p+n*1.08f,p+n*(main?1.26f:1.16f),main?.064f:.031f,.005f,5,false);
            }
            b.Group(Hang(p));
            b.Paint(0xb1936e,Alloy).Ring(p,.731f,.039f,I,32,5);
            for(int k=0;k<8;k++){
                var n=Rad(k*PI/4);
                b.Paint(0x65baf8,Ice).Ball(p+n*.715f,V(.095f,.156f,.094f),7);
                b.Paint(0x58a7f2,Light).Orb(p+n*.804f,.042f,6);
            }
            b.Paint(0x408ae8,Ice);
            c.Lathe(p,6,(-.624f,0),(-.097f,.249f),(.13f,.209f),(.614f,0));
            b.Paint(0x88ccff,Vein).Ring(p,.236f,.029f,I,6,5);
            b.Group(0);
            b.Paint(0x88aace,Alloy).Rod(p+Y(1.64f),p+Y(12.88f),.024f,-1,6,false);
            c.Ring(p+Y(2.21f),.196f,.034f,I,10,5);
            b.Paint(0x569bcd,Ice).Rod(p+Y(2.27f),p+Y(1.61f),.213f,.011f,6);
        }
        var rig=b.PutOn(root,"Небесные часы Измора");
        // Source rings lie flat. Pad the bounds for their vertical sweep.
        rig.GetComponent<MeshRenderer>().localBounds=new Bounds(V(0,11.1f,0),V(28.6f,15.2f,18.3f));
    }
}
