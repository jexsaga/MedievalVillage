using System.Collections.Generic;
using UnityEngine;

public enum DragonState { Patrol, Hunt, Retreat, Sleep }

public class VillageDragonAgent : MonoBehaviour
{
    public float maxEnergy = 100f;
    public float maxHealth = 120f;
    public float speed = 5.5f;
    public float sightRange = 28f;
    public float biteRange = 1.15f;
    public float patrolCruise = 3.2f;
    public float patrolSpeed = 6f;
    public float huntSpeed = 9f;
    public float retreatSpeed = 7.5f;
    public float closeSpeed = 4.6f;
    public float closeRange = 5.5f;
    public float closeTurnRate = 175f;
    public float huntTimeout = 4f;
    public float maxSlope = 30f;
    public float biteCooldown = 1f;
    public float huntBelow = 0.75f;
    public float retreatBelow = 0.2f;
    public float wakeAbove = 0.9f;
    public float huntDrain = 1.8f;
    public float idleDrain = 0.4f;
    public float eatGain = 35f;
    public float patrolRadius = 36f;
    public float groundOffset = 3f;
    public float bodyHeight = 1.4f;

    public float energy;
    public float health;
    public int defeated;
    public DragonState state;
    public int kills;
    public int genDefeats;
    public float[] policy = new float[5];
    public string Tactic { get; private set; }

    public static List<VillageDragonAgent> All = new List<VillageDragonAgent>();

    private VillageEvolutionManager manager;
    private VillageResourceNode nestNode;
    private Renderer[] tinted;
    private Vector3 patrolTarget;
    private Vector3 startPos;
    private float nextBite;
    private float nextPulse;
    private float[] bestPolicy = new float[5];
    private float bestScore;
    private Transform visual;
    private Transform[] hips;
    private Transform[] knees;
    private Quaternion[] hipRest;
    private Quaternion[] kneeRest;
    private float yVel;
    private Vector3 smoothHeading;
    private VillageVillagerAgent huntTarget;
    private float huntTimer;
    private VillageVillagerAgent avoided;
    private float avoidUntil;
    private float huntResumeAt;
    private float lastYaw;
    private float lastY;
    private float bank;
    private float pitch;
    private DragonWingMotionV2 wings;

    public Vector3 Center
    {
        get { return transform.position + Vector3.up * bodyHeight; }
    }

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    public static VillageDragonAgent Nearest(Vector3 from)
    {
        VillageDragonAgent best = null;
        float bestSq = float.MaxValue;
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

    public void Setup(VillageEvolutionManager m)
    {
        manager = m;
        startPos = transform.position;
        nestNode = VillageResourceNode.Nearest(VillageNodeType.DragonNest, startPos, 100000f);
        List<Renderer> parts = new List<Renderer>();
        Renderer[] all = GetComponentsInChildren<Renderer>();
        for (int i = 0; i < all.Length; i++)
        {
            Material shared = all[i].sharedMaterial;
            if (shared != null && shared.name == "Mat_DragonScales") parts.Add(all[i]);
        }
        tinted = parts.ToArray();
        wings = GetComponentInChildren<DragonWingMotionV2>();
        visual = transform.Find("Visual");
        List<Transform> hipList = new List<Transform>();
        List<Transform> kneeList = new List<Transform>();
        Transform[] bones = GetComponentsInChildren<Transform>();
        for (int i = 0; i < bones.Length; i++)
        {
            if (bones[i].name.StartsWith("Hip_")) hipList.Add(bones[i]);
            else if (bones[i].name.StartsWith("Knee_")) kneeList.Add(bones[i]);
        }
        hips = hipList.ToArray();
        knees = kneeList.ToArray();
        hipRest = new Quaternion[hips.Length];
        kneeRest = new Quaternion[knees.Length];
        for (int i = 0; i < hips.Length; i++) hipRest[i] = hips[i].localRotation;
        for (int i = 0; i < knees.Length; i++) kneeRest[i] = knees[i].localRotation;
        lastYaw = transform.eulerAngles.y;
        lastY = transform.position.y;
        ResetPolicy();
        ResetDragon();
    }

    public void ResetPolicy()
    {
        policy[0] = 1f;
        policy[1] = 1f;
        policy[2] = 1f;
        policy[3] = 0.5f;
        policy[4] = 0.5f;
        policy.CopyTo(bestPolicy, 0);
        bestScore = float.MinValue;
        UpdateTactic();
    }

    public void EvolvePolicy()
    {
        float score = kills - genDefeats * 2f + health / maxHealth * 0.5f;
        if (score >= bestScore)
        {
            bestScore = score;
            policy.CopyTo(bestPolicy, 0);
        }
        else
        {
            bestPolicy.CopyTo(policy, 0);
        }
        for (int i = 0; i < policy.Length; i++)
            policy[i] = Mathf.Clamp(policy[i] + Random.Range(-0.25f, 0.25f), 0f, i == 4 ? 1f : 2f);
        UpdateTactic();
    }

    void UpdateTactic()
    {
        float hunter = (policy[4] * 2f + policy[0]) * 0.5f;
        float ambusher = (policy[2] + policy[3]) * 0.5f;
        float opportunist = policy[1];
        if (hunter >= ambusher && hunter >= opportunist) Tactic = "Aggressive Hunter";
        else if (ambusher >= opportunist) Tactic = "Cautious Ambusher";
        else Tactic = "Tactical Opportunist";
    }

    public void ResetDragon()
    {
        energy = maxEnergy * 0.6f;
        kills = 0;
        genDefeats = 0;
        health = maxHealth;
        state = DragonState.Patrol;
        Vector3 start = startPos;
        start.y = VillageEvolutionManager.GroundHeight(start) + groundOffset;
        transform.position = start;
        patrolTarget = start;
        yVel = 0f;
        smoothHeading = Vector3.zero;
        huntTarget = null;
        huntTimer = 0f;
        avoided = null;
    }

    static float Slope(Vector3 p)
    {
        Terrain t = Terrain.activeTerrain;
        if (t == null) return 0f;
        Vector3 local = p - t.transform.position;
        Vector3 size = t.terrainData.size;
        return t.terrainData.GetSteepness(Mathf.Clamp01(local.x / size.x), Mathf.Clamp01(local.z / size.z));
    }

    Vector3 PickWaypoint(float minDistance)
    {
        Vector3 nest = nestNode.transform.position;
        Vector3 best = nest + new Vector3(3f, 0f, 3f);
        float bestDistance = -1f;
        for (int i = 0; i < 24; i++)
        {
            Vector2 r = Random.insideUnitCircle * patrolRadius;
            Vector3 c = nest + new Vector3(r.x, 0f, r.y);
            Vector3 fromCenter = c - manager.arenaCenter;
            fromCenter.y = 0f;
            if (fromCenter.magnitude > manager.arenaRadius * 0.75f) continue;
            if (Slope(c) > maxSlope) continue;
            if (VillageEvolutionManager.GroundHeight(c) > 14f) continue;
            Vector3 away = c - transform.position;
            away.y = 0f;
            if (away.magnitude >= minDistance) return c;
            if (away.magnitude > bestDistance)
            {
                bestDistance = away.magnitude;
                best = c;
            }
        }
        return best;
    }

    bool NeedsRest()
    {
        return energy < maxEnergy * retreatBelow || health < maxHealth * 0.3f;
    }

    void Update()
    {
        if (manager == null || nestNode == null) return;
        float dt = Time.deltaTime;

        if (state == DragonState.Patrol)
        {
            energy -= idleDrain * dt;
            Vector3 toWaypoint = patrolTarget - transform.position;
            toWaypoint.y = 0f;
            bool passed = toWaypoint.magnitude < 7f && Vector3.Dot(transform.forward, toWaypoint) < 0f;
            if (toWaypoint.magnitude <= 2.5f || passed) patrolTarget = PickWaypoint(18f);
            MoveToward(patrolTarget, Mathf.Max(patrolSpeed, speed), 110f, 0.75f, dt, patrolCruise, float.NaN, 0f);

            if (NeedsRest()) EnterRetreat();
            else if (Time.time >= huntResumeAt && energy < maxEnergy * (huntBelow + (policy[4] - 0.5f) * 0.4f) && FindPrey() != null) state = DragonState.Hunt;
        }
        else if (state == DragonState.Hunt)
        {
            energy -= huntDrain * dt;
            VillageVillagerAgent prey = FindPrey();
            if (prey != huntTarget)
            {
                huntTarget = prey;
                huntTimer = 0f;
            }
            if (NeedsRest())
            {
                EnterRetreat();
            }
            else if (prey == null)
            {
                patrolTarget = PickWaypoint(18f);
                state = DragonState.Patrol;
            }
            else
            {
                huntTimer += dt;
                if (huntTimer > huntTimeout)
                {
                    avoided = prey;
                    avoidUntil = Time.time + 6f;
                    huntTarget = null;
                    huntTimer = 0f;
                    patrolTarget = PickWaypoint(18f);
                    state = DragonState.Patrol;
                }
                else
                {
                    Vector3 d = prey.transform.position - transform.position;
                    d.y = 0f;
                    float far = Mathf.Clamp01((d.magnitude - closeRange) / 3f);
                    float approach = Mathf.Lerp(closeSpeed, Mathf.Max(huntSpeed, speed), far);
                    float turn = Mathf.Lerp(closeTurnRate, 120f, far);
                    MoveToward(prey.transform.position, approach, turn, Mathf.Lerp(0.5f, 0.8f, far), dt, patrolCruise, prey.transform.position.y + 0.5f, 0f);
                    if (Vector3.Distance(transform.position, prey.transform.position) <= biteRange && Time.time >= nextBite)
                        Bite(prey);
                }
            }
        }
        else if (state == DragonState.Retreat)
        {
            energy -= huntDrain * 0.5f * dt;
            Vector3 d = nestNode.transform.position - transform.position;
            d.y = 0f;
            MoveToward(nestNode.transform.position, Mathf.Max(retreatSpeed, speed), 110f, 0.75f, dt, patrolCruise, float.NaN, 1f - Mathf.Clamp01((d.magnitude - 3f) / 12f));
            if (d.magnitude < 3f) state = DragonState.Sleep;
        }
        else
        {
            nestNode.Recover(this, dt);
            Settle(dt);
            if (Time.time >= nextPulse && health < maxHealth)
            {
                nextPulse = Time.time + 1.5f;
                VillageEffects.Burst(nestNode.transform.position + Vector3.up * 0.3f, new Color(0.3f, 1f, 0.4f, 0.6f), 9f, 1.2f, true);
            }
            if (energy >= maxEnergy * wakeAbove && health >= maxHealth * 0.8f)
                state = DragonState.Patrol;
        }

        energy = Mathf.Max(0f, energy);
        UpdateRig(dt);
        UpdateColor();
    }

    void Settle(float dt)
    {
        Vector3 p = transform.position;
        float target = VillageEvolutionManager.GroundHeight(p) + 0.05f;
        p.y = Mathf.Lerp(p.y, target, 1f - Mathf.Exp(-3f * dt));
        transform.position = p;
    }

    void UpdateRig(float dt)
    {
        float yawRate = Mathf.DeltaAngle(lastYaw, transform.eulerAngles.y) / Mathf.Max(dt, 0.0001f);
        float climb = (transform.position.y - lastY) / Mathf.Max(dt, 0.0001f);
        lastYaw = transform.eulerAngles.y;
        lastY = transform.position.y;
        float height = transform.position.y - VillageEvolutionManager.GroundHeight(transform.position);
        float flight = Mathf.Clamp01(height / 1.2f);
        float blend = 1f - Mathf.Exp(-4f * dt);
        bank = Mathf.Lerp(bank, Mathf.Clamp(-yawRate * 0.25f, -28f, 28f) * flight, blend);
        pitch = Mathf.Lerp(pitch, Mathf.Clamp(-climb * 5f, -22f, 22f) * flight, blend);
        if (visual != null) visual.localRotation = Quaternion.Euler(pitch, 0f, bank);
        for (int i = 0; i < hips.Length; i++) hips[i].localRotation = Quaternion.Slerp(hipRest[i], hipRest[i] * Quaternion.Euler(70f, 0f, 0f), flight);
        for (int i = 0; i < knees.Length; i++) knees[i].localRotation = Quaternion.Slerp(kneeRest[i], kneeRest[i] * Quaternion.Euler(55f, 0f, 0f), flight);
        if (wings == null) return;
        float amplitude = 14f;
        float frequency = 0.45f;
        float fold = 0.6f;
        if (state == DragonState.Sleep)
        {
            amplitude = 6f;
            frequency = 0.2f;
            fold = 1f;
        }
        else if (state == DragonState.Hunt)
        {
            amplitude = 40f;
            frequency = 2.2f;
            fold = 0f;
        }
        else if (state == DragonState.Retreat)
        {
            amplitude = 26f;
            frequency = 1f;
            fold = 0.3f;
        }
        float k = 1f - Mathf.Exp(-3f * dt);
        wings.amplitude = Mathf.Lerp(wings.amplitude, amplitude, k);
        wings.frequency = Mathf.Lerp(wings.frequency, frequency, k);
        wings.fold = Mathf.Lerp(wings.fold, fold, k);
    }

    void EnterRetreat()
    {
        if (health < maxHealth * 0.3f)
            manager.Milestone("Dragon driven back to its nest");
        state = DragonState.Retreat;
    }

    bool NearResource(Vector3 pos)
    {
        for (int i = 0; i < VillageResourceNode.All.Count; i++)
        {
            VillageResourceNode n = VillageResourceNode.All[i];
            if (n.type != VillageNodeType.Food && n.type != VillageNodeType.IronMine) continue;
            Vector3 d = n.transform.position - pos;
            d.y = 0f;
            if (d.sqrMagnitude < 64f) return true;
        }
        return false;
    }

    VillageVillagerAgent FindPrey()
    {
        VillageVillagerAgent best = null;
        float bestValue = float.MinValue;
        bool hungry = energy < maxEnergy * 0.5f;
        for (int i = 0; i < VillageVillagerAgent.All.Count; i++)
        {
            VillageVillagerAgent v = VillageVillagerAgent.All[i];
            if (!v.alive || v.inHouse) continue;
            if (v == avoided && Time.time < avoidUntil) continue;
            bool threat = v.hasIron && Time.time - v.lastFightTime < 3f;
            if (v.hasIron && !threat) continue;
            Vector3 d = v.transform.position - transform.position;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist > sightRange) continue;

            int neighbours = 0;
            int armed = 0;
            for (int j = 0; j < VillageVillagerAgent.All.Count; j++)
            {
                VillageVillagerAgent o = VillageVillagerAgent.All[j];
                if (o == v || !o.alive) continue;
                Vector3 od = o.transform.position - v.transform.position;
                od.y = 0f;
                float odist = od.magnitude;
                if (odist <= 8f) neighbours++;
                if (o.hasIron && odist <= 10f) armed++;
            }

            float value = policy[0] * (1f - dist / sightRange);
            value += policy[1] / (1f + neighbours);
            if (armed >= 2) value -= policy[2];
            if (hungry && NearResource(v.transform.position)) value += policy[3];
            if (value > bestValue)
            {
                bestValue = value;
                best = v;
            }
        }
        return best;
    }

    void Bite(VillageVillagerAgent v)
    {
        nextBite = Time.time + biteCooldown;
        if (manager.enableDangerZones) VillageDangerMarker.Spawn(v.transform.position);
        bool killed = true;
        if (v.hasIron)
            killed = v.TakeHit(1f);
        else
            v.Eaten();
        if (killed)
        {
            energy = Mathf.Min(maxEnergy, energy + eatGain);
            manager.eaten++;
            kills++;
            huntTarget = null;
            huntTimer = 0f;
            huntResumeAt = Time.time + 2.5f;
            patrolTarget = PickWaypoint(18f);
            state = DragonState.Patrol;
            VillageEffects.Burst(v.transform.position + Vector3.up, new Color(1f, 0.1f, 0.05f, 0.7f), 2.2f, 0.4f, false);
        }
    }

    public void TakeDamage(float amount)
    {
        health -= amount;
        if (health <= 0f)
        {
            health = maxHealth * 0.15f;
            defeated++;
            genDefeats++;
            manager.dragonDefeats++;
            VillageEffects.Burst(Center, new Color(1f, 0.85f, 0.2f, 0.9f), 16f, 1.2f, false);
            for (int i = 0; i < VillageVillagerAgent.All.Count; i++)
            {
                VillageVillagerAgent v = VillageVillagerAgent.All[i];
                if (v.alive && v.hasIron && Time.time - v.lastFightTime < 3f) v.dragonDefeats++;
            }
            manager.Milestone("Dragon defeated by iron-armed villagers");
            state = DragonState.Retreat;
        }
    }

    void MoveToward(Vector3 target, float spd, float turnDegrees, float minFactor, float dt, float cruise, float diveY, float landing)
    {
        Vector3 d = target - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.01f) return;
        Vector3 wanted = d.normalized;
        if (smoothHeading.sqrMagnitude < 0.01f) smoothHeading = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        smoothHeading = Vector3.RotateTowards(smoothHeading, wanted, turnDegrees * Mathf.Deg2Rad * dt, 0f);
        transform.rotation = Quaternion.LookRotation(smoothHeading);

        float alignment = Mathf.Clamp01(Vector3.Dot(smoothHeading, wanted) * 0.5f + 0.5f);
        Vector3 p = transform.position + smoothHeading * spd * Mathf.Lerp(minFactor, 1f, alignment) * dt;

        Vector3 pos = transform.position;
        float ground = VillageEvolutionManager.GroundHeight(pos);
        float terrain = ground;
        float[] reach = { 3f, 6f, 10f };
        for (int i = 0; i < reach.Length; i++)
            terrain = Mathf.Max(terrain, VillageEvolutionManager.GroundHeight(pos + smoothHeading * reach[i]));
        float desired = terrain + cruise;
        if (!float.IsNaN(diveY)) desired = Mathf.Max(diveY, terrain + 0.4f);
        if (landing > 0f) desired = Mathf.Lerp(desired, ground + 0.05f, landing);
        p.y = Mathf.SmoothDamp(pos.y, desired, ref yVel, 0.45f, 14f, dt);
        transform.position = p;
    }

    void UpdateColor()
    {
        if (tinted == null) return;
        Color c = new Color(0.45f, 0.05f, 0.05f);
        if (state == DragonState.Hunt) c = new Color(1f, 0.1f, 0.05f);
        else if (state == DragonState.Retreat) c = new Color(1f, 0.5f, 0.1f);
        else if (state == DragonState.Sleep) c = new Color(0.3f, 0.2f, 0.6f);
        for (int i = 0; i < tinted.Length; i++)
            tinted[i].material.color = c;
    }
}
