using UnityEngine;

public static class VillageObstacles
{
    static readonly RaycastHit[] hits = new RaycastHit[12];
    static readonly float[] angles = { 0f, 38f, -38f };

    public static Vector3 Steer(Vector3 origin, Vector3 forward, float radius, float lookAhead, bool ignoreNest, float exemptRange, out float urgency)
    {
        urgency = 0f;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) return forward;
        forward.Normalize();

        Vector3 force = Vector3.zero;
        for (int k = 0; k < angles.Length; k++)
        {
            Vector3 dir = Quaternion.AngleAxis(angles[k], Vector3.up) * forward;
            float range = k == 0 ? lookAhead : lookAhead * 0.6f;
            float dist;
            Vector3 normal;
            if (!Nearest(origin, dir, radius, range, ignoreNest, exemptRange, out dist, out normal)) continue;

            float w = 1f - Mathf.Clamp01(dist / range);
            normal.y = 0f;
            normal = normal.sqrMagnitude < 0.0001f ? -dir : normal.normalized;
            if (k == 0)
            {
                Vector3 tangent = Vector3.Cross(Vector3.up, normal);
                if (Vector3.Dot(tangent, forward) < 0f) tangent = -tangent;
                force += tangent * (w * 1.5f) + normal * (w * 0.5f);
            }
            else
            {
                force += normal * w;
            }
        }

        urgency = Mathf.Clamp01(force.magnitude);
        if (urgency <= 0f) return forward;
        return (forward + force * 2f).normalized;
    }

    static bool Nearest(Vector3 origin, Vector3 dir, float radius, float range, bool ignoreNest, float exemptRange, out float dist, out Vector3 normal)
    {
        dist = float.MaxValue;
        normal = Vector3.zero;
        int n = Physics.SphereCastNonAlloc(origin, radius, dir, hits, range, ~0, QueryTriggerInteraction.Ignore);
        bool found = false;
        for (int i = 0; i < n; i++)
        {
            RaycastHit h = hits[i];
            if (h.distance >= dist) continue;
            if (!Relevant(h, origin, ignoreNest, exemptRange)) continue;
            dist = h.distance;
            normal = h.normal;
            found = true;
        }
        return found;
    }

    static bool Relevant(RaycastHit h, Vector3 origin, bool ignoreNest, float exemptRange)
    {
        Collider c = h.collider;
        if (c is TerrainCollider)
        {
            if (h.point == Vector3.zero) return false;
            return h.point.y - VillageEvolutionManager.GroundHeight(h.point) > 0.6f;
        }
        if (c.GetComponentInParent<VillageVillagerAgent>() != null) return false;
        if (c.GetComponentInParent<VillageDragonAgent>() != null) return false;
        VillageResourceNode node = c.GetComponentInParent<VillageResourceNode>();
        if (node == null) return true;
        if (ignoreNest && node.type == VillageNodeType.DragonNest) return false;
        if (exemptRange > 0f && (node.type == VillageNodeType.IronMine || node.type == VillageNodeType.Food))
        {
            Vector3 d = node.transform.position - origin;
            d.y = 0f;
            if (d.magnitude <= exemptRange) return false;
        }
        return true;
    }
}
