using UnityEngine;

public class VillageGenome
{
    public const int Inputs = 22;
    public const int Hidden = 10;
    public const int Outputs = 5;
    public const int TraitCount = 5;
    public const int HiddenStride = Inputs + 1;
    public const int OutputStride = Hidden + 1;
    public const int WeightCount = Hidden * HiddenStride + Outputs * OutputStride;

    public float[] weights = new float[WeightCount];
    public float[] traits = new float[TraitCount];
    public float fitness;

    private float[] hidden = new float[Hidden];

    public static VillageGenome CreateRandom()
    {
        VillageGenome g = new VillageGenome();
        for (int i = 0; i < WeightCount; i++)
            g.weights[i] = Random.Range(-1f, 1f);
        for (int i = 0; i < TraitCount; i++)
            g.traits[i] = Random.value;
        return g;
    }

    public VillageGenome Clone()
    {
        VillageGenome g = new VillageGenome();
        weights.CopyTo(g.weights, 0);
        traits.CopyTo(g.traits, 0);
        return g;
    }

    public static VillageGenome Crossover(VillageGenome a, VillageGenome b)
    {
        VillageGenome child = new VillageGenome();
        for (int h = 0; h < Hidden; h++)
        {
            VillageGenome src = Random.value < 0.5f ? a : b;
            for (int i = 0; i < HiddenStride; i++)
                child.weights[h * HiddenStride + i] = src.weights[h * HiddenStride + i];
            for (int o = 0; o < Outputs; o++)
            {
                int idx = Hidden * HiddenStride + o * OutputStride + h;
                child.weights[idx] = src.weights[idx];
            }
        }
        for (int o = 0; o < Outputs; o++)
        {
            VillageGenome src = Random.value < 0.5f ? a : b;
            int idx = Hidden * HiddenStride + o * OutputStride + Hidden;
            child.weights[idx] = src.weights[idx];
        }
        for (int i = 0; i < TraitCount; i++)
            child.traits[i] = (Random.value < 0.5f ? a : b).traits[i];
        return child;
    }

    public void Mutate(float rate, float strength)
    {
        for (int i = 0; i < WeightCount; i++)
        {
            float r = Random.value;
            if (r < rate * 0.1f)
                weights[i] = Random.Range(-3f, 3f);
            else if (r < rate)
                weights[i] += Random.Range(-strength, strength);
        }
        for (int i = 0; i < TraitCount; i++)
        {
            if (Random.value < rate * 2f)
                traits[i] = Mathf.Clamp01(traits[i] + Random.Range(-0.15f, 0.15f));
        }
    }

    public void Evaluate(float[] input, float[] output)
    {
        for (int h = 0; h < Hidden; h++)
        {
            float sum = weights[h * HiddenStride + Inputs];
            for (int i = 0; i < Inputs; i++)
                sum += input[i] * weights[h * HiddenStride + i];
            hidden[h] = (float)System.Math.Tanh(sum);
        }
        for (int o = 0; o < Outputs; o++)
        {
            int baseIdx = Hidden * HiddenStride + o * OutputStride;
            float sum = weights[baseIdx + Hidden];
            for (int h = 0; h < Hidden; h++)
                sum += hidden[h] * weights[baseIdx + h];
            output[o] = (float)System.Math.Tanh(sum);
        }
    }
}
