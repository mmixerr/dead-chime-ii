using UnityEngine;

public static class Arsenal
{
    // Metres from the forward binding, along the blade's local +Z.
    public const float Tip=2.674f, SecondGrip=.216f, Pommel=.430f;

    public static Transform Sword(Transform root){
        var blade=new AtelierRig("sword",root);
        blade.Sample("rest",0);
        return blade.root;
    }

    public static Transform Shotgun(Transform parent)=>Shotgun(parent,out _);
    public static Transform Shotgun(Transform parent,out AtelierRig mechanism){
        mechanism=new AtelierRig("gun",parent);
        mechanism.Sample("rest",0);
        return mechanism.root;
    }
}
