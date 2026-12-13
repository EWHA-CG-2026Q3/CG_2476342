using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

static class PlaceFloorDecals
{
    const string Menu = "Tools/Place Floor Decals";
    const string GroupName = "Floor Decals";
    const string ShaderPath = "Packages/com.unity.render-pipelines.universal/Shaders/Decal.shadergraph";

    [MenuItem(Menu, true)]
    static bool CanPlace() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        SceneManager.GetActiveScene().path == "Assets/Final/AquariumWalk_Final.unity";

    [MenuItem(Menu)]
    static void Place()
    {
        var signs = GameObject.Find("Exhibit Signs");
        var floor = GameObject.Find("Gallery Floor");
        if (!signs || !floor || !floor.TryGetComponent(out MeshRenderer surface)) return;

        var existing = signs.transform.Find(GroupName);
        if (existing)
        {
            foreach (var mark in existing.GetComponentsInChildren<DecalProjector>())
                AddSpotlight(mark.transform);
            Selection.activeGameObject = existing.gameObject;
            return;
        }

        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        var jelly = LoadMark("Jelly");
        var manta = LoadMark("Manta");
        if (!shader || !shader.isSupported || !jelly || !manta)
        {
            EditorUtility.DisplayDialog(GroupName, "Check the URP Decal shader and both route textures.", "OK");
            return;
        }

        var straight = MakeMaterial(shader, jelly);
        var right = MakeMaterial(shader, manta);
        var group = new GameObject(GroupName);
        group.transform.SetParent(signs.transform, true);
        group.transform.position = new Vector3(0f, surface.bounds.max.y, 0f);

        // 입구에서 정면 수조로, 모서리를 지난 뒤에는 오른쪽 큰 수조로 안내한다.
        Project("Jellyfish - Straight", straight, -.24f, -1.48f, 1.72f, 1.18f);
        Project("Manta Ray - Right", right, .61f, 5.94f, 1.68f, 1.06f);

        Undo.RegisterCreatedObjectUndo(group, "Place Floor Decals");
        Selection.activeGameObject = group;

        void Project(string label, Material material, float x, float z, float width, float length)
        {
            var mark = new GameObject(label);
            mark.transform.SetParent(group.transform, false);
            mark.transform.localPosition = new Vector3(x, 0f, z);
            mark.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // 바닥 표면을 중심으로 얕게 투영한다. 그림의 위쪽이 복도의 +Z이다.
            var projector = mark.AddComponent<DecalProjector>();
            projector.material = material;
            projector.pivot = Vector3.zero;
            projector.size = new Vector3(width, length, .12f);
            projector.drawDistance = 18f;
            projector.fadeScale = .8f;
            projector.fadeFactor = .90f;
            AddSpotlight(mark.transform);
        }
    }

    // 투영 방향과 동일하게 바닥을 비추며, 조명 범위를 통로 안으로 한정한다.
    static void AddSpotlight(Transform mark)
    {
        if (mark.Find("Floor Spotlight")) return;
        var lamp = new GameObject("Floor Spotlight");
        lamp.transform.SetParent(mark, false);
        lamp.transform.localPosition = Vector3.back * 3.1f;
        var light = lamp.AddComponent<Light>();
        light.type = LightType.Spot;
        light.spotAngle = 49f;
        light.innerSpotAngle = 25f;
        light.range = 4.8f;
        light.intensity = 2f;
        light.color = new Color(.89f, .95f, 1f);
        light.shadows = LightShadows.None;
        Undo.RegisterCreatedObjectUndo(lamp, "Add Floor Spotlight");
    }

    static Texture2D LoadMark(string id)
    {
        string path = "Assets/Final/RouteDecals/Route_" + id + ".png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer) return null;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = true;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 8;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material MakeMaterial(Shader shader, Texture2D texture)
    {
        string path = "Assets/Final/Materials/Mat_Final_" + texture.name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(shader);
        material.SetTexture("Base_Map", texture);
        material.SetFloat("Normal_Blend", 0f); // 기존 석재 바닥의 요철은 그대로 둔다.
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
