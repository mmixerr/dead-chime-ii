using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Walker
{
    void DressOrder05()
    {
        // Six distinct faces cut across an oblique fracture. Only the fracture,
        // two interior planes and the points shine. The dark sides catch light.
        void Shard05(Carve mesh05,Vector3 foot05,Vector3 rise05,float width05,float spin05)
        {
            Quaternion turn05=Quaternion.FromToRotation(U,rise05.normalized)*Q(0,spin05);
            Vector3 axis05=turn05*X(width05);
            Vector3 tip05=foot05+rise05+axis05*.18f;
            Vector3 Edge05(int step05,int tier05)
            {
                float angle05=Tau*(step05%6)/6;
                float break05=.09f*Sin(angle05+.62f);
                float t05=tier05==0?0:tier05==1?.17f+break05*.46f:
                          tier05==2?.235f+break05*.46f:.69f+break05;
                float r05=tier05==0?.79f:tier05==3?.78f:1f;
                return foot05+rise05*t05+turn05*V(Sin(angle05)*width05*r05,0,Cos(angle05)*width05*r05*.74f);
            }
            mesh05.M(P.silver,0x966d42).Rod(foot05-rise05*.05f,foot05+rise05*.09f,width05*1.14f,width05,6);
            for(int facet05=0;facet05<6;facet05++){
                var a05=Edge05(facet05,0);var b05=Edge05(facet05+1,0);
                var c05=Edge05(facet05,1);var d05=Edge05(facet05+1,1);
                var e05=Edge05(facet05,2);var f05=Edge05(facet05+1,2);
                var g05=Edge05(facet05,3);var h05=Edge05(facet05+1,3);
                mesh05.M(P.silver,0x203949).Face(foot05,b05,a05);
                mesh05.T(0x356982).Face(a05,b05,d05,c05);
                mesh05.M(P.rune,0x51c4eb).Face(c05,d05,f05,e05);
                if(facet05%3==0)mesh05.M(P.rune,0x207ea8);
                else mesh05.M(P.silver,facet05%3==1?0x8cc7d8:0x366180);
                mesh05.Face(e05,f05,h05,g05);
                mesh05.M(P.rune,facet05%2==0?0x63c7ec:0x307594).Face(g05,h05,tip05);
            }
        }

        // Guard sleeves flare towards the outer wrist. Elbow is the origin,
        // wrist is at -.272 Y. Keep the elbow cut and hand articulation free.
        for(int arm05=0;arm05<2;arm05++){
            int side05=arm05*2-1;
            var cuff05=new Carve();
            Vector3 Shell05(float angle05,float y05,float extra05=0)
            {
                float lower05=Clamp01((-y05-.134f)/.111f);
                float r05=.109f+.009f*Sin(Clamp01((-y05-.034f)/.212f)*PI);
                return V(.014f*side05+Sin(angle05)*(r05+extra05),y05,
                         -.003f-.017f*lower05+Cos(angle05)*(r05+.003f+extra05-.011f*lower05));
            }
            // Overlapping rolled plates. A scallop, a recessed channel and a
            // narrow contrasting lip share the same profile at every seam.
            for(int row05=0;row05<4;row05++){
                float top05=-.049f-.048f*row05;
                Vector3 Plate05(int i05,int j05)
                {
                    float a05=Tau*i05/36;
                    float fluting05=Cos(9*a05+.32f*row05);
                    float v05=j05==0?-.055f:j05==1?-.056f:j05==2?-.052f:
                              j05==3?-.047f:j05==4?-.042f:j05==5?-.005f:0;
                    float edge05=j05==0?-.012f:j05==1?.008f:j05==2?.011f:
                                 j05==3?.010f:j05==4?.005f:j05==5?0:-.013f;
                    return Shell05(a05,top05+v05+.004f*fluting05,edge05+.0017f*fluting05);
                }
                cuff05.M(P.silver,row05%2==0?0x385265:0x283946);
                cuff05.Grid(36,1,Plate05,.72f,.02f,true);
                cuff05.Grid(36,3,(i05,j05)=>Plate05(i05,j05+3),.72f,.047f,true);
                cuff05.T(row05==0||row05==3?0xb19061:0x9eb7bf);
                cuff05.Grid(36,2,(i05,j05)=>Plate05(i05,j05+1),.72f,.01f,true);
                for(int pin05=0;pin05<4;pin05++){
                    float a05=side05*(-.64f+pin05*1.55f);
                    var p05=Shell05(a05,top05-.025f,.003f);
                    cuff05.T(0xb3946c).Rod(p05-Rad(a05,.005f),p05+Rad(a05,.007f),.006f,.004f,6);
                }
            }
            cuff05.M(P.silver,0x617986);
            cuff05.Grid(36,5,(i05,j05)=>{
                float a05=Tau*i05/36;
                float r05=j05==0||j05==5?-.014f:j05==1||j05==4?.005f:.008f;
                return Shell05(a05,-.060f+.005f*j05,r05);
            },.73f,.025f,true);
            for(int stud05=0;stud05<10;stud05++){
                float a05=Tau*stud05/10;
                var p05=Shell05(a05,-.0475f,.007f);
                cuff05.T(0xb99c67).Rod(p05-Rad(a05,.003f),p05+Rad(a05,.004f),.005f,.003f,6);
            }
            // An articulated chevron on each front plate echoes the crest.
            for(int v05=0;v05<4;v05++){
                float y05=-.067f-.048f*v05;
                for(int wing05=-1;wing05<=1;wing05+=2){
                    Vector3 from05=Shell05(wing05*.38f,y05+.004f,.004f);
                    Vector3 hinge05=Shell05(wing05*.19f,y05-.004f,.009f);
                    Vector3 end05=Shell05(0,y05-.018f,.007f);
                    cuff05.M(P.silver,0xa7bdc2).Curve(from05,hinge05,end05,.003f,.005f,6,5);
                }
                cuff05.M(P.rune,0x369ccb).Rod(Shell05(0,y05-.004f,.004f),Shell05(0,y05-.015f,.009f),.0032f,.002f,5);
            }
            // Paired, splayed fans on the outside of each forearm. No shard
            // crosses the wrist. The longer group alternates between arms.
            for(int bank05=0;bank05<2;bank05++){
                for(int tine05=0;tine05<5;tine05++){
                    int offset05=tine05-2;
                    float a05=side05*(1.46f+.32f*offset05+.15f*bank05);
                    float height05=-.114f-.092f*bank05+.009f*Abs(offset05);
                    float length05=(bank05==arm05?1f:.81f)*(1f-.23f*Abs(offset05));
                    Vector3 base05=Shell05(a05,height05,.004f);
                    Vector3 spike05=Rad(a05+side05*offset05*.13f,.069f*length05)+Y(.088f*length05);
                    Shard05(cuff05,base05,spike05,.011f+.009f*length05,37*tine05+21*bank05);
                }
            }
            cuff05.Finish(arms[arm05].lower,arm05==0?"Ледолом · правый наруч":"Ледолом · левый наруч");
        }

        // Cranium is offset -.091 Y from the occipital joint. In joint space
        // the crown reaches +.147. Sweep the comb back, clear of the face.
        var crest05=new Carve();
        Vector3 Brow05(float a05,float y05,float rim05=0)
        {
            float brow05=Cos(a05);
            return V((.099f+rim05)*Sin(a05),y05+.013f*brow05,
                     -.007f+(.112f+rim05)*brow05);
        }
        Vector3 Circlet05(int i05,int j05)
        {
            float rim05=j05==0||j05==6?-.015f:j05==1||j05==5?.004f:j05==3?0:.006f;
            return Brow05(Tau*i05/40,.046f+.005f*j05,rim05);
        }
        crest05.M(P.silver,0x425160).Grid(40,2,(i05,j05)=>Circlet05(i05,j05+2),.68f,.01f,true);
        crest05.T(0xbea377).Grid(40,2,Circlet05,.68f,.01f,true);
        crest05.Grid(40,2,(i05,j05)=>Circlet05(i05,j05+4),.68f,.01f,true);
        for(int nail05=0;nail05<12;nail05++){
            float a05=Tau*(nail05+.5f)/12;
            var p05=Brow05(a05,.061f);
            crest05.T(0xe2d6ae).Rod(p05,p05+Rad(a05,.009f),.0058f,.0038f,6);
        }
        for(int half05=-1;half05<=1;half05+=2){
            float a05=half05*1.31f;
            var temple05=Brow05(a05,.061f);
            crest05.T(0x567586).Rod(temple05,temple05+Rad(a05,.012f),.023f,.019f,10);
            crest05.T(0xc8ab76).Rod(temple05+Rad(a05,.012f),temple05+Rad(a05,.016f),.016f,.013f,10);
            crest05.M(P.rune,0x3599c1).Rod(temple05+Rad(a05,.016f),temple05+Rad(a05,.019f),.009f,.006f,6);
            crest05.M(P.silver,0x98b1be).Curve(Brow05(half05*.6f,.069f,.003f),
                V(half05*.044f,.100f,.112f),V(.005f,.107f,.083f),.004f,.007f,10,6);
        }
        // Diagonal steel spine cradling the broken ice ridge.
        Vector3 Spine05(float t05)
        {
            float phi05=Lerp(-1.26f,1.26f,t05);
            return V(.096f*Sin(phi05),.035f+.112f*Cos(phi05),.018f-.048f*t05);
        }
        crest05.M(P.silver,0x405669).Tube(24,10,Spine05,t05=>.015f+.005f*Sin(PI*t05),F,.84f);
        for(int tooth05=0;tooth05<7;tooth05++){
            float t05=(tooth05+.35f)/7;
            float rake05=t05*2-1;
            float h05=tooth05==4?.129f:tooth05==5?.098f:tooth05==3?.086f:
                      tooth05==6?.058f:tooth05==2?.048f:tooth05==1?.032f:.021f;
            Vector3 foot05=Spine05(t05);
            Vector3 rise05=V(.017f+.056f*rake05,h05,-.56f*h05);
            Shard05(crest05,foot05+Y(.009f),rise05,.015f+h05*.064f,31*tooth05);
            if(tooth05>=2&&tooth05<=5)
                Shard05(crest05,foot05+Z(.013f),V(.016f*rake05,.46f*h05,.018f),.011f,52*tooth05);
        }
        crest05.Finish(skull,"Ледолом · надломленный гребень");
    }
}
