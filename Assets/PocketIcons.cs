using UnityEngine;
public enum PocketItem { Конфета, Чупик, Нож, Бомба, Игрушка, Бумажки, Сопля, Сабля, Пистолет, Вертолёт, БПЛА, Граната, Гномик, ИгрушечнаяСабля }

public static class PocketIcons
{
    // Rows of a small pixel-art placeholder, from top to bottom.
    static readonly string[] shapes={
        "0000 0000 8421 CFF3 EFF7 CFF3 8421 0000",
        "0F00 1F80 1F80 0F00 0300 0300 0300 0300",
        "0003 000F 003E 00F8 03E0 0780 1C00 3800",
        "0034 00C0 03C0 0FF0 1BF8 1FF8 0FF0 07E0",
        "318C 1FF8 1FF8 0C30 3FFC 0FF0 0FF0 1C38",
        "07F0 1FF8 1818 1BD8 1818 1BD8 1818 1FF8",
        "0080 0180 03C0 07E0 0BF0 1BF8 1FF8 07E0",
        "0003 0006 000E 003C 18F8 0FE0 1E00 3300",
        "0000 3FFF 3FFF 1CC0 1F80 3800 3800 0000",
        "1FF8 0180 81F8 E7FC 3FC6 07FC 0120 07FC",
        "0180 0180 03C0 7FFE FFFF 0180 07E0 0FF0",
        "03E0 03B0 07C8 0DB0 0DB0 0DB0 0DB0 07E0",
        "0100 0380 07C0 0FE0 1B70 0FE0 07C0 0380"
    };
    public static Texture2D Create(PocketItem item)
    {
        var tex=new Texture2D(16,8,TextureFormat.RGBA32,false);
        tex.filterMode=FilterMode.Point;
        var rows=shapes[(int)(item==PocketItem.ИгрушечнаяСабля ? PocketItem.Сабля : item)].Split(' ');
        for(int y=0;y<8;y++){
            int bits=System.Convert.ToInt32(rows[y],16);
            for(int x=0;x<16;x++)
                tex.SetPixel(x,7-y,(bits & (1<<(15-x)))!=0?Color.white:Color.clear);
        }
        tex.Apply();
        return tex;
    }
}

