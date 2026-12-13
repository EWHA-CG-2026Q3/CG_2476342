using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

static class BakeAquariumReflections
{
    const string Menu = "Tools/Bake Aquarium Reflections";
    const string Folder = "Assets/Final/Reflections/";
    const string RailPath = "Assets/Final/Materials/Mat_Final_RailMetal.mat";
    const string PostPath = "Assets/Final/Materials/Mat_Final_SignMetal.mat";

    [MenuItem(Menu, true)]
    static bool CanBake() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        !Lightmapping.isRunning && SceneManager.GetActiveScene().path == "Assets/Final/AquariumWalk_Final.unity";

    [MenuItem(Menu)]
    static void Bake()
    {
        var lights = GameObject.Find("Lighting");
        var rail = GameObject.Find("Handrail");
        var sign = GameObject.Find("Exhibit Signs/Moon Jelly Sign");
        var postMetal = AssetDatabase.LoadAssetAtPath<Material>(PostPath);
        if (!lights || !rail || !sign || !postMetal ||
            !sign.TryGetComponent(out MeshRenderer post) || post.sharedMaterial != postMetal)
        {
            EditorUtility.DisplayDialog("Reflections", "Check Lighting, Handrail and Moon Jelly Sign.", "OK");
            return;
        }

        var rails = rail.GetComponentsInChildren<MeshRenderer>();
        if (rails.Length == 0) return;
        var group = lights.transform.Find("Reflection Probes");
        if (!group)
        {
            group = new GameObject("Reflection Probes").transform;
            group.SetParent(lights.transform, true);
            Undo.RegisterCreatedObjectUndo(group.gameObject, "Create Reflection Probes");
            ApplyMetals(rails, postMetal);
        }

        // 캡처 위치와 반사 범위의 중심을 분리해 긴 복도와 모서리에 각각 맞춘다.
        var hall = Probe(group, "Hall - Handrail", new Vector3(-2.19f, 1.03f, .55f),
            new Vector3(-.27f, 1.74f, .50f), new Vector3(4.24f, 3.48f, 15.68f), 1);
        var corner = Probe(group, "Corner - Jelly Sign", new Vector3(1.60f, 1.14f, 7.58f),
            new Vector3(2.72f, 1.74f, 6.48f), new Vector3(4.8f, 3.48f, 3.72f), 2);

        Capture(hall, "Hall", rails);
        Capture(corner, "JellyCorner", new[] { post });
        Selection.activeGameObject = group.gameObject;
        SceneView.RepaintAll();
    }

    static void ApplyMetals(MeshRenderer[] rails, Material postMetal)
    {
        // 중간 과제의 공용 재질은 유지하고, 기말 난간과 연결대에만 복사본을 쓴다.
        var metal = AssetDatabase.LoadAssetAtPath<Material>(RailPath);
        if (!metal)
        {
            metal = new Material(rails[0].sharedMaterial);
            metal.SetColor("_BaseColor", new Color(.84f, .819f, .765f));
            metal.SetFloat("_Metallic", .88f);
            metal.SetFloat("_Smoothness", .91f);
            AssetDatabase.CreateAsset(metal, RailPath);
        }
        foreach (var part in rails)
        {
            Undo.RecordObject(part, "Apply Handrail Metal");
            part.sharedMaterial = metal;
        }
        // 안내판의 첫 번째 슬롯만 금속이다. 글자와 라벤더 테두리는 그대로 둔다.
        Undo.RecordObject(postMetal, "Polish Sign Metal");
        postMetal.SetColor("_BaseColor", new Color(.62f, .68f, .76f));
        postMetal.SetFloat("_Metallic", .82f);
        postMetal.SetFloat("_Smoothness", .87f);
        EditorUtility.SetDirty(postMetal);
        AssetDatabase.SaveAssetIfDirty(postMetal);
    }

    static ReflectionProbe Probe(Transform group, string label, Vector3 eye,
                                 Vector3 center, Vector3 size, int priority)
    {
        var existing = group.Find(label);
        ReflectionProbe probe;
        if (existing)
        {
            probe = existing.GetComponent<ReflectionProbe>();
            Undo.RecordObject(probe, "Fit " + label);
        }
        else
        {
            var go = new GameObject(label);
            go.transform.SetParent(group, false);
            go.transform.position = eye;
            probe = go.AddComponent<ReflectionProbe>();
            probe.intensity = 1.2f;
            Undo.RegisterCreatedObjectUndo(go, "Create " + label);
        }
        // Custom으로 한 번 캡처하면 Static이 아닌 수조 생물도 그 시점의 모습으로 저장된다.
        probe.mode = ReflectionProbeMode.Custom;
        probe.renderDynamicObjects = true;
        probe.hdr = true;
        probe.resolution = 256;
        probe.nearClipPlane = .06f;
        probe.farClipPlane = 24f;
        probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
        probe.backgroundColor = new Color(.045f, .065f, .11f);
        // 벽면에 반사 영역의 경계가 드러나지 않도록 실내 벽의 안쪽까지만 포함한다.
        probe.size = size;
        probe.center = center - probe.transform.position;
        probe.boxProjection = true;
        probe.blendDistance = .08f;
        probe.importance = priority;
        return probe;
    }

    static void Capture(ReflectionProbe probe, string filename, MeshRenderer[] receivers)
    {
        string path = Folder + filename + ".exr";
        // 자기 자신이 시야를 막지 않게 촬영할 때만 해당 금속 물체를 숨긴다.
        bool[] hidden = System.Array.ConvertAll(receivers, r => r.forceRenderingOff);
        try
        {
            foreach (var r in receivers) r.forceRenderingOff = true;
            if (!Lightmapping.BakeReflectionProbe(probe, path))
                throw new System.InvalidOperationException("Cannot bake " + path);
        }
        finally
        {
            for (int i = 0; i < receivers.Length; i++) receivers[i].forceRenderingOff = hidden[i];
        }

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
        if (!cube) throw new System.InvalidOperationException("Missing reflection cubemap at " + path);
        Undo.RecordObject(probe, "Assign " + filename + " Cubemap");
        probe.customBakedTexture = cube;
        EditorUtility.SetDirty(probe);
    }
}
