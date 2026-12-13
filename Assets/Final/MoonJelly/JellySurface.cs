using System.Collections.Generic;
using UnityEngine;

// 위쪽은 회전 곡면, 아래쪽은 주름진 구완 4개와 가느다란 촉수 12개.
// 삼각형과 UV는 한 번 만들고 매 프레임 정점 위치만 갱신한다.
internal sealed class JellySurface
{
    const float Tau = 2f * Mathf.PI;
    const float Radius = 0.34f;
    const int Spokes = 64, Rings = 18;
    const int Arms = 4, ArmSteps = 26, Columns = 5;
    const int Threads = 12, ThreadSteps = 22, TubeSides = 4;
    const int ThreadStart = Arms * (ArmSteps + 1) * Columns;
    const int BellStart = ThreadStart + Threads * (ThreadSteps + 1) * TubeSides;
    const int Size = BellStart + 1 + Rings * Spokes;

    public readonly Vector3[] points = new Vector3[Size];
    public readonly Vector2[] uv = new Vector2[Size];
    public readonly Vector2[] parts = new Vector2[Size];
    public readonly int[] indices;

    static Vector3 Radial(float a) => new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));

    public JellySurface()
    {
        var triangles = new List<int>(Size * 6);
        // 안쪽 조직부터 그려서 반투명 우산을 통해 보이게 한다.
        for (int i = 0; i < Arms; i++)
            Grid(triangles, i * (ArmSteps + 1) * Columns, ArmSteps, Columns, 1);
        for (int i = 0; i < Threads; i++)
            Grid(triangles, ThreadStart + i * (ThreadSteps + 1) * TubeSides, ThreadSteps, TubeSides, 2);

        // 꼭대기의 단일 정점에서 첫 번째 고리로 연결한다.
        for (int k = 1; k <= Rings; k++)
        {
            int row = BellStart + 1 + (k - 1) * Spokes;
            for (int j = 0; j < Spokes; j++)
            {
                int a = row + j, b = row + (j + 1) % Spokes;
                Vector3 radial = Radial(Tau * j / Spokes);
                uv[a] = new Vector2(radial.x, radial.z) * ((float)k / Rings);
                if (k == 1)
                {
                    triangles.Add(BellStart); triangles.Add(b); triangles.Add(a);
                }
                else Quad(triangles, a - Spokes, b - Spokes, b, a);
            }
        }
        indices = triangles.ToArray();
    }

    // 구완은 양쪽이 열린 띠, 촉수는 마지막 열을 첫 열에 잇는 가는 관이다.
    void Grid(List<int> triangles, int first, int rows, int cols, int kind)
    {
        for (int k = 0; k <= rows; k++)
        for (int j = 0; j < cols; j++)
        {
            int a = first + k * cols + j;
            uv[a] = new Vector2((float)j / (cols - 1), (float)k / rows);
            parts[a] = new Vector2(kind, 0f);
            if (k == 0 || (kind == 1 && j == cols - 1)) continue;
            int b = first + k * cols + (j + 1) % cols;
            Quad(triangles, a - cols, b - cols, b, a);
        }
    }

    static void Quad(List<int> list, int a, int b, int c, int d)
    {
        list.Add(a); list.Add(b); list.Add(c);
        list.Add(a); list.Add(c); list.Add(d);
    }

    static float Squeeze(float phase)
    {
        float pulse = 0.5f + 0.5f * Mathf.Cos(phase);
        return pulse * pulse; // 짧게 오므리고 천천히 펴기
    }

    static Vector3 Drift(float time, float phase, float seed, float amount)
    {
        // 수축이 가장 클 때 위로 움직이는 속도가 가장 크다.
        return new Vector3(0.095f * Mathf.Sin(0.53f * time + seed) * amount,
            0.073f * Mathf.Sin(0.69f * time + seed) * amount + 0.048f * Mathf.Sin(phase),
            0.057f * Mathf.Cos(0.47f * time + seed) * amount);
    }

    public void Swim(float time, float seconds, float offset, float amount)
    {
        float seed = Tau * offset;
        float speed = Tau / Mathf.Max(0.5f, seconds);
        float phase = time * speed + seed;
        float pulse = Squeeze(phase);
        Vector3 center = Drift(time, phase, seed, amount);
        Bell(center, pulse, phase);

        // 끝으로 갈수록 앞선 프레임의 움직임을 따라가므로 물속에서 뒤늦게 흔들린다.
        for (int k = 0; k <= ArmSteps; k++)
        {
            float t = (float)k / ArmSteps;
            float lag = 0.58f * t;
            Vector3 anchor = Drift(time - lag, phase - speed * lag, seed, amount);
            for (int i = 0; i < Arms; i++)
                OralArm(i, k, t, anchor, phase, seed);
        }
        for (int k = 0; k <= ThreadSteps; k++)
        {
            float t = (float)k / ThreadSteps;
            float lag = t * 0.91f;
            float delayed = phase - speed * lag;
            Vector3 anchor = Drift(time - lag, delayed, seed, amount);
            for (int i = 0; i < Threads; i++)
                Tentacle(i, k, t, anchor, delayed, seed);
        }
    }

    static float Scallop(float angle, float phase) =>
        Mathf.Cos(8f * angle + 0.22f * Mathf.Sin(phase));

    static float Ripple(float angle, float phase) =>
        0.014f * Scallop(angle, phase) + 0.010f * Mathf.Sin(3f * angle + phase);

    static Vector3 Profile(float t, float a, float pulse, float phase)
    {
        float theta = 1.78f * t;
        float edge = t * t * t * t;
        float r = Radius * Mathf.Sin(theta) * (1f - pulse * (0.06f + 0.18f * t * t) - 0.055f * edge * edge);
        float y = Radius * (0.66f + 0.22f * pulse) * Mathf.Cos(theta);
        return r * (1f + 0.029f * edge * Scallop(a, phase)) * Radial(a)
             + Vector3.up * (y + edge * Ripple(a, phase));
    }

    void Bell(Vector3 center, float pulse, float phase)
    {
        // 타원 단면 (r, y)을 Y축 둘레로 회전한다. 수축할 때 가장자리가 안으로
        // 모이고 위쪽이 솟는다. 가장자리는 8갈래로 완만히 굽는다.
        float height = Radius * (0.66f + 0.22f * pulse);
        points[BellStart] = center + Vector3.up * height;
        for (int k = 1; k <= Rings; k++)
        {
            float t = (float)k / Rings;
            for (int j = 0; j < Spokes; j++)
            {
                float a = Tau * j / Spokes;
                points[BellStart + 1 + (k - 1) * Spokes + j] = center + Profile(t, a, pulse, phase);
            }
        }
    }

    void OralArm(int i, int k, float t, Vector3 anchor, float phase, float seed)
    {
        float a = Tau * i / Arms + 0.45f + seed + t * 2.4f;
        float wave = Mathf.Sin(6f * t - phase + i);
        float length = 0.54f + 0.085f * Mathf.Cos(i * 2.3f + seed);
        float join = Mathf.Max(0f, 1f - 6f * t);
        float top = Radius * (0.66f + 0.22f * Squeeze(phase));
        Vector3 axis = anchor + Radial(a) * (0.05f * (1f - join) + 0.045f * t + 0.036f * t * wave)
                     + Vector3.up * (0.08f - length * t + join * (top - 0.083f));
        float width = (0.052f + 0.011f * Mathf.Sin(31f * t + i)) * (1f - 0.91f * t * t) * (1f - 0.84f * join);
        Vector3 across = Radial(a + t * 3.2f);
        Vector3 normal = Vector3.Cross(across, Vector3.up);
        for (int j = 0; j < Columns; j++)
        {
            float u = 2f * j / (Columns - 1) - 1f;
            float frill = 0.62f * u * u * Mathf.Sin(42f * t + 3f * u - phase + i);
            points[(i * (ArmSteps + 1) + k) * Columns + j] = axis + width * (u * across + frill * normal);
        }
    }

    void Tentacle(int i, int k, float t, Vector3 anchor, float phase, float seed)
    {
        // 시작점은 우산의 마지막 고리 정점과 정확히 공유한다.
        int spoke = (2 * i + 1) * Spokes / (2 * Threads);
        float a = Tau * spoke / Spokes;
        float reach = 0.52f + 0.16f * Mathf.Sin(2.4f * i + seed) + 0.12f * Mathf.Cos(3.1f * i);
        Vector3 rim = Profile(1f, a, Squeeze(phase), phase);
        rim.x *= 1f - 0.36f * t;
        rim.z *= 1f - 0.36f * t;
        Vector3 sway = new Vector3(0.067f * Mathf.Sin(phase + i + 5f * t), 0f,
                                   0.042f * Mathf.Cos(phase + 2f * i - 4f * t));
        Vector3 axis = anchor + rim + t * sway - Vector3.up * (reach * t);
        float thickness = 0.0054f * (1f - 0.77f * t);
        for (int j = 0; j < TubeSides; j++)
            points[ThreadStart + (i * (ThreadSteps + 1) + k) * TubeSides + j] =
                axis + thickness * Radial(Tau * j / TubeSides);
    }
}
