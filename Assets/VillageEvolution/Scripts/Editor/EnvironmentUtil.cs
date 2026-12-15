using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class EnvironmentUtil
{
    public const string J = "Assets/VillageEvolution/";
    public const string ScenePath = J + "Scenes/VillageEvolution.unity";
    public const float ArenaClearRadius = 16f;
    public const float HillTop = 8f;
    public static readonly Vector2 HillCenter = new Vector2(0f, 48f);

    public static bool OpenScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Stop Play mode first");
            return false;
        }
        Scene active = SceneManager.GetActiveScene();
        if (active.path == ScenePath) return true;
        if (active.isDirty)
        {
            Debug.LogError("Save or close the current scene first");
            return false;
        }
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        return true;
    }

    public static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    public static void RemoveRoot(string name)
    {
        GameObject old = GameObject.Find(name);
        while (old != null)
        {
            Object.DestroyImmediate(old);
            old = GameObject.Find(name);
        }
    }

    public static List<Vector3> Obstacles(bool includeNest)
    {
        List<Vector3> list = new List<Vector3>();
        VillageResourceNode[] nodes = Object.FindObjectsByType<VillageResourceNode>(FindObjectsSortMode.None);
        for (int i = 0; i < nodes.Length; i++)
        {
            Vector3 p = nodes[i].transform.position;
            if (nodes[i].type == VillageNodeType.House)
            {
                list.Add(new Vector3(p.x, 3.6f, p.z));
                Vector3 door = p - nodes[i].transform.forward * 2.02f;
                list.Add(new Vector3(door.x, 3.2f, door.z));
            }
            else if (nodes[i].type == VillageNodeType.IronMine) list.Add(new Vector3(p.x, 4.9f, p.z));
            else if (nodes[i].type == VillageNodeType.Food) list.Add(new Vector3(p.x, 3.4f, p.z));
            else if (nodes[i].type == VillageNodeType.DragonNest && includeNest) list.Add(new Vector3(p.x, 6f, p.z));
        }
        return list;
    }

    public static bool IsClear(List<Vector3> obstacles, Vector3 p, float extra)
    {
        for (int i = 0; i < obstacles.Count; i++)
        {
            float dx = p.x - obstacles[i].x;
            float dz = p.z - obstacles[i].z;
            float r = obstacles[i].y + extra;
            if (dx * dx + dz * dz < r * r) return false;
        }
        return true;
    }

    public static List<Vector3> DirtPatches()
    {
        List<Vector3> patches = new List<Vector3>();
        VillageResourceNode[] nodes = Object.FindObjectsByType<VillageResourceNode>(FindObjectsSortMode.None);
        for (int i = 0; i < nodes.Length; i++)
        {
            Vector3 p = nodes[i].transform.position;
            if (nodes[i].type == VillageNodeType.House)
            {
                Vector3 c = p - nodes[i].transform.forward * 3.4f;
                patches.Add(new Vector3(c.x, c.z, 4.6f));
            }
            else if (nodes[i].type == VillageNodeType.IronMine) patches.Add(new Vector3(p.x, p.z, 5.4f));
        }
        return patches;
    }

    static float Sm(float a, float b, float x)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));
    }

    static float SpurCore(float x, float z)
    {
        float cx = 11f * Mathf.Sin((z - 48f) * 0.04f);
        float wd = (20f + 18f * Sm(48f, 105f, z)) * (0.8f + 0.4f * Mathf.PerlinNoise(z * 0.045f + 3f, 7f));
        float dx = Mathf.Abs(x - cx) + (Mathf.PerlinNoise(x * 0.035f + 5f, z * 0.035f + 9f) - 0.5f) * 15f * Sm(8f, 26f, Mathf.Sqrt(x * x + (z - 48f) * (z - 48f)));
        return 1f - Sm(wd * 0.25f, wd, Mathf.Max(0f, dx));
    }

    public static float HillMask(float x, float z)
    {
        return SpurCore(x, z) * Sm(4f, 40f, z);
    }

    static float RuggedRidged(float x, float z)
    {
        float sum = 0f, amp = 0.55f, freq = 0.04f, norm = 0f;
        for (int i = 0; i < 3; i++)
        {
            float n = Mathf.PerlinNoise(x * freq + 17f * i + 5f, z * freq + 29f * i + 2f);
            sum += (1f - Mathf.Abs(n * 2f - 1f)) * amp;
            norm += amp;
            amp *= 0.55f;
            freq *= 2.2f;
        }
        return sum / norm;
    }

    public static float HillElevation(float x, float z)
    {
        float along = z < 55f ? HillTop * Sm(6f, 41f, z) : HillTop + 15f * Sm(55f, 100f, z);
        float c = SpurCore(x, z);
        float relief = (Mathf.PerlinNoise(x * 0.09f + 3f, z * 0.09f + 8f) - 0.35f) * 8.8f * c * (1f - c) * Mathf.Min(1f, along / 4f);
        float smooth = along * c + relief;
        float crest = Mathf.Pow(RuggedRidged(x, z), 1.3f);
        float rugged = along * c * (0.65f + 0.7f * crest);
        float dn = Mathf.Sqrt(x * x + (z - 48f) * (z - 48f));
        float f = Sm(40f, 62f, z) * Sm(3.5f, 13f, dn);
        return Mathf.Lerp(smooth, rugged, f) * (1f - Sm(105f, 165f, z));
    }

    public static float Ground(Vector3 p)
    {
        Terrain t = Terrain.activeTerrain;
        return t != null ? t.SampleHeight(p) + t.transform.position.y : 0f;
    }

    public static Material Mat(string name, Color color, float smoothness, Shader shader = null)
    {
        string path = J + "Materials/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader != null ? shader : Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }
        if (shader == null)
        {
            m.color = color;
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", 0f);
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    public static Mesh Lumpy(string name, int seed, int lumps, float spread, float radius, float squash, int seg, float roughness)
    {
        Random.State saved = Random.state;
        Random.InitState(seed);
        List<Vector3> verts = new List<Vector3>();
        List<int> tris = new List<int>();
        int lat = Mathf.Max(3, seg / 2 + 1);
        for (int l = 0; l < lumps; l++)
        {
            Vector3 c = lumps == 1 ? Vector3.zero : new Vector3(Random.Range(-1f, 1f) * spread, Random.Range(0f, 0.6f) * spread * squash, Random.Range(-1f, 1f) * spread);
            float rad = radius * (lumps == 1 ? 1f : Random.Range(0.55f, 1f));
            Vector3[,] grid = new Vector3[seg + 1, lat + 1];
            for (int y = 0; y <= lat; y++)
            {
                for (int x = 0; x <= seg; x++)
                {
                    float th = Mathf.PI * y / lat;
                    float ph = 2f * Mathf.PI * (x % seg) / seg;
                    Vector3 d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    float jitter = 1f + (Mathf.PerlinNoise(d.x * 2.1f + seed * 0.37f + l * 3.1f, d.z * 2.1f + d.y * 1.7f) - 0.5f) * roughness * 2f;
                    Vector3 p = c + new Vector3(d.x * rad * jitter, d.y * rad * squash * jitter, d.z * rad * jitter);
                    if (p.y < 0f) p.y = 0f;
                    grid[x, y] = p;
                }
            }
            for (int y = 0; y < lat; y++)
            {
                for (int x = 0; x < seg; x++)
                {
                    Vector3 a = grid[x, y], b = grid[x + 1, y], d2 = grid[x, y + 1], e = grid[x + 1, y + 1];
                    AddTri(verts, tris, a, b, d2);
                    AddTri(verts, tris, b, e, d2);
                }
            }
        }
        Random.state = saved;
        Mesh m = new Mesh { name = name };
        m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        Vector2[] uv = new Vector2[verts.Count];
        for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(verts[i].x, verts[i].z);
        m.uv = uv;
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    static void AddTri(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
    {
        if ((b - a).sqrMagnitude < 1e-8f || (c - a).sqrMagnitude < 1e-8f || (c - b).sqrMagnitude < 1e-8f) return;
        int i = verts.Count;
        verts.Add(a);
        verts.Add(b);
        verts.Add(c);
        tris.Add(i);
        tris.Add(i + 1);
        tris.Add(i + 2);
    }

    public static Mesh SaveMesh(Mesh mesh)
    {
        string path = J + "Models/" + mesh.name + ".asset";
        Mesh old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null)
        {
            old.Clear();
            EditorUtility.CopySerialized(mesh, old);
            EditorUtility.SetDirty(old);
            return old;
        }
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    public static GameObject MeshPrefab(string name, Mesh mesh, Material mat, bool solid = false)
    {
        GameObject go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        if (solid)
        {
            MeshCollider col = go.AddComponent<MeshCollider>();
            col.sharedMesh = mesh;
            col.convex = true;
        }
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, J + "Prefabs/" + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    public static GameObject Spawn(GameObject prefab, Vector3 pos, float yaw, float scale, Transform parent)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = Vector3.one * scale;
        return go;
    }
}
