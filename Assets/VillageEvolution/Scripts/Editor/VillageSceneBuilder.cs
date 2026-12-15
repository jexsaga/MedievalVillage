using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class VillageSceneBuilder
{
    const string J = "Assets/VillageEvolution/";
    const string RigPath = "Assets/DragonIKGeneratedV2/DragonV2.prefab";
    const string HumanPath = "Assets/01 - Models/Human/00 - Basic - Prefabs/Basic Motions Dummy - Walk.prefab";

    [MenuItem("VillageEvolution/Build Village Scene")]
    public static void Build()
    {
        Material villagerMat = GetMaterial("Mat_Villager", new Color(0.25f, 0.55f, 1f));
        Material foodMat = GetMaterial("Mat_Food", new Color(0.2f, 0.8f, 0.25f));
        Material mineMat = GetMaterial("Mat_IronMine", new Color(0.25f, 0.25f, 0.3f));
        Material groundMat = GetMaterial("Mat_Ground", new Color(0.28f, 0.4f, 0.2f));

        GameObject villager = new GameObject("Villager");
        GameObject humanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HumanPath);
        if (humanPrefab != null)
        {
            GameObject human = (GameObject)PrefabUtility.InstantiatePrefab(humanPrefab);
            human.name = "Human";
            human.transform.SetParent(villager.transform, false);
            human.transform.localPosition = Vector3.zero;
            human.transform.localRotation = Quaternion.identity;
            Collider[] cols = human.GetComponentsInChildren<Collider>();
            for (int i = 0; i < cols.Length; i++) Object.DestroyImmediate(cols[i]);
            Rigidbody[] bodies = human.GetComponentsInChildren<Rigidbody>();
            for (int i = 0; i < bodies.Length; i++) Object.DestroyImmediate(bodies[i]);
        }
        else
        {
            GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = "Body";
            Object.DestroyImmediate(capsule.GetComponent<Collider>());
            capsule.transform.SetParent(villager.transform, false);
            capsule.transform.localPosition = Vector3.up * 0.9f;
            capsule.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            capsule.GetComponent<Renderer>().sharedMaterial = villagerMat;
        }
        villager.AddComponent<VillageVillagerAgent>();
        GameObject villagerPrefab = SavePrefab(villager, "Villager");

        Material scalesMat = GetScalesMaterial();
        GameObject dragon = BuildRigDragon(scalesMat);
        if (dragon == null)
        {
            Debug.LogError("Dragon IK V2 prefab is missing");
            return;
        }
        GameObject dragonPrefab = SavePrefab(dragon, "Dragon");

        GameObject food = MakePrefab("FoodNode", PrimitiveType.Sphere, new Vector3(1.2f, 1.2f, 1.2f), foodMat);
        food.AddComponent<VillageResourceNode>().type = VillageNodeType.Food;
        GameObject foodPrefab = SavePrefab(food, "FoodNode");

        GameObject mine = MakePrefab("IronMine", PrimitiveType.Cube, new Vector3(2.5f, 2.5f, 2.5f), mineMat);
        mine.AddComponent<BoxCollider>();
        mine.AddComponent<VillageResourceNode>().type = VillageNodeType.IronMine;
        GameObject minePrefab = SavePrefab(mine, "IronMine");

        Material wallMat = GetMaterial("Mat_HouseWall", new Color(0.75f, 0.62f, 0.45f));
        Material roofMat = GetMaterial("Mat_HouseRoof", new Color(0.5f, 0.15f, 0.1f));
        GameObject house = new GameObject("House");
        house.AddComponent<VillageResourceNode>().type = VillageNodeType.House;
        AddPart(house, PrimitiveType.Cube, "Walls", new Vector3(0f, 1.25f, 0f), Vector3.zero, new Vector3(4f, 2.5f, 4f), wallMat);
        AddPart(house, PrimitiveType.Cube, "RoofLeft", new Vector3(-1.2f, 3.1f, 0f), new Vector3(0f, 0f, 35f), new Vector3(3.2f, 0.3f, 4.6f), roofMat);
        AddPart(house, PrimitiveType.Cube, "RoofRight", new Vector3(1.2f, 3.1f, 0f), new Vector3(0f, 0f, -35f), new Vector3(3.2f, 0.3f, 4.6f), roofMat);
        AddPart(house, PrimitiveType.Cube, "Door", new Vector3(0f, 0.9f, -2.02f), Vector3.zero, new Vector3(1f, 1.8f, 0.1f), roofMat);
        BoxCollider houseBody = house.AddComponent<BoxCollider>();
        houseBody.center = new Vector3(0f, 2.1f, 0f);
        houseBody.size = new Vector3(4.4f, 4.2f, 4.6f);
        GameObject housePrefab = SavePrefab(house, "House");

        string nestPath = J + "Prefabs/DragonNest.prefab";
        GameObject nestContents = PrefabUtility.LoadPrefabContents(nestPath);
        VillageResourceNode nestNode = nestContents.GetComponent<VillageResourceNode>();
        if (nestNode == null) nestNode = nestContents.AddComponent<VillageResourceNode>();
        nestNode.type = VillageNodeType.DragonNest;
        nestNode.healRate = 6f;
        PrefabUtility.SaveAsPrefabAsset(nestContents, nestPath);
        PrefabUtility.UnloadPrefabContents(nestContents);
        GameObject nestPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(nestPath);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(30f, 1f, 30f);
        ground.GetComponent<Renderer>().sharedMaterial = groundMat;

        GameObject nest = (GameObject)PrefabUtility.InstantiatePrefab(nestPrefab);
        nest.transform.position = new Vector3(0f, EnvironmentUtil.HillTop + 0.27f, EnvironmentUtil.HillCenter.y);

        Vector4[] houseLayout = { new Vector4(-30f, -12f, 22f, 0f), new Vector4(-8f, -30f, -14f, 0f), new Vector4(22f, -20f, 38f, 0f), new Vector4(40f, 4f, -62f, 0f) };
        Vector3[] minePositions = { new Vector3(-34f, 0f, 14f), new Vector3(36f, 0f, 18f), new Vector3(4f, 0f, -6f) };
        Vector3[] housePositions = new Vector3[houseLayout.Length];
        Transform houseRoot = new GameObject("Houses").transform;
        for (int i = 0; i < houseLayout.Length; i++)
        {
            Vector3 hp = new Vector3(houseLayout[i].x, 0f, houseLayout[i].y);
            Place(housePrefab, hp, houseRoot).transform.rotation = Quaternion.Euler(0f, houseLayout[i].z, 0f);
            housePositions[i] = hp;
        }

        Random.InitState(11);
        Transform foodRoot = new GameObject("FoodNodes").transform;
        Vector3 hillCenter = new Vector3(EnvironmentUtil.HillCenter.x, 0f, EnvironmentUtil.HillCenter.y);
        for (int i = 0; i < 18; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            Vector3 p = new Vector3(dir.x, 0f, dir.y) * Random.Range(0.15f, 0.95f) * 70f;
            bool blocked = Vector3.Distance(p, hillCenter) < 34f;
            for (int h = 0; h < housePositions.Length; h++)
                if (Vector3.Distance(p, housePositions[h]) < 8f) blocked = true;
            for (int m = 0; m < minePositions.Length; m++)
                if (Vector3.Distance(p, minePositions[m]) < 7f) blocked = true;
            if (blocked)
            {
                i--;
                continue;
            }
            p.y = 0.6f;
            Place(foodPrefab, p, foodRoot);
        }

        Transform mineRoot = new GameObject("IronMines").transform;
        for (int i = 0; i < minePositions.Length; i++)
            Place(minePrefab, minePositions[i] + Vector3.up * 1.25f, mineRoot);

        Transform dragonRoot = new GameObject("Dragons").transform;
        Place(dragonPrefab, new Vector3(5f, EnvironmentUtil.HillTop + 3f, EnvironmentUtil.HillCenter.y + 4f), dragonRoot);

        GameObject sim = new GameObject("VillageSim");
        VillageEvolutionManager manager = sim.AddComponent<VillageEvolutionManager>();
        manager.popSize = 20;
        manager.arenaRadius = 70f;
        manager.arenaCenter = Vector3.zero;
        manager.simSpeed = 1f;
        manager.villagerPrefab = villagerPrefab;
        manager.dragonPrefab = dragonPrefab;
        manager.foodPrefab = foodPrefab;
        manager.minePrefab = minePrefab;

        Camera cam = Camera.main;
        if (cam != null)
        {
            if (cam.GetComponent<FreeCamera>() == null) cam.gameObject.AddComponent<FreeCamera>();
            cam.transform.position = new Vector3(0f, 42f, -78f);
            cam.transform.rotation = Quaternion.Euler(20f, 0f, 0f);
            cam.farClipPlane = 600f;
        }

        EditorSceneManager.SaveScene(scene, J + "Scenes/VillageEvolution.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("Village scene built");
    }

    static GameObject BuildRigDragon(Material scales)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(RigPath);
        if (source == null) return null;
        GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        visual.name = "Visual";
        GameObject dragon = new GameObject("Dragon");
        visual.transform.SetParent(dragon.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one * 1.2f;

        Object.DestroyImmediate(visual.GetComponent<DragonProceduralMotionV2>());
        DragonFabrikV2[] solvers = visual.GetComponentsInChildren<DragonFabrikV2>(true);
        for (int i = 0; i < solvers.Length; i++)
            if (solvers[i].name.StartsWith("Foot_")) Object.DestroyImmediate(solvers[i]);
        for (int i = visual.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = visual.transform.GetChild(i);
            if (child.name.StartsWith("Target_") || child.name.StartsWith("Pole_") || child.name.StartsWith("Home_"))
                Object.DestroyImmediate(child.gameObject);
        }

        Renderer[] renderers = dragon.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Material[] mats = renderers[i].sharedMaterials;
            for (int m = 0; m < mats.Length; m++) mats[m] = OwnMaterial(mats[m], scales);
            renderers[i].sharedMaterials = mats;
        }
        MeshFilter[] filters = dragon.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < filters.Length; i++) filters[i].sharedMesh = OwnMesh(filters[i].sharedMesh);
        SkinnedMeshRenderer[] skins = dragon.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        for (int i = 0; i < skins.Length; i++) skins[i].sharedMesh = OwnMesh(skins[i].sharedMesh);

        VillageDragonAgent agent = dragon.AddComponent<VillageDragonAgent>();
        agent.maxHealth = 120f;
        agent.groundOffset = 3f;
        return dragon;
    }

    static Material OwnMaterial(Material m, Material scales)
    {
        if (m == null) return null;
        string path = AssetDatabase.GetAssetPath(m);
        if (m.name == "Scales") return scales;
        if (!path.StartsWith("Assets/DragonIKGeneratedV2")) return m;
        string copy = J + "Materials/DragonRig_" + m.name + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(copy) == null) AssetDatabase.CopyAsset(path, copy);
        return AssetDatabase.LoadAssetAtPath<Material>(copy);
    }

    static Mesh OwnMesh(Mesh mesh)
    {
        if (mesh == null) return null;
        string path = AssetDatabase.GetAssetPath(mesh);
        if (!path.StartsWith("Assets/DragonIKGeneratedV2")) return mesh;
        string copy = J + "Models/DragonRig_" + System.IO.Path.GetFileName(path);
        if (AssetDatabase.LoadAssetAtPath<Mesh>(copy) == null) AssetDatabase.CopyAsset(path, copy);
        return AssetDatabase.LoadAssetAtPath<Mesh>(copy);
    }

    static float ScaleHeight(float u, float v)
    {
        float y = v * 10f;
        int row = Mathf.FloorToInt(y);
        float x = u * 8f + (row % 2 == 0 ? 0f : 0.5f);
        float fx = x - Mathf.Floor(x) - 0.5f;
        float fy = y - row - 0.2f;
        return Mathf.Clamp01(1f - Mathf.Sqrt(fx * fx + fy * fy) * 1.5f);
    }

    static Texture2D SaveScaleTexture(string name, bool normal)
    {
        string path = J + "Textures/" + name + ".png";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) != null) return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        const int size = 256;
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float e = 1f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x * e;
                float v = y * e;
                float h = ScaleHeight(u, v);
                if (!normal)
                {
                    float g = Mathf.Lerp(0.4f, 1f, Mathf.Sqrt(h)) * (0.92f + 0.08f * Mathf.PerlinNoise(u * 40f, v * 40f));
                    t.SetPixel(x, y, new Color(g, g, g, 1f));
                    continue;
                }
                float dx = ScaleHeight(u + e, v) - ScaleHeight(u - e, v);
                float dy = ScaleHeight(u, v + e) - ScaleHeight(u, v - e);
                Vector3 n = new Vector3(-dx * 14f, -dy * 14f, 1f).normalized;
                t.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
            }
        }
        t.Apply();
        System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material GetScalesMaterial()
    {
        string path = J + "Materials/Mat_DragonScales.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = new Color(0.45f, 0.05f, 0.05f);
        m.mainTexture = SaveScaleTexture("DragonScales_Albedo", false);
        m.mainTextureScale = new Vector2(3f, 3f);
        m.SetTexture("_BumpMap", SaveScaleTexture("DragonScales_Normal", true));
        m.SetTextureScale("_BumpMap", new Vector2(3f, 3f));
        m.SetFloat("_BumpScale", 1f);
        m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_Metallic", 0.15f);
        m.SetFloat("_Glossiness", 0.4f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void AddPart(GameObject parent, PrimitiveType type, string name, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(parent.transform, false);
        part.transform.localPosition = pos;
        part.transform.localRotation = Quaternion.Euler(euler);
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = mat;
    }

    static GameObject Place(GameObject prefab, Vector3 pos, Transform parent)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        return go;
    }

    static Material GetMaterial(string name, Color color)
    {
        string path = J + "Materials/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = color;
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject MakePrefab(string name, PrimitiveType type, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static GameObject SavePrefab(GameObject go, string name)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, J + "Prefabs/" + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }
}
