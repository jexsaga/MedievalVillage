
using EvoSim;
using System.ComponentModel;
using UnityEngine;

public class BarnCover : Cover
{
    private Bounds bounds; 
    [SerializeField] private Terrain terrain;

    private void Awake()
    {
        MeshRenderer meshRenderer = GetComponentInChildren<MeshRenderer>();

        if (meshRenderer != null)
        {
            bounds = meshRenderer.bounds;
        }
        else
        {
            Debug.LogError("BarnCover: No MeshRenderer found on barn!");
        }
    }

    public override bool InCover(Vector3 p)
    {
        return bounds.Contains(p);
    }

    public override bool NearestCover(
    Vector3 p,
    float radius,
    out Vector3 point,
    out float distance)
    {
        Vector3 candidate = new Vector3(
            Mathf.Clamp(p.x, bounds.min.x+ 1f, bounds.max.x - 1f),
            0f,
            Mathf.Clamp(p.z, bounds.min.z + 1f, bounds.max.z - 1f)
        );

        if (terrain == null)
        {
            point = candidate;
            distance = float.PositiveInfinity;
            return false;
        }

        float terrainHeight =
            terrain.SampleHeight(candidate)
            + terrain.transform.position.y;

        point = new Vector3(
            candidate.x,
            terrainHeight,
            candidate.z
        );

        //print("Hiding point: " + point);

        distance = Vector3.Distance(
            new Vector3(p.x, 0f, p.z),
            new Vector3(point.x, 0f, point.z)
        );

        //Debug.Log(
        //    $"Prey position: {p} | " +
        //    $"Hiding point: {point} | " +
        //    $"Distance: {distance} | " +
        //    $"Within radius: {distance <= radius}"
        //);

        return distance <= radius;
    }
}
