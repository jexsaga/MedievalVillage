using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class JoshuaTerrainBuilder
{
    const string J = "Assets/Joshua/";
    const float Size = 360f;
    const float Height = 100f;
    const int HeightRes = 513;
    const int AlphaRes = 512;
    const int TexSize = 512;

    [MenuItem("Joshua/Build Final Terrain & Foliage")]
    public static void Build()
    {
        if (!JoshuaEnvironmentUtil.OpenScene()) return;
        JoshuaEnvironmentUtil.EnsureFolder("Assets/Joshua", "Terrain");
        JoshuaEnvironmentUtil.EnsureFolder("Assets/Joshua", "Models");

        TerrainLayer[] layers = new TerrainLayer[7];
        layers[0] = MakeLayer("Meadow", 1, 8f);
        layers[1] = MakeLayer("Dirt", 2, 6f);
        layers[2] = MakeLayer("SandRock", 3, 14f);
        layers[3] = MakeLayer("Scorched", 4, 6f);
        layers[4] = MakeLayer("Basalt", 5, 10f);
        layers[5] = MakeLayer("Alpine", 6, 8f);
        layers[6] = MakeLayer("Fissure", 7, 3f);

        string dataPath = J + "Terrain/VillageTerrainData.asset";
        TerrainData td = AssetDatabase.LoadAssetAtPath<TerrainData>(dataPath);
        if (td == null)
        {
            td = new TerrainData();
            AssetDatabase.CreateAsset(td, dataPath);
        }
        td.heightmapResolution = HeightRes;
        td.size = new Vector3(Size, Height, Size);
        td.baseMapResolution = 1024;
        td.alphamapResolution = AlphaRes;
        td.terrainLayers = layers;

        float[,] h = new float[HeightRes, HeightRes];
        for (int z = 0; z < HeightRes; z++)
        {
            for (int x = 0; x < HeightRes; x++)
            {
                float wx = -Size * 0.5f + Size * x / (HeightRes - 1);
                float wz = -Size * 0.5f + Size * z / (HeightRes - 1);
                h[z, x] = Elevation(wx, wz) / Height;
            }
        }
        td.SetHeights(0, 0, h);
        PaintLayers(td);
        EditorUtility.SetDirty(td);

        JoshuaEnvironmentUtil.RemoveRoot("Ground");
        JoshuaEnvironmentUtil.RemoveRoot("Joshua_Terrain");
        JoshuaEnvironmentUtil.RemoveRoot("Joshua_Foliage");
        GameObject tg = Terrain.CreateTerrainGameObject(td);
        tg.name = "Joshua_Terrain";
        tg.transform.position = new Vector3(-Size * 0.5f, 0f, -Size * 0.5f);
        Terrain terrain = tg.GetComponent<Terrain>();
        Shader std = Shader.Find("Nature/Terrain/Standard");
        if (std != null) terrain.materialTemplate = JoshuaEnvironmentUtil.Mat("Mat_TerrainStandard", Color.white, 0f, std);
        terrain.heightmapPixelError = 4f;
        terrain.basemapDistance = 220f;
        terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        terrain.treeDistance = 900f;
        terrain.treeBillboardDistance = 160f;
        terrain.treeCrossFadeLength = 25f;
        terrain.treeMaximumFullLODCount = 90;

        Scatter();
        PlantForest(td);

        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Final terrain and foliage built");
    }

    static float Ridged(float x, float z)
    {
        float sum = 0f, amp = 0.55f, freq = 0.0075f, norm = 0f;
        for (int i = 0; i < 4; i++)
        {
            float n = Mathf.PerlinNoise(x * freq + 31f * i, z * freq + 17f * i);
            sum += (1f - Mathf.Abs(n * 2f - 1f)) * amp;
            norm += amp;
            amp *= 0.5f;
            freq *= 2.1f;
        }
        return sum / norm;
    }

    static float Elevation(float x, float z)
    {
        float hill = JoshuaEnvironmentUtil.HillElevation(x, z);
        float r = Mathf.Sqrt(x * x + z * z);
        float m = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(84f, 150f, r));
        float n = Mathf.PerlinNoise(x * 0.011f + 100f, z * 0.011f + 100f) * 0.6f + Mathf.PerlinNoise(x * 0.028f, z * 0.028f) * 0.28f + Mathf.PerlinNoise(x * 0.07f + 40f, z * 0.07f + 9f) * 0.12f;
        float ring = m * (3f + 10f * n);
        float crest = Mathf.Pow(Ridged(x, z), 2.3f);
        float saddle = 0.55f + 0.45f * Mathf.PerlinNoise(x * 0.012f + 60f, z * 0.012f + 20f);
        float range = 78f * Sm(62f, 165f, z) * crest * saddle;
        return Mathf.Min(96f, Mathf.Max(hill, ring + range));
    }

    static void PaintLayers(TerrainData td)
    {
        List<Vector3> dirt = JoshuaEnvironmentUtil.DirtPatches();
        Vector3 nest = new Vector3(0f, 0f, JoshuaEnvironmentUtil.HillCenter.y);
        VillageResourceNode[] nodes = Object.FindObjectsByType<VillageResourceNode>(FindObjectsSortMode.None);
        for (int i = 0; i < nodes.Length; i++)
            if (nodes[i].type == VillageNodeType.DragonNest) nest = nodes[i].transform.position;
        float[,,] a = new float[AlphaRes, AlphaRes, 7];
        for (int z = 0; z < AlphaRes; z++)
        {
            for (int x = 0; x < AlphaRes; x++)
            {
                float u = (x + 0.5f) / AlphaRes;
                float v = (z + 0.5f) / AlphaRes;
                float wx = -Size * 0.5f + u * Size;
                float wz = -Size * 0.5f + v * Size;
                float grain = Mathf.PerlinNoise(wx * 0.3f, wz * 0.3f);
                float mid = Mathf.PerlinNoise(wx * 0.09f + 11f, wz * 0.09f + 5f);
                float wide = Mathf.PerlinNoise(wx * 0.04f + 20f, wz * 0.04f + 20f);
                float dirtW = 0f;
                for (int k = 0; k < dirt.Count; k++)
                {
                    float dd = Mathf.Sqrt((wx - dirt[k].x) * (wx - dirt[k].x) + (wz - dirt[k].y) * (wz - dirt[k].y));
                    dd += (grain - 0.5f) * 3.4f + (mid - 0.5f) * 3f;
                    dirtW = Mathf.Max(dirtW, 1f - Sm(dirt[k].z * 0.3f, dirt[k].z, dd));
                }
                float hill = JoshuaEnvironmentUtil.HillMask(wx, wz);
                float rn = Mathf.Sqrt((wx - nest.x) * (wx - nest.x) + (wz - nest.z) * (wz - nest.z));
                float scorch = 1f - Sm(3.5f, 7.5f, rn + (grain - 0.5f) * 3f);
                float e = td.GetInterpolatedHeight(u, v);
                float st = td.GetSteepness(u, v);
                float hw = hill + (Mathf.PerlinNoise(wx * 0.09f + 40f, wz * 0.09f + 13f) - 0.5f) * 0.5f + (grain - 0.5f) * 0.12f;
                float spur = Sm(0.3f, 0.7f, hw) * (1f - Sm(95f, 140f, wz));
                float basalt = Mathf.Max(Mathf.Max(Sm(24f, 36f, st), Sm(28f, 46f, e + (wide - 0.5f) * 6f)), spur) * 0.95f;
                float scree = Sm(20f, 30f, e + (grain - 0.5f) * 4f) * (1f - Sm(40f, 52f, e)) * 0.6f * (1f - basalt);
                float alpine = Mathf.Max(Sm(7f, 16f, e), Sm(0.08f, 0.4f, hw) * 0.85f) * (1f - basalt) * (1f - scree);
                float fissure = Fissure(wx - nest.x, wz - nest.z);
                float wRock = scree * (1f - scorch);
                float wBasalt = basalt * (1f - scorch);
                float wAlpine = alpine * (1f - scorch) * (1f - wRock) * (1f - wBasalt);
                float wDirt = dirtW * (1f - wRock) * (1f - wBasalt) * (1f - wAlpine) * (1f - scorch);
                float wGrass = Mathf.Max(0f, 1f - wRock - wDirt - wBasalt - wAlpine - scorch);
                float sum = (wGrass + wDirt + wRock + scorch + wBasalt + wAlpine) / Mathf.Max(0.0001f, 1f - fissure);
                a[z, x, 0] = wGrass / sum;
                a[z, x, 1] = wDirt / sum;
                a[z, x, 2] = wRock / sum;
                a[z, x, 3] = scorch / sum;
                a[z, x, 4] = wBasalt / sum;
                a[z, x, 5] = wAlpine / sum;
                a[z, x, 6] = fissure;
            }
        }
        td.SetAlphamaps(0, 0, a);
    }

    static float Fissure(float qx, float qz)
    {
        float r = Mathf.Sqrt(qx * qx + qz * qz);
        if (r < 2.4f || r > 6.8f) return 0f;
        float th = Mathf.Atan2(qz, qx);
        float[] bases = { 3.7f, 0.5f, 2.2f };
        float best = 0f;
        for (int k = 0; k < bases.Length; k++)
        {
            float warp = 0.3f * Mathf.Sin(r * 1.6f + k * 2.1f) + (Mathf.PerlinNoise(r * 0.7f + k * 11f, 4f) - 0.5f) * 0.55f;
            float jitter = (Mathf.PerlinNoise(qx * 0.9f + k * 7f, qz * 0.9f) - 0.5f) * 0.4f;
            float d = Mathf.Abs(Mathf.DeltaAngle(th * Mathf.Rad2Deg, (bases[k] + warp) * Mathf.Rad2Deg)) * Mathf.Deg2Rad * r;
            float main = 1f - Sm(0.22f, 0.55f, d + jitter);
            float dB = Mathf.Abs(Mathf.DeltaAngle(th * Mathf.Rad2Deg, (bases[k] + warp + 0.6f * Sm(3.6f, 5.6f, r)) * Mathf.Rad2Deg)) * Mathf.Deg2Rad * r;
            float branch = (1f - Sm(0.2f, 0.5f, dB + jitter)) * 0.85f * Sm(3.8f, 4.5f, r);
            float fade = Sm(2.4f, 3f, r) * (1f - Sm(4.4f + k * 0.7f, 5.6f + k * 0.8f, r));
            best = Mathf.Max(best, Mathf.Max(main, branch) * fade);
        }
        return best;
    }

    static void Scatter()
    {
        GameObject[] prefabs = new GameObject[3];
        Color[] greens = { new Color(0.22f, 0.4f, 0.14f), new Color(0.3f, 0.46f, 0.16f), new Color(0.36f, 0.4f, 0.14f) };
        for (int i = 0; i < 3; i++)
        {
            Mesh mesh = JoshuaEnvironmentUtil.SaveMesh(JoshuaEnvironmentUtil.Lumpy("Bush_Mesh_" + i, 100 + i * 17, 5 + i, 0.75f, 0.75f, 0.8f, 7, 0.22f));
            Material mat = JoshuaEnvironmentUtil.Mat("Mat_Bush_" + i, greens[i], 0.05f);
            string path = J + "Prefabs/Joshua_Bush_" + i + ".prefab";
            GameObject go = new GameObject("Joshua_Bush_" + i);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<JoshuaBushSway>();
            prefabs[i] = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }

        List<Vector3> obstacles = JoshuaEnvironmentUtil.Obstacles(true);
        Transform root = new GameObject("Joshua_Foliage").transform;
        List<Vector2> placed = new List<Vector2>();
        Random.State saved = Random.state;
        Random.InitState(2026);

        VillageResourceNode[] nodes = Object.FindObjectsByType<VillageResourceNode>(FindObjectsSortMode.None);
        for (int n = 0; n < nodes.Length; n++)
        {
            if (nodes[n].type != VillageNodeType.House) continue;
            Vector3 hp = nodes[n].transform.position;
            int made = 0;
            for (int t = 0; t < 100 && made < 11; t++)
            {
                float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float rad = Random.Range(3.9f, 7.5f);
                Vector3 p = hp + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * rad;
                if (TryPlace(prefabs, root, p, Random.Range(1.0f, 1.7f), obstacles, placed, 2.1f)) made++;
            }
        }

        for (int c = 0; c < 14; c++)
        {
            float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float rad = Random.Range(24f, 66f);
            Vector3 center = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * rad;
            int count = Random.Range(3, 7);
            for (int i = 0; i < count; i++)
            {
                Vector2 o = Random.insideUnitCircle * Random.Range(2f, 6f);
                TryPlace(prefabs, root, center + new Vector3(o.x, 0f, o.y), Random.Range(0.6f, 1.2f), obstacles, placed, 2.2f);
            }
        }

        for (int c = 0; c < 20; c++)
        {
            float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float rad = Random.Range(76f, 165f);
            Vector3 center = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * rad;
            int count = Random.Range(5, 10);
            for (int i = 0; i < count; i++)
            {
                Vector2 o = Random.insideUnitCircle * Random.Range(3f, 8f);
                TryPlace(prefabs, root, center + new Vector3(o.x, 0f, o.y), Random.Range(0.9f, 1.9f), obstacles, placed, 2.2f);
            }
        }

        Random.state = saved;
        Debug.Log("Bushes placed: " + root.childCount);
    }

    static void PlantForest(TerrainData td)
    {
        string dir = "Assets/04 - Terrain Assets/Environment/Trees/";
        GameObject broad = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "Broadleaf/Broadleaf_Desktop.spm");
        GameObject conifer = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "Conifer/Conifer_Desktop.spm");
        if (broad == null || conifer == null)
        {
            Debug.LogError("Tree prefabs not found");
            return;
        }
        td.treePrototypes = new[] { new TreePrototype { prefab = broad }, new TreePrototype { prefab = conifer } };
        List<Vector3> obstacles = JoshuaEnvironmentUtil.Obstacles(true);
        List<TreeInstance> trees = new List<TreeInstance>();
        HashSet<long> cells = new HashSet<long>();
        Random.State saved = Random.state;
        Random.InitState(808);
        Grow(td, trees, cells, obstacles, 0f, 125f, 5200, 160000, 3.2f, 0.36f, 0.58f, 1f);
        Random.InitState(909);
        Grow(td, trees, cells, obstacles, 125f, 400f, 5200 + 5000, 400000, 4.2f, 0.36f, 0.56f, 1f);
        Random.state = saved;
        td.SetTreeInstances(trees.ToArray(), true);
        Debug.Log("Trees planted: " + trees.Count);
    }

    static void Grow(TerrainData td, List<TreeInstance> trees, HashSet<long> cells, List<Vector3> obstacles, float rMin, float rMax, int cap, int iterations, float spacing, float g0, float g1, float sizeBoost)
    {
        Vector2 nest = JoshuaEnvironmentUtil.HillCenter;
        for (int i = 0; i < iterations && trees.Count < cap; i++)
        {
            float wx = Random.Range(-170f, 170f);
            float wz = Random.Range(-170f, 170f);
            float r = Mathf.Sqrt(wx * wx + wz * wz);
            if (r < rMin || r >= rMax) continue;
            float hm = JoshuaEnvironmentUtil.HillMask(wx, wz);
            if (hm > 0.3f && wz < 75f) continue;
            if (r < 56f && hm < 0.02f) continue;
            if (Mathf.Sqrt((wx - nest.x) * (wx - nest.x) + (wz - nest.y) * (wz - nest.y)) < 20f) continue;
            float u = (wx + Size * 0.5f) / Size;
            float v = (wz + Size * 0.5f) / Size;
            float st = td.GetSteepness(u, v);
            float h = td.GetInterpolatedHeight(u, v);
            if (h > 12f || st > 26f) continue;
            bool dense = h < 6f && st < 22f;
            if (!JoshuaEnvironmentUtil.IsClear(obstacles, new Vector3(wx, 0f, wz), 3f)) continue;
            float grove = Mathf.PerlinNoise(wx * 0.021f + 7f, wz * 0.021f + 3f);
            float dens = Sm(52f, 110f, r) * 0.9f + (hm > 0.02f ? 0.55f : 0f);
            if (Random.value > dens * Sm(g0, g1, grove) * (dense ? 1f : 0.2f)) continue;
            long cell = ((long)Mathf.FloorToInt(wx / spacing) << 32) ^ (long)Mathf.FloorToInt(wz / spacing);
            if (!cells.Add(cell)) continue;
            float conifers = Sm(10f, 24f, h) * 0.85f + 0.15f;
            TreeInstance t = new TreeInstance();
            t.prototypeIndex = Random.value < conifers ? 1 : 0;
            t.position = new Vector3(u, 0f, v);
            t.widthScale = dense ? Random.Range(0.8f, 1.5f) * sizeBoost : Random.Range(0.65f, 0.85f);
            t.heightScale = t.widthScale * Random.Range(0.9f, 1.25f);
            t.rotation = Random.Range(0f, Mathf.PI * 2f);
            t.color = Color.white;
            t.lightmapColor = Color.white;
            trees.Add(t);
        }
    }

    static bool TryPlace(GameObject[] prefabs, Transform root, Vector3 p, float scale, List<Vector3> obstacles, List<Vector2> placed, float spacing)
    {
        float r = Mathf.Sqrt(p.x * p.x + p.z * p.z);
        if (r < JoshuaEnvironmentUtil.ArenaClearRadius) return false;
        if (!JoshuaEnvironmentUtil.IsClear(obstacles, p, 0f)) return false;
        if (JoshuaEnvironmentUtil.HillMask(p.x, p.z) > 0.02f) return false;
        for (int i = 0; i < placed.Count; i++)
            if ((placed[i] - new Vector2(p.x, p.z)).sqrMagnitude < spacing * spacing) return false;
        Terrain t = Terrain.activeTerrain;
        if (t != null)
        {
            float u = (p.x - t.transform.position.x) / Size;
            float v = (p.z - t.transform.position.z) / Size;
            if (u < 0.02f || u > 0.98f || v < 0.02f || v > 0.98f) return false;
            if (t.terrainData.GetSteepness(u, v) > 32f) return false;
        }
        p.y = JoshuaEnvironmentUtil.Ground(p) - 0.08f;
        JoshuaEnvironmentUtil.Spawn(prefabs[Random.Range(0, prefabs.Length)], p, Random.Range(0f, 360f), scale, root);
        placed.Add(new Vector2(p.x, p.z));
        return true;
    }

    static TerrainLayer MakeLayer(string name, int kind, float tile)
    {
        string diffuse = J + "Textures/Terrain_" + name + "_Albedo.png";
        string normal = J + "Textures/Terrain_" + name + "_Normal.png";
        if (!File.Exists(diffuse) || !File.Exists(normal)) GenerateTextures(name, kind, diffuse, normal);
        string path = J + "Terrain/Layer_" + name + ".terrainlayer";
        TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (layer == null)
        {
            layer = new TerrainLayer();
            AssetDatabase.CreateAsset(layer, path);
        }
        layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(diffuse);
        layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(normal);
        layer.tileSize = new Vector2(tile, tile);
        layer.smoothness = 0.05f;
        layer.metallic = 0f;
        layer.normalScale = kind == 2 ? 1.2f : 0.9f;
        EditorUtility.SetDirty(layer);
        return layer;
    }

    static float Sm(float a, float b, float x)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));
    }

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 1274126177;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xffffff) / (float)0x1000000;
        }
    }

    static int Wrap(int v, int n)
    {
        return ((v % n) + n) % n;
    }

    static float Noise(float u, float v, int freq, int seed)
    {
        float x = u * freq, y = v * freq;
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        float a = Hash(Wrap(x0, freq), Wrap(y0, freq), seed);
        float b = Hash(Wrap(x0 + 1, freq), Wrap(y0, freq), seed);
        float c = Hash(Wrap(x0, freq), Wrap(y0 + 1, freq), seed);
        float d = Hash(Wrap(x0 + 1, freq), Wrap(y0 + 1, freq), seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    static float Fbm(float u, float v, int freq, int octaves, int seed)
    {
        float sum = 0f, amp = 0.5f, norm = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += Noise(u, v, freq << i, seed + i * 31) * amp;
            norm += amp;
            amp *= 0.5f;
        }
        return sum / norm;
    }

    static float Cells(float u, float v, int cells, int seed, out float edge)
    {
        float x = u * cells, y = v * cells;
        int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
        float f1 = 9f, f2 = 9f;
        for (int j = -1; j <= 1; j++)
        {
            for (int i = -1; i <= 1; i++)
            {
                int gx = cx + i, gy = cy + j;
                int wx = Wrap(gx, cells), wy = Wrap(gy, cells);
                float px = gx + 0.15f + Hash(wx, wy, seed) * 0.7f;
                float py = gy + 0.15f + Hash(wx, wy, seed + 7) * 0.7f;
                float d = Mathf.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                if (d < f1)
                {
                    f2 = f1;
                    f1 = d;
                }
                else if (d < f2) f2 = d;
            }
        }
        edge = f2 - f1;
        return f1;
    }

    static void GenerateTextures(string name, int kind, string diffusePath, string normalPath)
    {
        int n = TexSize;
        Color32[] col = new Color32[n * n];
        float[] hgt = new float[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                Color c;
                float hv;
                float fine = Hash(x, y, 91);
                if (kind == 1)
                {
                    float broad = Fbm(u, v, 4, 4, 11);
                    float blade = Noise(u, v, 96, 5) * 0.5f + Noise(u, v, 48, 6) * 0.5f;
                    c = Color.Lerp(new Color(0.16f, 0.3f, 0.09f), new Color(0.42f, 0.56f, 0.18f), broad * 0.7f + blade * 0.35f);
                    c = Color.Lerp(c, new Color(0.5f, 0.45f, 0.2f), Sm(0.62f, 0.85f, Fbm(u, v, 3, 3, 23)) * 0.35f);
                    c *= 0.9f + fine * 0.2f;
                    hv = blade * 0.6f + broad * 0.4f;
                }
                else if (kind == 2)
                {
                    float edge;
                    float f1 = Cells(u, v, 24, 3, out edge);
                    float tone = Fbm(u, v, 5, 4, 17);
                    float pebble = 1f - Sm(0.05f, 0.2f, f1);
                    c = Color.Lerp(new Color(0.27f, 0.2f, 0.13f), new Color(0.47f, 0.36f, 0.24f), tone);
                    c = Color.Lerp(c, new Color(0.55f, 0.48f, 0.38f), pebble * 0.4f);
                    c *= 0.9f + fine * 0.2f;
                    hv = tone * 0.6f + pebble * 0.4f;
                }
                else if (kind == 3)
                {
                    float grit = Fbm(u, v, 8, 4, 29);
                    float streak = Sm(0.4f, 0.75f, Fbm(u, v, 8, 4, 41)) * 0.6f;
                    Color sand = Color.Lerp(new Color(0.62f, 0.53f, 0.38f), new Color(0.74f, 0.66f, 0.5f), grit);
                    Color stone = Color.Lerp(new Color(0.34f, 0.33f, 0.32f), new Color(0.52f, 0.5f, 0.47f), grit);
                    c = Color.Lerp(sand, stone, streak);
                    c *= 0.9f + fine * 0.2f;
                    hv = grit * 0.7f + streak * 0.3f;
                }
                else if (kind == 5)
                {
                    float tone = Fbm(u, v, 6, 4, 71);
                    float strata = 1f - Mathf.Abs(Fbm(u, v, 5, 3, 33) * 2f - 1f);
                    float grit = Fbm(u, v, 24, 3, 57);
                    c = Color.Lerp(new Color(0.17f, 0.16f, 0.16f), new Color(0.4f, 0.37f, 0.34f), tone);
                    c = Color.Lerp(c, new Color(0.46f, 0.42f, 0.37f), Sm(0.72f, 0.96f, strata) * 0.45f);
                    c *= 0.82f + grit * 0.36f;
                    if (fine > 0.97f) c = Color.Lerp(c, new Color(0.6f, 0.56f, 0.5f), 0.5f);
                    hv = tone * 0.5f + strata * 0.3f + grit * 0.2f;
                }
                else if (kind == 6)
                {
                    float broad = Fbm(u, v, 5, 4, 83);
                    float blade = Noise(u, v, 96, 12) * 0.5f + Noise(u, v, 48, 13) * 0.5f;
                    c = Color.Lerp(new Color(0.3f, 0.38f, 0.15f), new Color(0.58f, 0.6f, 0.3f), broad * 0.7f + blade * 0.3f);
                    if (fine > 0.975f) c = Color.Lerp(c, new Color(0.5f, 0.48f, 0.45f), 0.6f);
                    c *= 0.9f + fine * 0.2f;
                    hv = blade * 0.6f + broad * 0.4f;
                }
                else if (kind == 7)
                {
                    float soot = Fbm(u, v, 7, 4, 97);
                    float lava = Fbm(u, v, 9, 3, 101);
                    c = Color.Lerp(new Color(0.95f, 0.32f, 0.05f), new Color(1f, 0.72f, 0.22f), lava);
                    if (soot < 0.38f) c = Color.Lerp(c, new Color(0.35f, 0.07f, 0.03f), 0.65f);
                    hv = soot;
                }
                else
                {
                    float soot = Fbm(u, v, 6, 4, 53);
                    c = Color.Lerp(new Color(0.07f, 0.065f, 0.06f), new Color(0.22f, 0.19f, 0.17f), soot);
                    c *= 0.9f + fine * 0.2f;
                    hv = soot;
                }
                Color32 packed = c;
                packed.a = 14;
                col[y * n + x] = packed;
                hgt[y * n + x] = hv;
            }
        }
        float strength = kind == 5 ? 4f : kind == 2 ? 1.5f : kind == 3 ? 3f : 0.9f;
        Color32[] nrm = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = hgt[y * n + Wrap(x + 1, n)] - hgt[y * n + Wrap(x - 1, n)];
                float dy = hgt[Wrap(y + 1, n) * n + x] - hgt[Wrap(y - 1, n) * n + x];
                Vector3 nv = new Vector3(-dx * strength * 4f, -dy * strength * 4f, 1f).normalized;
                nrm[y * n + x] = new Color(nv.x * 0.5f + 0.5f, nv.y * 0.5f + 0.5f, nv.z * 0.5f + 0.5f, 1f);
            }
        }
        WritePng(diffusePath, col, false);
        WritePng(normalPath, nrm, true);
    }

    static void WritePng(string path, Color32[] pixels, bool normal)
    {
        Texture2D tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
        tex.SetPixels32(pixels);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.filterMode = FilterMode.Trilinear;
        imp.anisoLevel = 4;
        imp.mipmapEnabled = true;
        imp.SaveAndReimport();
    }
}
