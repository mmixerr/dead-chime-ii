using UnityEngine;

public sealed partial class Walker
{
    readonly GameObject[] orderLayerObjects;

    // Run once after the outfit, inactive limb caps and both halves exist.
    // Later wound linings follow their host renderer independently.
    GameObject[] CaptureOrderLayers(){
        var renderers=root.GetComponentsInChildren<MeshRenderer>(true);
        var objects=new GameObject[renderers.Length];
        int count=0;
        foreach(var renderer in renderers){
            var obj=renderer.gameObject;
            if(obj.layer==P.Actor)objects[count++]=obj;
        }
        if(count!=objects.Length)System.Array.Resize(ref objects,count);
        return objects;
    }

    void ApplyOrderLayers(float distance,bool spawning){
        // A new life starts with the outer threshold, regardless of the
        // distance at which its previous corpse left the arena.
        bool far=distance>(!spawning && distant?13f:15.5f);
        if(!spawning && far==distant)return;
        distant=far;
        int layer=far?P.HiddenMirror:P.Actor;
        foreach(var obj in orderLayerObjects){
            if(!obj)continue;
            int current=obj.layer;
            if(current!=layer && (current==P.Actor || current==P.HiddenMirror))
                obj.layer=layer;
        }
    }
}
