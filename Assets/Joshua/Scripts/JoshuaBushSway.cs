using UnityEngine;

public class JoshuaBushSway : MonoBehaviour
{
    public float amplitude = 1.1f;
    public float speed = 0.9f;
    public float tintRange = 0.14f;

    Quaternion baseRotation;
    float phase;

    void Start()
    {
        baseRotation = transform.localRotation;
        Vector3 p = transform.position;
        phase = p.x * 0.23f + p.z * 0.17f;
        Renderer r = GetComponent<Renderer>();
        if (r == null || r.sharedMaterial == null) return;
        Color c = r.sharedMaterial.color;
        float k = 1f + Random.Range(-tintRange, tintRange);
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        r.GetPropertyBlock(block);
        block.SetColor("_Color", new Color(c.r * k, c.g * (1f + Random.Range(-tintRange, tintRange) * 0.5f), c.b * k, c.a));
        r.SetPropertyBlock(block);
    }

    void Update()
    {
        float w = Mathf.Sin(Time.unscaledTime * speed + phase) * amplitude;
        transform.localRotation = baseRotation * Quaternion.Euler(w, 0f, w * 0.6f);
    }
}
