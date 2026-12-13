using UnityEngine;

[RequireComponent(typeof(Camera))]
public class JoshuaPostEffect : MonoBehaviour
{
    public Shader shader;
    public float exposure = 1.3f;
    public float bloomThreshold = 0.9f;
    public float bloomIntensity = 0.55f;
    public float vignette = 0.3f;
    public float saturation = 1.18f;

    Material material;

    void OnEnable()
    {
        GetComponent<Camera>().allowHDR = true;
    }

    void OnDisable()
    {
        if (material != null) DestroyImmediate(material);
    }

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (shader == null || !shader.isSupported)
        {
            Graphics.Blit(src, dst);
            return;
        }
        if (material == null) material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        material.SetVector("_Params", new Vector4(bloomThreshold, bloomIntensity, exposure, 1.15f));
        material.SetVector("_Params2", new Vector4(vignette, saturation, 0f, 0f));
        int w = Mathf.Max(8, src.width / 4), h = Mathf.Max(8, src.height / 4);
        RenderTexture a = RenderTexture.GetTemporary(w, h, 0, src.format);
        RenderTexture b = RenderTexture.GetTemporary(w, h, 0, src.format);
        Graphics.Blit(src, a, material, 0);
        for (int i = 0; i < 2; i++)
        {
            Graphics.Blit(a, b, material, 1);
            Graphics.Blit(b, a, material, 2);
        }
        material.SetTexture("_Bloom", a);
        Graphics.Blit(src, dst, material, 3);
        RenderTexture.ReleaseTemporary(a);
        RenderTexture.ReleaseTemporary(b);
    }
}
