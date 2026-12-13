using System.Collections.Generic;
using UnityEngine;

// Inspector에서 큰 가지 수를 바꾸면 편집 모드에서도 다시 그린다.
[ExecuteAlways, DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class StaghornCoral : MonoBehaviour
{
    [Range(4, 14)] public int branchCount = 9;
    [Range(5, 10)] public int sides = 7;

    Mesh generated;
    bool dirty;

    void OnEnable() => Rebuild();
    void OnValidate() => dirty = true;

    void Update()
    {
        if (dirty) Rebuild();
    }

    void Rebuild()
    {
        dirty = false;
        if (generated == null)
            generated = new Mesh { name = "Staghorn Coral", hideFlags = HideFlags.HideAndDontSave };

        var shape = new CoralGeometry(Mathf.Clamp(sides, 5, 10));
        shape.Grow(Mathf.Clamp(branchCount, 4, 14));
        generated.Clear();
        generated.SetVertices(shape.vertices);
        generated.SetUVs(0, shape.uv);
        generated.SetColors(shape.colors);
        generated.SetTriangles(shape.triangles, 0);
        generated.RecalculateNormals();
        generated.RecalculateTangents();
        GetComponent<MeshFilter>().sharedMesh = generated;
    }

    void OnDisable()
    {
        if (!generated) return;
        if (TryGetComponent(out MeshFilter filter) && filter.sharedMesh == generated)
            filter.sharedMesh = null;
        if (Application.IsPlaying(gameObject)) Destroy(generated);
        else DestroyImmediate(generated);
        generated = null;
    }
}

// 한 메시 안에 굵은 줄기와 위로 갈라지는 잔가지를 만든다.
internal sealed class CoralGeometry
{
    public readonly List<Vector3> vertices = new List<Vector3>();
    public readonly List<Vector2> uv = new List<Vector2>();
    public readonly List<Color> colors = new List<Color>();
    public readonly List<int> triangles = new List<int>();
    readonly int sides;
    readonly Vector3 up = Vector3.up;

    public CoralGeometry(int sides) => this.sides = sides;

    // 2차 베지어 곡선. 중간 제어점을 바깥쪽으로 밀어 끝이 위로 굽게 한다.
    static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, float t)
    {
        float u = 1f - t;
        return u * u * a + 2f * u * t * b + t * t * c;
    }

    public void Grow(int count)
    {
        Stem(-0.04f * up, 0.08f * up, 0.27f * up, 0.143f, 4, false);
        for (int i = 0; i < count; i++)
        {
            // 황금각으로 벌려 어느 쪽 관람창에서 보아도 가지가 덜 겹치게 한다.
            float angle = i * 2.4f + 0.33f;
            Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 side = Vector3.Cross(up, radial);
            float spread = Mathf.Sqrt((i + 0.25f) / count);
            float height = 1.17f - 0.54f * spread * spread + 0.10f * Mathf.Sin(4.1f * i);
            Vector3 root = up * (0.22f - 0.14f * spread) + 0.035f * radial;
            Vector3 bend = root + 0.52f * spread * radial + (0.15f + 0.09f * Mathf.Sin(angle)) * up;
            Vector3 end = height * up + 0.72f * spread * radial + 0.08f * Mathf.Cos(angle * 3f) * side;
            Stem(root, bend, end, 0.072f - 0.019f * spread, 8);

            for (int j = 0; j < 4; j++)
            {
                float t = 0.31f + 0.17f * j + 0.04f * Mathf.Sin(i + j);
                Vector3 fork = Curve(root, bend, end, t);
                Vector3 outward = (end - bend).normalized;
                Vector3 across = ((i + j) % 2 == 0 ? side : -side);
                float length = (0.38f - 0.047f * j) * (1f + 0.22f * Mathf.Sin(i * 5f + j));
                Vector3 offset = length * (0.61f * across + (0.15f + 0.22f * Mathf.Cos(i + j)) * radial);
                Vector3 middle = fork + 0.8f * offset + length * 0.24f * outward;
                Vector3 tip = fork + offset + length * ((0.78f + 0.16f * Mathf.Cos(angle + j)) * up + 0.22f * outward);
                Stem(fork, middle, tip, 0.037f - j * 0.0035f, 5);

                // 큰 갈래 사이에는 짧은 새 가지를 남긴다.
                if (j < 2)
                {
                    Vector3 bud = Curve(fork, middle, tip, 0.51f);
                    Vector3 reach = length * (0.28f * radial + 0.12f * across);
                    Stem(bud, bud + reach * 0.8f + up * 0.04f, bud + reach + up * length * 0.41f, 0.018f, 4);
                }
            }
        }
    }

    void Stem(Vector3 a, Vector3 b, Vector3 c, float radius, int steps, bool growing = true)
    {
        Vector3[] prev = new Vector3[sides], ring = new Vector3[sides];
        Vector3 axis = Vector3.Cross(b - a, Vector3.forward).normalized;
        float v = 0, prevT = 0;
        Vector3 center = a;
        for (int k = 0; k <= steps; k++)
        {
            // 마지막 두 단면을 가깝게 두어 끝이 길고 뾰족해지지 않게 한다.
            float t = growing && k < steps ? 0.975f * k / (steps - 1) : (float)k / steps;
            Vector3 p = Curve(a, b, c, t);
            Vector3 tangent = Vector3.Lerp(b - a, c - b, t).normalized;
            // 앞 단면의 가로축을 새 단면에 투영해 굽은 곳에서 UV가 뒤집히지 않게 한다.
            axis = Vector3.ProjectOnPlane(axis, tangent).normalized;
            Vector3 other = Vector3.Cross(tangent, axis);
            float r = radius * (1f - 0.47f * t);
            if (growing && k == steps) r *= 0.64f;
            for (int s = 0; s < sides; s++)
            {
                float angle = 2f * Mathf.PI * s / sides;
                ring[s] = p + r * (axis * Mathf.Cos(angle) + other * Mathf.Sin(angle));
            }

            float nextV = v + Vector3.Distance(p, center) / (2f * Mathf.PI * radius);
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                float u0 = (float)s / sides, u1 = (float)(s + 1) / sides;
                // 이웃 면과 위치는 같아도 정점 번호를 분리해 각진 모서리를 만든다.
                if (k > 0)
                {
                    int start = vertices.Count;
                    float baseT = growing ? prevT : 0f;
                    Add(prev[s], u0, v, baseT);
                    Add(prev[next], u1, v, baseT);
                    Add(ring[next], u1, nextV, growing ? t : 0f);
                    Add(ring[s], u0, nextV, growing ? t : 0f);
                    Triangle(start, start + 1, start + 2);
                    Triangle(start, start + 2, start + 3);
                }
                if (k == 0 || k == steps)
                {
                    int start = vertices.Count;
                    float tip = growing ? t : 0f;
                    Add(p, 0.5f, 0.5f, tip);
                    AddCap(ring[s], u0, tip);
                    AddCap(ring[next], u1, tip);
                    if (k == 0) Triangle(start, start + 2, start + 1);
                    else Triangle(start, start + 1, start + 2);
                }
            }
            var temp = prev; prev = ring; ring = temp;
            center = p;
            v = nextV;
            prevT = t;
        }
    }

    void AddCap(Vector3 p, float u, float tip)
    {
        float angle = u * 2f * Mathf.PI;
        Add(p, 0.5f + 0.5f * Mathf.Cos(angle), 0.5f + 0.5f * Mathf.Sin(angle), tip);
    }

    void Add(Vector3 p, float u, float v, float growth)
    {
        vertices.Add(p);
        uv.Add(new Vector2(u, v));
        // R은 모래에서부터의 높이, G는 각 가지의 새로 자란 끝부분.
        colors.Add(new Color(Mathf.Clamp01(p.y / 0.92f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.77f, 1f, growth)), 0f, 1f));
    }

    void Triangle(int a, int b, int c)
    {
        triangles.Add(a);
        triangles.Add(b);
        triangles.Add(c);
    }
}

