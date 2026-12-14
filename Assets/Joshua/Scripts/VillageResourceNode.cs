using System.Collections.Generic;
using UnityEngine;

public enum VillageNodeType { Food, IronMine, DragonNest, House }

public class VillageResourceNode : MonoBehaviour
{
    public VillageNodeType type;
    public float energyGain = 40f;
    public float respawnTime = 15f;
    public float healRate = 6f;
    public float energyRecoveryRate = 8f;
    public float shelterRadius = 3f;
    public float mineClearance = 1.8f;
    public float houseClearance = 2.3f;

    public static List<VillageResourceNode> All = new List<VillageResourceNode>();

    public bool Available { get; private set; }

    private float respawnAt;
    private Renderer[] renderers;

    void OnEnable()
    {
        All.Add(this);
        renderers = GetComponentsInChildren<Renderer>();
        Available = true;
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    void Update()
    {
        if (!Available && Time.time >= respawnAt)
            SetAvailable(true);
    }

    void SetAvailable(bool on)
    {
        Available = on;
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].enabled = on;
    }

    public void ResetNode()
    {
        SetAvailable(true);
    }

    public static VillageResourceNode Nearest(VillageNodeType t, Vector3 from, float range)
    {
        VillageResourceNode best = null;
        float bestSq = range * range;
        for (int i = 0; i < All.Count; i++)
        {
            VillageResourceNode n = All[i];
            if (n.type != t || !n.Available) continue;
            Vector3 d = n.transform.position - from;
            d.y = 0f;
            float sq = d.sqrMagnitude;
            if (sq < bestSq)
            {
                bestSq = sq;
                best = n;
            }
        }
        return best;
    }

    public static Vector3 PushOut(Vector3 p)
    {
        for (int i = 0; i < All.Count; i++)
        {
            VillageResourceNode n = All[i];
            float clearance = n.type == VillageNodeType.IronMine ? n.mineClearance : n.type == VillageNodeType.House ? n.houseClearance : 0f;
            if (clearance <= 0f) continue;
            Vector3 d = p - n.transform.position;
            d.y = 0f;
            if (d.magnitude >= clearance) continue;
            if (d.sqrMagnitude < 0.0001f) d = Vector3.right;
            Vector3 edge = n.transform.position + d.normalized * clearance;
            p.x = edge.x;
            p.z = edge.z;
        }
        return p;
    }

    public bool Shelters(Vector3 pos)
    {
        Vector3 d = transform.position - pos;
        d.y = 0f;
        return type == VillageNodeType.House && d.sqrMagnitude <= shelterRadius * shelterRadius;
    }

    public bool Feed(VillageVillagerAgent v)
    {
        if (type != VillageNodeType.Food || !Available || v.inHouse || v.energy > v.maxEnergy * 0.9f) return false;
        v.energy = Mathf.Min(v.maxEnergy, v.energy + energyGain);
        respawnAt = Time.time + respawnTime;
        SetAvailable(false);
        return true;
    }

    public bool Equip(VillageVillagerAgent v)
    {
        if (type != VillageNodeType.IronMine || v.hasIron) return false;
        v.hasIron = true;
        return true;
    }

    public void Recover(VillageDragonAgent d, float dt)
    {
        if (type != VillageNodeType.DragonNest) return;
        d.energy = Mathf.Min(d.maxEnergy, d.energy + energyRecoveryRate * dt);
        d.health = Mathf.Min(d.maxHealth, d.health + healRate * dt);
    }
}
