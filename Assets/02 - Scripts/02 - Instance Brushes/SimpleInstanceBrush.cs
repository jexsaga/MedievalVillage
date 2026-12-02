using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SimpleInstanceBrush : InstanceBrush {
    private bool drawn = false;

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
            spawnObject(x, z);
            drawn = true;
        }
    }
}
