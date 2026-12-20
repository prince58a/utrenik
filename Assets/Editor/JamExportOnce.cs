using UnityEditor;
using System.IO;
using System.Linq;
[InitializeOnLoad]
static class JamExportOnce {
    static JamExportOnce() { EditorApplication.delayCall += Run; }
    static void Run(){
        if(EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) return;
        string dir=Path.GetFullPath("../../Builds");
        string log=dir+"/JamBuild.log";
        if(!Directory.Exists(dir)||File.Exists(log)) return;
        File.WriteAllText(log,"Started\n");
        try{
            foreach(var target in new[]{BuildTarget.StandaloneWindows64}){
                if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,target)){File.AppendAllText(log,"Unsupported "+target+"\n");continue;}
                var path=dir+(target==BuildTarget.StandaloneOSX?"/Utrennik.app":"/Windows/Utrennik.exe");
                if(Directory.Exists(path)||File.Exists(path))continue;
                var report=BuildPipeline.BuildPlayer(EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),path,target,BuildOptions.None);
                File.AppendAllText(log,target+" "+report.summary.result+" "+report.summary.totalErrors+"\n");
            }
        }catch(System.Exception ex){File.AppendAllText(log,ex.ToString());}
    }
}
