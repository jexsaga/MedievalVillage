using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class JoshuaEnvironmentPolish
{
    const string J = "Assets/Joshua/";

    [MenuItem("Joshua/Polish Environment Atmosphere")]
    public static void Build()
    {
        if (!JoshuaEnvironmentUtil.OpenScene()) return;
        ConfigureLighting();
        BuildProps();
        DressMines();
        BuildParticles();
        ConfigurePost();
        Scene scene = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Environment atmosphere polished");
    }

    static void ConfigureLighting()
    {
        Light sun = null;
        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
            if (lights[i].type == LightType.Directional) sun = lights[i];
        if (sun == null)
        {
            sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
        }
        sun.transform.rotation = Quaternion.Euler(14f, 150f, 0f);
        sun.color = new Color(1f, 0.74f, 0.45f);
        sun.intensity = 1.5f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.85f;
        sun.shadowBias = 0.05f;
        sun.shadowNormalBias = 0.4f;

        Shader skyShader = AssetDatabase.LoadAssetAtPath<Shader>(J + "Shaders/JoshuaSunsetSky.shader");
        Material sky = AssetDatabase.LoadAssetAtPath<Material>(J + "Materials/Mat_JoshuaSky.mat");
        if (sky == null)
        {
            sky = new Material(skyShader);
            AssetDatabase.CreateAsset(sky, J + "Materials/Mat_JoshuaSky.mat");
        }
        sky.shader = skyShader;
        sky.SetColor("_Zenith", new Color(0.2f, 0.36f, 0.8f));
        sky.SetColor("_Upper", new Color(1f, 0.5f, 0.3f));
        sky.SetColor("_Horizon", new Color(1f, 0.52f, 0.16f));
        sky.SetColor("_Ground", new Color(0.75f, 0.48f, 0.32f));
        sky.SetColor("_SunColor", new Color(1f, 0.82f, 0.5f));
        sky.SetFloat("_SunPower", 1f);
        EditorUtility.SetDirty(sky);

        RenderSettings.sun = sun;
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.5f, 0.58f, 0.82f);
        RenderSettings.ambientEquatorColor = new Color(0.95f, 0.7f, 0.5f);
        RenderSettings.ambientGroundColor = new Color(0.32f, 0.26f, 0.2f);
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0015f;
        RenderSettings.fogColor = new Color(1f, 0.66f, 0.4f);
        DynamicGI.UpdateEnvironment();

        Camera cam = Camera.main;
        if (cam != null) cam.clearFlags = CameraClearFlags.Skybox;
    }

    static void BuildProps()
    {
        JoshuaEnvironmentUtil.RemoveRoot("Joshua_Props");
        Material rock = JoshuaEnvironmentUtil.Mat("Mat_PropRock", new Color(0.46f, 0.43f, 0.4f), 0.1f);
        Material charred = JoshuaEnvironmentUtil.Mat("Mat_PropCharred", new Color(0.1f, 0.085f, 0.08f), 0.2f);
        Material wood = JoshuaEnvironmentUtil.Mat("Mat_PropWood", new Color(0.4f, 0.27f, 0.16f), 0.05f);

        GameObject[] boulders = new GameObject[3];
        for (int i = 0; i < 3; i++)
        {
            Mesh m = JoshuaEnvironmentUtil.SaveMesh(JoshuaEnvironmentUtil.Lumpy("Boulder_Mesh_" + i, 300 + i * 13, 1, 0f, 1f, 0.72f, 7, 0.2f));
            boulders[i] = JoshuaEnvironmentUtil.MeshPrefab("Joshua_Boulder_" + i, m, rock);
        }
        GameObject[] charredRocks = new GameObject[2];
        for (int i = 0; i < 2; i++)
        {
            Mesh m = JoshuaEnvironmentUtil.SaveMesh(JoshuaEnvironmentUtil.Lumpy("CharredRock_Mesh_" + i, 400 + i * 11, 2, 0.5f, 0.8f, 0.8f, 6, 0.26f));
            charredRocks[i] = JoshuaEnvironmentUtil.MeshPrefab("Joshua_CharredRock_" + i, m, charred);
        }
        Material cobbleMat = JoshuaEnvironmentUtil.Mat("Mat_PropCobble", new Color(0.5f, 0.46f, 0.4f), 0.05f);
        GameObject cobble = JoshuaEnvironmentUtil.MeshPrefab("Joshua_CobblePatch", JoshuaEnvironmentUtil.SaveMesh(JoshuaEnvironmentUtil.Lumpy("Cobble_Mesh", 512, 16, 1.6f, 0.5f, 0.28f, 6, 0.16f)), cobbleMat);
        GameObject logs = MakeLogPile(wood);

        List<Vector3> obstacles = JoshuaEnvironmentUtil.Obstacles(true);
        List<Vector3> nestFree = JoshuaEnvironmentUtil.Obstacles(false);
        Transform root = new GameObject("Joshua_Props").transform;
        Random.State saved = Random.state;
        Random.InitState(77);

        VillageResourceNode[] nodes = Object.FindObjectsByType<VillageResourceNode>(FindObjectsSortMode.None);
        Vector3 nest = Vector3.zero;
        for (int n = 0; n < nodes.Length; n++)
        {
            if (nodes[n].type == VillageNodeType.DragonNest) nest = nodes[n].transform.position;
            if (nodes[n].type != VillageNodeType.House) continue;
            Transform h = nodes[n].transform;
            Vector3 door = h.position - h.forward * 2.02f;
            for (int c = 0; c < 3; c++)
            {
                Vector3 cp = door - h.forward * (4.3f + c * 0.6f) + h.right * (c == 0 ? 0f : (c == 1 ? -2.6f : 2.5f));
                if (JoshuaEnvironmentUtil.IsClear(obstacles, cp, 0f)) Place(cobble, cp, h.eulerAngles.y + Random.Range(-20f, 20f), c == 0 ? 1.7f : 1.1f, root, -0.1f);
            }
            Vector3[] logSpots = { h.TransformPoint(new Vector3(-5.6f, 0f, 2.4f)), h.TransformPoint(new Vector3(5.8f, 0f, 1.2f)) };
            for (int l = 0; l < logSpots.Length; l++)
                if (JoshuaEnvironmentUtil.IsClear(obstacles, logSpots[l], 0f)) Place(logs, logSpots[l], h.eulerAngles.y + Random.Range(-15f, 15f) + l * 90f, 1.15f, root, 0f);
            int made = 0;
            for (int t = 0; t < 80 && made < 2; t++)
            {
                float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                Vector3 p = h.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(6.8f, 10f);
                if (!JoshuaEnvironmentUtil.IsClear(obstacles, p, 0.5f)) continue;
                float sc = Random.Range(1f, 1.7f);
                Place(boulders[Random.Range(0, 3)], p, Random.Range(0f, 360f), sc, root, -0.1f);
                for (int k = 0; k < 2; k++)
                {
                    float ka = a + (k == 0 ? 0.5f : -0.45f) + Random.Range(-0.15f, 0.15f);
                    Vector3 q = p + new Vector3(Mathf.Cos(ka), 0f, Mathf.Sin(ka)) * Random.Range(1.6f, 2.4f) * sc;
                    if (JoshuaEnvironmentUtil.IsClear(obstacles, q, 0f)) Place(boulders[Random.Range(0, 3)], q, Random.Range(0f, 360f), sc * Random.Range(0.45f, 0.75f), root, -0.1f);
                }
                Pebbles(boulders, p, sc, obstacles, root);
                made++;
            }
        }

        for (int i = 0; i < 26; i++)
        {
            float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float r = Random.Range(74f, 140f);
            Vector3 p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
            p.y = JoshuaEnvironmentUtil.Ground(p);
            Terrain t = Terrain.activeTerrain;
            if (t != null && t.terrainData.GetSteepness((p.x - t.transform.position.x) / 360f, (p.z - t.transform.position.z) / 360f) > 30f) continue;
            Place(boulders[Random.Range(0, 3)], p, Random.Range(0f, 360f), Random.Range(1.6f, 4.2f), root, -0.25f);
        }

        for (int n = 0; n < nodes.Length; n++)
        {
            if (nodes[n].type != VillageNodeType.IronMine) continue;
            Vector3 mp = nodes[n].transform.position;
            int made = 0;
            for (int t = 0; t < 40 && made < 3; t++)
            {
                float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                Vector3 p = mp + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(5.2f, 8f);
                if (!JoshuaEnvironmentUtil.IsClear(obstacles, p, 0f)) continue;
                Place(boulders[Random.Range(0, 3)], p, Random.Range(0f, 360f), Random.Range(0.35f, 0.9f), root, -0.1f);
                made++;
            }
        }

        for (int i = 0; i < 22; i++)
        {
            float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector3 p = new Vector3(JoshuaEnvironmentUtil.HillCenter.x, 0f, JoshuaEnvironmentUtil.HillCenter.y) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(10f, 24f);
            if (JoshuaEnvironmentUtil.HillMask(p.x, p.z) < 0.08f || !JoshuaEnvironmentUtil.IsClear(nestFree, p, 0f)) continue;
            Place(charredRocks[i % 2], p, Random.Range(0f, 360f), Random.Range(1.1f, 2.4f), root, -0.2f);
        }

        for (int i = 0; i < 11; i++)
        {
            float a = (i / 11f + Random.Range(-0.03f, 0.03f)) * Mathf.PI * 2f;
            Vector3 p = nest + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(4.6f, 7.5f);
            if (!JoshuaEnvironmentUtil.IsClear(nestFree, p, 0f)) continue;
            Place(charredRocks[i % 2], p, Random.Range(0f, 360f), Random.Range(0.6f, 1.3f), root, -0.05f);
        }
        Random.state = saved;
    }

    static void Pebbles(GameObject[] boulders, Vector3 center, float scale, List<Vector3> obstacles, Transform root)
    {
        int count = Random.Range(3, 7);
        for (int i = 0; i < count; i++)
        {
            Vector2 o = Random.insideUnitCircle.normalized * Random.Range(1.2f, 2.6f) * scale;
            Vector3 p = center + new Vector3(o.x, 0f, o.y);
            if (!JoshuaEnvironmentUtil.IsClear(obstacles, p, 0f)) continue;
            Place(boulders[Random.Range(0, 3)], p, Random.Range(0f, 360f), Random.Range(0.1f, 0.24f), root, -0.02f);
        }
    }

    static void Place(GameObject prefab, Vector3 p, float yaw, float scale, Transform root, float sink)
    {
        p.y = JoshuaEnvironmentUtil.Ground(p) + sink * scale;
        JoshuaEnvironmentUtil.Spawn(prefab, p, yaw, scale, root);
    }

    static GameObject MakeLogPile(Material wood)
    {
        GameObject go = new GameObject("Joshua_LogPile");
        for (int row = 0; row < 3; row++)
        {
            int n = 4 - row;
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) * 0.5f) * 0.5f;
                Part(go, PrimitiveType.Cylinder, new Vector3(x, 0.24f + row * 0.43f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.46f, 0.85f, 0.46f), wood);
            }
        }
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, J + "Prefabs/Joshua_LogPile.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static void DressMines()
    {
        JoshuaEnvironmentUtil.RemoveRoot("Joshua_OreDressing");
        Material ore = JoshuaEnvironmentUtil.Mat("Mat_OreRock", new Color(0.15f, 0.14f, 0.16f), 0.22f);
        Material wood = JoshuaEnvironmentUtil.Mat("Mat_PropWood", new Color(0.4f, 0.27f, 0.16f), 0.05f);
        Material iron = JoshuaEnvironmentUtil.Mat("Mat_OreIron", new Color(0.2f, 0.2f, 0.23f), 0.6f);
        Material glint = JoshuaEnvironmentUtil.Mat("Mat_OreGlint", new Color(0.8f, 0.52f, 0.2f), 0.75f);
        glint.SetFloat("_Metallic", 0.85f);
        glint.EnableKeyword("_EMISSION");
        glint.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.15f) * 0.7f);
        EditorUtility.SetDirty(glint);
        iron.SetFloat("_Metallic", 0.7f);

        Mesh[] oreMeshes = new Mesh[3];
        for (int i = 0; i < 3; i++) oreMeshes[i] = JoshuaEnvironmentUtil.SaveMesh(JoshuaEnvironmentUtil.Lumpy("OreBoulder_Mesh_" + i, 600 + i * 7, 2, 0.35f, 0.9f, 0.85f, 6, 0.28f));
        Mesh shard = JoshuaEnvironmentUtil.SaveMesh(JoshuaEnvironmentUtil.Lumpy("OreShard_Mesh", 640, 1, 0f, 0.5f, 1.5f, 5, 0.3f));

        Random.State saved = Random.state;
        Random.InitState(99);
        VillageResourceNode[] nodes = Object.FindObjectsByType<VillageResourceNode>(FindObjectsSortMode.None);
        for (int n = 0; n < nodes.Length; n++)
        {
            if (nodes[n].type != VillageNodeType.IronMine) continue;
            Transform mine = nodes[n].transform;
            Renderer cube = mine.GetComponent<Renderer>();
            if (cube != null) cube.sharedMaterial = ore;
            GameObject holder = new GameObject("Joshua_OreDressing");
            holder.transform.SetParent(mine, false);
            Vector3 ls = mine.lossyScale;
            holder.transform.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);
            Transform t = holder.transform;
            float gy = JoshuaEnvironmentUtil.Ground(mine.position) - mine.position.y;

            for (int i = 0; i < 7; i++)
            {
                float a = (0.5f + i / 7f * 0.85f) * Mathf.PI * 2f + 0.9f;
                Vector3 p = new Vector3(Mathf.Cos(a) * Random.Range(1.4f, 2.1f), gy + 0.3f, Mathf.Sin(a) * Random.Range(1.4f, 2.1f));
                OreMesh(t, oreMeshes[i % 3], ore, p, Random.Range(1.4f, 2.4f));
            }
            OreMesh(t, oreMeshes[0], ore, new Vector3(0.1f, 1.1f, 0.3f), 2f);
            OreMesh(t, oreMeshes[1], ore, new Vector3(-0.9f, 0.7f, 0.9f), 1.5f);
            for (int i = 0; i < 6; i++)
            {
                float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a) * Random.Range(0.8f, 1.7f), Random.Range(0.3f, 2.2f), Mathf.Sin(a) * Random.Range(0.8f, 1.7f));
                GameObject s = new GameObject("OreGlint");
                s.transform.SetParent(t, false);
                s.AddComponent<MeshFilter>().sharedMesh = shard;
                s.AddComponent<MeshRenderer>().sharedMaterial = glint;
                s.transform.localPosition = p;
                s.transform.localRotation = Quaternion.Euler(Random.Range(-30f, 30f), Random.Range(0f, 360f), Random.Range(-30f, 30f));
                s.transform.localScale = Vector3.one * Random.Range(0.35f, 0.7f);
            }

            Part(t.gameObject, PrimitiveType.Cube, new Vector3(-1.5f, gy + 1.3f, -2.6f), Vector3.zero, new Vector3(0.24f, 2.6f, 0.24f), wood);
            Part(t.gameObject, PrimitiveType.Cube, new Vector3(1.5f, gy + 1.3f, -2.6f), Vector3.zero, new Vector3(0.24f, 2.6f, 0.24f), wood);
            Part(t.gameObject, PrimitiveType.Cube, new Vector3(0f, gy + 2.65f, -2.6f), Vector3.zero, new Vector3(3.6f, 0.26f, 0.28f), wood);
            Part(t.gameObject, PrimitiveType.Cube, new Vector3(-1.1f, gy + 2.2f, -2.6f), new Vector3(0f, 0f, 45f), new Vector3(0.9f, 0.14f, 0.14f), wood);
            Part(t.gameObject, PrimitiveType.Cube, new Vector3(1.1f, gy + 2.2f, -2.6f), new Vector3(0f, 0f, -45f), new Vector3(0.9f, 0.14f, 0.14f), wood);
            Part(t.gameObject, PrimitiveType.Cylinder, new Vector3(3.1f, gy + 0.3f, -2f), Vector3.zero, new Vector3(0.7f, 0.3f, 0.7f), wood);
            Part(t.gameObject, PrimitiveType.Cube, new Vector3(3.1f, gy + 0.72f, -2f), new Vector3(0f, 25f, 0f), new Vector3(1f, 0.26f, 0.42f), iron);
            Part(t.gameObject, PrimitiveType.Cube, new Vector3(3.62f, gy + 0.72f, -1.8f), new Vector3(0f, 25f, 0f), new Vector3(0.4f, 0.16f, 0.26f), iron);

            GameObject lightGo = new GameObject("OreGlow");
            lightGo.transform.SetParent(t, false);
            lightGo.transform.localPosition = new Vector3(0f, gy + 1.6f, -1.8f);
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.6f, 0.25f);
            l.range = 7f;
            l.intensity = 0.7f;
            l.shadows = LightShadows.None;
        }
        Random.state = saved;
    }

    static void OreMesh(Transform parent, Mesh mesh, Material mat, Vector3 pos, float scale)
    {
        GameObject go = new GameObject("OreBoulder");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        go.transform.localScale = Vector3.one * scale;
    }

    static void Part(GameObject parent, PrimitiveType type, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
    {
        GameObject p = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(p.GetComponent<Collider>());
        p.transform.SetParent(parent.transform, false);
        p.transform.localPosition = pos;
        p.transform.localRotation = Quaternion.Euler(euler);
        p.transform.localScale = scale;
        p.GetComponent<Renderer>().sharedMaterial = mat;
    }

    static Material ParticleMat(string name, Color tint)
    {
        string path = J + "Materials/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Legacy Shaders/Particles/Additive"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(J + "Textures/EmberSoft.png");
        m.SetColor("_TintColor", tint);
        EditorUtility.SetDirty(m);
        return m;
    }

    static ParticleSystem MakeSystem(string name, Transform parent, Vector3 pos, Material mat)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    static Gradient Fade(Color c, float peak)
    {
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peak, 0.25f), new GradientAlphaKey(peak, 0.75f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    static void BuildParticles()
    {
        JoshuaEnvironmentUtil.RemoveRoot("Joshua_Atmosphere");
        Transform root = new GameObject("Joshua_Atmosphere").transform;
        Vector3 nest = Vector3.zero;
        VillageResourceNode[] nodes = Object.FindObjectsByType<VillageResourceNode>(FindObjectsSortMode.None);
        for (int i = 0; i < nodes.Length; i++)
            if (nodes[i].type == VillageNodeType.DragonNest) nest = nodes[i].transform.position;

        ParticleSystem embers = MakeSystem("NestEmberDrift", root, nest + Vector3.up * 0.4f, ParticleMat("Mat_AtmoEmber", new Color(1f, 0.5f, 0.15f, 0.9f)));
        var m = embers.main;
        m.loop = true;
        m.prewarm = true;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.startLifetime = new ParticleSystem.MinMaxCurve(3f, 6f);
        m.startSpeed = 0f;
        m.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.25f), new Color(1f, 0.3f, 0.08f));
        m.maxParticles = 200;
        var em = embers.emission;
        em.rateOverTime = 22f;
        var sh = embers.shape;
        sh.shapeType = ParticleSystemShapeType.Circle;
        sh.radius = 5.5f;
        sh.rotation = new Vector3(-90f, 0f, 0f);
        var vel = embers.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
        vel.y = new ParticleSystem.MinMaxCurve(0.7f, 2.2f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
        var nz = embers.noise;
        nz.enabled = true;
        nz.strength = 0.6f;
        nz.frequency = 0.5f;
        var col = embers.colorOverLifetime;
        col.enabled = true;
        col.color = Fade(Color.white, 1f);
        var sz = embers.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        Transform fireRoot = new GameObject("NestFire").transform;
        fireRoot.SetParent(root, false);
        fireRoot.position = nest + Vector3.up * 0.25f;

        ParticleSystem flames = MakeSystem("Flames", fireRoot, fireRoot.position, ParticleMat("Mat_AtmoFlame", new Color(1f, 0.55f, 0.15f, 0.8f)));
        m = flames.main;
        m.loop = true;
        m.prewarm = true;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.3f, 0.9f), new Color(1f, 0.4f, 0.08f, 0.9f));
        m.maxParticles = 160;
        em = flames.emission;
        em.rateOverTime = 38f;
        sh = flames.shape;
        sh.shapeType = ParticleSystemShapeType.Circle;
        sh.radius = 0.95f;
        sh.rotation = new Vector3(-90f, 0f, 0f);
        vel = flames.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
        vel.y = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
        nz = flames.noise;
        nz.enabled = true;
        nz.strength = 0.5f;
        nz.frequency = 1.2f;
        col = flames.colorOverLifetime;
        col.enabled = true;
        Gradient fg = new Gradient();
        fg.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.85f, 0.4f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.1f), 0.45f), new GradientColorKey(new Color(0.7f, 0.12f, 0.04f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.2f), new GradientAlphaKey(0.4f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = fg;
        sz = flames.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.15f));

        ParticleSystem sparks = MakeSystem("Sparks", fireRoot, fireRoot.position + Vector3.up * 0.3f, ParticleMat("Mat_AtmoSpark", new Color(1f, 0.7f, 0.25f, 1f)));
        m = sparks.main;
        m.loop = true;
        m.prewarm = true;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.startLifetime = new ParticleSystem.MinMaxCurve(1f, 2.4f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.45f, 0.1f));
        m.gravityModifier = -0.05f;
        m.maxParticles = 80;
        em = sparks.emission;
        em.rateOverTime = 14f;
        sh = sparks.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 22f;
        sh.radius = 0.7f;
        sh.rotation = new Vector3(-90f, 0f, 0f);
        nz = sparks.noise;
        nz.enabled = true;
        nz.strength = 0.7f;
        nz.frequency = 0.8f;
        col = sparks.colorOverLifetime;
        col.enabled = true;
        col.color = Fade(Color.white, 1f);

        GameObject lampGo = new GameObject("NestFireLight");
        lampGo.transform.SetParent(fireRoot, false);
        lampGo.transform.position = fireRoot.position + Vector3.up * 0.9f;
        Light lamp = lampGo.AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.color = new Color(1f, 0.5f, 0.14f);
        lamp.range = 12f;
        lamp.intensity = 2.4f;
        lamp.shadows = LightShadows.None;
        lampGo.AddComponent<JoshuaFlicker>();

        flames.Play();
        sparks.Play();

        ParticleSystem dust = MakeSystem("DriftingDust", root, new Vector3(0f, 6f, 0f), ParticleMat("Mat_AtmoDust", new Color(1f, 0.85f, 0.6f, 0.22f)));
        m = dust.main;
        m.loop = true;
        m.prewarm = true;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.startLifetime = new ParticleSystem.MinMaxCurve(12f, 18f);
        m.startSpeed = 0f;
        m.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
        m.startColor = new Color(1f, 0.88f, 0.65f, 0.5f);
        m.maxParticles = 320;
        em = dust.emission;
        em.rateOverTime = 20f;
        sh = dust.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(150f, 12f, 150f);
        vel = dust.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
        vel.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.1f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.2f);
        nz = dust.noise;
        nz.enabled = true;
        nz.strength = 0.4f;
        nz.frequency = 0.15f;
        col = dust.colorOverLifetime;
        col.enabled = true;
        col.color = Fade(Color.white, 1f);

        ParticleSystem flies = MakeSystem("Fireflies", root, new Vector3(0f, 2f, 0f), ParticleMat("Mat_AtmoFirefly", new Color(0.8f, 1f, 0.35f, 0.9f)));
        m = flies.main;
        m.loop = true;
        m.prewarm = true;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.startLifetime = new ParticleSystem.MinMaxCurve(10f, 18f);
        m.startSpeed = 0f;
        m.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.5f);
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 1f, 0.4f), new Color(1f, 0.85f, 0.35f));
        m.maxParticles = 140;
        em = flies.emission;
        em.rateOverTime = 8f;
        sh = flies.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(130f, 3.5f, 130f);
        nz = flies.noise;
        nz.enabled = true;
        nz.strength = 1.1f;
        nz.frequency = 0.25f;
        nz.scrollSpeed = 0.4f;
        col = flies.colorOverLifetime;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.25f, 0.35f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0.3f, 0.75f), new GradientAlphaKey(0f, 1f) });
        col.enabled = true;
        col.color = g;

        embers.Play();
        dust.Play();
        flies.Play();
    }

    static void ConfigurePost()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        JoshuaPostEffect fx = cam.GetComponent<JoshuaPostEffect>();
        if (fx != null) Object.DestroyImmediate(fx);
        fx = cam.gameObject.AddComponent<JoshuaPostEffect>();
        fx.shader = AssetDatabase.LoadAssetAtPath<Shader>(J + "Shaders/JoshuaPostFX.shader");
        cam.allowHDR = true;
    }
}
