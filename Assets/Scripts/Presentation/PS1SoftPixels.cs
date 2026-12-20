using UnityEngine;

// The opaque background already uses aligned 4x4 blocks.
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class PS1SoftPixels : MonoBehaviour
{
    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        var effect = GetComponent<PS1Camera>();
        if (effect && effect.isActiveAndEnabled)
            effect.DrawSoftPixels(source, destination);
        else
            Graphics.Blit(source, destination);
    }
}
