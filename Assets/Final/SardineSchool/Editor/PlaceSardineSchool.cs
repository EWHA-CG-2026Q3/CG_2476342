using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

static class PlaceSardineSchool
{
    const string Menu = "Tools/Place Silver Sardines";
    const string Group = "Silver Sardines";
    const string Folder = "Assets/Final/SardineSchool/";
    const string Source = "Assets/ThirdParty/Sardine/";

    [MenuItem(Menu, true)]
    static bool CanPlace() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        SceneManager.GetActiveScene().path == "Assets/Final/AquariumWalk_Final.unity";

    [MenuItem(Menu)]
    static void Place()
    {
        var parent = GameObject.Find("Marine Life")?.transform;
        var tank = GameObject.Find("Tank Water Volume");
        if (!parent || !tank || !parent.Find("FishSchool") || !parent.Find("MantaSwimmer"))
        {
            EditorUtility.DisplayDialog(Group, "Check Marine Life and Tank Water Volume.", "OK");
            return;
        }
        var existing = parent.Find(Group);
        if (existing)
        {
            Selection.activeGameObject = existing.gameObject;
            return;
        }
        var obj = AssetDatabase.LoadAssetAtPath<GameObject>(Source + "Sardine.obj");
        var mesh = obj ? obj.GetComponentInChildren<MeshFilter>()?.sharedMesh : null;
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Source + "Sardine_Flank.png");
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "SilverScales.shader");
        if (!mesh || !mesh.isReadable || !texture || !shader || !shader.isSupported ||
            ShaderUtil.ShaderHasError(shader) || Mathf.Abs(mesh.bounds.size.z - 1) > .05f)
        {
            EditorUtility.DisplayDialog(Group, "Check Sardine.obj, Sardine_Flank and SilverScales.", "OK");
            return;
        }
        // 정어리 머리가 있는 UV의 왼쪽이 로컬 +Z인지 가져온 메시에서 확인한다.
        Vector3[] vertices = mesh.vertices;
        Vector2[] uv = mesh.uv;
        float head = 0;
        for (int i = 0; i < vertices.Length; i++) head += vertices[i].z * (.5f - uv[i].x);
        const string path = Folder + "Mat_SilverScales.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            mat = new Material(shader) { enableInstancing = true };
            mat.SetTexture("_BaseMap", texture);
            AssetDatabase.CreateAsset(mat, path);
        }
        var root = new GameObject(Group);
        root.transform.SetParent(parent, false);
        root.transform.position = new Vector3(4.86f, 2.68f, -.62f);
        var school = root.AddComponent<SardineSchool>();
        school.reversedMesh = head < 0;
        school.fish = new Transform[SardineSchool.Count];
        for (int i = 0; i < school.fish.Length; i++)
        {
            var member = new GameObject($"Sardine {i+1:00}", typeof(MeshFilter), typeof(MeshRenderer));
            member.transform.SetParent(root.transform, false);
            member.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = member.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            school.fish[i] = member.transform;
        }
        school.SetInitialPose();
        Undo.RegisterCreatedObjectUndo(root, "Place Silver Sardines");
        Selection.activeGameObject = root;
        SceneView.RepaintAll();
    }
}
