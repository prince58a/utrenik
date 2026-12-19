using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class Setup
{
    static Transform Place(string name, Vector3 pos, PrimitiveType? shape = null)
    {
        var obj = shape.HasValue ? GameObject.CreatePrimitive(shape.Value) : new GameObject();
        obj.name = name;
        obj.transform.position = pos;
        return obj.transform;
    }

    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);
        PlayerSettings.productName = "Утренник";
        var cam = Camera.main;
        cam.transform.position = new Vector3(5,7,-8);
        cam.transform.LookAt(new Vector3(0,0,3));
        cam.orthographic = true;
        cam.orthographicSize = 5;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.15f,.23f,.31f);
        Place("Пол",new Vector3(0,-.1f,3),PrimitiveType.Cube).localScale = new Vector3(14,.2f,14);
        Place("Стол",new Vector3(0,.5f,-1),PrimitiveType.Cube).localScale = new Vector3(3,1,1);
        var q = Place("Очередь",Vector3.zero).gameObject.AddComponent<VisitQueue>();
        q.deskPoint = Place("У стола",Vector3.up);
        q.exitPoint = Place("Выход",new Vector3(5,1,0));
        q.children = new Transform[3];
        for(int i=0;i<3;i++){
            var t = Place("Ребёнок "+(i+1),new Vector3(0,1,3+i*2),PrimitiveType.Capsule);
            var mat = new Material(Shader.Find("Standard"));
            mat.color = new[]{Color.red,Color.blue,Color.green}[i];
            AssetDatabase.CreateAsset(mat,"Assets/Child"+i+".mat");
            t.GetComponent<Renderer>().sharedMaterial = mat;
            q.children[i]=t;
        }
        const string path="Assets/Queue.unity";
        if(!EditorSceneManager.SaveScene(scene,path)) throw new System.Exception("Save failed");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
        AssetDatabase.SaveAssets();
        for(int i=0;i<3;i++){
            q.Finish();
            for(int j=0;j<90;j++) q.Tick(.02f);
            if(q.Index!=i || q.State!=VisitQueue.Phase.Checking || q.children[i].position!=Vector3.up) throw new System.Exception("Arrival failed");
            q.Finish(); q.Finish();
            for(int j=0;j<84;j++) q.Tick(.02f);
            if(q.Index!=i+1 || q.children[i].gameObject.activeSelf) throw new System.Exception("Exit failed");
        }
        if(q.State!=VisitQueue.Phase.Done) throw new System.Exception("End failed");
        Debug.Log("QUEUE TEST PASSED");
    }
}
