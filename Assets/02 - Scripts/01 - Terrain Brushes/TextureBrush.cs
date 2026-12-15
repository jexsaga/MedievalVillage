using UnityEngine;

public class TextureBrush : TerrainBrush
{
    public enum BrushShape
    {
        SQUARE,
        CIRCLE
    }

    public BrushShape shape;
    public int radiusMultiplier = 1;

    [Min(0.01f)]
    public float hColorChange = 50f;

    public float waterLevel = 0f;

    public override void draw(int x, int z)
    {
        int editRadius = radius * Mathf.Max(1, radiusMultiplier);

        float[] weights = new float[4];

        for (int zi = -editRadius; zi <= editRadius; zi++)
        {
            for (int xi = -editRadius; xi <= editRadius; xi++)
            {
                if (shape == BrushShape.CIRCLE &&
                    xi * xi + zi * zi > editRadius * editRadius)
                {
                    continue;
                }

                int px = x + xi;
                int pz = z + zi;

                float actualHeight = terrain.get(px, pz);
                float angle = terrain.getSteepness(px, pz);

                float afrac = Mathf.Pow(angle / 90f, 2f);
                float hfrac = Mathf.Clamp01(actualHeight / hColorChange);

                // Calculate texture weights
                weights[0] = hfrac * (1f - afrac);        // Rocks
                weights[1] = (1f - hfrac) * (1f - afrac); // Grass
                weights[2] = afrac;                       // Cliff
                weights[3] = 0f;                          // Water

                // Apply water texture below water level
                if (actualHeight <= waterLevel)
                {
                    weights[0] = 0f;
                    weights[1] = 0f;
                    weights[2] = 0f;
                    weights[3] = 1f;
                }

                terrain.setTextures(px, pz, weights);
            }
        }
    }
}