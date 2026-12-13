using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// 현재 수조 기준으로 배치. 기존 산호를 다시 선택해도 중복 생성하지 않는다.
static class PlaceAquariumCoral
{
    const string Menu = "Tools/Place Aquarium Coral";
    const string MaterialPath = "Assets/Final/Materials/Mat_Final_Coral.mat";
    const string Rocks = "Assets/ThirdParty/Textures/rock_3_";

    [MenuItem(Menu, true)]
    static bool CanPlace() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        SceneManager.GetActiveScene().path == "Assets/Final/AquariumWalk_Final.unity";

    [MenuItem(Menu)]
    static void Place()
    {
        var parent = GameObject.Find("Marine Life");
        if (!parent) return;

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (!mat)
        {
            var shader = Shader.Find("CG/Final_Coral");
            var rock = AssetDatabase.LoadAssetAtPath<Texture2D>(Rocks + "diff_4k.jpg");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(Rocks + "nor_gl_4k.exr");
            var ao = AssetDatabase.LoadAssetAtPath<Texture2D>(Rocks + "ao_4k.jpg");
            if (!shader || !rock || !normal || !ao)
            {
                EditorUtility.DisplayDialog("Coral", "Check the coral shader and the three rock_3 textures.", "OK");
                return;
            }
            mat = new Material(shader);
            mat.SetTexture("_BaseMap", rock);
            mat.SetTexture("_BumpMap", normal);
            mat.SetTexture("_OcclusionMap", ao);
            AssetDatabase.CreateAsset(mat, MaterialPath);
        }

        // 같은 산호종을 두 관람창에 서로 다른 크기와 가지 수로 배치한다.
        Add("Coral - Side Window", new Vector3(3.04f, 0.585f, -1.18f), 63f, 0.65f, 6);
        Selection.activeGameObject = Add("Coral - Staghorn", new Vector3(6.67f, 0.585f, 2.76f), -18f, 1f, 9);

        GameObject Add(string label, Vector3 position, float yaw, float size, int count)
        {
            Transform existing = parent.transform.Find(label);
            if (existing) return existing.gameObject;
            var go = new GameObject(label);
            go.transform.SetParent(parent.transform, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * size;
            var coral = go.AddComponent<StaghornCoral>();
            var settings = new SerializedObject(coral);
            settings.FindProperty("branchCount").intValue = count;
            settings.ApplyModifiedPropertiesWithoutUndo();
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Undo.RegisterCreatedObjectUndo(go, "Place Aquarium Coral");
            return go;
        }
    }
}
