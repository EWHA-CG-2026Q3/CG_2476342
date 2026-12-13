using UnityEngine;

[ExecuteAlways, DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class MoonJelly : MonoBehaviour
{
    [Range(1.6f, 5f)] public float pulseSeconds = 2.9f;
    [Range(0f, 1f)] public float phaseOffset = 0.1f;
    [Range(0f, 1f)] public float drift = 0.85f;

    JellySurface surface;
    Mesh jelly;
    bool refresh;

    void OnValidate() => refresh = true;

    void OnEnable()
    {
        surface = new JellySurface();
        jelly = new Mesh { name = "Moon Jelly Surface", hideFlags = HideFlags.HideAndDontSave };
        jelly.MarkDynamic();
        jelly.vertices = surface.points;
        jelly.uv = surface.uv;
        jelly.uv2 = surface.parts;
        jelly.triangles = surface.indices;
        Draw(0f);
        GetComponent<MeshFilter>().sharedMesh = jelly;
    }

    void Update()
    {
        if (Application.IsPlaying(gameObject)) Draw(Time.time);
        else if (refresh) Draw(0f);
    }

    void Draw(float time)
    {
        refresh = false;
        surface.Swim(time, pulseSeconds, phaseOffset, drift);
        jelly.vertices = surface.points;
        jelly.RecalculateNormals();
        jelly.RecalculateBounds();
    }

    void OnDisable()
    {
        if (!jelly) return;
        if (TryGetComponent(out MeshFilter filter) && filter.sharedMesh == jelly)
            filter.sharedMesh = null;
        if (Application.IsPlaying(gameObject)) Destroy(jelly);
        else DestroyImmediate(jelly);
        jelly = null;
        surface = null;
    }
}
