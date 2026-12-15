using System.Collections.Generic;
using UnityEngine;

public class VillageDangerMarker : MonoBehaviour
{
    public float life = 20f;
    public float radius = 4f;

    public static List<VillageDangerMarker> All = new List<VillageDangerMarker>();

    private static Material lineMaterial;

    private float age;
    private LineRenderer outer;
    private LineRenderer inner;

    public float Intensity
    {
        get { return Mathf.Clamp01(1f - age / life); }
    }

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    public static void Spawn(Vector3 position)
    {
        VillageDangerMarker near = Nearest(position, 3f);
        if (near != null)
        {
            near.age = 0f;
            return;
        }
        if (All.Count >= 40) All[0].age = All[0].life;

        GameObject go = new GameObject("DangerMemory");
        position.y = VillageEvolutionManager.GroundHeight(position) + 0.15f;
        go.transform.position = position;
        go.AddComponent<VillageDangerMarker>().Build();
    }

    public static VillageDangerMarker Nearest(Vector3 from, float range)
    {
        VillageDangerMarker best = null;
        float bestSq = range * range;
        for (int i = 0; i < All.Count; i++)
        {
            Vector3 d = All[i].transform.position - from;
            d.y = 0f;
            float sq = d.sqrMagnitude;
            if (sq < bestSq)
            {
                bestSq = sq;
                best = All[i];
            }
        }
        return best;
    }

    public static void ClearAll()
    {
        List<VillageDangerMarker> copy = new List<VillageDangerMarker>(All);
        All.Clear();
        for (int i = 0; i < copy.Count; i++)
            Destroy(copy[i].gameObject);
    }

    void Build()
    {
        if (lineMaterial == null)
            lineMaterial = new Material(Shader.Find("Sprites/Default"));
        outer = MakeRing("Outer", 0.4f);
        inner = MakeRing("Inner", 0.2f);
    }

    LineRenderer MakeRing(string ringName, float width)
    {
        GameObject go = new GameObject(ringName);
        go.transform.SetParent(transform, false);
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = lineMaterial;
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.positionCount = 40;
        lr.widthMultiplier = width;
        lr.alignment = LineAlignment.TransformZ;
        lr.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        return lr;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= life)
        {
            Destroy(gameObject);
            return;
        }
        float pulse = 1f + 0.08f * Mathf.Sin(Time.time * 3f);
        Color c = new Color(1f, 0.1f, 0.08f, 0.6f * Intensity);
        Shape(outer, radius * pulse, c);
        Shape(inner, radius * 0.5f * pulse, c);
    }

    void Shape(LineRenderer lr, float r, Color c)
    {
        lr.startColor = c;
        lr.endColor = c;
        for (int i = 0; i < lr.positionCount; i++)
        {
            float a = i * Mathf.PI * 2f / lr.positionCount;
            lr.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
        }
    }
}
