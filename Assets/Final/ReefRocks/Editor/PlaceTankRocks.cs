using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// 외부 모델 2종으로 기말 씬의 큰 수조만 꾸민다. 출처는 ThirdParty/ReefRocks/Credits.txt 참고.
static class PlaceTankRocks
{
    const string Menu = "Tools/Place Tank Rocks";
    const string Source = "Assets/ThirdParty/ReefRocks/";
    const string Folder = "Assets/Final/ReefRocks/";
    const string Group = "Reef Rocks";

    [MenuItem(Menu, true)]
    static bool CanPlace() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        SceneManager.GetActiveScene().path == "Assets/Final/AquariumWalk_Final.unity";

    [MenuItem(Menu)]
    static void Place()
    {
        Transform tank = GameObject.Find("Main Tank - Structure")?.transform;
        if (!tank || !tank.Find("Tank - Sand Bed")) return;
        var existing = tank.Find(Group);
        if (existing)
        {
            Selection.activeGameObject = existing.gameObject;
            return;
        }

        var big = AssetDatabase.LoadAssetAtPath<Mesh>(Source + "Boulder01.obj");
        var small = AssetDatabase.LoadAssetAtPath<Mesh>(Source + "BeachRock.obj");
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (!big || !small || !lit)
        {
            EditorUtility.DisplayDialog(Group, "Check both rock meshes and URP Lit.", "OK");
            return;
        }
        var bigMat = RockMaterial("Boulder01", lit, true);
        var smallMat = RockMaterial("BeachRock", lit, false);
        if (!bigMat || !smallMat)
        {
            EditorUtility.DisplayDialog(Group, "Check the maps in " + Source, "OK");
            return;
        }

        var sand = tank.Find("Tank - Sand Bed").GetComponent<Renderer>().bounds;
        var root = new GameObject(Group);
        root.transform.SetParent(tank, false);
        root.transform.position = new Vector3(sand.center.x, sand.max.y, sand.center.z);

        // 월드 X, Z, 회전각, 가로, 높이, 길이, 모래에 묻히는 깊이(m)
        int boulders = 0, stones = 0;
        // 양쪽 관람창에서 보이는 두 덩어리
        Add(true, 7.27f, -2.31f, 191f, 1.48f, 1.91f, 2.42f, 0.40f);
        Add(true, 3.03f, 1.87f, 16f, 1.23f, 1.27f, 1.88f, 0.30f);
        // 벽에서 모래 쪽으로 낮아지는 바위
        Add(false, 6.14f, -3.01f, 67f, 1.20f, 0.99f, 1.80f, 0.23f);
        Add(false, 6.39f, -1.96f, 122f, 0.86f, 0.64f, 1.48f, 0.16f);
        Add(false, 7.52f, -0.74f, 163f, 0.91f, 0.97f, 1.51f, 0.23f);
        Add(false, 7.23f, 0.03f, 38f, 0.70f, 0.51f, 1.20f, 0.14f);
        Add(false, 6.60f, -0.40f, -54f, 0.36f, 0.26f, 0.54f, 0.08f);
        Add(false, 5.08f, -3.21f, -73f, 0.61f, 0.47f, 1.07f, 0.14f);
        // 작은 창에서 코너로 향하는 구간
        Add(false, 2.81f, 0.97f, 26f, 0.75f, 0.62f, 1.37f, 0.15f);
        Add(false, 3.56f, 2.44f, -91f, 0.73f, 0.56f, 1.15f, 0.14f);
        Add(false, 3.79f, 1.88f, 147f, 0.45f, 0.33f, 0.64f, 0.11f);
        // 기포가 올라오는 자리 옆
        Add(false, 4.33f, 2.88f, 83f, 0.34f, 0.23f, 0.59f, 0.08f);
        Add(false, 4.75f, 2.57f, -14f, 0.25f, 0.20f, 0.37f, 0.07f);
        // 큰 산호 가장자리
        Add(false, 7.38f, 2.60f, 34f, 0.60f, 0.43f, 1.07f, 0.14f);
        Add(false, 7.05f, 2.97f, 117f, 0.34f, 0.24f, 0.46f, 0.10f);
        // 작은 산호 가장자리
        Add(false, 2.84f, -1.53f, 62f, 0.31f, 0.24f, 0.64f, 0.08f);
        Add(false, 3.30f, -1.35f, -22f, 0.26f, 0.19f, 0.37f, 0.08f);

        Undo.RegisterCreatedObjectUndo(root, "Place Tank Rocks");
        Selection.activeGameObject = root;
        SceneView.RepaintAll();

        void Add(bool large, float x, float z, float yaw, float width, float height,
                 float length, float burial)
        {
            Mesh mesh = large ? big : small;
            string label = large ? $"Boulder {++boulders:00}" : $"Beach Rock {++stones:00}";
            var go = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = large ? bigMat : smallMat;
            var tr = go.transform;
            tr.SetParent(root.transform, false);
            var size = mesh.bounds.size;
            tr.localScale = new Vector3(width / size.x, height / size.y, length / size.z);
            tr.rotation = Quaternion.Euler(0f, yaw, 0f);
            var center = new Vector3(x, sand.max.y + height * 0.5f - burial, z);
            tr.position = center - tr.TransformVector(mesh.bounds.center);
        }
    }

    static Material RockMaterial(string id, Shader shader, bool hasAO)
    {
        string path = Folder + "Mat_" + id + ".mat";
        var current = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (current) return current;
        var color = AssetDatabase.LoadAssetAtPath<Texture2D>(Source + id + "_Base.jpg");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(Source + id + "_Normal.png");
        var ao = hasAO ? AssetDatabase.LoadAssetAtPath<Texture2D>(Source + id + "_AO.jpg") : null;
        if (!color || !normal || (hasAO && !ao)) return null;

        var mat = new Material(shader) { enableInstancing = true };
        mat.SetTexture("_BaseMap", color);
        mat.SetColor("_BaseColor", new Color(0.84f, 0.92f, 0.96f));
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", 0.20f);
        mat.SetTexture("_BumpMap", normal);
        mat.SetFloat("_BumpScale", 0.85f);
        mat.EnableKeyword("_NORMALMAP");
        if (ao)
        {
            mat.SetTexture("_OcclusionMap", ao);
            mat.SetFloat("_OcclusionStrength", 0.75f);
            mat.EnableKeyword("_OCCLUSIONMAP");
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
}
