using UnityEngine;

public class VillageEffects : MonoBehaviour
{
    private static Material material;

    private float age;
    private float life;
    private float size;
    private Color color;
    private bool flat;
    private Renderer rend;
    private MaterialPropertyBlock block;

    public static void Burst(Vector3 position, Color color, float size, float life, bool flat)
    {
        if (material == null) material = new Material(Shader.Find("Sprites/Default"));
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Effect";
        Destroy(go.GetComponent<Collider>());
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.1f;
        VillageEffects fx = go.AddComponent<VillageEffects>();
        fx.color = color;
        fx.size = size;
        fx.life = life;
        fx.flat = flat;
        fx.rend = go.GetComponent<Renderer>();
        fx.rend.sharedMaterial = material;
        fx.rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        fx.rend.receiveShadows = false;
        fx.block = new MaterialPropertyBlock();
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = age / life;
        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }
        float s = size * Mathf.Sqrt(t) + 0.1f;
        transform.localScale = new Vector3(s, flat ? 0.08f : s, s);
        Color c = color;
        c.a = (1f - t) * color.a;
        block.SetColor("_Color", c);
        rend.SetPropertyBlock(block);
    }
}
