using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

static class PlaceMoonJellies
{
    const string Menu = "Tools/Place Moon Jellies";
    const string MaterialPath = "Assets/Final/Materials/Mat_Final_MoonJelly.mat";

    [MenuItem(Menu, true)]
    static bool CanPlace() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        SceneManager.GetActiveScene().path == "Assets/Final/AquariumWalk_Final.unity";

    [MenuItem(Menu)]
    static void Place()
    {
        GameObject tank = GameObject.Find("Jellyfish Tank");
        if (!tank) return;
        Transform group = tank.transform.Find("Moon Jellies");
        if (group)
        {
            Selection.activeGameObject = group.gameObject;
            return;
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (!mat)
        {
            Shader shader = Shader.Find("CG/Final_MoonJelly");
            if (!shader || !shader.isSupported)
            {
                EditorUtility.DisplayDialog("Moon Jellies", "Check the CG/Final_MoonJelly shader.", "OK");
                return;
            }
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, MaterialPath);
        }

        group = new GameObject("Moon Jellies").transform;
        group.SetParent(tank.transform, false);
        group.localPosition = new Vector3(-0.15f, 1.94f, 9.55f);
        // 위치, 크기, 기울기, 수축 주기, 시작 위상을 개체별로 다르게 둔다.
        Add("Moon Jelly 01", new Vector3(-0.32f, 2.225f, 9.16f), 1.13f, 7f, -10f, 2.91f, 0.11f);
        Add("Moon Jelly 02", new Vector3(-1.32f, 2.46f, 9.83f), 0.76f, -8f, 14f, 3.32f, 0.39f);
        Add("Moon Jelly 03", new Vector3(-1.09f, 1.73f, 9.12f), 0.57f, 9f, -14f, 2.49f, 0.71f);
        Add("Moon Jelly 04", new Vector3(0.59f, 1.955f, 9.4f), 0.83f, -13f, 12f, 3.11f, 0.56f);
        Add("Moon Jelly 05", new Vector3(1.02f, 2.54f, 9.74f), 0.62f, 10f, -17f, 2.68f, 0.89f);

        Undo.RegisterCreatedObjectUndo(group.gameObject, "Place Moon Jellies");
        Selection.activeGameObject = group.gameObject;

        void Add(string label, Vector3 position, float size, float tilt, float roll, float seconds, float phase)
        {
            GameObject go = new GameObject(label);
            go.transform.SetParent(group, false);
            go.transform.localPosition = position - group.localPosition;
            go.transform.localScale = Vector3.one * size;
            go.transform.localRotation = Quaternion.Euler(tilt, 0f, roll);
            var settings = new SerializedObject(go.AddComponent<MoonJelly>());
            settings.FindProperty("pulseSeconds").floatValue = seconds;
            settings.FindProperty("phaseOffset").floatValue = phase;
            settings.ApplyModifiedPropertiesWithoutUndo();
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
    }
}
