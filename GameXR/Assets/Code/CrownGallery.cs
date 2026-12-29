using UnityEngine;

// The skeleton and damage volumes belong to one of the three combat families.
// Each challenger owns its own regalia attached to the sampled joints.
public sealed partial class Morok
{
    static readonly Vector4[] CourtPalette={
        default,default,default,
        new Vector4(2.12f,.134f,.146f,.99f),new Vector4(.58f,1.76f,2.38f,.79f),new Vector4(2.17f,.103f,.31f,.96f),
        new Vector4(.116f,1.69f,2.36f,.91f),new Vector4(.153f,1.83f,.944f,.96f),new Vector4(2.53f,1.26f,.148f,.96f),
        new Vector4(1.86f,1.36f,.97f,.96f),new Vector4(1.67f,.207f,.32f,.92f),new Vector4(.152f,1.64f,1.75f,.91f),
        new Vector4(.595f,.226f,1.12f,.97f),new Vector4(2.59f,1.67f,.34f,.97f),new Vector4(1.23f,.23f,2.36f,.90f)
    };
    void EquipCrown(){
        if(Chapter.Variant==0)return;
        var block=new MaterialPropertyBlock();
        foreach(var mr in rig.renderers){
            mr.GetPropertyBlock(block);
            block.SetVector("_OrderDye",CourtPalette[Chapter.Number-1]);
            mr.SetPropertyBlock(block);
        }
        switch(chapter*10+Chapter.Variant){
            case 11: Crown11();break; // Кровавый регент
            case 12: Crown12();break; // Громокрыл
            case 13: Crown13();break; // Пепельный епископ
            case 14: Crown14();break; // Властелин затмения
            case 21: Crown21();break; // Снегобор
            case 22: Crown22();break; // Ткач душ
            case 23: Crown23();break; // Князь погребений
            case 24: Crown24();break; // Слепое солнце
            case 31: Crown31();break; // Шипоцвет
            case 32: Crown32();break; // Янтарная матка
            case 33: Crown33();break; // Ловец прилива
            case 34: Crown34();break; // Пожиратель звёзд
        }
        Debug.Log($"CROWN encounter={Chapter.Number} level={chapter} cycle={Chapter.Variant+1} boss={Chapter.BossName}");
    }
}
