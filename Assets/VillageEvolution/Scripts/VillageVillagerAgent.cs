using System.Collections.Generic;
using UnityEngine;

public enum VillageRole { None, Forager, Sentinel, Slayer }

public class VillageVillagerAgent : MonoBehaviour
{
    public float speed;
    public float eyeSight;
    public float maxEnergy;
    public float energyConsumptionRate;
    public float lifeSpan;
    public bool hasIron;
    public bool isSheltered;
    public float fleeRange = 24f;
    public float enterRadius = 1.15f;
    public bool buffed;
    public float battleBuffTimer;
    public float battleBuffDuration = 12f;

    public float turnRate = 220f;
    public float interactRange = 3f;
    public float attackRange = 3.5f;
    public float coopRadius = 7f;
    public float attackDamage = 6f;
    public float attackCooldown = 0.8f;
    public float alarmRadius = 25f;
    public float alarmCooldown = 3f;
    public float alarmDuration = 6f;

    public float energy;
    public float health = 2f;
    public float age;
    public float alarmLevel;
    public int foodEaten;
    public float foodScore;
    public int ironCollected;
    public int attacksSurvived;
    public int alertsHelped;
    public int dragonDefeats;
    public int alarmsSent;
    public int strikes;
    public int coopStrikes;
    public float dragonSeenTime;
    public float damageDealt;
    public float coopDamage;
    public float lastFightTime = -100f;
    public bool alive;
    public bool survived;
    public VillageGenome genome;
    public float turnAmount;

    public static List<VillageVillagerAgent> All = new List<VillageVillagerAgent>();

    private static Material lineMaterial;
    private static Material markerMaterial;

    private VillageEvolutionManager manager;
    private float[] inputs = new float[VillageGenome.Inputs];
    private float[] outputs = new float[VillageGenome.Outputs];
    private Vector3 alarmDragonPos;
    private bool dragonSeen;
    private VillageDragonAgent dragonTarget;
    private float nextAttack;
    private float nextAlarm;
    private float ringTimer;
    private float beamTimer;
    private bool beamCoop;
    private float hitFlash;
    private Renderer[] bodies;
    private Material[] bodyMats;
    private Animator animator;
    private float groundOffset;
    private float baseMaxEnergy;
    private Vector3 baseScale;
    private float throttleNow;
    private bool shelteredNoted;
    private float turnSmooth;
    private VillageResourceNode shelterHouse;
    private Vector3 entryPoint;
    private float shelterTimer;
    private float shelterCooldown;
    private GameObject sword;
    private LineRenderer ring;
    private LineRenderer beam;
    private GameObject roleMarker;
    private Renderer roleRenderer;
    private MaterialPropertyBlock roleBlock;
    private VillageRole shownRole = VillageRole.None;

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    public void Setup(VillageGenome g, VillageEvolutionManager m)
    {
        genome = g;
        manager = m;
        speed = Mathf.Lerp(2.5f, 5f, g.traits[0]);
        eyeSight = Mathf.Lerp(8f, 30f, g.traits[1]);
        maxEnergy = Mathf.Lerp(60f, 140f, g.traits[2]);
        energyConsumptionRate = Mathf.Lerp(0.6f, 2f, g.traits[3]);
        lifeSpan = Mathf.Lerp(70f, 160f, g.traits[4]);
        baseMaxEnergy = maxEnergy;
        baseScale = transform.localScale;
        energy = maxEnergy;
        alive = true;
        groundOffset = GetComponent<Renderer>() != null ? transform.localScale.y : 0f;
        BuildVisuals();
    }

    void BuildVisuals()
    {
        bodies = GetComponentsInChildren<Renderer>();
        bodyMats = new Material[bodies.Length];
        for (int i = 0; i < bodies.Length; i++)
            bodyMats[i] = bodies[i].material;
        animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false;

        sword = GameObject.CreatePrimitive(PrimitiveType.Cube);
        sword.name = "IronSword";
        Destroy(sword.GetComponent<Collider>());
        sword.transform.SetParent(transform, false);
        sword.transform.localPosition = new Vector3(0.4f, 1f, 0.35f);
        sword.transform.localScale = new Vector3(0.07f, 0.9f, 0.07f);
        sword.GetComponent<Renderer>().material.color = new Color(0.9f, 0.92f, 1f);
        sword.SetActive(false);

        if (lineMaterial == null)
            lineMaterial = new Material(Shader.Find("Sprites/Default"));

        if (markerMaterial == null)
            markerMaterial = new Material(Shader.Find("Sprites/Default"));
        roleMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        roleMarker.name = "RoleMarker";
        Destroy(roleMarker.GetComponent<Collider>());
        roleMarker.transform.SetParent(transform, false);
        roleMarker.transform.localPosition = new Vector3(0f, 2.3f, 0f);
        roleMarker.transform.localScale = Vector3.one * 0.38f;
        roleRenderer = roleMarker.GetComponent<Renderer>();
        roleRenderer.sharedMaterial = markerMaterial;
        roleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        roleRenderer.receiveShadows = false;
        roleBlock = new MaterialPropertyBlock();
        roleMarker.SetActive(false);

        ring = MakeLine("AlarmRing", 36, true);
        beam = MakeLine("AttackBeam", 2, false);
    }

    LineRenderer MakeLine(string lineName, int points, bool loop)
    {
        GameObject go = new GameObject(lineName);
        go.transform.SetParent(transform, false);
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = lineMaterial;
        lr.useWorldSpace = true;
        lr.loop = loop;
        lr.positionCount = points;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.enabled = false;
        return lr;
    }

    void Update()
    {
        if (!alive) return;
        float dt = Time.deltaTime;
        age += dt;
        if (buffed)
        {
            battleBuffTimer -= dt;
            if (battleBuffTimer <= 0f) EndBuff();
        }
        alarmLevel = Mathf.Max(0f, alarmLevel - dt / alarmDuration);

        if (age >= lifeSpan)
        {
            manager.Milestone("A villager lived out its full lifespan");
            Finish(true);
            return;
        }

        Sense();
        if (dragonSeen) dragonSeenTime += dt;
        genome.Evaluate(inputs, outputs);
        Act(dt);

        if (alive && energy <= 0f) Finish(false);
        if (alive && !isSheltered)
        {
            UpdateRole();
            UpdateVisuals(dt);
        }
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    void Fill(int slot, Vector3 target, float range)
    {
        Vector3 d = Flat(target - transform.position);
        float dist = d.magnitude;
        if (dist > range || dist < 0.01f) return;
        Vector3 local = transform.InverseTransformDirection(d / dist);
        inputs[slot] = local.x;
        inputs[slot + 1] = local.z;
        inputs[slot + 2] = 1f - dist / range;
    }

    void Sense()
    {
        System.Array.Clear(inputs, 0, inputs.Length);
        Vector3 pos = transform.position;
        float range = eyeSight * (1f + alarmLevel * 0.5f);

        VillageResourceNode food = VillageResourceNode.Nearest(VillageNodeType.Food, pos, range);
        if (food != null) Fill(0, food.transform.position, range);

        VillageResourceNode mine = VillageResourceNode.Nearest(VillageNodeType.IronMine, pos, range);
        if (mine != null) Fill(3, mine.transform.position, range);

        dragonSeen = false;
        dragonTarget = VillageDragonAgent.Nearest(pos);
        VillageDragonAgent dragon = dragonTarget;
        if (dragon != null)
        {
            float dist = Flat(dragon.transform.position - pos).magnitude;
            dragonSeen = dist <= eyeSight;
            if (dist <= range) Fill(6, dragon.transform.position, range);
            else if (alarmLevel > 0.05f) Fill(6, alarmDragonPos, range + alarmRadius);
        }

        VillageVillagerAgent peer = null;
        float bestSq = range * range;
        for (int i = 0; i < All.Count; i++)
        {
            VillageVillagerAgent other = All[i];
            if (other == this || !other.alive) continue;
            float sq = Flat(other.transform.position - pos).sqrMagnitude;
            if (sq < bestSq)
            {
                bestSq = sq;
                peer = other;
            }
        }
        if (peer != null) Fill(9, peer.transform.position, range);

        VillageDangerMarker danger = manager.enableDangerZones ? VillageDangerMarker.Nearest(pos, range) : null;
        if (danger != null)
        {
            Fill(19, danger.transform.position, range);
            inputs[21] *= danger.Intensity;
        }

        VillageResourceNode house = VillageResourceNode.Nearest(VillageNodeType.House, pos, range);
        if (house != null) Fill(15, house.transform.position, range);

        inputs[18] = isSheltered ? 1f : 0f;

        inputs[12] = energy / maxEnergy;
        inputs[13] = hasIron ? 1f : 0f;
        inputs[14] = alarmLevel;
    }

    bool Fleeing(out Vector3 heading)
    {
        heading = Vector3.zero;
        VillageDragonAgent dragon = dragonTarget;
        if (dragon == null || hasIron || dragon.state == DragonState.Sleep) return false;
        Vector3 away = Flat(transform.position - dragon.transform.position);
        if (away.magnitude > fleeRange) return false;
        heading = away.normalized;
        if (shelterHouse == null && Time.time >= shelterCooldown)
            shelterHouse = VillageResourceNode.Nearest(VillageNodeType.House, transform.position, fleeRange);
        if (shelterHouse != null)
        {
            Vector3 toHouse = Flat(shelterHouse.transform.position - transform.position);
            float closeIn = 1f - Mathf.Clamp01((toHouse.magnitude - 4f) / 8f);
            heading = Vector3.Slerp(heading * 0.35f + toHouse.normalized * 0.65f, toHouse.normalized, closeIn).normalized;
        }
        return true;
    }

    void Act(float dt)
    {
        if (isSheltered)
        {
            UpdateShelter(dt);
            return;
        }
        float turn = outputs[0];
        turnSmooth = Mathf.Lerp(turnSmooth, turn, 1f - Mathf.Exp(-6f * dt));
        turnAmount += Mathf.Abs(turnSmooth) * dt;
        transform.Rotate(0f, turnSmooth * turnRate * dt, 0f);
        float throttle = Mathf.Max((outputs[1] + 1f) * 0.5f, 0.3f);
        Vector3 flee;
        bool fleeing = Fleeing(out flee);
        if (fleeing)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flee), turnRate * 0.8f * dt);
            throttle = Mathf.Max(throttle, 0.9f);
        }
        else
        {
            shelterHouse = null;
        }
        float moveSpeed = speed * (buffed ? 1.5f : 1f) * Mathf.Lerp(0.6f, 1f, genome.traits[3]) * throttle;
        float urgency;
        Vector3 heading = VillageObstacles.Steer(transform.position + Vector3.up * 0.6f, transform.forward, 0.4f, 2.5f, false, interactRange + 0.5f, out urgency);
        if (urgency > 0f && shelterHouse == null)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(heading), turnRate * urgency * dt);
        Vector3 p = transform.position + transform.forward * moveSpeed * dt;
        p = VillageResourceNode.PushOut(manager.ClampToArena(p), shelterHouse);
        p.y = VillageEvolutionManager.GroundHeight(p) + groundOffset;
        throttleNow = throttle;
        transform.position = p;

        if (shelterHouse != null && Flat(shelterHouse.transform.position - p).magnitude <= enterRadius)
            EnterHouse(p);

        energy -= energyConsumptionRate * (0.6f + 0.4f * throttle * speed / 6f) * (1f + eyeSight / 100f) * (isSheltered ? 1.5f : 1f) * dt;

        if (outputs[2] > 0f)
        {
            VillageResourceNode food = VillageResourceNode.Nearest(VillageNodeType.Food, p, interactRange);
            if (food != null && food.Feed(this))
            {
                foodEaten++;
                foodScore += manager.FoodReward(food);
                manager.Milestone("First food eaten");
            }
            VillageResourceNode mine = VillageResourceNode.Nearest(VillageNodeType.IronMine, p, interactRange);
            if (mine != null && mine.Equip(this))
            {
                ironCollected++;
                manager.Milestone("First iron weapon collected");
            }
        }

        VillageDragonAgent dragon = dragonTarget;
        if (dragon == null) return;

        if (manager.enableAlarmPropagation && outputs[3] > 0.2f && dragonSeen && Time.time >= nextAlarm)
            BroadcastAlarm(dragon.transform.position);

        if (outputs[4] > 0f && hasIron && Time.time >= nextAttack && Flat(dragon.transform.position - p).magnitude <= attackRange)
            Fight(dragon);
    }

    void BroadcastAlarm(Vector3 dragonPos)
    {
        nextAlarm = Time.time + alarmCooldown;
        alarmsSent++;
        ringTimer = 0.7f;
        manager.alarms++;
        manager.Milestone("First alarm broadcast");
        for (int i = 0; i < All.Count; i++)
        {
            VillageVillagerAgent other = All[i];
            if (other == this || !other.alive) continue;
            if (Flat(other.transform.position - transform.position).magnitude > alarmRadius) continue;
            if (other.alarmLevel < 0.2f) alertsHelped++;
            other.ReceiveAlarm(dragonPos);
        }
    }

    public void ReceiveAlarm(Vector3 dragonPos)
    {
        if (!manager.enableAlarmPropagation) return;
        alarmLevel = 1f;
        alarmDragonPos = dragonPos;
    }

    void Fight(VillageDragonAgent dragon)
    {
        nextAttack = Time.time + attackCooldown;
        lastFightTime = Time.time;

        int allies = 0;
        for (int i = 0; i < All.Count; i++)
        {
            VillageVillagerAgent v = All[i];
            if (!v.alive || !v.hasIron || Time.time - v.lastFightTime > 1f) continue;
            if (Flat(v.transform.position - dragon.transform.position).magnitude <= coopRadius) allies++;
        }

        bool coop = allies >= 2;
        float multiplier = coop ? Mathf.Min(1f + 0.5f * (allies - 1), 3f) : 1f;
        float damage = attackDamage * multiplier;
        dragon.TakeDamage(damage);
        GrantBuff();
        strikes++;
        damageDealt += attackDamage;
        coopDamage += damage - attackDamage;

        if (coop)
        {
            manager.coopHits++;
            coopStrikes++;
            VillageEffects.Burst(dragon.transform.position + Vector3.up * 1.2f, new Color(1f, 0.1f, 0.9f, 0.8f), 3.5f, 0.5f, false);
            manager.Milestone("First cooperative strike on the dragon");
        }

        beamTimer = 0.25f;
        beamCoop = coop;
    }

    void GrantBuff()
    {
        battleBuffTimer = battleBuffDuration;
        if (buffed) return;
        buffed = true;
        maxEnergy = baseMaxEnergy * 1.5f;
        energy = Mathf.Min(maxEnergy, energy * 1.5f);
        transform.localScale = baseScale * 1.15f;
        manager.Milestone("First villager entered battle rage");
    }

    void EndBuff()
    {
        buffed = false;
        battleBuffTimer = 0f;
        maxEnergy = baseMaxEnergy;
        energy = Mathf.Min(energy, maxEnergy);
        transform.localScale = baseScale;
    }

    public VillageRole Role()
    {
        float sentinel = alarmsSent * 1.5f + dragonSeenTime * 0.08f;
        float slayer = strikes * 2f + coopStrikes * 2f + (hasIron ? 1.5f : 0f);
        float forager = foodEaten * 2f;
        float best = Mathf.Max(sentinel, Mathf.Max(slayer, forager));
        if (best < 2f) return VillageRole.None;
        if (slayer >= best) return VillageRole.Slayer;
        if (sentinel >= best) return VillageRole.Sentinel;
        return VillageRole.Forager;
    }

    public static Color RoleColor(VillageRole role)
    {
        if (role == VillageRole.Sentinel) return new Color(1f, 0.8f, 0.1f);
        if (role == VillageRole.Slayer) return new Color(0.95f, 0.28f, 0.08f);
        if (role == VillageRole.Forager) return new Color(0.15f, 0.85f, 0.45f);
        return new Color(0.6f, 0.6f, 0.65f);
    }

    void UpdateRole()
    {
        VillageRole role = Role();
        if (role == shownRole) return;
        shownRole = role;
        roleMarker.SetActive(role != VillageRole.None);
        roleBlock.SetColor("_Color", RoleColor(role));
        roleRenderer.SetPropertyBlock(roleBlock);
    }

    public bool TakeHit(float amount)
    {
        health -= amount;
        hitFlash = 0.25f;
        if (health <= 0f)
        {
            Finish(false);
            return true;
        }
        attacksSurvived++;
        manager.Milestone("A villager survived a dragon attack");
        return false;
    }

    public void Eaten()
    {
        Finish(false);
    }

    public void Finish(bool survivedRun)
    {
        if (!alive) return;
        alive = false;
        survived = survivedRun;
        manager.Report(this);
        Destroy(gameObject);
    }

    void UpdateVisuals(float dt)
    {
        Color c = hasIron ? new Color(0.8f, 0.85f, 0.95f) : new Color(0.25f, 0.55f, 1f);
        if (buffed) c = Color.Lerp(c, new Color(1f, 0.55f, 0.1f), 0.65f);
        if (alarmLevel > 0.05f) c = Color.Lerp(c, new Color(1f, 0.9f, 0.1f), alarmLevel);
        if (hitFlash > 0f)
        {
            hitFlash -= dt;
            c = Color.red;
        }
        if (isSheltered) c = Color.Lerp(c, new Color(0f, 0.9f, 1f), 0.7f);
        for (int i = 0; i < bodyMats.Length; i++)
            bodyMats[i].color = c;
        if (animator != null) animator.speed = Mathf.Lerp(0.2f, 1.4f, throttleNow);
        if (sword.activeSelf != hasIron) sword.SetActive(hasIron);

        if (ringTimer > 0f)
        {
            ringTimer -= dt;
            float t = 1f - Mathf.Clamp01(ringTimer / 0.7f);
            float radius = alarmRadius * t;
            Color rc = new Color(1f, 0.85f, 0.1f, 1f - t);
            ring.startColor = rc;
            ring.endColor = rc;
            ring.widthMultiplier = 0.3f;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / ring.positionCount;
                Vector3 pt = transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
                pt.y = VillageEvolutionManager.GroundHeight(pt) + 0.4f;
                ring.SetPosition(i, pt);
            }
            ring.enabled = true;
        }
        else if (ring.enabled)
        {
            ring.enabled = false;
        }

        VillageDragonAgent dragon = dragonTarget;
        if (beamTimer > 0f && dragon != null)
        {
            beamTimer -= dt;
            Color bc = beamCoop ? new Color(1f, 0.1f, 0.9f) : new Color(1f, 0.95f, 0.3f);
            beam.startColor = bc;
            beam.endColor = bc;
            beam.widthMultiplier = beamCoop ? 0.35f : 0.12f;
            beam.SetPosition(0, transform.position + Vector3.up);
            beam.SetPosition(1, dragon.Center);
            beam.enabled = true;
        }
        else if (beam.enabled)
        {
            beam.enabled = false;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, eyeSight);
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, alarmRadius);
    }

    void SetHidden(bool hidden)
    {
        for (int i = 0; i < bodies.Length; i++)
            bodies[i].enabled = !hidden;
        if (hidden)
        {
            sword.SetActive(false);
            roleMarker.SetActive(false);
            ring.enabled = false;
            beam.enabled = false;
            shownRole = VillageRole.None;
        }
    }

    void EnterHouse(Vector3 from)
    {
        entryPoint = from;
        isSheltered = true;
        shelterTimer = 0f;
        throttleNow = 0f;
        transform.position = new Vector3(shelterHouse.transform.position.x, from.y, shelterHouse.transform.position.z);
        SetHidden(true);
        if (!shelteredNoted && (alarmLevel > 0.05f || dragonSeen))
        {
            shelteredNoted = true;
            manager.Milestone("First villager sheltered in a house from the dragon");
        }
    }

    void UpdateShelter(float dt)
    {
        shelterTimer += dt;
        energy -= energyConsumptionRate * 0.6f * (1f + eyeSight / 100f) * 1.5f * dt;
        bool danger = dragonSeen || alarmLevel > 0.05f;
        if ((shelterTimer > 3f && !danger) || energy < maxEnergy * 0.2f)
        {
            isSheltered = false;
            transform.position = entryPoint;
            shelterHouse = null;
            shelterCooldown = Time.time + 6f;
            SetHidden(false);
        }
    }
}
