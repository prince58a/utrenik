using UnityEngine;

// One baked placeholder per full-body pose. Replace with hand-drawn sprites in Inspector.
public static class StandIn
{
    public static Sprite Draw(Child v,bool crying=false)
    {
        var t=new Texture2D(128,192,TextureFormat.RGBA32,false);
        t.filterMode=FilterMode.Point;
        t.SetPixels32(new Color32[128*192]);
        void Oval(int x,int y,int w,int h,Color32 c)
        {
            for(int j=-h;j<=h;j++)
            for(int i=-w;i<=w;i++)
                if(i*i*h*h+j*j*w*w<=w*w*h*h) t.SetPixel(x+i,y+j,c);
        }
        Color32 ink=new Color32(38,39,58,255), skin=new Color32(255,201,156,255),
            white=new Color32(250,246,222,255), red=new Color32(207,62,47,255);
        bool pirate=v.outfit=="Пират";
        bool tiger=v.outfit=="Тигр";
        Color32 suit=tiger?new Color32(239,149,50,255):new Color32(124,182,203,255);
        if((v.parts & Parts.Хвост)!=0) Oval(31,59,13,13,white);
        foreach(int d in new[]{-1,1})
        {
            int x=64+d*14;
            Oval(x,33,10,26,suit);
            Oval(x,10,10,8,white);
            if(v.shoes==Shoes.Уличная){
                Oval(x,16,11,14,ink); Oval(x+d*3,8,12,7,ink);
                Oval(x,23,11,3,red);
            } else if(v.shoes==Shoes.Тапочки){
                Oval(x+d*2,7,12,6,new Color32(44,196,141,255));
                Oval(x,9,6,2,white);
            }
            Oval(64+d*29,83,10,23,suit);
            Oval(64+d*29,62,8,8,skin);
            if(!pirate) Oval(64+d*18,166,10,tiger?10:24,suit);
            if(!pirate) Oval(64+d*18,166,5,tiger?5:18,skin);
        }
        Oval(64,78,27,37,suit);
        if(tiger) for(int y=64;y<100;y+=14) Oval(64,y,26,4,ink);
        Oval(64,79,16,26,white);
        Oval(64,134,35,34,suit);
        Oval(64,129,28,25,skin);
        foreach(int x in new[]{54,74}) Oval(x,131,3,4,ink);
        Oval(64,119,4,2,ink);
        if(pirate){
            Oval(64,163,28,21,ink);
            Oval(64,155,45,9,ink);
            Oval(64,155,34,3,red);
            Oval(54,131,9,8,ink);
        }
        if(v.hasShoeBag){
            Oval(101,50,10,12,white); Oval(101,50,7,9,ink);
            Oval(102,31,20,19,red);
            foreach(int x in new[]{96,108}) { Oval(x,31,4,8,white); Oval(x+2,27,5,3,white); }
        }
        if(crying){
            foreach(int x in new[]{54,74}) Oval(x,118,2,10,new Color32(66,162,253,255));
            Oval(64,117,6,6,ink);
        }
        t.Apply();
        return Sprite.Create(t,new Rect(0,0,128,192),new Vector2(.5f,.5f),96);
    }
}


