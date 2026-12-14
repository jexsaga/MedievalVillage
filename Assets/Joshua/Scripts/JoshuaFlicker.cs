using UnityEngine;

public class JoshuaFlicker : MonoBehaviour
{
    public float baseIntensity = 2.4f;
    public float amount = 0.45f;
    public float speed = 7f;
    public Color warm = new Color(1f, 0.5f, 0.14f);
    public Color hot = new Color(1f, 0.32f, 0.08f);

    Light lamp;
    Vector3 origin;
    float seed;

    void Start()
    {
        lamp = GetComponent<Light>();
        origin = transform.localPosition;
        seed = Random.value * 100f;
    }

    void Update()
    {
        if (lamp == null) return;
        float t = Time.unscaledTime * speed + seed;
        float n = Mathf.PerlinNoise(t, 0.3f) * 0.7f + Mathf.PerlinNoise(t * 2.7f, 5f) * 0.3f;
        lamp.intensity = baseIntensity * (1f - amount + n * amount * 2f);
        lamp.color = Color.Lerp(hot, warm, n);
        transform.localPosition = origin + new Vector3(Mathf.PerlinNoise(t * 0.8f, 9f) - 0.5f, 0f, Mathf.PerlinNoise(1f, t * 0.8f) - 0.5f) * 0.3f;
    }
}
