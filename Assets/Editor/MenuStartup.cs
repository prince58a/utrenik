using UnityEditor;
using UnityEditor.SceneManagement;

internal sealed class MenuStartup : AssetPostprocessor
{
    static void OnPostprocessAllAssets(string[] imported, string[] deleted,
        string[] moved, string[] movedFrom, bool didDomainReload)
    {
        if (didDomainReload)
            EditorSceneManager.playModeStartScene =
                AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity");
    }
}
