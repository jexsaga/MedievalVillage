using System.Collections.Generic;
using UnityEngine;

public static class VillageChart
{
    public static readonly Color Best = new Color(0.18f, 0.9f, 0.616f);
    public static readonly Color Avg = new Color(1f, 0.722f, 0.302f);

    private static readonly Color Background = new Color(0f, 0f, 0f, 0f);
    private static Color[] pixels = new Color[0];
    private static List<Vector2> points = new List<Vector2>();

    public static float NiceMax(float v)
    {
        if (v <= 1f) return 1f;
        float mag = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(v)));
        float f = v / mag;
        float[] steps = { 1f, 1.5f, 2f, 2.5f, 3f, 4f, 5f, 6f, 8f, 10f };
        for (int i = 0; i < steps.Length; i++)
            if (f <= steps[i] + 0.0001f) return steps[i] * mag;
        return 10f * mag;
    }

    public static float PlotY(float fraction, int h)
    {
        return fraction * (h - 8) + 4f;
    }

    public static Texture2D Render(Texture2D tex, List<float> best, List<float> avg, int w, int h, float max)
    {
        if (tex == null || tex.width != w || tex.height != h)
        {
            if (tex != null) Object.Destroy(tex);
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
        }
        if (pixels.Length != w * h) pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Background;

        DrawGrid(w, h, best.Count);
        DrawSeries(avg, w, h, max, Avg);
        DrawSeries(best, w, h, max, Best);

        tex.SetPixels(pixels);
        tex.Apply(false);
        return tex;
    }

    static void Blend(int x, int y, int w, int h, Color c, float a)
    {
        if (x < 0 || y < 0 || x >= w || y >= h || a <= 0f) return;
        int i = y * w + x;
        Color d = pixels[i];
        float t = Mathf.Clamp01(a * c.a);
        float outA = d.a + t * (1f - d.a);
        float k = d.a * (1f - t);
        pixels[i] = new Color((d.r * k + c.r * t) / outA, (d.g * k + c.g * t) / outA, (d.b * k + c.b * t) / outA, outA);
    }

    static void DrawGrid(int w, int h, int count)
    {
        for (int k = 0; k <= 4; k++)
        {
            int y = Mathf.RoundToInt(PlotY(k / 4f, h));
            Color c = new Color(1f, 1f, 1f, k == 0 ? 0.4f : 0.22f);
            for (int x = 0; x < w; x++)
                Blend(x, y, w, h, c, 1f);
        }
        if (count < 2) return;
        int step = Mathf.Max(1, Mathf.CeilToInt(count / 20f));
        for (int i = 0; i < count; i += step)
        {
            int x = Mathf.RoundToInt(XOf(i, count, w));
            for (int y = 0; y < h; y++)
                Blend(x, y, w, h, new Color(1f, 1f, 1f, 0.1f), 1f);
            for (int y = 0; y < 6; y++)
                Blend(x, y, w, h, new Color(1f, 1f, 1f, 0.5f), 1f);
        }
    }

    static float XOf(int i, int count, int w)
    {
        float pad = 12f;
        if (count < 2) return w * 0.5f;
        return pad + i / (float)(count - 1) * (w - 2f * pad);
    }

    static float Spline(float p0, float p1, float p2, float p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    static void DrawSeries(List<float> data, int w, int h, float max, Color color)
    {
        int n = data.Count;
        if (n == 0) return;

        points.Clear();
        if (n == 1)
        {
            points.Add(new Vector2(XOf(0, 1, w), PlotY(Mathf.Clamp01(data[0] / max), h)));
        }
        else
        {
            for (int i = 0; i < n - 1; i++)
            {
                float p0 = data[Mathf.Max(i - 1, 0)];
                float p1 = data[i];
                float p2 = data[i + 1];
                float p3 = data[Mathf.Min(i + 2, n - 1)];
                for (int s = 0; s < 14; s++)
                {
                    float t = s / 14f;
                    float v = Mathf.Clamp(Spline(p0, p1, p2, p3, t), 0f, max);
                    float x = Mathf.Lerp(XOf(i, n, w), XOf(i + 1, n, w), t);
                    points.Add(new Vector2(x, PlotY(v / max, h)));
                }
            }
            points.Add(new Vector2(XOf(n - 1, n, w), PlotY(Mathf.Clamp01(data[n - 1] / max), h)));
        }

        int seg = 0;
        for (int x = Mathf.CeilToInt(points[0].x); x <= Mathf.FloorToInt(points[points.Count - 1].x); x++)
        {
            while (seg < points.Count - 2 && points[seg + 1].x < x) seg++;
            Vector2 a = points[seg];
            Vector2 b = points[Mathf.Min(seg + 1, points.Count - 1)];
            float span = b.x - a.x;
            float yc = span > 0.001f ? Mathf.Lerp(a.y, b.y, (x - a.x) / span) : a.y;
            int top = Mathf.FloorToInt(yc);
            for (int y = 0; y <= top; y++)
                Blend(x, y, w, h, color, 0.04f + 0.2f * (y / Mathf.Max(1f, yc)));
        }

        for (int i = 0; i < points.Count - 1; i++)
            Segment(points[i], points[i + 1], 1.1f, color, w, h);

        if (n <= 40)
        {
            for (int i = 0; i < n; i++)
            {
                Vector2 p = new Vector2(XOf(i, n, w), PlotY(Mathf.Clamp01(data[i] / max), h));
                Disc(p, 4.6f, new Color(1f, 1f, 1f, 0.9f), w, h);
                Disc(p, 3.2f, color, w, h);
            }
        }
    }

    static void Segment(Vector2 a, Vector2 b, float halfWidth, Color c, int w, int h)
    {
        int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x) - halfWidth - 1f);
        int x1 = Mathf.CeilToInt(Mathf.Max(a.x, b.x) + halfWidth + 1f);
        int y0 = Mathf.FloorToInt(Mathf.Min(a.y, b.y) - halfWidth - 1f);
        int y1 = Mathf.CeilToInt(Mathf.Max(a.y, b.y) + halfWidth + 1f);
        Vector2 ab = b - a;
        float len = Mathf.Max(ab.sqrMagnitude, 0.0001f);
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len);
                float d = Vector2.Distance(p, a + ab * t);
                Blend(x, y, w, h, c, Mathf.Clamp01(halfWidth + 0.5f - d));
            }
        }
    }

    static void Disc(Vector2 center, float radius, Color c, int w, int h)
    {
        int x0 = Mathf.FloorToInt(center.x - radius - 1f);
        int x1 = Mathf.CeilToInt(center.x + radius + 1f);
        int y0 = Mathf.FloorToInt(center.y - radius - 1f);
        int y1 = Mathf.CeilToInt(center.y + radius + 1f);
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                Blend(x, y, w, h, c, Mathf.Clamp01(radius + 0.5f - d));
            }
        }
    }
}
