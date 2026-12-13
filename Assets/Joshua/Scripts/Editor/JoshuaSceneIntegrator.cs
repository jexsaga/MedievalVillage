using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class JoshuaSceneIntegrator
{
    const string P = "Assets/Joshua/Prefabs/";

    [MenuItem("Joshua/Integrate Into Current Scene")]
    public static void Integrate()
    {
        GameObject nestPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(P + "DragonNest.prefab");
        GameObject dragonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(P + "Joshua_Dragon.prefab");
        GameObject villagerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(P + "Joshua_Villager.prefab");
        GameObject foodPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(P + "Joshua_FoodNode.prefab");
        GameObject minePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(P + "Joshua_IronMine.prefab");
        if (nestPrefab == null || dragonPrefab == null || villagerPrefab == null || foodPrefab == null || minePrefab == null)
        {
            Debug.LogError("Joshua prefabs are missing");
            return;
        }

        Transform nest = EnsureNest(nestPrefab);
        int dragons = EnsureDragon(dragonPrefab, nest);
        int houses = TagHouses();
        bool simCreated = EnsureSim(villagerPrefab, dragonPrefab, foodPrefab, minePrefab);
        bool inputCreated = EnsureDeformerInput();

        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("Joshua integration done: nest at " + nest.position + ", dragons " + dragons + ", houses tagged " + houses + ", sim " + (simCreated ? "created" : "found") + ", deformer input " + (inputCreated ? "added" : "found"));
    }

    static Transform EnsureNest(GameObject nestPrefab)
    {
        VillageResourceNode[] nodes = Object.FindObjectsByType<VillageResourceNode>(FindObjectsSortMode.None);
        for (int i = 0; i < nodes.Length; i++)
            if (nodes[i].type == VillageNodeType.DragonNest) return nodes[i].transform;

        GameObject existing = null;
        GameObject[] roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
            if (roots[i].name.StartsWith("DragonNest")) existing = roots[i];

        if (existing == null)
        {
            Terrain terrain = Terrain.activeTerrain;
            Vector3 pos = new Vector3(250f, 0f, 250f);
            if (terrain != null)
            {
                Vector3 size = terrain.terrainData.size;
                pos = terrain.transform.position + new Vector3(size.x * 0.5f, 0f, size.z * 0.5f);
                pos.y = terrain.SampleHeight(pos) + terrain.transform.position.y;
            }
            existing = (GameObject)PrefabUtility.InstantiatePrefab(nestPrefab);
            existing.transform.position = pos;
            Undo.RegisterCreatedObjectUndo(existing, "Place DragonNest");
        }

        VillageResourceNode node = existing.GetComponent<VillageResourceNode>();
        if (node == null) node = Undo.AddComponent<VillageResourceNode>(existing);
        node.type = VillageNodeType.DragonNest;
        return existing.transform;
    }

    static int EnsureDragon(GameObject dragonPrefab, Transform nest)
    {
        if (Object.FindFirstObjectByType<VillageDragonAgent>() != null) return 1;

        GameObject found = null;
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            string n = all[i].name;
            if (!n.Contains("Dragon") || n.Contains("DragonNest") || n.Contains("DragonEgg") || n.StartsWith("Joshua")) continue;
            if (all[i].GetComponent<Renderer>() == null && all[i].GetComponentInChildren<Renderer>() == null) continue;
            found = all[i].gameObject;
            break;
        }

        if (found != null)
        {
            VillageDragonAgent agent = Undo.AddComponent<VillageDragonAgent>(found);
            Renderer[] rs = found.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            agent.groundOffset = Mathf.Max(0f, found.transform.position.y - b.min.y);
            return 1;
        }

        GameObject d = (GameObject)PrefabUtility.InstantiatePrefab(dragonPrefab);
        Vector3 p = nest.position + new Vector3(9f, 0f, 8f);
        p.y = VillageEvolutionManager.GroundHeight(p) + 1.6f;
        d.transform.position = p;
        Undo.RegisterCreatedObjectUndo(d, "Place Dragon");
        return 1;
    }

    static int TagHouses()
    {
        int count = 0;
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            string n = t.name;
            if (!(n.Contains("House") || n.Contains("Hut") || n.Contains("Cottage"))) continue;
            if (t.GetComponentInParent<VillageResourceNode>() != null) continue;
            if (t.GetComponentInChildren<Renderer>() == null) continue;
            if (t.parent != null && IsHouseName(t.parent.name)) continue;

            Renderer[] rs = t.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds;
            for (int r = 1; r < rs.Length; r++) b.Encapsulate(rs[r].bounds);
            float half = Mathf.Max(b.extents.x, b.extents.z);

            VillageResourceNode node = Undo.AddComponent<VillageResourceNode>(t.gameObject);
            node.type = VillageNodeType.House;
            node.houseClearance = half + 0.3f;
            node.shelterRadius = half + 1f;
            count++;
        }
        return count;
    }

    static bool IsHouseName(string n)
    {
        return n.Contains("House") || n.Contains("Hut") || n.Contains("Cottage");
    }

    static bool EnsureSim(GameObject villager, GameObject dragon, GameObject food, GameObject mine)
    {
        VillageEvolutionManager manager = Object.FindFirstObjectByType<VillageEvolutionManager>();
        bool created = manager == null;
        if (created)
        {
            GameObject go = new GameObject("VillageSim");
            manager = Undo.AddComponent<VillageEvolutionManager>(go);
            Undo.RegisterCreatedObjectUndo(go, "Create VillageSim");
        }
        if (manager.villagerPrefab == null) manager.villagerPrefab = villager;
        if (manager.dragonPrefab == null) manager.dragonPrefab = dragon;
        if (manager.foodPrefab == null) manager.foodPrefab = food;
        if (manager.minePrefab == null) manager.minePrefab = mine;
        EditorUtility.SetDirty(manager);
        return created;
    }

    static bool EnsureDeformerInput()
    {
        if (Object.FindFirstObjectByType<JoshuaMeshDeformerInput>() != null) return false;
        GameObject go = new GameObject("JoshuaDeformerInput");
        Undo.AddComponent<JoshuaMeshDeformerInput>(go);
        Undo.RegisterCreatedObjectUndo(go, "Create deformer input");
        return true;
    }
}
