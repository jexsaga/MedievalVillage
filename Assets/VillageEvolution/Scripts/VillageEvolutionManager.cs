using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

public class VillageEvolutionManager : MonoBehaviour
{
    public int popSize = 40;
    public float generationTime = 45f;
    public float eliteFraction = 0.1f;
    public int tournamentSize = 3;
    public float mutationRate = 0.06f;
    public float mutationStrength = 0.35f;
    public float arenaRadius = 70f;
    public int foodCount = 18;
    public int mineCount = 3;
    [Range(1f, 50f)] public float simSpeed = 1f;

    public bool enableDangerZones = true;
    public bool enableAlarmPropagation = true;
    public bool enableDragonCoEvolution = true;
    public int randomSeed = 42;
    public bool autoIncrementSeedOnReset = true;
    public int maxGenerations;
    public int holdAtGeneration;
    public float holdAtTime = 35f;
    public bool held;

    public GameObject villagerPrefab;
    public GameObject dragonPrefab;
    public GameObject foodPrefab;
    public GameObject minePrefab;


    public List<BoxCollider> foodAreas = new List<BoxCollider>();
    public List<MeshCollider> villagerSpawnAreas = new List<MeshCollider>();

    public float survivalWeight = 1f;
    public float foodWeight = 25f;
    public float turnWeight = 1f;
    public float ironWeight = 80f;
    public float coopWeight = 5f;
    public float damageWeight = 2.5f;
    public float defeatWeight = 300f;
    public float survivedAttackWeight = 20f;
    public float alertWeight = 5f;
    public float survivorBonus = 60f;
    public float hardFoodBonus = 30f;
    public float easyFoodBonus = 15f;

    public float hardFoodEnergy = 60f;
    public float easyFoodEnergy = 25f;

    public int alarms;
    public int coopHits;
    public int eaten;
    public int dragonDefeats;

    public static bool overHud;

    private List<VillageGenome> population = new List<VillageGenome>();
    private List<VillageGenome> results = new List<VillageGenome>();
    private List<string> milestones = new List<string>();
    private HashSet<string> milestoneKeys = new HashSet<string>();
    private List<VillageResourceNode> foods = new List<VillageResourceNode>();
    public Vector3 arenaCenter = Vector3.zero;
    public float nestClearRadius = 26f;
    private Vector3 center;
    private Vector3 nestPos;
    private int generation;
    private float genTimer;
    private float bestLast;
    private float avgLast;
    private float bestEver;
    private List<float> bestHistory = new List<float>();
    private List<float> avgHistory = new List<float>();
    private int ironEquipped;
    private int survivors;
    private GUIStyle style;
    private GUISkin skin;
    private GUIStyle small;
    private GUIStyle smallRight;
    private GUIStyle smallCenter;
    private Texture2D dotTexture;
    private Texture2D gripTexture;
    private Texture2D chartTexture;
    private int chartCount = -1;
    private float chartMax;
    private int chartW;
    private int chartH;
    private Rect hudRect;
    private Rect graphRect;
    private bool hudOpen = true;
    private bool graphOpen = true;
    private float lineWidth = 400f;
    private int[] roleCounts = new int[4];
    private Vector2 hudScroll;
    private string runId = "";
    private string studyTag = "";
    private bool finished;

    public string Condition
    {
        get
        {
            bool d = enableDangerZones;
            bool a = enableAlarmPropagation;
            bool c = enableDragonCoEvolution;
            if (d && a && c) return "Full";
            if (!d && a && c) return "NoDangerZones";
            if (d && !a && c) return "NoAlarms";
            if (d && a && !c) return "StaticDragon";
            if (!d && !a && c) return "NoSocialCues";
            return "Custom";
        }
    }

    void ApplyBatchJob()
    {
        if (PlayerPrefs.GetInt("Ablation.Active", 0) != 1) return;
        string condition = PlayerPrefs.GetString("Ablation.Condition", "Full");
        randomSeed = PlayerPrefs.GetInt("Ablation.Seed", randomSeed);
        maxGenerations = PlayerPrefs.GetInt("Ablation.Generations", 0);
        simSpeed = PlayerPrefs.GetFloat("Ablation.Speed", 50f);
        studyTag = PlayerPrefs.GetString("Ablation.Tag", "");
        enableDangerZones = condition != "NoDangerZones" && condition != "NoSocialCues";
        enableAlarmPropagation = condition != "NoAlarms" && condition != "NoSocialCues";
        enableDragonCoEvolution = condition != "StaticDragon";
        autoIncrementSeedOnReset = false;
    }

    void BeginRun()
    {
        Random.InitState(randomSeed);
        string stamp = System.DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        runId = (studyTag.Length > 0 ? studyTag : stamp) + "_" + Condition + "_s" + randomSeed;
        EnsureCsv();
    }

    void Start()
    {
        ApplyBatchJob();
        BeginRun();
        SetupWorld();
        for (int i = 0; i < popSize; i++)
            population.Add(VillageGenome.CreateRandom());
        StartGeneration();
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    public static float GroundHeight(Vector3 p)
    {
        Terrain t = Terrain.activeTerrain;
        return t != null ? t.SampleHeight(p) + t.transform.position.y : 0f;
    }

    public Vector3 ClampToArena(Vector3 p)
    {
        Vector3 d = p - center;
        d.y = 0f;
        if (d.magnitude > arenaRadius)
        {
            Vector3 c = center + d.normalized * arenaRadius;
            p.x = c.x;
            p.z = c.z;
        }
        return p;
    }

    GameObject MakePrimitive(PrimitiveType type, string objName, Vector3 pos, Vector3 scale, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = objName;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(transform, false);
        go.transform.localScale = scale;
        go.transform.position = Grounded(pos, type, scale);
        go.GetComponent<Renderer>().material.color = color;
        return go;
    }

    GameObject Spawn(GameObject prefab, PrimitiveType type, string objName, Vector3 pos, Vector3 scale, Color color)
    {
        if (prefab == null)
            return MakePrimitive(type, objName, pos, scale, color);
        GameObject go = Instantiate(prefab, transform);
        go.name = objName;
        go.transform.position = Grounded(pos, type, go.transform.localScale);
        return go;
    }

    static Vector3 Grounded(Vector3 pos, PrimitiveType type, Vector3 scale)
    {
        pos.y = GroundHeight(pos) + scale.y * (type == PrimitiveType.Capsule ? 1f : 0.5f);
        return pos;
    }

    Vector3 RandomInArena(float minFraction, float maxFraction)
    {
        Vector3 p = center;
        for (int i = 0; i < 16; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            float r = Random.Range(minFraction, maxFraction) * arenaRadius;
            p = center + new Vector3(dir.x, 0f, dir.y) * r;
            Vector3 d = p - nestPos;
            d.y = 0f;
            if (d.magnitude >= nestClearRadius) break;
        }
        return p;
    }

    Vector3 RandomInFoodArea()
    {
        List<BoxCollider> validAreas = new List<BoxCollider>();

        for (int i = 0; i < foodAreas.Count; i++)
        {
            if (foodAreas[i] != null)
                validAreas.Add(foodAreas[i]);
        }

        if (validAreas.Count == 0)
        {
            Debug.LogWarning("No food areas assigned. Falling back to the arena.");
            return RandomInArena(0.15f, 0.95f);
        }

        BoxCollider area = validAreas[Random.Range(0, validAreas.Count)];

        Vector3 localPosition = area.center + new Vector3(
            Random.Range(-area.size.x * 0.5f, area.size.x * 0.5f),
            0f,
            Random.Range(-area.size.z * 0.5f, area.size.z * 0.5f));

        return area.transform.TransformPoint(localPosition);
    }


    Vector3 RandomInVillagerSpawnArea()
    {
        List<MeshCollider> validAreas = new List<MeshCollider>();

        foreach (MeshCollider area in villagerSpawnAreas)
        {
            if (area != null && area.enabled)
                validAreas.Add(area);
        }

        if (validAreas.Count == 0)
        {
            Debug.LogError("No valid villager spawn areas assigned!");
            return center;
        }
        MeshCollider house = validAreas[Random.Range(0, validAreas.Count)];

        Vector3 spawnPosition = house.bounds.center;
        spawnPosition.y = GroundHeight(spawnPosition);

        return spawnPosition;
    }


    public float FoodReward(VillageResourceNode food)
    {
        for (int i = 0; i < foodAreas.Count; i++)
        {
            BoxCollider area = foodAreas[i];

            if (area == null) continue;
            if (!area.bounds.Contains(food.transform.position)) continue;

            if (i < 2)
                return foodWeight + hardFoodBonus;
            return foodWeight + easyFoodBonus;
        }

        return foodWeight;
    }
    public float FoodEnergyGain(VillageResourceNode food)
    {
        for (int i = 0; i < foodAreas.Count; i++)
        {
            BoxCollider area = foodAreas[i];

            if (area == null) continue;
            if (!area.bounds.Contains(food.transform.position)) continue;

            if (i < 2)
                return hardFoodEnergy;

            return easyFoodEnergy;
        }

        return easyFoodEnergy;
    }

    T AddOrGet<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    void SetupWorld()
    {
        VillageResourceNode nest = null;
        int mines = 0;
        foods.Clear();
        for (int i = 0; i < VillageResourceNode.All.Count; i++)
        {
            VillageResourceNode n = VillageResourceNode.All[i];
            if (n.type == VillageNodeType.DragonNest && nest == null) nest = n;
            else if (n.type == VillageNodeType.Food) foods.Add(n);
            else if (n.type == VillageNodeType.IronMine) mines++;
        }

        if (nest == null)
        {
            GameObject nestGo = MakePrimitive(PrimitiveType.Cylinder, "DragonNest", new Vector3(250f, 0f, 250f), new Vector3(6f, 0.3f, 6f), new Color(0.2f, 0.12f, 0.1f));
            nest = nestGo.AddComponent<VillageResourceNode>();
            nest.type = VillageNodeType.DragonNest;
        }
        nestPos = nest.transform.position;
        center = arenaCenter;

        if (mines == 0)
        {
            for (int i = 0; i < mineCount; i++)
            {
                float angle = (i / (float)mineCount + Random.Range(-0.05f, 0.05f)) * Mathf.PI * 2f;
                Vector3 p = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Random.Range(0.45f, 0.8f) * arenaRadius;
                GameObject mine = Spawn(minePrefab, PrimitiveType.Cube, "IronMine", p, new Vector3(2.5f, 2.5f, 2.5f), new Color(0.25f, 0.25f, 0.3f));
                AddOrGet<VillageResourceNode>(mine).type = VillageNodeType.IronMine;
            }
        }

        if (foods.Count == 0)
        {
            for (int i = 0; i < foodCount; i++)
            {
                GameObject food = Spawn(foodPrefab, PrimitiveType.Sphere, "Food", RandomInFoodArea(), new Vector3(1.2f, 1.2f, 1.2f), new Color(0.2f, 0.8f, 0.25f));
                VillageResourceNode node = AddOrGet<VillageResourceNode>(food);
                node.type = VillageNodeType.Food;
                foods.Add(node);
            }
        }

        if (VillageDragonAgent.All.Count == 0)
        {
            GameObject dragonGo = Spawn(dragonPrefab, PrimitiveType.Capsule, "Dragon", nestPos + new Vector3(4f, 0f, 4f), new Vector3(3f, 2.2f, 3f), new Color(0.45f, 0.05f, 0.05f));
            AddOrGet<VillageDragonAgent>(dragonGo);
        }

        List<VillageDragonAgent> dragons = new List<VillageDragonAgent>(VillageDragonAgent.All);
        for (int i = 0; i < dragons.Count; i++)
            dragons[i].Setup(this);
    }

    void StartGeneration()
    {
        generation++;
        genTimer = 0f;
        alarms = 0;
        coopHits = 0;
        eaten = 0;
        dragonDefeats = 0;
        System.Array.Clear(roleCounts, 0, roleCounts.Length);
        VillageDangerMarker.ClearAll();
        ironEquipped = 0;
        survivors = 0;
        results.Clear();

        for (int i = 0; i < foods.Count; i++)
            foods[i].ResetNode();
        for (int i = 0; i < VillageDragonAgent.All.Count; i++)
            VillageDragonAgent.All[i].ResetDragon();

        for (int i = 0; i < population.Count; i++)
        {
            GameObject go = Spawn(villagerPrefab, PrimitiveType.Capsule, "Villager", RandomInVillagerSpawnArea(), new Vector3(0.7f, 0.9f, 0.7f), new Color(0.25f, 0.55f, 1f));
            go.transform.Rotate(0f, Random.value * 360f, 0f);
            AddOrGet<VillageVillagerAgent>(go).Setup(population[i].Clone(), this);
        }
    }

    void Update()
    {
        if (finished) return;
        if (held)
        {
            Time.timeScale = 0f;
            return;
        }
        Time.timeScale = simSpeed;
        if (!enableDangerZones && VillageDangerMarker.All.Count > 0) VillageDangerMarker.ClearAll();
        if (style != null)
        {
            Vector2 m = Input.mousePosition;
            m.y = Screen.height - m.y;
            overHud = Shown(hudRect, hudOpen).Contains(m) || Shown(graphRect, graphOpen).Contains(m);
        }
        Time.maximumDeltaTime = 0.25f;
        genTimer += Time.deltaTime;
        if (holdAtGeneration > 0 && generation == holdAtGeneration && genTimer >= holdAtTime) held = true;
        if (genTimer >= generationTime || VillageVillagerAgent.All.Count == 0)
            EndGeneration();
    }

    public float Fitness(VillageVillagerAgent v)
    {
        print("turn: -" + v.turnAmount * turnWeight);
        print(v.foodEaten * foodWeight);
        return v.age * survivalWeight
            + v.foodEaten * foodWeight
            + v.ironCollected * ironWeight
            + v.coopDamage * coopWeight
            + v.damageDealt * damageWeight
            + v.attacksSurvived * survivedAttackWeight
            + v.alertsHelped * alertWeight
            + v.dragonDefeats * defeatWeight
            + (v.survived ? survivorBonus : 0f)
            - v.turnAmount * turnWeight;
    }

    public void Report(VillageVillagerAgent v)
    {
        v.genome.fitness = Fitness(v);
        results.Add(v.genome);
        roleCounts[(int)v.Role()]++;
        if (v.ironCollected > 0) ironEquipped++;
        if (v.survived) survivors++;
    }

    public void Milestone(string text)
    {
        if (milestoneKeys.Add(text))
            milestones.Add("Gen " + generation + ": " + text);
    }

    void ResetToGenOne()
    {
        List<VillageVillagerAgent> current = new List<VillageVillagerAgent>(VillageVillagerAgent.All);
        for (int i = 0; i < current.Count; i++)
        {
            current[i].alive = false;
            Destroy(current[i].gameObject);
        }
        VillageVillagerAgent.All.Clear();
        generation = 0;
        bestLast = 0f;
        avgLast = 0f;
        bestEver = 0f;
        milestones.Clear();
        milestoneKeys.Clear();
        bestHistory.Clear();
        avgHistory.Clear();
        for (int i = 0; i < VillageDragonAgent.All.Count; i++)
            VillageDragonAgent.All[i].ResetPolicy();
        VillageDangerMarker.ClearAll();
        if (autoIncrementSeedOnReset) randomSeed++;
        BeginRun();
        population.Clear();
        for (int i = 0; i < popSize; i++)
            population.Add(VillageGenome.CreateRandom());
        StartGeneration();
    }

    string CsvPath()
    {
        return Application.dataPath + "/VillageEvolution/Data/evolution_metrics.csv";
    }

    const string CsvHeader = "RunID,Seed,Condition,Generation,BestFitness,AvgFitness,AliveCount,ArmedPct,ForagerPct,SentinelPct,SlayerPct,Alarms,VillagersEaten,CoopHits,DragonDefeats,ActiveDangerZones,DragonTactic,DragonDistW,DragonIsolW,DragonAvoidArmedW,DragonAmbushW";

    void EnsureCsv()
    {
        if (!Application.isEditor) return;
        try
        {
            string path = CsvPath();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (!File.Exists(path))
            {
                File.WriteAllText(path, CsvHeader + "\n");
                return;
            }
            string first = "";
            using (StreamReader reader = new StreamReader(path))
                first = reader.ReadLine() ?? "";
            if (first.Trim() == CsvHeader) return;
            string backup = Application.dataPath + "/VillageEvolution/Data/evolution_metrics_backup_" + System.DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".csv";
            File.Copy(path, backup);
            File.WriteAllText(path, CsvHeader + "\n");
        }
        catch (System.Exception)
        {
        }
    }

    void WriteCsvRow()
    {
        if (!Application.isEditor) return;
        if (!File.Exists(CsvPath())) EnsureCsv();
        float n = Mathf.Max(1, results.Count);
        VillageDragonAgent d = VillageDragonAgent.All.Count > 0 ? VillageDragonAgent.All[0] : null;
        string row = string.Format(CultureInfo.InvariantCulture,
            "{0},{1},{2},{3},{4:F2},{5:F2},{6},{7:F1},{8:F1},{9:F1},{10:F1},{11},{12},{13},{14},{15},{16},{17:F3},{18:F3},{19:F3},{20:F3}\n",
            runId, randomSeed, Condition, generation, bestLast, avgLast, survivors,
            ironEquipped * 100f / n,
            roleCounts[(int)VillageRole.Forager] * 100f / n,
            roleCounts[(int)VillageRole.Sentinel] * 100f / n,
            roleCounts[(int)VillageRole.Slayer] * 100f / n,
            alarms, eaten, coopHits, dragonDefeats, VillageDangerMarker.All.Count,
            d != null ? d.Tactic : "None",
            d != null ? d.policy[0] : 0f,
            d != null ? d.policy[1] : 0f,
            d != null ? d.policy[2] : 0f,
            d != null ? d.policy[3] : 0f);
        try
        {
            File.AppendAllText(CsvPath(), row);
        }
        catch (System.Exception)
        {
        }
    }

    void FinishBatch()
    {
        finished = true;
        PlayerPrefs.SetInt("Ablation.RunDone", 1);
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    void EndGeneration()
    {
        List<VillageVillagerAgent> remaining = new List<VillageVillagerAgent>(VillageVillagerAgent.All);
        for (int i = 0; i < remaining.Count; i++)
            remaining[i].Finish(true);

        if (ironEquipped >= popSize / 2) Milestone("Half the village armed itself with iron");
        if (survivors >= popSize / 2) Milestone("Half the village survived a whole generation");

        Evolve();
        WriteCsvRow();
        if (maxGenerations > 0 && generation >= maxGenerations)
        {
            FinishBatch();
            return;
        }
        if (enableDragonCoEvolution)
        {
            for (int i = 0; i < VillageDragonAgent.All.Count; i++)
                VillageDragonAgent.All[i].EvolvePolicy();
        }
        StartGeneration();
    }

    void Evolve()
    {
        results.Sort((a, b) => b.fitness.CompareTo(a.fitness));
        float sum = 0f;
        for (int i = 0; i < results.Count; i++)
            sum += results[i].fitness;
        bestLast = results[0].fitness;
        avgLast = sum / results.Count;
        bestEver = Mathf.Max(bestEver, bestLast);
        bestHistory.Add(bestLast);
        avgHistory.Add(avgLast);

        List<VillageGenome> next = new List<VillageGenome>();
        int elites = Mathf.Max(1, Mathf.RoundToInt(popSize * eliteFraction));
        for (int i = 0; i < elites && i < results.Count; i++)
            next.Add(results[i].Clone());

        while (next.Count < popSize)
        {
            VillageGenome child = VillageGenome.Crossover(Tournament(), Tournament());
            child.Mutate(mutationRate, mutationStrength);
            next.Add(child);
        }
        population = next;
    }

    VillageGenome Tournament()
    {
        VillageGenome best = results[Random.Range(0, results.Count)];
        for (int i = 1; i < tournamentSize; i++)
        {
            VillageGenome other = results[Random.Range(0, results.Count)];
            if (other.fitness > best.fitness) best = other;
        }
        return best;
    }

    static Texture2D Solid(Color c)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    static void Flat(GUIStyle s, Color normal, Color hover)
    {
        Texture2D n = Solid(normal);
        Texture2D h = Solid(hover);
        s.normal.background = n;
        s.onNormal.background = n;
        s.focused.background = n;
        s.onFocused.background = n;
        s.hover.background = h;
        s.onHover.background = h;
        s.active.background = h;
        s.onActive.background = h;
        s.border = new RectOffset(0, 0, 0, 0);
    }

    static Texture2D CheckTexture(bool on)
    {
        int n = 14;
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Point;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                bool edge = x == 1 || y == 1 || x == n - 2 || y == n - 2;
                bool inside = x > 1 && y > 1 && x < n - 2 && y < n - 2;
                bool inner = x > 3 && y > 3 && x < n - 4 && y < n - 4;
                float a = 0f;
                if (edge && x >= 1 && y >= 1 && x <= n - 2 && y <= n - 2) a = 0.8f;
                else if (inside) a = 0.15f;
                if (on && inner) a = 1f;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        t.Apply();
        return t;
    }

    void BuildSkin()
    {
        skin = Instantiate(GUI.skin);
        Color panel = new Color(0.28f, 0.3f, 0.32f, 0.42f);
        Color track = new Color(0.32f, 0.34f, 0.36f, 0.35f);
        Color thumb = new Color(0.55f, 0.57f, 0.6f, 0.65f);
        Color thumbHover = new Color(0.7f, 0.72f, 0.75f, 0.8f);

        Flat(skin.window, panel, panel);
        skin.window.alignment = TextAnchor.UpperCenter;
        skin.window.fontStyle = FontStyle.Bold;
        Color titleColor = new Color(0.94f, 0.95f, 0.96f, 1f);
        skin.window.normal.textColor = titleColor;
        skin.window.onNormal.textColor = titleColor;
        skin.window.hover.textColor = titleColor;
        skin.window.onHover.textColor = titleColor;
        skin.window.active.textColor = titleColor;
        skin.window.onActive.textColor = titleColor;
        skin.window.focused.textColor = titleColor;
        skin.window.onFocused.textColor = titleColor;
        skin.window.padding = new RectOffset(0, 0, 0, 0);
        skin.window.contentOffset = new Vector2(0f, 4f);

        Flat(skin.button, thumb, thumbHover);
        skin.button.normal.textColor = Color.white;
        skin.button.hover.textColor = Color.white;
        skin.button.active.textColor = Color.white;
        skin.button.alignment = TextAnchor.MiddleCenter;
        skin.button.margin = new RectOffset(0, 0, 0, 0);

        Flat(skin.verticalScrollbar, track, track);
        skin.verticalScrollbar.fixedWidth = 8f;
        skin.verticalScrollbar.margin = new RectOffset(0, 0, 0, 0);
        skin.verticalScrollbar.padding = new RectOffset(0, 0, 0, 0);
        skin.verticalScrollbar.overflow = new RectOffset(0, 0, 0, 0);
        Flat(skin.verticalScrollbarThumb, thumb, thumbHover);
        skin.verticalScrollbarThumb.fixedWidth = 8f;
        skin.verticalScrollbarThumb.margin = new RectOffset(0, 0, 0, 0);
        skin.verticalScrollbarThumb.padding = new RectOffset(0, 0, 0, 0);
        skin.verticalScrollbarThumb.overflow = new RectOffset(0, 0, 0, 0);
        skin.verticalScrollbarUpButton = GUIStyle.none;
        skin.verticalScrollbarDownButton = GUIStyle.none;

        Texture2D clear = Solid(Color.clear);
        skin.horizontalSlider.normal.background = clear;
        skin.horizontalSlider.hover.background = clear;
        skin.horizontalSlider.active.background = clear;
        skin.horizontalSlider.focused.background = clear;
        skin.horizontalSlider.onNormal.background = clear;
        skin.horizontalSlider.onHover.background = clear;
        skin.horizontalSlider.onActive.background = clear;
        skin.horizontalSlider.onFocused.background = clear;
        skin.horizontalSlider.border = new RectOffset(0, 0, 0, 0);
        skin.horizontalSlider.margin = new RectOffset(0, 0, 0, 0);
        skin.horizontalSlider.padding = new RectOffset(0, 0, 0, 0);
        skin.horizontalSlider.fixedHeight = 0f;
        skin.toggle.normal.background = CheckTexture(false);
        skin.toggle.hover.background = CheckTexture(false);
        skin.toggle.active.background = CheckTexture(false);
        skin.toggle.onNormal.background = CheckTexture(true);
        skin.toggle.onHover.background = CheckTexture(true);
        skin.toggle.onActive.background = CheckTexture(true);
        skin.toggle.border = new RectOffset(14, 0, 0, 0);
        skin.toggle.padding = new RectOffset(18, 0, 3, 0);
        skin.toggle.fontSize = 12;
        skin.toggle.normal.textColor = Color.white;
        skin.toggle.onNormal.textColor = Color.white;
        skin.toggle.hover.textColor = Color.white;
        skin.toggle.onHover.textColor = Color.white;
        Flat(skin.horizontalSliderThumb, thumb, thumbHover);
        skin.horizontalSliderThumb.fixedWidth = 8f;
        skin.horizontalSliderThumb.fixedHeight = 0f;
        skin.horizontalSliderThumb.margin = new RectOffset(0, 0, 0, 0);
        skin.horizontalSliderThumb.padding = new RectOffset(0, 0, 0, 0);
        skin.horizontalSliderThumb.overflow = new RectOffset(0, 0, 0, 0);
        skin.horizontalSliderThumb.alignment = TextAnchor.MiddleCenter;
    }

    void EnsureGui()
    {
        if (skin == null) BuildSkin();
        GUI.skin = skin;
        if (style != null) return;
        style = new GUIStyle(GUI.skin.label);
        style.fontSize = 14;
        style.normal.textColor = Color.white;
        small = new GUIStyle(style);
        small.fontSize = 12;
        smallRight = new GUIStyle(small);
        smallRight.alignment = TextAnchor.UpperRight;
        smallCenter = new GUIStyle(small);
        smallCenter.alignment = TextAnchor.UpperCenter;
        dotTexture = MakeShape(true);
        gripTexture = MakeShape(false);
        hudRect = new Rect(12f, 12f, 390f, 260f);
        graphRect = new Rect(12f, 282f, 390f, 270f);
    }

    static Texture2D MakeShape(bool circle)
    {
        int n = 32;
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float a;
                if (circle)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f));
                    a = Mathf.Clamp01(n * 0.5f - d);
                }
                else
                {
                    a = x + y >= n - 1 ? 1f : 0f;
                }
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        t.Apply();
        return t;
    }

    void ClampRect(ref Rect r)
    {
        r.width = Mathf.Min(r.width, Screen.width);
        r.x = Mathf.Clamp(r.x, 0f, Mathf.Max(0f, Screen.width - 80f));
        r.y = Mathf.Clamp(r.y, 0f, Mathf.Max(0f, Screen.height - 24f));
    }

    Rect Shown(Rect r, bool open)
    {
        if (!open) r.height = 24f;
        return r;
    }

    void OnGUI()
    {
        EnsureGui();
        ClampRect(ref hudRect);
        ClampRect(ref graphRect);

        Rect h = GUI.Window(9101, Shown(hudRect, hudOpen), DrawHud, "Village Evolution");
        hudRect.x = h.x;
        hudRect.y = h.y;
        Rect g = GUI.Window(9102, Shown(graphRect, graphOpen), DrawTelemetry, "Evolution Metrics");
        graphRect.x = g.x;
        graphRect.y = g.y;
    }

    void ResizeGrip(ref Rect r, Vector2 min)
    {
        Rect grip = new Rect(r.width - 18f, r.height - 18f, 14f, 14f);
        GUI.color = new Color(1f, 1f, 1f, 0.6f);
        GUI.DrawTexture(grip, gripTexture);
        GUI.color = Color.white;
        int id = GUIUtility.GetControlID(FocusType.Passive);
        Event e = Event.current;
        switch (e.GetTypeForControl(id))
        {
            case EventType.MouseDown:
                if (grip.Contains(e.mousePosition))
                {
                    GUIUtility.hotControl = id;
                    e.Use();
                }
                break;
            case EventType.MouseDrag:
                if (GUIUtility.hotControl == id)
                {
                    r.width = Mathf.Clamp(e.mousePosition.x + 6f, min.x, Screen.width);
                    r.height = Mathf.Clamp(e.mousePosition.y + 6f, min.y, Screen.height);
                    e.Use();
                }
                break;
            case EventType.MouseUp:
                if (GUIUtility.hotControl == id)
                {
                    GUIUtility.hotControl = 0;
                    e.Use();
                }
                break;
        }
    }

    void Line(ref float y, string text)
    {
        GUI.Label(new Rect(10, y, lineWidth, 22), text, style);
        y += 20f;
    }

    void Fill(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void Dot(float x, float y, float size, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y, size, size), dotTexture);
        GUI.color = Color.white;
    }

    void DrawHud(int id)
    {
        float w = hudRect.width;
        lineWidth = w - 20f;
        if (GUI.Button(new Rect(w - 28f, 3f, 22f, 18f), hudOpen ? "-" : "+")) hudOpen = !hudOpen;
        if (!hudOpen)
        {
            GUI.DragWindow(new Rect(0f, 0f, w - 32f, 24f));
            return;
        }

        int armed = 0;
        for (int i = 0; i < VillageVillagerAgent.All.Count; i++)
            if (VillageVillagerAgent.All[i].hasIron) armed++;

        int shown = Mathf.Min(milestones.Count, 12);
        float contentHeight = 4f + 140f + 48f + 40f * VillageDragonAgent.All.Count + 20f * shown + 26f;
        float viewWidth = w - 8f;
        float innerWidth = viewWidth - 12f;
        lineWidth = innerWidth - 12f;

        hudScroll = GUI.BeginScrollView(new Rect(4f, 24f, viewWidth, hudRect.height - 46f), hudScroll, new Rect(0f, 0f, innerWidth, contentHeight), GUIStyle.none, GUI.skin.verticalScrollbar);
        float y = 4f;
        Line(ref y, "Generation " + generation + "   time " + (int)genTimer + "/" + (int)generationTime);
        GUI.Label(new Rect(10, y, 125, 22), "Time scale x" + simSpeed.ToString("F1"), style);
        Rect sliderRect = new Rect(138f, y + 4f, Mathf.Max(40f, innerWidth - 138f - 140f), 14f);
        Fill(new Rect(sliderRect.x, sliderRect.center.y - 1.5f, sliderRect.width, 3f), new Color(0.75f, 0.77f, 0.8f, 0.4f));
        simSpeed = GUI.HorizontalSlider(sliderRect, simSpeed, 1f, 50f);
        if (GUI.Button(new Rect(innerWidth - 134f, y + 1f, 130f, 20f), "Reset Generation"))
            ResetToGenOne();
        y += 24f;
        Line(ref y, "Alive " + VillageVillagerAgent.All.Count + "/" + popSize + "   armed " + armed + "   danger zones " + VillageDangerMarker.All.Count);
        Line(ref y, "Condition " + Condition + "   seed " + randomSeed);
        Line(ref y, "Best fitness " + bestLast.ToString("F0") + "   average " + avgLast.ToString("F0") + "   best ever " + bestEver.ToString("F0"));
        for (int i = 0; i < VillageDragonAgent.All.Count; i++)
        {
            VillageDragonAgent d = VillageDragonAgent.All[i];
            Line(ref y, "Dragon " + (i + 1) + " " + d.state + "   energy " + d.energy.ToString("F0") + "   health " + d.health.ToString("F0") + "   defeated " + d.defeated);
            Line(ref y, "Tactic: " + d.Tactic + "   (kills " + d.kills + ")");
        }
        Line(ref y, "Alarms " + alarms + "   coop hits " + coopHits + "   villagers eaten " + eaten);
        Line(ref y, "Ablation controls:");
        float third = (innerWidth - 10f) / 3f;
        enableDangerZones = GUI.Toggle(new Rect(10, y, third, 22), enableDangerZones, "Danger zones");
        enableAlarmPropagation = GUI.Toggle(new Rect(10 + third, y, third, 22), enableAlarmPropagation, "Peer alarms");
        enableDragonCoEvolution = GUI.Toggle(new Rect(10 + third * 2f, y, third, 22), enableDragonCoEvolution, "Dragon co-evo");
        y += 24f;
        Line(ref y, "Learned behaviours:");
        for (int i = milestones.Count - shown; i < milestones.Count; i++)
            Line(ref y, milestones[i]);
        GUI.Label(new Rect(10, y + 6f, lineWidth, 20), "Camera: F dragon   T top villager   H home", small);
        GUI.EndScrollView();

        ResizeGrip(ref hudRect, new Vector2(300f, 140f));
        GUI.DragWindow(new Rect(0f, 0f, w - 32f, 24f));
    }

    void RoleLegend(float x, float y, float w, VillageRole role, string label, int count, int total)
    {
        Dot(x, y + 2f, 10f, VillageVillagerAgent.RoleColor(role));
        int pct = total > 0 ? Mathf.RoundToInt(count * 100f / total) : 0;
        GUI.Label(new Rect(x + 13f, y, w - 13f, 18f), label + " " + pct + "%", small);
    }

    void DrawTelemetry(int id)
    {
        float w = graphRect.width;
        float h = graphRect.height;
        if (GUI.Button(new Rect(w - 28f, 3f, 22f, 18f), graphOpen ? "-" : "+")) graphOpen = !graphOpen;
        if (!graphOpen)
        {
            GUI.DragWindow(new Rect(0f, 0f, w - 32f, 24f));
            return;
        }

        Fill(new Rect(8f, 26f, w - 16f, 22f), new Color(1f, 1f, 1f, 0.07f));
        Dot(16f, 32f, 11f, VillageChart.Best);
        GUI.Label(new Rect(31f, 29f, 150f, 20f), "Best Fitness " + bestLast.ToString("F0"), small);
        Dot(w * 0.4f, 32f, 11f, VillageChart.Avg);
        GUI.Label(new Rect(w * 0.4f + 15f, 29f, 150f, 20f), "Avg Fitness " + avgLast.ToString("F0"), small);
        GUI.Label(new Rect(w - 130f, 29f, 112f, 20f), "Gen " + generation, smallRight);

        float roleTop = h - 70f;
        Rect plot = new Rect(54f, 56f, Mathf.Max(60f, w - 54f - 14f), Mathf.Max(40f, roleTop - 56f - 22f));
        float max = 1f;
        for (int i = 0; i < bestHistory.Count; i++)
            max = Mathf.Max(max, Mathf.Max(bestHistory[i], avgHistory[i]));
        max = VillageChart.NiceMax(max);

        int pw = Mathf.RoundToInt(plot.width);
        int ph = Mathf.RoundToInt(plot.height);
        if (chartTexture == null || chartCount != bestHistory.Count || chartMax != max || chartW != pw || chartH != ph)
        {
            chartTexture = VillageChart.Render(chartTexture, bestHistory, avgHistory, pw, ph, max);
            chartCount = bestHistory.Count;
            chartMax = max;
            chartW = pw;
            chartH = ph;
        }
        GUI.DrawTexture(plot, chartTexture, ScaleMode.StretchToFill, true);

        for (int k = 0; k <= 2; k++)
        {
            float ty = plot.yMax - VillageChart.PlotY(k / 2f, ph);
            GUI.Label(new Rect(4f, Mathf.Max(ty - 9f, 50f), 46f, 18f), (max * k / 2f).ToString("F0"), smallRight);
        }
        GUI.Label(new Rect(plot.x, plot.yMax + 3f, 80f, 18f), "Gen 1", small);
        GUI.Label(new Rect(plot.xMax - 80f, plot.yMax + 3f, 80f, 18f), "Gen " + Mathf.Max(1, bestHistory.Count), smallRight);
        if (bestHistory.Count >= 3)
            GUI.Label(new Rect(plot.center.x - 40f, plot.yMax + 3f, 80f, 18f), "Gen " + (1 + bestHistory.Count) / 2, smallCenter);
        if (bestHistory.Count == 0)
            GUI.Label(new Rect(plot.x, plot.center.y - 10f, plot.width, 20f), "waiting for the first generation to finish", smallCenter);

        int[] live = new int[4];
        for (int i = 0; i < VillageVillagerAgent.All.Count; i++)
            live[(int)VillageVillagerAgent.All[i].Role()]++;
        int total = VillageVillagerAgent.All.Count;

        GUI.Label(new Rect(8f, roleTop, w - 16f, 18f), "Role distribution (living villagers)", small);
        Rect bar = new Rect(10f, roleTop + 20f, w - 20f, 12f);
        Fill(bar, new Color(1f, 1f, 1f, 0.08f));
        float bx = bar.x;
        VillageRole[] order = { VillageRole.Forager, VillageRole.Sentinel, VillageRole.Slayer, VillageRole.None };
        for (int i = 0; i < order.Length; i++)
        {
            float sw = total > 0 ? bar.width * live[(int)order[i]] / total : 0f;
            Fill(new Rect(bx, bar.y, sw, bar.height), VillageVillagerAgent.RoleColor(order[i]));
            bx += sw;
        }
        float cell = (w - 20f) / 4f;
        RoleLegend(10f, roleTop + 36f, cell, VillageRole.Forager, "Forager", live[(int)VillageRole.Forager], total);
        RoleLegend(10f + cell, roleTop + 36f, cell, VillageRole.Sentinel, "Sentinel", live[(int)VillageRole.Sentinel], total);
        RoleLegend(10f + cell * 2f, roleTop + 36f, cell, VillageRole.Slayer, "Slayer", live[(int)VillageRole.Slayer], total);
        RoleLegend(10f + cell * 3f, roleTop + 36f, cell, VillageRole.None, "Unassigned", live[(int)VillageRole.None], total);

        ResizeGrip(ref graphRect, new Vector2(360f, 260f));
        GUI.DragWindow(new Rect(0f, 0f, w - 32f, 24f));
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, arenaRadius);
    }
}
