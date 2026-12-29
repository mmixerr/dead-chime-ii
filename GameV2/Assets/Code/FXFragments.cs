using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // One opaque batch of actual solids. Profiles 0-5 keep the old impact API.
    // 0 stone, 1 clot, 2 bone, 3 wood, 4 tissue, 5 case, 6 ice, 7 shell,
    // 8 bronze and 9 steel flakes.
    const int FxShapes=10,FxSides=8,FxRows=6,FxPoints=FxSides*FxRows,FxFaces=(FxRows-1)*FxSides*6;
    struct Chip
    {
        public Vector3 pos,vel,spin,probe;
        public Quaternion rot,rest;
        public Color32 col;
        public float size,life,height;
        public int shape,kind,bufferAt;
        public bool landed,first;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct ChipVertex
    {
        public Vector3 pos,normal;
        public Color32 col;
        public Vector2 detail;
    }
    Chip[] chips=new Chip[144];
    readonly Vector3[] splinters=new Vector3[FxShapes*4*FxPoints];
    readonly Vector3[] pulpNormals=new Vector3[FxShapes*4*FxPoints];
    FXBatch<ChipVertex> solids;
    int chipSlot,solidCount;
    static Vector3 ChipProfile(int kind,int row,int side,float seed){
        // All pieces share connectivity. Broken facets end on oblique fracture planes.
        float a=side*(Tau/FxSides),u=Sin(a),v=Cos(a),y=row*.2f-.5f;
        float noise=Sin(seed+side*7.31f+row*9.36f),ridge=Cos(seed*3+side*14.19f);
        float w=1.02f+.15f*noise+.12f*ridge;
        bool cap=row==0||row==5;
        if(kind==1||kind==4){
            // Uneven lobes joined by a bent, thinning strand. Ring centres are
            // staggered along the cut. The poles collapse to a single point.
            float t=y+.5f;
            float bulb=kind==1?.258f:.136f;
            float reach=kind==1?.77f:1.04f;
            float bend=Sin(seed+.44f)*.18f;
            float sweep=bend*Sin(PI*t)+.061f*Sin(t*Tau+seed);
            float waist=cap?0:Pow(Sin(PI*t),.59f)*(.84f+.23f*Sin(10*t+seed));
            float width=bulb*waist*(1+.132f*ridge+.095f*noise)*(1.13f-.65f*t);
            float twist=a+Sin(seed+t*4.8f)*.34f;
            return V(sweep+Sin(twist)*width,reach*y+waist*ridge*.042f,
                     .076f*Cos(t*4.7f+seed)+Cos(twist)*width*(kind==1?.85f:.58f));
        }
        if(kind==5){
            // Closed base, rolled lip and recessed, blackened interior.
            float rad=row==0?0:row<3?.205f:row==5?0:row==4?.136f:.17f;
            float h=row<=1?-.5f:row==2?-.424f:row==3?.5f:row==4?.475f:-.28f;
            return V(u*rad,h,v*rad);
        }
        if(kind==3){
            float q=.119f/Max(Abs(u),Abs(v));
            return V(u*q*(cap?.21f:1)*w,y+.27f*ridge*Abs(y),v*q*(cap?.16f:.69f));
        }
        if(kind>=8){
            float taper=cap?.036f:row==1?.8f:row==2?1:row==3?.79f:.42f;
            return V(.194f*taper*u*w,y+.087f*ridge*taper,.037f*taper*v*w+.48f*y*y+.11f*u*y);
        }
        if(kind==2||kind==6||kind==7){
            float taper=cap?0:row==1?.74f:row==2?1:row==3?.92f:.53f;
            float width=kind==2?.21f:kind==6?.279f:.396f;
            float depth=kind==7?.056f:.158f;
            return V(width*taper*u*w+.07f*y,y+.126f*ridge*taper,depth*taper*v*w+(kind==7?.5f*y*y:0));
        }
        float ring=cap?0:(row==1||row==4?.68f:1)*w;
        float x=.419f;
        return V(u*ring*x+.068f*Sin(seed+row*1.1f),y+.061f*ring*ridge,v*ring*x*.85f);
    }
    void InitChips(){
        for(int variant=0;variant<FxShapes*4;variant++)
            for(int j=0;j<FxPoints;j++)
                splinters[variant*FxPoints+j]=ChipProfile(variant/4,j/FxSides,j%FxSides,variant*42.7f);
        for(int variant=0;variant<FxShapes*4;variant++){
            if(variant/4!=1&&variant/4!=4)continue;
            for(int j=0;j<FxPoints;j++){
                int idx=variant*FxPoints+j,side=j%FxSides,row=j/FxSides;
                if(row==0||row==FxRows-1){pulpNormals[idx]=row==0?-U:U;continue;}
                int baseIndex=idx-side;
                Vector3 sideT=splinters[baseIndex+(side+1)%FxSides]-splinters[baseIndex+(side+FxSides-1)%FxSides];
                Vector3 longT=splinters[idx+FxSides]-splinters[idx-FxSides];
                pulpNormals[idx]=FxUnit(Vector3.Cross(sideT,longT),U);
            }
        }
        ushort[] ix=new ushort[chips.Length*FxFaces];
        int n=0;
        for(int i=0;i<chips.Length;i++)
            for(int row=0;row<FxRows-1;row++)
                for(int s=0;s<FxSides;s++){
                    int low=i*FxPoints+row*FxSides;
                    int a=low+s,b=low+(s+1)%FxSides;
                    ix[n++]=(ushort)a;ix[n++]=(ushort)b;ix[n++]=(ushort)(b+FxSides);
                    ix[n++]=(ushort)(b+FxSides);ix[n++]=(ushort)(a+FxSides);ix[n++]=(ushort)a;
                }
        solids=new FXBatch<ChipVertex>("Осколки и гильзы",P.Effects,FxPoints*chips.Length,ix,P.Make("FXFragments"),
            new VertexAttributeDescriptor(VertexAttribute.Position),
            new VertexAttributeDescriptor(VertexAttribute.Normal),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
    }
    void Fragment(int kind,Vector3 p,Vector3 dir,float size,float energy,float life=4,int breed=-1,Vector3 surface=default){
        if(breed<0)breed=Chapter.Level;
        if(kind==2&&breed>=2)kind=breed==2?6:7;
        if((kind==1||kind==4)&&breed==2)kind=6;
        if(breed<2&&(kind==1||kind==4))size*=FxRand(.61f,.84f);
        int tint=kind==0?0x8c827b:kind==2?0xe9ce99:kind==3?0x9e582a:kind==5?0xffba57:
                 kind==6?0x82e0ff:kind==7?0x372d59:kind==8?0xda944d:kind==9?0xa9bbc4:FluidTint(breed,kind==4);
        ref var c=ref chips[chipSlot];chipSlot=(chipSlot+1)%chips.Length;
        c=new Chip{
            pos=p,probe=p,vel=(dir+FxScatter()*.85f+U*FxRand(.2f,1.08f))*energy,
            rot=FxRotation(),rest=Q(90,FxRand(-180,180),0),spin=FxScatter()*980,
            size=size,life=life,kind=kind,col=C(tint,kind),shape=(kind*4+(int)FxRand(0,4))*FxPoints,first=true,
            height=Max(.012f,size*(kind==3?.123f:kind==5?.185f:kind==4?.17f:kind>=7?.09f:.227f))
        };
        if(kind==7&&surface.sqrMagnitude>.81f){
            // Peel away from the original shell plane, then tumble on the tangent.
            Vector3 tangent=Vector3.ProjectOnPlane(dir,surface);
            if(tangent.sqrMagnitude>.0001f)c.rot=Quaternion.LookRotation(surface,tangent);
            c.spin=c.spin*.48f+X(FxRand(324,728));
        }
    }
    void ChipTick(float dt){
        int count=0;
        bool dirty=false;
        for(int i=0;i<chips.Length;i++){
            ref var c=ref chips[i];
            if(c.life<=0)continue;
            c.life-=dt;
            if(c.life<=0)continue;
            // Reuse static spans until a slot moves, expires or starts shrinking.
            if(c.landed&&c.life>=.39f&&c.bufferAt==count){count+=FxPoints;continue;}
            dirty=true;
            c.bufferAt=count;
            if(!c.landed){
                c.pos+=dt*(c.vel-Y(4.905f*dt));c.vel.y-=9.81f*dt;
                c.rot*=Quaternion.Euler(c.spin*dt);
                if(ProbeMatter(ref c.probe,c.pos,out var hit)){
                    c.pos=c.probe=hit.point+hit.normal*Max(.012f,c.height);
                    c.vel=Vector3.Reflect(c.vel,hit.normal)*.42f;
                    c.spin*=.56f;
                }
                if(c.pos.y<c.height&&c.vel.y<0){
                    c.pos.y=c.height;c.probe=c.pos;
                    bool wet=Nave.Water(c.pos),soft=wet||Nave.Mud(c.pos)||c.kind==1||c.kind==4;
                    if(c.first){
                        if(wet&&c.kind!=1&&c.kind!=4&&c.vel.y<-1.2f)WaterTouch(c.pos,Clamp(c.size*3,.16f,.56f),c.vel);
                        if(c.kind==1||c.kind==4)
                            Stain(XZ(c.pos),U,c.vel,c.col,c.size*1.74f);
                        c.first=false;
                    }
                    c.vel=Vector3.Scale(c.vel,soft?V(.29f,-.119f,.29f):V(.62f,-.353f,.62f));
                    c.spin*=.57f;
                    if(c.vel.y<.46f){
                        c.landed=true;
                        // Long shards and soft slivers cannot balance on one tip.
                        // Only the roughly equiaxed stones keep their tumble pose.
                        if(c.kind!=0)c.rot=c.rest;
                        // Sit on the lowest vertex even for thin shell splinters.
                        float bottom=0;
                        for(int j=0;j<FxPoints;j++)bottom=Min(bottom,(c.rot*splinters[c.shape+j]).y);
                        c.pos.y=.0005f-bottom*c.size;
                    }
                }
            }
            float shrink=S(0,.39f,c.life),size=c.size*shrink;
            var center=c.pos;
            if(c.landed)center.y*=shrink;
            var matrix=Matrix4x4.TRS(center,c.rot,V(size,size,size));
            bool softBody=c.kind==1||c.kind==4;
            for(int j=0;j<FxPoints;j++){
                var local=splinters[c.shape+j];
                solids.vertices[count++]=new ChipVertex{pos=matrix.MultiplyPoint3x4(local),col=c.col,
                    normal=softBody?matrix.MultiplyVector(pulpNormals[c.shape+j]):O,
                    detail=softBody?new Vector2(local.x+.58f*local.z,local.y+.5f):new Vector2((j%FxSides)*.125f,(j/FxSides)*.2f)};
            }
        }
        if(dirty||solidCount!=count)solids.Upload(count,count/FxPoints*FxFaces);
        solidCount=count;
    }
}
