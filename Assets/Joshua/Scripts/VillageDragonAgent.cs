using System.Collections.Generic;
using UnityEngine;

public enum DragonState { Patrol, Hunt, Retreat, Sleep }

public class VillageDragonAgent : MonoBehaviour
{
    public float maxEnergy = 100f;
    public float maxHealth = 120f;
    public float speed = 5.5f;
    public float sightRange = 28f;
    public float biteRange = 2.6f;
    public float biteCooldown = 1f;
    public float huntBelow = 0.75f;
    public float retreatBelow = 0.2f;
    public float wakeAbove = 0.9f;
    public float huntDrain = 1.8f;
    public float idleDrain = 0.4f;
    public float eatGain = 35f;
    public float patrolRadius = 36f;
    public float groundOffset = 1.6f;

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
            if (!all[i].name.StartsWith("Wing")) parts.Add(all[i]);
        tinted = parts.ToArray();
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
            Vector3 flat = patrolTarget - transform.position;
            flat.y = 0f;
            if (flat.magnitude < 2f)
            {
                Vector2 r = Random.insideUnitCircle * patrolRadius;
                patrolTarget = nestNode.transform.position + new Vector3(r.x, 0f, r.y);
            }
            MoveToward(patrolTarget, speed * 0.4f, dt);

            if (NeedsRest()) EnterRetreat();
            else if (energy < maxEnergy * (huntBelow + (policy[4] - 0.5f) * 0.4f) && FindPrey() != null) state = DragonState.Hunt;
        }
        else if (state == DragonState.Hunt)
        {
            energy -= huntDrain * dt;
            VillageVillagerAgent prey = FindPrey();
            if (NeedsRest())
            {
                EnterRetreat();
            }
            else if (prey == null)
            {
                state = DragonState.Patrol;
            }
            else
            {
                MoveToward(prey.transform.position, speed, dt);
                Vector3 d = prey.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude <= biteRange && Time.time >= nextBite)
                    Bite(prey);
            }
        }
        else if (state == DragonState.Retreat)
        {
            energy -= huntDrain * 0.5f * dt;
            MoveToward(nestNode.transform.position, speed, dt);
            Vector3 d = nestNode.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude < 3f) state = DragonState.Sleep;
        }
        else
        {
            nestNode.Recover(this, dt);
            if (Time.time >= nextPulse && health < maxHealth)
            {
                nextPulse = Time.time + 1.5f;
                VillageEffects.Burst(nestNode.transform.position + Vector3.up * 0.3f, new Color(0.3f, 1f, 0.4f, 0.6f), 9f, 1.2f, true);
            }
            if (energy >= maxEnergy * wakeAbove && health >= maxHealth * 0.8f)
                state = DragonState.Patrol;
        }

        energy = Mathf.Max(0f, energy);
        UpdateColor();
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
            VillageEffects.Burst(transform.position + Vector3.up, new Color(1f, 0.85f, 0.2f, 0.9f), 16f, 1.2f, false);
            for (int i = 0; i < VillageVillagerAgent.All.Count; i++)
            {
                VillageVillagerAgent v = VillageVillagerAgent.All[i];
                if (v.alive && v.hasIron && Time.time - v.lastFightTime < 3f) v.dragonDefeats++;
            }
            manager.Milestone("Dragon defeated by iron-armed villagers");
            state = DragonState.Retreat;
        }
    }

    void MoveToward(Vector3 target, float spd, float dt)
    {
        Vector3 d = target - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 8f * dt);
        Vector3 p = transform.position + d.normalized * spd * dt;
        p.y = VillageEvolutionManager.GroundHeight(p) + groundOffset;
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
