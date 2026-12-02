using UnityEngine;

public class SimpleBrush : TerrainBrush
{
    public double frequency = 0.5;
    public float amplitude = 5;
    public int radiusMultiplier = 1;

    public bool clear = false;

    public override void draw(int x, int z)
    {
        int editRadius = radius;
        if (radiusMultiplier > 0) { editRadius *= radiusMultiplier; }
        for (int zi = -editRadius; zi <= editRadius; zi++)
        {
            for (int xi = -editRadius; xi <= editRadius; xi++)
            {
                if (clear) { terrain.set(x + xi, z + zi, 0); }
                else
                {
                    float actualHeight = terrain.get(x + xi, z + zi);
                    float noise = Mathf.PerlinNoise((float)(x + xi * frequency), (float)(z + zi * frequency));
                    float noisyHeight = noise * amplitude;

                    float distance = Mathf.Sqrt(xi * xi + zi * zi);
                    float influence = Mathf.Clamp01(1.0f - distance / editRadius);
                    float y = Mathf.Lerp(actualHeight, noisyHeight, influence);
                    terrain.set(x + xi, z + zi, y);

                }
            }
        }
    }

}
