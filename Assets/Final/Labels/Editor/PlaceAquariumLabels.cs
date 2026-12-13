using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

static class PlaceAquariumLabels
{
    const string Menu = "Tools/Place Aquarium Labels";

    [MenuItem(Menu, true)]
    static bool CanPlace() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        SceneManager.GetActiveScene().path == "Assets/Final/AquariumWalk_Final.unity";

    [MenuItem(Menu)]
    static void Place()
    {
        // 발표자료의 항목 이름과 대상. 촬영 순서는 입구에서 두 수조까지의 동선 순서.
        var items = new (string name, string label, Vector3 offset, float range, Vector3 eye, float aimHeight, float fov)[]
        {
            ("Aquarium Tour", "[기말] ⑥ 카메라 경로: 복도 스플라인 경로",
                new Vector3(0, 1.96f, -.6f), 6, Vector3.zero, 0, 60),
            ("Jellyfish - Straight", "[기말] 심화: 데칼: 바닥의 생물과 화살표",
                new Vector3(0, .08f, 1.02f), 6.5f, new Vector3(-.24f, 1.60f, -3.50f), 0, 46),
            ("Hall Handrail", "[기말] 심화: 반사 또는 VFX: 금속 난간의 반사",
                Vector3.up * .32f, 7.2f, new Vector3(-1.13f, 1.36f, -1.48f), .02f, 43),
            ("Coral - Side Window", "[기말] ⑤ 조명 1: 산호의 밝은 끝과 그늘",
                Vector3.up * 1.04f, 4.3f, new Vector3(1.19f, 1.24f, -1.38f), .43f, 47),
            ("FishSchool", "[중간] ④ 변환: 흰동가리 무리의 회전",
                Vector3.up * .64f, 6.5f, new Vector3(.95f, 1.58f, .15f), 0, 39),
            ("Moon Jelly - Local Volume", "[기말] 심화: 포스트프로세싱: 해파리 수조 색 보정",
                new Vector3(0, 1.09f, 1.5f), 5.3f, new Vector3(-.19f, 1.68f, 5.58f), 0, 55),
            ("Moon Jelly 03", "[기말] ⑤ 조명 2: 해파리의 테두리 빛",
                Vector3.up * .39f, 5.6f, new Vector3(-.97f, 1.59f, 6.49f), -.08f, 32),
            ("Moon Jelly 01", "[기말] ⑥ 곡면 메시: 해파리의 우산 곡면",
                Vector3.up * .56f, 5.6f, new Vector3(-.1f, 1.96f, 6.46f), -.14f, 38),
            ("Moon Jelly Sign", "[기말] ProBuilder 메시: 해파리 안내판",
                Vector3.up * 1.37f, 4.3f, new Vector3(1.26f, 1.52f, 6.03f), .73f, 51),
            ("BubbleEmitter", "[중간] 추가 요소: 기포 분출기와 기포",
                Vector3.up * 2.30f, 5.6f, new Vector3(4.37f, 1.98f, 5.77f), 1.08f, 50),
            ("Coral - Staghorn", "[기말] 코드 메시: 사슴뿔산호의 가지",
                Vector3.up * 1.47f, 5.2f, new Vector3(6.86f, 1.41f, 5.42f), .60f, 47),
            ("Starfish", "[중간] ① 반복문 메시: 다섯 팔 불가사리",
                Vector3.up * .57f, 4.7f, new Vector3(5.59f, 1.51f, 6.09f), 0, 44)
        };

        var objects = new GameObject[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            var go = GameObject.Find(items[i].name);
            if (!go || go.scene != SceneManager.GetActiveScene())
            {
                EditorUtility.DisplayDialog(Menu, "대상을 찾을 수 없습니다. " + items[i].name, "확인");
                return;
            }
            objects[i] = go;
        }
        if (!objects[0].TryGetComponent(out AquariumTour tour) || !tour.view) return;
        if (objects[0].TryGetComponent(out AquariumLabelReview existing))
        {
            Selection.activeObject = existing;
            return;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Place Aquarium Labels");
        var shots = new AquariumLabelReview.Shot[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            var go = objects[i];
            var item = items[i];
            if (!go.TryGetComponent(out FinalLabel tag)) tag = Undo.AddComponent<FinalLabel>(go);
            using (var so = new SerializedObject(tag))
            {
                so.FindProperty("label").stringValue = item.label;
                so.FindProperty("offset").vector3Value = item.offset;
                so.FindProperty("maxDistance").floatValue = item.range;
                so.ApplyModifiedProperties();
            }
            shots[i] = new AquariumLabelReview.Shot {
                subject = tag, eye = item.eye, aimHeight = item.aimHeight, fov = item.fov
            };
        }
        var review = Undo.AddComponent<AquariumLabelReview>(objects[0]);
        Undo.RecordObject(review, "Set review shots");
        review.shots = shots;
        EditorUtility.SetDirty(review);
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(objects[0].scene);
        Selection.activeGameObject = objects[0];
        SceneView.RepaintAll();
    }
}
