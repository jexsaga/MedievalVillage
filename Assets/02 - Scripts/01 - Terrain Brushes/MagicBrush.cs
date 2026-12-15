using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class MagicBrush : TerrainBrush
{

    public enum BrushType
    {
        ERASE,
        SIMPLE,
        INCREMENTAL,
        NORMAL,
        NOISE,
        SMOOTH,
        EROSION,
        PERLIN,
        // TEXTURE,

    };

    public enum BrushShape
    {
        SQUARE,
        CIRCLE,
    };

    public float height = 5;
    public float erosionFactor = 1;
    public double frequency = 0.5;
    public float amplitude = 5;
    public int radiusMultiplier = 1;
    // public float hColorChange = 50f;

    public BrushType type;
    public BrushShape shape;

    public override void draw(int x, int z)
    {
        float actualHeight;

        int editRadius = radius;
        if (radiusMultiplier > 0) { editRadius *= radiusMultiplier; }

        for (int zi = -editRadius; zi <= editRadius; zi++)
        {
            for (int xi = -editRadius; xi <= editRadius; xi++)
            {
                if (shape == BrushShape.CIRCLE && xi * xi + zi * zi > radius * radius)
                {
                    continue;
                }

                actualHeight = terrain.get(x + xi, z + zi);
                switch (type)
                {
                    case BrushType.SIMPLE:
                        terrain.set(x + xi, z + zi, height);
                        break;

                    case BrushType.INCREMENTAL:
                        terrain.set(x + xi, z + zi, height + actualHeight);
                        break;

                    case BrushType.NORMAL:
                        float standardDeviation = radius / 2;
                        float distanceSquared = xi * xi + zi * zi;
                        float gaussianValue = Mathf.Exp(-distanceSquared / (2 * standardDeviation * standardDeviation));
                        float newheight = gaussianValue * height + actualHeight;
                        terrain.set(x + xi, z + zi, newheight);
                        break;

                    case BrushType.NOISE:
                        float randomFloat = UnityEngine.Random.Range(0.0f, height) + actualHeight;
                        terrain.set(x + xi, z + zi, randomFloat);
                        break;

                    case BrushType.SMOOTH:
                        float hlocprevx = terrain.get(x + xi - 1, z + zi);
                        float hlocnextx = terrain.get(x + xi + 1, z + zi);
                        float hlocprevz = terrain.get(x + xi, z + zi - 1);
                        float hlocnextz = terrain.get(x + xi, z + zi + 1);
                        float smoothheight = (hlocprevx + hlocnextx + hlocprevz + hlocnextz) / 4;
                        terrain.set(x + xi, z + zi, smoothheight);
                        break;

                    case BrushType.ERASE:
                        terrain.set(x + xi, z + zi, 0);
                        break;

                    case BrushType.EROSION:
                        hlocprevx = terrain.get(x + xi - 1, z + zi);
                        hlocnextx = terrain.get(x + xi + 1, z + zi);
                        hlocprevz = terrain.get(x + xi, z + zi - 1);
                        hlocnextz = terrain.get(x + xi, z + zi + 1);
                        float h = (hlocprevx + hlocnextx + hlocprevz + hlocnextz) / 4;
                        float steepness = (terrain.getSteepness(x + xi + 1, z + zi) + terrain.getSteepness(x + xi - 1, z + zi) + terrain.getSteepness(x + xi, z + zi + 1) + terrain.getSteepness(x + xi, z + zi - 1)) / 4.0f;
                        terrain.set(x + xi, z + zi, h - (float)1e-5 * erosionFactor * steepness * steepness);
                        break;

                    case BrushType.PERLIN:
                        float noise = Mathf.PerlinNoise((float)((x + xi) * frequency), (float)((z + zi) * frequency));
                        float noisyHeight = noise * amplitude;

                        float distance = Mathf.Sqrt(xi * xi + zi * zi);
                        float influence = Mathf.Clamp01(1.0f - distance / editRadius);
                        // float deltaH = Mathf.Lerp(actualHeight, noisyHeight, influence);
                        terrain.set(x + xi, z + zi, actualHeight + noisyHeight * influence);
                        break;

                    // case BrushType.TEXTURE:
                    //     // this brush is set for use with four terrain layers, rocks, grass, cliff and water
                    //     float angle = terrain.getSteepness(x + xi, z + zi);
                    //     float afrac = (float)Math.Pow(angle / 90.0f, 2f);
                    //     float hfrac = Math.Min(actualHeight, hColorChange) / hColorChange;
                    //     float[] valeurs = { hfrac * (1f - afrac), (1f - hfrac) * (1f - afrac), afrac, 0f };
                    //     if (actualHeight == 0f)
                    //     {
                    //         for (int i = 0; i < 3; i++)
                    //         {
                    //             valeurs[i] = 0f;
                    //         }
                    //         valeurs[3] = 1f;
                    //     }
                    //     terrain.setTextures(x + xi, z + zi, valeurs);
                    //     break;
                }
            }
        }
    }
}
