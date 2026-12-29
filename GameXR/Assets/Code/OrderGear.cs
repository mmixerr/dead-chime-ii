using UnityEngine;
using static UnityEngine.Mathf;

// Twelve individuals. Character gear is made once on the same skeletal joints
// as the authored poses. Each new life keeps the outfit but resets its wounds.
public sealed partial class Walker {
    public static readonly string[] OrderNames={
        "Кадильщик",
        "Звонарь",
        "Привратник",
        "Слепой ловчий",
        "Солистка праха",
        "Ледолом",
        "Рогатый узник",
        "Смотритель фонаря",
        "Чумной рыцарь",
        "Костоправ",
        "Оракул бездны",
        "Палач утопленников"
    };
    public string OrderName=>OrderNames[id%OrderNames.Length];
    public int Role=>id%OrderNames.Length;
    static readonly float[] TimeToStrike={1.04f,.93f,1.08f,.81f,.96f,1.16f,.87f,1.09f,.93f,.84f,1.07f,1.20f};
    // The tunic dye and oxidised hardware vary by office. Keep this on the
    // renderer block so that clipping, motion buffers and living skin are shared.
    static readonly Vector4[] OrderColors={
        new Vector4(2.05f,.335f,.155f,  .28f), // ember
        new Vector4(.98f,.80f,.53f,     .07f), // old linen
        new Vector4(.37f,.54f,.80f,     .15f), // blued steel
        new Vector4(.37f,1.20f,1.18f,  .13f), // verdigris
        new Vector4(.52f,.065f,.16f,   .62f), // wine
        new Vector4(.44f,1.54f,2.0f,   .54f), // glacier
        new Vector4(1.63f,1.21f,.54f,  .09f), // straw
        new Vector4(.078f,.29f,.30f,   .68f), // dark teal
        new Vector4(.54f,1.16f,.31f,   .43f), // salt
        new Vector4(.48f,.36f,.56f,    .39f), // ash
        new Vector4(.203f,.072f,.44f,  .82f), // amethyst
        new Vector4(1.46f,.28f,.22f,   .24f)  // garnet
    };
    static readonly float[] Stature={1,.99f,1.015f,.945f,.965f,1.068f,1.055f,.929f,.982f,1.022f,1.067f,1.085f};
    void OrderGear(){
        var block=new MaterialPropertyBlock();
        foreach(var mr in rig.renderers){
            mr.GetPropertyBlock(block);
            block.SetVector("_OrderDye",OrderColors[Role]);
            mr.SetPropertyBlock(block);
        }
        root.name=OrderName;
        switch(Role){
            case 0: DressOrder00();break;
            case 1: DressOrder01();break;
            case 2: DressOrder02();break;
            case 3: DressOrder03();break;
            case 4: DressOrder04();break;
            case 5: DressOrder05();break;
            case 6: DressOrder06();break;
            case 7: DressOrder07();break;
            case 8: DressOrder08();break;
            case 9: DressOrder09();break;
            case 10: DressOrder10();break;
            case 11: DressOrder11();break;
        }
    }
}

