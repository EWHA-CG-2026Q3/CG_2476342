using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;
using UnityEngine.SceneManagement;

static class PlaceJellySign
{
    const string Menu = "Tools/Place Jelly Sign";
    const string SignName = "Moon Jelly Sign";
    const string PanelPath = "Assets/Final/JellySign/MoonJellyPanel.png";

    [MenuItem(Menu, true)]
    static bool CanPlace() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        SceneManager.GetActiveScene().path == "Assets/Final/AquariumWalk_Final.unity";

    [MenuItem(Menu)]
    static void Place()
    {
        var group = GameObject.Find("Exhibit Signs");
        if (!group) return;
        var existing = group.transform.Find(SignName);
        if (existing)
        {
            Selection.activeGameObject = existing.gameObject;
            return;
        }

        var panel = AssetDatabase.LoadAssetAtPath<Texture2D>(PanelPath);
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (!panel || !lit || !unlit)
        {
            EditorUtility.DisplayDialog(SignName, "Check MoonJellyPanel.png and URP shaders.", "OK");
            return;
        }

        var metal = Finish("Metal", lit, new Color(.34f, .39f, .49f));
        var trim = Finish("Trim", unlit, new Color(.64f, .64f, .89f));
        var label = Finish("Panel", unlit, Color.white, panel);

        var mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(.70f, .042f, .40f));
        var go = mesh.gameObject;
        go.name = SignName;
        go.transform.SetParent(group.transform, false);
        go.transform.SetPositionAndRotation(new Vector3(1.65f, 0f, 7.63f), Quaternion.Euler(0f, 18f, 0f));
        go.GetComponent<MeshRenderer>().sharedMaterials = new[] { metal, trim, label };
        ShapeStand(mesh);
        var box = go.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, .63f, 0f);
        box.size = new Vector3(1f, 1.26f, .4f);

        Undo.RegisterCreatedObjectUndo(go, "Place Moon Jelly Sign");
        Selection.activeGameObject = go;
    }

    static void ShapeStand(ProBuilderMesh mesh)
    {
        // 큐브의 밑면이 바닥에 닿도록 원점을 잡고 윗면만 계속 뽑아 올린다.
        mesh.positions = mesh.positions.Select(p => p + Vector3.up * .021f).ToArray();
        Face top = mesh.faces.Single(f => f.distinctIndexes.All(i => mesh.positions[i].y > .04f));
        float height = .042f;

        void Raise(float y, float width, float depth, int material = 0)
        {
            Face[] sides = mesh.Extrude(new[] { top }, ExtrudeMethod.IndividualFaces, y - height);
            foreach (var side in sides) side.submeshIndex = material;
            // 옆면과 윗면이 공유하는 모서리의 정점도 함께 옮긴다.
            var points = mesh.positions.ToArray();
            for (int i = 0; i < points.Length; i++)
                if (Mathf.Abs(points[i].y - y) < .0001f)
                    points[i] = new Vector3(Mathf.Sign(points[i].x) * width / 2f, y,
                                            Mathf.Sign(points[i].z) * depth / 2f);
            mesh.positions = points;
            height = y;
        }

        Raise(.058f, .665f, .365f);    // 받침대 경사
        Raise(.071f, .260f, .180f);
        Raise(.119f, .190f, .110f);    // 기둥 아래 연결부
        Raise(.916f, .155f, .098f);    // 위로 갈수록 좁아지는 기둥
        Raise(.928f, .155f, .098f, 1);
        Raise(1.075f, .185f, .110f);   // 안내판 아래 지지부
        Raise(1.160f, 1.020f, .530f);
        Raise(1.196f, 1.020f, .530f);  // 두께와 테두리
        Raise(1.204f, 1.004f, .514f, 1);
        Raise(1.207f, .960f, .480f);

        // 글자는 별도의 쿼드 없이 윗면에만 매핑한다. +Z 방향이 글자의 위쪽이다.
        top.manualUV = true;
        top.submeshIndex = 2;
        var uv = new Vector2[mesh.vertexCount];
        foreach (int i in top.distinctIndexes)
        {
            Vector3 p = mesh.positions[i];
            uv[i] = new Vector2(.5f + p.x / .960f, .5f + p.z / .480f);
        }
        mesh.textures = uv;
        Vector3 hinge = Vector3.up * 1.16f;
        Quaternion tilt = Quaternion.Euler(-52f, 0f, 0f);
        mesh.positions = mesh.positions.Select(p => p.y > 1f ? hinge + tilt * (p - hinge) : p).ToArray();
        mesh.ToMesh();
        mesh.Refresh();
    }

    static Material Finish(string part, Shader shader, Color tint, Texture2D image = null)
    {
        string path = "Assets/Final/Materials/Mat_Final_Sign" + part + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(shader);
        material.SetColor("_BaseColor", tint);
        if (image) material.SetTexture("_BaseMap", image);
        if (material.HasProperty("_Metallic"))
        {
            material.SetFloat("_Metallic", .32f);
            material.SetFloat("_Smoothness", .58f);
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
