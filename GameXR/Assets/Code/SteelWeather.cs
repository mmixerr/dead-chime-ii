using UnityEngine;
using static UnityEngine.Mathf;
using static R;

public sealed partial class Chime
{
    // One bank follows the length of the physical blade, not its position on screen.
    // Small local contributions layer over earlier stains. Passing that section
    // through the water washes the steel, without changing damage on the creature.
    readonly Vector4[] bladeFilm=new Vector4[16];
    static readonly int CoatBank=Shader.PropertyToID("_CutFilm");
    static readonly int OnArmour=Shader.PropertyToID("_Spatter");
    static readonly int Wear=Shader.PropertyToID("_Weathered");
    static readonly int Temper=Shader.PropertyToID("_WeaponFire");
    Vector4 plateFilm;
    float damp,clay,filmWet;
    bool changedFilm=true;
    void RecordFilm(Zone region,Vector3 p,Vector3 d,float k,Damage cause){
        if(knight==null)return;
        RememberScar(region,cause);
        bool pellet=cause==Damage.Pellets;
        int chapter=region.mob!=null?0:Chapter.Level;
        if(region.part==Part.Bell||cause==Damage.Flare)return;
        var pigment=chapter==3?new Vector4(.235f,.324f,.006f,1):chapter==2?
            new Vector4(.084f,.411f,.659f,1):new Vector4(.174f,.0027f,.0038f,1);
        float distance=Vector3.Distance(p,knight.chest.position);
        if(distance<3.51f){
            float accum=plateFilm.w;
            float intensity=S(3.51f,.54f,distance)*Clamp01(k*.85f)*(pellet?.26f:.72f);
            plateFilm=Vector4.Lerp(plateFilm,pigment,accum<.012f?1f:Clamp01(intensity*1.436f));
            plateFilm.w=Min(1,accum+.81f*intensity);
        }
        if(pellet||cause==Damage.Fist)return;
        var sword=knight.sword;
        float z=Clamp(sword.InverseTransformPoint(p).z,.278f,Arsenal.Tip);
        if(cause==Damage.Thrown)z=Min(2.42f,Arsenal.Tip-.16f*k);
        bool draw=cause==Damage.Return||cause==Damage.Tear;
        float radius=draw?.874f:cause==Damage.Heavy?.72f:Max(.41f,k*.623f);
        float force=Clamp01(.382f+.428f*k);
        for(int i=0;i<16;i++){
            float local=Arsenal.Tip*i/15f;
            float coverage=S(radius,.043f,Abs(local-z))*force;
            if(coverage<=0)continue;
            var old=bladeFilm[i];
            var col=Vector4.Lerp(old,pigment,old.w<.08f?1f:Clamp01(coverage*1.49f));
            col.w=Min(.98f,old.w*.796f+coverage);
            bladeFilm[i]=col;
        }
        filmWet=1;changedFilm=true;
    }
    void Weather(float dt){
        if(dt>0){
            float speed=Min(1.48f,h.move.magnitude*.25f);
            bool water=Nave.Water(Me),mud=Nave.Mud(Me);
            bool prone=act==Act.Roll||act==Act.Death;
            float splash=prone?2.45f:.12f+speed;
            damp=MoveTowards(damp,water?Clamp01(.34f+splash*.42f):.028f,dt*(water?.82f:.112f));
            if(mud)clay=Min(1,clay+dt*(.041f+.77f*splash));
            else if(water)clay=Max(0,clay-dt*splash*.34f);
            plateFilm.w=Max(0,plateFilm.w-dt*(prone&&water?.872f:.0038f));
            filmWet=Max(0,filmWet-dt*.051f);
            if(Min(knight.sword.position.y,knight.Tip.y)<.128f){
                for(int i=0;i<16;i++){
                    if(bladeFilm[i].w<=0)continue;
                    var p=VL(knight.sword.position,knight.Tip,i/15f);
                    if(p.y<.129f&&Nave.Water(p)){
                        bladeFilm[i].w=Max(0,bladeFilm[i].w-dt*1.44f);
                        changedFilm=true;
                    }
                }
            }
        }
        if(changedFilm){Shader.SetGlobalVectorArray(CoatBank,bladeFilm);changedFilm=false;}
        Shader.SetGlobalVector(OnArmour,plateFilm);
        Shader.SetGlobalVector(Wear,new Vector4(damp,clay,filmWet,rolling?1:0));
        float hot=raging?.284f:act==Act.Wind?h.weight*.122f:blade==Blade.Coming?.143f:0;
        Shader.SetGlobalFloat(Temper,hot);
    }
}

