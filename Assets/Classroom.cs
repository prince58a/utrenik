using UnityEngine;
using System.Collections.Generic;

public sealed class Classroom : MonoBehaviour
{
    readonly Dictionary<int,Material> palette=new Dictionary<int,Material>();
    int count;
    Mesh cone;

    Transform Part(string label,Vector3 position,Vector3 size,int rgb,PrimitiveType shape=PrimitiveType.Cube)
    {
        var obj=GameObject.CreatePrimitive(shape);
        obj.name=label;
        obj.GetComponent<Collider>().enabled=false;
        var t=obj.transform;
        t.SetParent(transform,false);
        t.localPosition=position;
        t.localScale=size;
        if(!palette.TryGetValue(rgb,out var mat)){
            mat=new Material(Shader.Find("Standard"));
            mat.color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            palette.Add(rgb,mat);
        }
        obj.GetComponent<Renderer>().sharedMaterial=mat;
        return t;
    }

    void Box(string label,float x,float y,float z,float w,float h,float d,int color)
        => Part(label,new Vector3(x,y,z),new Vector3(w,h,d),color);

    public void Build(bool hall)
    {
        if(!hall) foreach(string name in new[]{"Стол","Пол"}){
            var original=GameObject.Find(name);
            if(original) original.GetComponent<Renderer>().enabled=false;
        }
        Box("Пол",0,-.08f,1,14,.16f,20,0xC79462);
        Box("Потолок",0,4.6f,1,14,.2f,20,0xFFF0D7);
        if(!hall) Box("Стол",0,.66f,-1.7f,2.7f,.1f,.72f,0xA9683B);
        for(int s=-1;s<=1;s+=2){
            Box("Стена",0,2.25f,1+s*10,14,4.5f,.12f,0xFFEAC9);
            Box("Панель",0,.56f,1+s*9.9f,14,1.12f,.1f,0x639A97);
            Box("Стена",s*7,2.25f,1,.12f,4.5f,20,0xFFEAC9);
            Box("Панель",s*6.9f,.56f,1,.1f,1.12f,20,0x639A97);
            for(int j=0;j<4;j++){
                float z=-5+j*4;
                Box("Окно",s*6.88f,2.5f,z,.12f,2.3f,2.6f,0x9CCBE5);
                Box("Рама",s*6.79f,2.5f,z,.1f,2.35f,.08f,0xFFF6DD);
                Box("Рама",s*6.79f,2.5f,z,.1f,.08f,2.64f,0xFFF6DD);
            }
            if(!hall) continue;
            for(int i=0;i<4;i++){
                float x=s*(2.1f+i*1.05f);
                Box("Сиденье",x,.48f,-7.6f,.68f,.09f,.64f,0xCA654A);
                Box("Спинка",x,.87f,-7.88f,.68f,.76f,.09f,0xD97A58);
                foreach(float dx in new[]{-.26f,.26f})
                    Box("Ножка",x+dx,.23f,-7.6f,.08f,.46f,.55f,0x925439);
            }
        }
        Box("Дверь",0,1.35f,10.82f,2,2.7f,.1f,0x956041);
        if(!hall){
            Box("Выход в зал",0,1.35f,-8.8f,2,2.7f,.1f,0x956041);
            Box("Ручка",.74f,1.1f,-8.7f,.2f,.08f,.1f,0xFFCE68);
            return;
        }
        Part("Ковёр",new Vector3(0,.01f,-6.2f),new Vector3(9,.01f,4.9f),0xB44C42,PrimitiveType.Cylinder);
        Tree();
    }

    void Tree()
    {
        Box("Ствол",0,.5f,-7.3f,.42f,1,.42f,0x73432C);
        const int n=16;
        var points=new Vector3[n+1];
        var triangles=new int[n*3];
        points[n]=Vector3.up;
        for(int i=0;i<n;i++){
            float a=2*Mathf.PI*i/n;
            points[i]=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
            triangles[3*i]=i; triangles[3*i+1]=(i+1)%n; triangles[3*i+2]=n;
        }
        cone=new Mesh{vertices=points,triangles=triangles};
        cone.RecalculateNormals();
        for(int k=0;k<4;k++){
            float r=1.5f-.25f*k, y=.48f+.65f*k;
            var t=Part("Ель",new Vector3(0,y,-7.3f),new Vector3(r,1.45f,r),k%2==0?0x18634B:0x278064);
            t.GetComponent<MeshFilter>().sharedMesh=cone;
            for(int j=0;j<9;j++){
                float a=j*.36f-1.44f+k*.08f;
                Part("Шар",new Vector3(Mathf.Sin(a)*r*.85f,y+.24f,-7.3f+Mathf.Cos(a)*r*.85f),Vector3.one*.16f,
                    new[]{0xFFCB57,0xE94A41,0xFBF5D6}[(j+k)%3],PrimitiveType.Sphere);
            }
        }
        Part("Верхушка",new Vector3(0,3.94f,-7.3f),Vector3.one*.34f,0xFFD253,PrimitiveType.Sphere);
    }

    public void Admit(Sprite sprite,string childName)
    {
        int i=count++;
        float x=(i%2==0?1:-1)*(.98f+(i/2%4)*1.12f);
        var t=new GameObject(childName).transform;
        t.SetParent(transform,false);
        t.localRotation=Quaternion.Euler(0,180,0);
        float scale=1.8f/sprite.bounds.size.y;
        t.localScale=Vector3.one*scale;
        t.localPosition=new Vector3(x,.93f,-5.95f+i/8*.85f)-t.localRotation*(sprite.bounds.center*scale);
        t.gameObject.AddComponent<SpriteRenderer>().sprite=sprite;
    }

    void OnDestroy(){
        foreach(var mat in palette.Values) Destroy(mat);
        if(cone) Destroy(cone);
    }
}

