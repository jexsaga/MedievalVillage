using UnityEditor;
using UnityEngine;

public static class DragonNestBuilder
{
    const string J = "Assets/VillageEvolution/";

    [MenuItem("VillageEvolution/Build Dragon Nest")]
    public static void Build()
    {
        if (GameObject.Find("DragonNest") != null)
        {
            Debug.LogWarning("DragonNest already exists.");
            return;
        }

        AssetDatabase.Refresh();

        Mesh egg = MakeEgg();
        Mesh ring = MakeRing();
        AssetDatabase.CreateAsset(egg, J + "Models/EggSphere.asset");
        AssetDatabase.CreateAsset(ring, J + "Models/NestRing.asset");

        Shader sh = Shader.Find("Standard");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
        Texture2D scales = AssetDatabase.LoadAssetAtPath<Texture2D>(J + "Textures/Meshy_AI_DragonScalesTexture.png");
        Texture2D rock = AssetDatabase.LoadAssetAtPath<Texture2D>(J + "Textures/Meshy_AI_VolcanicRockTexture.png");
        if (scales == null || rock == null || sh == null)
        {
            Debug.LogError("Missing texture or shader.");
            return;
        }

        Texture2D scalesNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(J + "Textures/DragonScales_Normal.png");
        Texture2D rockNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(J + "Textures/VolcanicRock_Normal.png");

        Material matEgg = MakeMat(sh, "Mat_DragonEgg", scales);
        Style(matEgg, scalesNormal, 3.5f, 0.55f, 0.25f, new Color(0.15f, 0.04f, 0.01f));
        EditorUtility.SetDirty(matEgg);

        Material matNest = MakeMat(sh, "Mat_DragonNest", rock);
        Style(matNest, rockNormal, 2.5f, 0.2f, 0f, Color.black);
        EditorUtility.SetDirty(matNest);

        Shader ps = Shader.Find("Legacy Shaders/Particles/Additive");
        Material matEmber = new Material(ps != null ? ps : sh);
        Texture2D soft = AssetDatabase.LoadAssetAtPath<Texture2D>(J + "Textures/EmberSoft.png");
        if (soft != null) matEmber.mainTexture = soft;
        if (matEmber.HasProperty("_TintColor")) matEmber.SetColor("_TintColor", new Color(1f, 0.45f, 0.1f, 0.6f));
        AssetDatabase.CreateAsset(matEmber, J + "Materials/Mat_DragonEmber.mat");
        AssetDatabase.SaveAssets();

        Vector3 pos = Vector3.zero;
        Terrain terr = Terrain.activeTerrain;
        if (terr != null)
        {
            Vector3 tp = terr.transform.position, size = terr.terrainData.size;
            pos = tp + new Vector3(size.x * 0.5f, 0f, size.z * 0.5f);
            pos.y = tp.y + terr.SampleHeight(pos) + 0.27f;
        }

        GameObject root = new GameObject("DragonNest");
        root.transform.position = pos;

        Part(root, "NestBase", ring, matNest, Vector3.zero, Vector3.one, Vector3.zero);
        Part(root, "DragonEgg_Main", egg, matEgg, new Vector3(0f, 0.34f, 0f), new Vector3(0.9f, 1.25f, 0.9f), new Vector3(0f, 20f, 3f));
        Part(root, "DragonEgg_Small", egg, matEgg, new Vector3(0.8f, 0.08f, 0.3f), new Vector3(0.55f, 0.75f, 0.55f), new Vector3(4f, 70f, -8f));
        Part(root, "DragonEgg_Small (1)", egg, matEgg, new Vector3(-0.55f, 0.08f, -0.7f), new Vector3(0.5f, 0.7f, 0.5f), new Vector3(-6f, 150f, 6f));

        GameObject lightGo = new GameObject("NestLight");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        Light li = lightGo.AddComponent<Light>();
        li.type = LightType.Point;
        li.color = new Color(1f, 0.5f, 0.15f);
        li.intensity = 1.6f;
        li.range = 6f;

        GameObject emb = new GameObject("NestEmbers");
        emb.transform.SetParent(root.transform, false);
        emb.transform.localPosition = new Vector3(0f, 0.1f, 0f);
        ParticleSystem psys = emb.AddComponent<ParticleSystem>();
        psys.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = psys.main;
        main.duration = 5f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.1f), new Color(1f, 0.2f, 0.05f));
        main.gravityModifier = -0.04f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 150;
        var em = psys.emission;
        em.rateOverTime = 8f;
        var sp = psys.shape;
        sp.shapeType = ParticleSystemShapeType.Circle;
        sp.radius = 1.5f;
        sp.rotation = new Vector3(-90f, 0f, 0f);
        var nz = psys.noise;
        nz.enabled = true;
        nz.strength = 0.3f;
        nz.frequency = 0.5f;
        var col = psys.colorOverLifetime;
        col.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        emb.GetComponent<ParticleSystemRenderer>().sharedMaterial = matEmber;
        psys.Play();

        LODGroup lg = root.AddComponent<LODGroup>();
        MeshRenderer[] mrs = root.GetComponentsInChildren<MeshRenderer>();
        lg.SetLODs(new LOD[] { new LOD(0.01f, mrs) });
        lg.RecalculateBounds();

        PrefabUtility.SaveAsPrefabAssetAndConnect(root, J + "Prefabs/DragonNest.prefab", InteractionMode.AutomatedAction);

        if (Object.FindFirstObjectByType<NestMeshDeformerInput>() == null)
        {
            GameObject inp = new GameObject("DeformerInput");
            inp.AddComponent<NestMeshDeformerInput>();
        }

        Selection.activeGameObject = root;
        Debug.Log("DragonNest built");
    }

    static GameObject Part(GameObject root, string name, Mesh mesh, Material mat, Vector3 lp, Vector3 scale, Vector3 euler)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(root.transform, false);
        go.transform.localPosition = lp;
        go.transform.localScale = scale;
        go.transform.localEulerAngles = euler;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        go.AddComponent<NestMeshDeformer>();
        return go;
    }

    static void Style(Material m, Texture2D normal, float tiling, float glossiness, float metallic, Color emission)
    {
        Vector2 scale = new Vector2(tiling, tiling);
        if (m.HasProperty("_MainTex")) m.SetTextureScale("_MainTex", scale);
        if (normal != null && m.HasProperty("_BumpMap"))
        {
            m.SetTexture("_BumpMap", normal);
            m.SetTextureScale("_BumpMap", scale);
            m.EnableKeyword("_NORMALMAP");
        }
        m.SetFloat("_Glossiness", glossiness);
        m.SetFloat("_Metallic", metallic);
        m.SetColor("_EmissionColor", emission);
        if (emission.maxColorComponent > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
    }

    static Material MakeMat(Shader sh, string name, Texture2D tex)
    {
        Material m = new Material(sh);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        AssetDatabase.CreateAsset(m, J + "Materials/" + name + ".mat");
        return m;
    }

    static Mesh Finish(Mesh m, Vector3[] v, Vector3[] n, Vector2[] uv, int[] t)
    {
        Vector3 a = v[t[0]], b = v[t[1]], c = v[t[2]];
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), n[t[0]] + n[t[1]] + n[t[2]]) < 0f)
        {
            for (int k = 0; k < t.Length; k += 3) { int tmp = t[k + 1]; t[k + 1] = t[k + 2]; t[k + 2] = tmp; }
        }
        m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.vertices = v;
        m.normals = n;
        m.uv = uv;
        m.triangles = t;
        m.RecalculateBounds();
        return m;
    }

    static int[] Grid(int cu, int cv)
    {
        int[] t = new int[cu * cv * 6];
        int p = 0;
        for (int y = 0; y < cv; y++)
        {
            for (int x = 0; x < cu; x++)
            {
                int i = y * (cu + 1) + x, d = cu + 1;
                t[p++] = i; t[p++] = i + d; t[p++] = i + 1;
                t[p++] = i + 1; t[p++] = i + d; t[p++] = i + d + 1;
            }
        }
        return t;
    }

    static Mesh MakeEgg()
    {
        int lon = 48, lat = 32;
        Vector3[] v = new Vector3[(lon + 1) * (lat + 1)];
        Vector3[] n = new Vector3[v.Length];
        Vector2[] uv = new Vector2[v.Length];
        for (int y = 0; y <= lat; y++)
        {
            for (int x = 0; x <= lon; x++)
            {
                float th = Mathf.PI * y / lat, ph = 2f * Mathf.PI * x / lon;
                Vector3 dir = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                float k = 1f - 0.14f * dir.y;
                int i = y * (lon + 1) + x;
                v[i] = new Vector3(dir.x * k, dir.y, dir.z * k) * 0.5f;
                n[i] = new Vector3(dir.x, dir.y / k, dir.z).normalized;
                uv[i] = new Vector2((float)x / lon * 2f, 1f - (float)y / lat);
            }
        }
        return Finish(new Mesh { name = "EggSphere" }, v, n, uv, Grid(lon, lat));
    }

    static Mesh MakeRing()
    {
        int cu = 72, cv = 28;
        float R = 2f, r = 0.6f, flat = 0.45f;
        Vector3[] v = new Vector3[(cu + 1) * (cv + 1)];
        Vector3[] n = new Vector3[v.Length];
        Vector2[] uv = new Vector2[v.Length];
        for (int y = 0; y <= cv; y++)
        {
            for (int x = 0; x <= cu; x++)
            {
                float ph = 2f * Mathf.PI * x / cu, th = 2f * Mathf.PI * y / cv;
                Vector3 nn = new Vector3(Mathf.Cos(th) * Mathf.Cos(ph), Mathf.Sin(th), Mathf.Cos(th) * Mathf.Sin(ph));
                Vector3 p = new Vector3(Mathf.Cos(ph), 0f, Mathf.Sin(ph)) * R + nn * r;
                float lump = (Mathf.PerlinNoise(p.x * 2.3f + 5f, p.z * 2.3f + p.y * 3f) - 0.5f) * 0.3f;
                p += nn * lump;
                p.y *= flat;
                int i = y * (cu + 1) + x;
                v[i] = p;
                n[i] = new Vector3(nn.x, nn.y / flat, nn.z).normalized;
                uv[i] = new Vector2((float)x / cu * 4f, (float)y / cv);
            }
        }
        return Finish(new Mesh { name = "NestRing" }, v, n, uv, Grid(cu, cv));
    }
}
