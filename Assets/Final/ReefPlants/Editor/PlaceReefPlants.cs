using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// 잎 메시와 배치는 편집할 때 한 번만 생성한다. 움직임은 셰이더가 담당한다.
static class PlaceReefPlants
{
    const string Command = "Tools/Plant Aquarium Seaweed";
    const string Folder = "Assets/Final/ReefPlants/";
    const string Group = "Seaweed";

    [MenuItem(Command, true)]
    static bool Ready() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        SceneManager.GetActiveScene().path == "Assets/Final/AquariumWalk_Final.unity";

    [MenuItem(Command)]
    static void Plant()
    {
        var tank = GameObject.Find("Main Tank - Structure")?.transform;
        if (!tank || !tank.Find("Reef Rocks") || !tank.Find("Tank - Sand Bed")) return;
        var old = tank.Find(Group);
        if (old)
        {
            Selection.activeGameObject = old.gameObject;
            return;
        }

        var shader = Shader.Find("CG/Final_Seaweed");
        if (!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
        {
            EditorUtility.DisplayDialog(Group, "Check the Final_Seaweed shader.", "OK");
            return;
        }
        const string path = Folder + "Mat_Seaweed.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        Mesh kelpA = Clump("KelpA", 317, 9, true);
        Mesh kelpB = Clump("KelpB", 52, 7, true);
        Mesh grassA = Clump("GrassA", 956, 22, false);
        Mesh grassB = Clump("GrassB", 163, 17, false);
        var sand = tank.Find("Tank - Sand Bed").GetComponent<Renderer>().bounds;
        var root = new GameObject(Group);
        root.transform.SetParent(tank, false);
        root.transform.position = new Vector3(sand.center.x, sand.max.y, sand.center.z);

        // 수조 좌표 X, Z, 높이, 옆으로 퍼지는 정도, 회전각
        int kelpCount = 0, grassCount = 0;
        // 뒤편 바위 틈
        Add(kelpA, 7.28f, -1.23f, 1.83f, 1.32f, 23f);
        Add(kelpB, 7.63f, -1.17f, 1.24f, 0.83f, 147f);
        Add(grassA, 6.79f, -0.57f, 0.52f, 0.69f, 68f);
        Add(grassB, 7.71f, 0.33f, 0.76f, 0.83f, 92f);
        Add(kelpB, 6.33f, -2.59f, 1.35f, 0.95f, 12f);
        Add(grassA, 5.57f, -2.78f, 0.57f, 0.68f, 173f);
        Add(grassB, 6.66f, -1.64f, 0.46f, 0.61f, 205f);
        // 관람창 두 곳이 만나는 코너
        Add(kelpA, 2.64f, 1.26f, 1.37f, 1.04f, 169f);
        Add(kelpB, 3.62f, 2.35f, 0.98f, 0.81f, 277f);
        Add(grassB, 3.80f, 2.14f, 0.45f, 0.53f, 28f);
        Add(grassA, 2.42f, 0.72f, 0.46f, 0.53f, 321f);
        // 큰 산호 옆
        Add(grassA, 7.13f, 2.69f, 0.52f, 0.48f, 56f);
        Add(grassB, 7.33f, 2.23f, 0.70f, 0.78f, 216f);
        // 작은 산호 옆
        Add(grassA, 3.27f, -1.51f, 0.26f, 0.37f, 41f);
        Add(grassB, 2.75f, -1.41f, 0.23f, 0.34f, 124f);
        Undo.RegisterCreatedObjectUndo(root, "Plant Aquarium Seaweed");
        Selection.activeGameObject = root;
        SceneView.RepaintAll();

        void Add(Mesh mesh, float x, float z, float height, float spread, float yaw)
        {
            string label = mesh == kelpA || mesh == kelpB
                ? $"Kelp {++kelpCount:00}" : $"Eelgrass {++grassCount:00}";
            var go = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            var tr = go.transform;
            tr.SetParent(root.transform, false);
            tr.localScale = new Vector3(spread, height, spread);
            tr.SetPositionAndRotation(new Vector3(x, sand.max.y - 0.025f, z), Quaternion.Euler(0, yaw, 0));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    static Mesh Clump(string id, int seed, int leaves, bool kelp)
    {
        string path = Folder + id + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh) return mesh;

        var random = new System.Random(seed);
        float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var colors = new List<Color32>();
        var triangles = new List<int>();
        int rows = kelp ? 32 : 16;
        int cols = kelp ? 6 : 2;
        for (int leaf = 0; leaf < leaves; ++leaf)
        {
            // 가운데 잎은 곧고 길게, 바깥쪽은 짧고 넓게 벌어진다.
            float outer = Mathf.Sqrt(leaf / (float)leaves);
            float angle = 2.39996f * leaf + Range(-0.35f, 0.35f);
            Vector3 outwards = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            Vector3 across = Vector3.Cross(Vector3.up, outwards);
            Vector3 root = outwards * (outer * (kelp ? 0.055f : 0.091f));
            float length = leaf == 0 ? 1f : Range(0.76f, 1.09f) * (1f - 0.31f * outer * outer);
            float lean = (0.05f + 0.17f * outer) * Range(0.72f, 1.15f);
            float phase = Range(0, 6.283185f);
            float twist = Range(-1.2f, 1.2f);
            float halfWidth = kelp ? Range(0.036f, 0.063f) : Range(0.011f, 0.024f);
            // 잎마다 흔들림 주기와 색, 종류, 유연성을 별도로 전달한다.
            Color32 tint = new Color(Range(0, 1), Range(0.1f, 0.96f), kelp ? 1 : 0, Range(0.60f, 1));
            for (int row = 0; row <= rows; ++row)
            {
                float t = row / (float)rows;
                float wave = phase + 8f * t;
                float spread = lean * t * (0.24f + 0.76f * t);
                float rise = length * t * (1f - 0.10f * outer * t * t * t);
                Vector3 center = root + Vector3.up * rise + outwards * spread
                    + across * (t * Mathf.Sin(wave) * (kelp ? 0.043f : 0.026f))
                    + new Vector3(0.056f, 0, -0.027f) * (t * t);
                float roll = 0.35f * Mathf.Sin(phase) + twist * t + 0.39f * Mathf.Sin(wave);
                Vector3 side = Mathf.Cos(roll) * across + Mathf.Sin(roll) * outwards;
                Vector3 face = Vector3.Cross(side, Vector3.up);
                float width = halfWidth * (kelp
                    ? (0.10f + 0.90f * Mathf.SmoothStep(0, 1, t / 0.32f)) * (0.93f + 0.07f * Mathf.Sin(18*t + phase))
                    : 0.96f - 0.21f * t);
                width *= 1f - 0.945f * Mathf.Pow(t, kelp ? 6 : 10);

                // 단면 가운데 잎맥을 세우고 다시마 잎의 양쪽 가장자리에만 잔주름을 넣는다.
                for (int col = 0; col <= cols; ++col)
                {
                    float u = col / (float)cols;
                    float v = u * 2f - 1f;
                    float ripple = kelp ? 0.26f * Mathf.Sin(39f*t + v*2.2f + phase) : 0;
                    float fold = 0.24f * (1f - Mathf.Abs(v)) + v * v * ripple;
                    int p = vertices.Count;
                    vertices.Add(center + width * (side * v + face * fold));
                    uv.Add(new Vector2(u,t));
                    colors.Add(tint);
                    if (row == 0 || col == 0) continue;
                    int a = p - cols - 2;
                    triangles.Add(a); triangles.Add(a+1); triangles.Add(p);
                    triangles.Add(a); triangles.Add(p); triangles.Add(p-1);
                }
            }
        }
        mesh = new Mesh { name = id };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0,uv);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals();
        var bounds = mesh.bounds;
        bounds.Expand(new Vector3(0.48f, 0.09f, 0.38f));
        mesh.bounds = bounds;
        AssetDatabase.CreateAsset(mesh,path);
        return mesh;
    }
}
