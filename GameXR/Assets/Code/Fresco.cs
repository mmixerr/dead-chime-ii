using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static R;

public static class P
{
    public const int Floor=8, Actor=9, HiddenMirror=10, World=11, Effects=12, Column=13;
    public static Material
        flags,clay,wall,brick,stone,cornice,marble,paving,oak,soot,cloth,mantle,banner,steel,silver,bright,iron,copper,gold,trim,
        gun,blade,leather,black,grip,ivory,tooth,skin,web,scar,blood,rag,decay,
        rune,fire,coal,lamp,glass,glass2,star,eye,bell,rage,etch,ink,glint;
    public static Texture2D Tex(string name)=>Resources.Load<Texture2D>("Surface/"+name);
    static readonly List<Object> made=new List<Object>();
    public static T Keep<T>(T resource) where T:Object{made.Add(resource);return resource;}
    public static Material Make(string name)=>Keep(new Material(Resources.Load<Shader>("Shaders/"+name)){name=name});
    public static void Reclaim(){
        WoundLedger.Reset();AtelierRig.Release();
        foreach(var obj in made)if(obj)Object.Destroy(obj);
        made.Clear();
    }
    public static Material Paint(string key,float scale=1,float power=1,float rough=.73f,float metal=0,float bump=.7f,float gray=.68f,float rim=0,float relief=0,float style=0,float light=0)
    {
        var m=Make("Relic");m.name=key+" • "+power;
        if(!string.IsNullOrEmpty(key)){
            m.SetTexture("_D",Tex(key+"D"));
            m.SetTexture("_N",Tex(key+"N"));
            m.SetTexture("_A",Tex(key+"A"));
        }
        m.SetFloat("_Scale",scale);m.SetFloat("_Metal",metal);m.SetFloat("_Rough",rough);
        m.SetFloat("_Bump",bump);m.SetFloat("_Gray",gray);m.SetFloat("_Amount",power);
        m.SetFloat("_Light",light);m.SetFloat("_Rim",rim);m.SetFloat("_Relief",relief);
        m.SetFloat("_Style",style);
        return m;
    }
    public static Material Glow(float k)=>Paint("",1,.01f,1,0,0,0,0,0,0,k);
    public static void Init()
    {
        flags=Paint("ground",.24f,.74f,.43f,.12f,.58f,.82f);
        flags.SetTexture("_H",Tex("groundH"));
        flags.SetTexture("_MudN",Tex("mudN"));flags.SetTexture("_MudD",Tex("mudD"));
        flags.EnableKeyword("FLOODED");
        clay=Paint("mud",.6f,.68f,.44f);
        wall=Paint("wall",.23f,.58f,.65f,.03f,.7f,.92f);
        brick=Paint("masonry",.28f,.42f,.79f,.02f,.9f,.95f);
        stone=Paint("cut",.38f,.46f,.58f,.06f,.76f,.85f);
        cornice=Paint("cut",.56f,.76f,.55f,.08f,.52f,.82f);
        marble=Paint("bone",.42f,.8f,.42f,.1f,.42f);
        paving=Paint("ground",.38f,.52f,.5f,.14f,.7f,.87f);
        oak=Paint("wood",.72f,.62f,.65f,0,.62f,.05f);
        cloth=Paint("cape",1.33f,.92f,.97f,0,1.21f,.14f,.105f,.01f,1);
        mantle=Paint("cape",1.0f,.84f,.92f,0,1.64f,.115f,.094f,.008f,6);
        banner=Paint("cape",1,1.36f,.59f,0,.87f,.035f,.09f,.05f,8);
        steel=Paint("armor",1.24f,1.62f,.28f,.88f,.29f,1f,.41f,.113f);
        silver=Paint("armor",2.3f,4.2f,.25f,.9f,.34f,.93f,.27f,.26f);
        bright=Paint("rust",1.35f,4.2f,.29f,.68f,.27f,1,.5f,.77f);
        iron=Paint("rust",1.15f,.78f,.4f,.78f,.42f,.85f,.24f,.32f);
        soot=Paint("rust",.47f,.69f,.56f,.72f,.44f,.56f,.08f,.10f);
        copper=Paint("rust",.93f,2.4f,.37f,.8f,.31f,.52f,.2f,.48f);
        gold=Paint("armor",1.18f,4.62f,.288f,.83f,.43f,.32f,.22f,.69f);
        trim=Paint("armor",.7f,3.62f,.278f,.72f,.28f,.4f,.15f,.48f);
        gun=Paint("armor",1.85f,2.16f,.29f,.95f,.33f,.93f,.37f,.33f);
        blade=Paint("rust",1.23f,1.88f,.31f,.8f,.4f,.95f,.5f,.53f,2);
        leather=Paint("hide",3,1.82f,.47f,.14f,.55f,.27f,.18f);
        black=Paint("hide",2,.54f,.49f,.31f,.72f,.83f,.14f);
        grip=Paint("wood",2.13f,1.4f,.37f,.11f,.41f,.13f,.19f);
        ivory=Paint("bone",1.22f,1.7f,.51f,.11f,.58f,.42f,.29f);
        tooth=Paint("bone",2.5f,1.4f,.31f,.32f,.35f,.2f,.38f);
        skin=Paint("flesh",1.14f,1.03f,.389f,.139f,.397f,.88f,.269f,.067f,5);
        web=Paint("hide",1f,1.42f,.648f,.11f,1.06f,.784f,.19f,.069f,7);
        blood=Paint("hide",1.86f,2.73f,.255f,.16f,.79f,.83f,.17f,.17f,1);
        scar=Paint("flesh",1.68f,3.37f,.31f,.27f,.62f,.63f,.28f,.24f,1);
        decay=Paint("flesh",1.12f,2.3f,.6f,.14f,.6f,.8f,.26f);
        rag=Paint("hide",2,.79f,.62f,.05f,.75f,.91f,.19f);
        coal=Glow(1.3f);lamp=Glow(6.6f);fire=Glow(18f);eye=Glow(5.3f);
        glass=Paint("",.38f,0,1,0,0,0,0,0,3,2.5f);
        glass2=Paint("",.63f,0,1,0,0,0,0,0,3,.75f);
        star=Glow(3f);
        rune=Glow(2.7f);bell=Glow(5);rage=Glow(.08f);
        ink=Paint("",1,.006f,.82f,0,0);
        etch=Paint("bone",2,.68f,.74f,.32f,.42f);
        glint=Glow(.15f);
    }
}
public sealed partial class Fresco:MonoBehaviour
{
    Camera eye,mirror,sun;
    public Chime vrPlate;
    int vrSharedFrame=-1;
    Material grade;
    public int renders;
    RenderTexture lake,umbra;
    Shader depth;
    Vector3[] corners=new Vector3[4];
    Matrix4x4 rays;
    public static float time,dark,injury,impact,power=1,blur,thunder,exposure=1.03f;
    public static bool still;
    public static float aperture;
    public static Vector3 player,boss;
    public static Vector4[] fires=new Vector4[8],waves=new Vector4[16],feet=new Vector4[18];
    public static void Foot(int idx,Vector3 c,float radius){feet[idx]=new Vector4(c.x,c.y,c.z,radius);}
    public static int waveIndex;
    public static Vector4 fireball,torch,edgelight,flame;
    public static Color fireColor=Color.white;
    public static void Wave(Vector3 p,float force=1){
        waves[waveIndex++%16]=new Vector4(p.x,p.z,0,force);
    }
    public static void Tick(float dt){
        time+=dt;
        for(int i=0;i<16;i++)waves[i].z+=dt;
        fireball.w*=Exp(-13*dt);flame.w*=Exp(-6*dt);
        injury=Max(0,injury-1.6f*dt);impact=Max(0,impact-6f*dt);thunder*=Exp(-6*dt);
    }
    void Awake()
    {
        eye=GetComponent<Camera>();
        if(Chime.VrActive)SelectNeural(0);
        else if(int.TryParse(Chime.Arg("dlss","1"),out int neural))SelectNeural(neural);
        ConfigureDepth();
        mirror=Node("Reflection").gameObject.AddComponent<Camera>();mirror.enabled=false;
        sun=Node("Silver light").gameObject.AddComponent<Camera>();sun.enabled=false;
        sun.stereoTargetEye=StereoTargetEyeMask.None;
        mirror.stereoTargetEye=StereoTargetEyeMask.None;
        sun.orthographic=true;sun.orthographicSize=17.5f;sun.aspect=1;
        sun.clearFlags=CameraClearFlags.SolidColor;
        sun.backgroundColor=Color.white;sun.cullingMask=(1<<P.Actor);
        sun.transform.rotation=Quaternion.LookRotation(-V(-.25f,.78f,.85f));
        sun.nearClipPlane=.1f;sun.farClipPlane=90;sun.allowHDR=false;
        depth=Resources.Load<Shader>("Shaders/DepthLight");
        umbra=new RenderTexture(2048,2048,24,RenderTextureFormat.RFloat){name="Silver Cast",wrapMode=TextureWrapMode.Clamp};
        sun.targetTexture=umbra;
        grade=P.Make("Lens");
        useHistory=!Chime.VrActive&&Chime.Arg("temporal","1")!="0"&&Chime.Arg("pose")==""&&Chime.Arg("beast")=="";
    }
    public void Diagnostic(){ExportDepth();Chime.Dump(lake,"-lake");Chime.Dump(umbra,"-shadow");}
    void OnDestroy(){
        ReleaseFlow();FreeNeural();DropHistory();FreeDepth();
        if(lake){lake.Release();Destroy(lake);}
        if(umbra){umbra.Release();Destroy(umbra);}
    }
    void OnPreCull()
    {
        SubpixelBegin();TargetDepth();
        if(vrPlate)vrPlate.VrPlateRender();
        if(Chime.VrActive&&vrSharedFrame==Time.frameCount)return;
        if(Chime.VrActive)vrSharedFrame=Time.frameCount;
        Shader.SetGlobalFloat("_Clock",time);
        Shader.SetGlobalFloat("_Dark",dark);
        Shader.SetGlobalFloat("_Lightning",thunder);
        Shader.SetGlobalVectorArray("_Fire",fires);
        Shader.SetGlobalVectorArray("_Wave",waves);
        Shader.SetGlobalVectorArray("_Feet",feet);
        Shader.SetGlobalVector("_Flash",fireball);
        Shader.SetGlobalColor("_FlashColor",fireColor);
        Shader.SetGlobalVector("_Plume",flame);
        Shader.SetGlobalVector("_RuneLight",edgelight);
        Shader.SetGlobalVector("_Lantern",torch);
        Shader.SetGlobalVector("_Hero",player);
        Shader.SetGlobalVector("_Monster",boss);
        sun.transform.position=XZ(player)*.82f+XZ(boss)*.18f-sun.transform.forward*40f;
        if(!skipUmbra)sun.RenderWithShader(depth,"");
        Shader.SetGlobalTexture("_DepthLight",umbra);
        Shader.SetGlobalMatrix("_DepthVP",GL.GetGPUProjectionMatrix(sun.projectionMatrix,true)*sun.worldToCameraMatrix);
        int w=Max(256,eye.pixelWidth*2/3),h=Max(144,eye.pixelHeight*2/3);
        if(Chime.VrActive&&eye.stereoEnabled){
            w=Clamp(UnityEngine.XR.XRSettings.eyeTextureWidth*3/4,768,2048);
            h=Clamp(UnityEngine.XR.XRSettings.eyeTextureHeight*3/4,768,2048);
        }
        if(!lake||lake.width!=w||lake.height!=h){
            if(lake){lake.Release();Destroy(lake);}
            lake=new RenderTexture(w,h,24,RenderTextureFormat.ARGBHalf){name="Font",wrapMode=TextureWrapMode.Clamp};
        }
        mirror.CopyFrom(eye);mirror.stereoTargetEye=StereoTargetEyeMask.None;
        mirror.enabled=false;mirror.targetTexture=lake;
        mirror.cullingMask=eye.cullingMask&~((1<<P.Floor)|(1<<P.HiddenMirror));
        mirror.depthTextureMode=DepthTextureMode.None;
        mirror.useOcclusionCulling=false;
        mirror.transform.position=Vector3.Scale(eye.transform.position,V(1,-1,1));
        mirror.transform.rotation=Quaternion.LookRotation(Vector3.Scale(eye.transform.forward,V(1,-1,1)),Vector3.Scale(eye.transform.up,V(1,-1,1)));
        mirror.worldToCameraMatrix=eye.worldToCameraMatrix*Matrix4x4.Scale(V(1,-1,1));
        mirror.projectionMatrix=Chime.VrActive?Matrix4x4.Perspective(117f,(float)w/h,.046f,125f):eye.projectionMatrix;
        Shader.SetGlobalFloat("_MirrorPass",1);
        GL.invertCulling=true;
        try{if(!skipMirror)mirror.Render();}finally{GL.invertCulling=false;}
        Shader.SetGlobalFloat("_MirrorPass",0);
        Shader.SetGlobalTexture("_WetImage",lake);
        Shader.SetGlobalMatrix("_WetVP",GL.GetGPUProjectionMatrix(mirror.projectionMatrix,true)*mirror.worldToCameraMatrix);
    }
    RenderTexture Temp(int w,int h){
        var rt=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGBHalf);
        rt.filterMode=FilterMode.Bilinear;rt.wrapMode=TextureWrapMode.Clamp;return rt;
    }
    void Blur(RenderTexture a,float radius)
    {
        var b=Temp(a.width,a.height);
        grade.SetVector("_StepUV",new Vector4(radius/a.width,0,0,0));Graphics.Blit(a,b,grade,2);
        grade.SetVector("_StepUV",new Vector4(0,radius/a.height,0,0));Graphics.Blit(b,a,grade,2);
        RenderTexture.ReleaseTemporary(b);
    }
    void OnRenderImage(RenderTexture src,RenderTexture dest)
    {
        renders++;
        if(renders==1)Debug.Log("NV HDR source "+src.format+" / "+src.graphicsFormat);
        if(skipLens){Graphics.Blit(src,dest);return;}
        int w=src.width,h=src.height;
        var which=eye.stereoEnabled?eye.stereoActiveEye:Camera.MonoOrStereoscopicEye.Mono;
        eye.CalculateFrustumCorners(new Rect(0,0,1,1),1,which,corners);
        if(vrPlate){
            var origin=eye.transform.position;
            if(which!=Camera.MonoOrStereoscopicEye.Mono){
                var e=which==Camera.MonoOrStereoscopicEye.Left?Camera.StereoscopicEye.Left:Camera.StereoscopicEye.Right;
                origin=eye.GetStereoViewMatrix(e).inverse.GetColumn(3);
            }
            vrPlate.VrApplyGlass(grade,origin);
            vrPlate.VrCaptureEye(src,which,origin,false);
        }
        rays.SetRow(0,transform.TransformVector(corners[0]));
        rays.SetRow(1,transform.TransformVector(corners[3]));
        rays.SetRow(2,transform.TransformVector(corners[2]));
        rays.SetRow(3,transform.TransformVector(corners[1]));
        grade.SetMatrix("_Frustum",rays);
        grade.SetFloat("_Injury",still?0:injury);grade.SetFloat("_Impact",still?0:impact);
        if(vrPlate)grade.SetFloat("_Impact",0);
        grade.SetFloat("_BlurAmount",still||vrPlate?0:blur);grade.SetFloat("_Exposure",exposure);
        var veil=Temp(w/2,h/2);var halo=Temp(w/3,h/3);var wide=Temp(w/9,h/9);var core=Temp(w,h);
        Graphics.Blit(src,veil,grade,0);
        Blur(veil,.54f);
        Graphics.Blit(src,halo,grade,1);
        Blur(halo,.97f);
        Graphics.Blit(halo,wide);Blur(wide,1.48f);
        grade.SetTexture("_Veil",veil);grade.SetTexture("_Bloom",halo);grade.SetTexture("_Wide",wide);
        Graphics.Blit(src,core,grade,3);
        if(still&&aperture>.001f){
            grade.SetFloat("_Aperture",aperture);
            var portrait=Temp(w,h);
            Graphics.Blit(core,portrait,grade,5);
            Graphics.Blit(portrait,dest,grade,4);
            RenderTexture.ReleaseTemporary(portrait);
        }else if(vrPlate && vrPlate.VrReadbackRequested){
            var finalEye=Temp(w,h);
            SubpixelResolve(core,finalEye);Graphics.Blit(finalEye,dest);
            vrPlate.VrCaptureEye(finalEye,which,transform.position,true);
            RenderTexture.ReleaseTemporary(finalEye);
        }else {actorSurface=src;SubpixelResolve(core,dest);actorSurface=null;}
        RenderTexture.ReleaseTemporary(veil);RenderTexture.ReleaseTemporary(halo);
        RenderTexture.ReleaseTemporary(wide);RenderTexture.ReleaseTemporary(core);
    }
}











