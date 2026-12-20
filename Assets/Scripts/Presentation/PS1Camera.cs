using UnityEngine;

[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class PS1Camera : MonoBehaviour
{
    [SerializeField] Shader shader;
    [SerializeField, Range(1, 12)] int pixelSize = 4;
    [SerializeField, Range(2, 128)] int colorSteps = 40;
    Material material;

    // Apply the effect before Unity draws transparent character sprites.
    [ImageEffectOpaque]
    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (!shader || !shader.isSupported)
        {
            Graphics.Blit(source, destination);
            return;
        }

        if (!material || material.shader != shader)
        {
            ReleaseMaterial();
            material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        material.SetFloat("_PixelSize", pixelSize);
        material.SetFloat("_Steps", colorSteps);
        Graphics.Blit(source, destination, material);
    }

    public void DrawSoftPixels(RenderTexture source, RenderTexture destination)
    {
        if (!material || pixelSize % 2 != 0)
        {
            Graphics.Blit(source, destination);
            return;
        }
        material.SetFloat("_PixelSize", 2);
        material.SetFloat("_Steps", 0);
        Graphics.Blit(source, destination, material);
    }

    void OnDisable() => ReleaseMaterial();

    void ReleaseMaterial()
    {
        if (!material) return;
        if (Application.isPlaying) Destroy(material);
        else DestroyImmediate(material);
        material = null;
    }
}
