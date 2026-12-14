using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class JoshuaVillageSceneBuilder
{
    const string J = "Assets/Joshua/";
    const string HumanPath = "Assets/01 - Models/Human/00 - Basic - Prefabs/Basic Motions Dummy - Walk.prefab";

    [MenuItem("Joshua/Build Village Scene")]
    public static void Build()
    {
        Material villagerMat = GetMaterial("Mat_Villager", new Color(0.25f, 0.55f, 1f));
        Material dragonMat = GetMaterial("Mat_Dragon", new Color(0.45f, 0.05f, 0.05f));
        Material foodMat = GetMaterial("Mat_Food", new Color(0.2f, 0.8f, 0.25f));
        Material mineMat = GetMaterial("Mat_IronMine", new Color(0.25f, 0.25f, 0.3f));
        Material groundMat = GetMaterial("Mat_Ground", new Color(0.28f, 0.4f, 0.2f));

        GameObject villager = new GameObject("Joshua_Villager");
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
        GameObject villagerPrefab = SavePrefab(villager, "Joshua_Villager");

        Material goldMat = GetMaterial("Mat_DragonGold", new Color(0.9f, 0.68f, 0.15f));
        GameObject dragon = new GameObject("Joshua_Dragon");
        AddPart(dragon, PrimitiveType.Sphere, "Body", Vector3.zero, Vector3.zero, new Vector3(2.2f, 1.6f, 3.2f), dragonMat);
        AddPart(dragon, PrimitiveType.Capsule, "Neck", new Vector3(0f, 0.9f, 1.7f), new Vector3(50f, 0f, 0f), new Vector3(0.7f, 0.9f, 0.7f), dragonMat);
        AddPart(dragon, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.6f, 2.5f), Vector3.zero, new Vector3(0.9f, 0.8f, 1.3f), dragonMat);
        AddPart(dragon, PrimitiveType.Capsule, "Tail", new Vector3(0f, -0.2f, -3.2f), new Vector3(-80f, 0f, 0f), new Vector3(0.5f, 1.6f, 0.5f), dragonMat);
        AddPart(dragon, PrimitiveType.Cube, "WingLeft", new Vector3(-2.2f, 0.8f, 0f), new Vector3(0f, 0f, -25f), new Vector3(3.2f, 0.08f, 1.8f), goldMat);
        AddPart(dragon, PrimitiveType.Cube, "WingRight", new Vector3(2.2f, 0.8f, 0f), new Vector3(0f, 0f, 25f), new Vector3(3.2f, 0.08f, 1.8f), goldMat);
        dragon.AddComponent<VillageDragonAgent>().maxHealth = 120f;
        GameObject dragonPrefab = SavePrefab(dragon, "Joshua_Dragon");

        GameObject food = MakePrefab("Joshua_FoodNode", PrimitiveType.Sphere, new Vector3(1.2f, 1.2f, 1.2f), foodMat);
        food.AddComponent<VillageResourceNode>().type = VillageNodeType.Food;
        GameObject foodPrefab = SavePrefab(food, "Joshua_FoodNode");

        GameObject mine = MakePrefab("Joshua_IronMine", PrimitiveType.Cube, new Vector3(2.5f, 2.5f, 2.5f), mineMat);
        mine.AddComponent<VillageResourceNode>().type = VillageNodeType.IronMine;
        GameObject minePrefab = SavePrefab(mine, "Joshua_IronMine");

        Material wallMat = GetMaterial("Mat_HouseWall", new Color(0.75f, 0.62f, 0.45f));
        Material roofMat = GetMaterial("Mat_HouseRoof", new Color(0.5f, 0.15f, 0.1f));
        GameObject house = new GameObject("Joshua_House");
        house.AddComponent<VillageResourceNode>().type = VillageNodeType.House;
        AddPart(house, PrimitiveType.Cube, "Walls", new Vector3(0f, 1.25f, 0f), Vector3.zero, new Vector3(4f, 2.5f, 4f), wallMat);
        AddPart(house, PrimitiveType.Cube, "RoofLeft", new Vector3(-1.2f, 3.1f, 0f), new Vector3(0f, 0f, 35f), new Vector3(3.2f, 0.3f, 4.6f), roofMat);
        AddPart(house, PrimitiveType.Cube, "RoofRight", new Vector3(1.2f, 3.1f, 0f), new Vector3(0f, 0f, -35f), new Vector3(3.2f, 0.3f, 4.6f), roofMat);
        AddPart(house, PrimitiveType.Cube, "Door", new Vector3(0f, 0.9f, -2.02f), Vector3.zero, new Vector3(1f, 1.8f, 0.1f), roofMat);
        GameObject housePrefab = SavePrefab(house, "Joshua_House");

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
        nest.transform.position = new Vector3(0f, JoshuaEnvironmentUtil.HillTop + 0.27f, JoshuaEnvironmentUtil.HillCenter.y);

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
        Vector3 hillCenter = new Vector3(JoshuaEnvironmentUtil.HillCenter.x, 0f, JoshuaEnvironmentUtil.HillCenter.y);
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
        Place(dragonPrefab, new Vector3(5f, JoshuaEnvironmentUtil.HillTop + 1.6f, JoshuaEnvironmentUtil.HillCenter.y + 4f), dragonRoot);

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
            if (cam.GetComponent<JoshuaFreeCamera>() == null) cam.gameObject.AddComponent<JoshuaFreeCamera>();
            cam.transform.position = new Vector3(0f, 42f, -78f);
            cam.transform.rotation = Quaternion.Euler(20f, 0f, 0f);
            cam.farClipPlane = 600f;
        }

        EditorSceneManager.SaveScene(scene, J + "Scenes/Joshua_VillageEvolution.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("Village scene built");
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
