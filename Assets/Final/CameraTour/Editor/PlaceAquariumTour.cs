using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
using Unity.Mathematics;

static class PlaceAquariumTour
{
    const string Menu = "Tools/Place Aquarium Tour";
    const string Name = "Aquarium Tour";

    [MenuItem(Menu, true)]
    static bool CanPlace() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        SceneManager.GetActiveScene().path == "Assets/Final/AquariumWalk_Final.unity";

    [MenuItem(Menu)]
    static void Place()
    {
        var existing = GameObject.Find(Name);
        if (existing)
        {
            Selection.activeGameObject = existing;
            return;
        }
        var camera = Camera.main;
        if (!camera || !camera.TryGetComponent(out AquariumWalk _))
        {
            EditorUtility.DisplayDialog(Name, "Check Main Camera and AquariumWalk.", "OK");
            return;
        }

        // 초, 관람객 위치(x, y, z), 좌우각, 아래로 숙이는 각, 수직 시야각
        var shots = new (float sec, float x, float y, float z, float yaw, float pitch, float fov)[]
        {
            // 입구, 해파리 바닥 표시, 난간에 비친 빛과 벽면 전시
            ( 0,  0.00f, 1.62f, -6.00f,   0,   0, 60),
            ( 4, -0.27f, 1.47f, -4.20f,   0,  26, 54),
            ( 6, -0.66f, 1.29f, -3.53f, -23,  18, 54),
            ( 9, -1.12f, 1.24f, -2.96f, -43,   2, 55),
            (11, -1.08f, 1.41f, -2.42f, -30,  -1, 55),

            // 작은 관람창. 산호의 면을 가까이서 보고 물고기 무리 쪽으로 시선을 올린다.
            (14, -0.51f, 1.54f, -2.00f,  14,   2, 58),
            (18,  0.58f, 1.41f, -1.65f,  73,   6, 49),
            (21,  1.26f, 1.22f, -1.32f,  85,   9, 43),
            (24,  1.29f, 1.25f, -0.79f,  98,   8, 43),
            (28,  0.97f, 1.48f,  0.32f,  90,   0, 53),
            (31,  0.69f, 1.59f,  1.20f,  70,  -2, 55),

            // 코너로 진입해 보라색 수조 전체에서 중앙 해파리까지 접근한다.
            (35,  0.13f, 1.57f,  2.35f,  14,  12, 58),
            (38, -0.10f, 1.51f,  3.31f,   9,  15, 55),
            (41, -0.36f, 1.56f,  4.35f,   4,   4, 49),
            (44, -0.54f, 1.74f,  5.23f,   5,  -2, 43),
            (48, -0.51f, 1.90f,  6.10f,   6,  -1, 38),
            (51, -0.10f, 1.96f,  6.46f,  -1,   0, 37),
            (54,  0.54f, 1.80f,  6.39f,  -9,   1, 42),

            // 안내판의 기둥과 패널, 바닥 가오리 화살표를 거쳐 우측으로 회전한다.
            (57,  1.06f, 1.57f,  6.02f,   3,  10, 52),
            (60,  1.31f, 1.46f,  6.29f,  14,  15, 44),
            (62,  1.33f, 1.44f,  6.45f,  15,  15, 43),
            (65,  0.28f, 1.49f,  5.46f,  36,  27, 59),
            (67, -0.52f, 1.57f,  5.69f,  72,  49, 58),
            (69, -0.26f, 1.54f,  6.52f, 113,  41, 57),

            // 큰 창을 옆으로 훑고, 불가사리와 큰 산호를 지나 수조 전경으로 마친다.
            (72,  1.34f, 1.64f,  7.04f, 124,   1, 57),
            (75,  3.38f, 1.66f,  6.90f, 142,  -2, 54),
            (78,  4.85f, 1.53f,  6.40f, 157,   0, 49),
            (80,  5.66f, 1.41f,  5.94f, 168,   3, 45),
            (83,  6.70f, 1.35f,  5.22f, 180,   4, 39),
            (85,  6.98f, 1.43f,  5.40f, 186,   4, 41),
            (90,  5.36f, 1.82f,  7.79f, 182,  -2, 58)
        };

        var go = new GameObject(Name);
        var container = go.AddComponent<SplineContainer>();
        var spline = new Spline(shots.Length);
        foreach (var s in shots)
            spline.Add(new float3(s.x, s.y, s.z), TangentMode.AutoSmooth);
        container.Spline = spline;

        var tour = go.AddComponent<AquariumTour>();
        tour.view = camera;
        tour.duration = shots[shots.Length - 1].sec;
        // 각 구간의 실제 길이를 반영한다. 등간격이 아닌 제어점에서도 속도가 부드럽게 변한다.
        tour.travel = Curve(i => spline.CurveToSplineT(i));
        tour.yaw = Curve(i => shots[i].yaw);
        tour.pitch = Curve(i => shots[i].pitch);
        tour.fieldOfView = Curve(i => shots[i].fov);

        Undo.RegisterCreatedObjectUndo(go, "Place Aquarium Tour");
        Selection.activeGameObject = go;
        SceneView.RepaintAll();

        AnimationCurve Curve(System.Func<int, float> value)
        {
            var keys = new Keyframe[shots.Length];
            for (int i = 0; i < shots.Length; i++)
                keys[i] = new Keyframe(shots[i].sec, value(i));
            var curve = new AnimationCurve(keys);
            for (int i = 1; i < keys.Length - 1; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            }
            return curve;
        }
    }
}
