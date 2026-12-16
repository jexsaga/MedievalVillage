using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public class SimpleInstanceBrush : InstanceBrush {
    private bool drawn = false;

    public bool Altitude = true;
    public bool Steepness = true;
    public bool RandomPlacement = true;
    public bool RandomTree = true;
    public bool MinDistance = true;
    public float minDistanceValue = 5;
    public float maxHeightValue = 50;
    public float maxSteepnessValue = 100;


    void Update()
    {
        if (Input.GetMouseButtonUp(0))
        {
            if (!Input.GetMouseButton(0))
            {
                drawn = false;
            }
        }
    }
    public override void draw(float x, float z) {
        if (!drawn)
        {
            create(x, z);
            drawn = true;
        }
    }

    private void create(float x, float z) {
        float dx = 0;
        float dz = 0;
        // float scaler = 1;
        System.Random rand = new System.Random();

        if (RandomPlacement) {
            dx = (float)((rand.NextDouble() - 0.5) * 2 * radius);
            dz = (float)((rand.NextDouble() - 0.5) * 2 * radius);
        }

        // if (RandomTree) {
        //     terrain.changeTree();
        // }

        // don't spawn if too close to other tree
        if (MinDistance) {
            for (int i = 0; i < terrain.getObjectCount(); i++)
            {
                Vector3 loc = terrain.getObjectLoc(i);
                float xloc = loc.x;
                float zloc = loc.z;
                if (dist(x + dx, z + dz, xloc, zloc) < minDistanceValue)
                {
                    return;
                }
            }
        }

        // don't spawn if terrain is too steep
        if (Steepness) {
            float steepness = terrain.getSteepness(x + dx, z + dz);
            if (steepness > maxSteepnessValue) {
                return;
            }
        }

        // if (Altitude) {
        //     float h = terrain.get(x + dx, z + dz);

        //     float hChoice = 1f / (1f + (float)Math.Exp(-h / maxHeightValue));
        //     float rdChoice = (float)rand.NextDouble();

        //     scaler = 1f - h / 2f / maxHeightValue;
        //     if (hChoice >= rdChoice)
        //     {
        //         return;
        //     }
        // }

        spawnObject(x + dx, z + dz);
    }

    private static float dist(float x1, float z1, float x2, float z2)
    {
        return (float)Math.Pow(Math.Pow(x1 - x2, 2) + Math.Pow(z1 - z2, 2), 0.5f);
    }
}
