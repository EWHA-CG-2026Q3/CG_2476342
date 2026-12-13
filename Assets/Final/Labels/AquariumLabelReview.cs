using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Splines;

// L로 이름표를 켠 상태에서만 G로 30초 확인 구간 시작. 수동 관람과 T 투어는 그대로 둔다.
[DisallowMultipleComponent, RequireComponent(typeof(AquariumTour))]
public sealed class AquariumLabelReview : MonoBehaviour
{
    [System.Serializable]
    public struct Shot
    {
        public FinalLabel subject;
        public Vector3 eye;
        public float aimHeight;
        public float fov;
    }

    [Header("L 켜기 → G 30초 확인   |   G / L / Esc 종료")]
    public Shot[] shots;
    const float ReviewSeconds = 30f;
    AquariumTour tour;
    AquariumWalk walk;
    CharacterController body;
    Camera view;
    Pose previousPose;
    float previousFov;
    CursorLockMode previousLock;
    float elapsed;
    bool running;

    void Start()
    {
        tour = GetComponent<AquariumTour>();
        view = tour.view;
        if (view) walk = view.GetComponent<AquariumWalk>();
    }

    void LateUpdate()
    {
        var keys = Keyboard.current;
        bool toggle = keys != null && keys.gKey.wasPressedThisFrame;
        if (!running)
        {
            // T 투어 도중에는 보행이 꺼져 있어 카메라를 가져오지 않는다.
            if (!toggle || !FinalLabel.Visible || !walk || !walk.enabled || shots == null || shots.Length == 0) return;
            previousPose = new Pose(view.transform.position, view.transform.rotation);
            previousFov = view.fieldOfView;
            previousLock = Cursor.lockState;
            body = view.GetComponent<CharacterController>();
            if (body && !body.enabled) body = null;
            if (body) body.enabled = false;
            walk.enabled = false;
            elapsed = 0;
            running = true;
        }
        else
        {
            elapsed += Time.unscaledDeltaTime;
            bool escape = keys != null && keys.escapeKey.wasPressedThisFrame;
            if (escape || toggle || !FinalLabel.Visible || elapsed >= ReviewSeconds)
            {
                StopReview(escape);
                return;
            }
        }

        float duration = ReviewSeconds / shots.Length;
        int i = Mathf.Min((int)(elapsed / duration), shots.Length - 1);
        Shot shot = shots[i];
        if (!shot.subject || !view) { StopReview(false); return; }
        FinalLabel.Focus = shot.subject;
        if (shot.subject.gameObject == gameObject)
        {
            // 경로 항목에서는 실제 관람 스플라인의 입구 구간을 재생한다.
            float t = elapsed - i * duration;
            Vector3 eye = tour.GetComponent<SplineContainer>().EvaluatePosition(tour.travel.Evaluate(t));
            var rotation = tour.transform.rotation * Quaternion.Euler(tour.pitch.Evaluate(t), tour.yaw.Evaluate(t), 0);
            view.transform.SetPositionAndRotation(eye, rotation);
            view.fieldOfView = tour.fieldOfView.Evaluate(t);
        }
        else
        {
            // 흰동가리처럼 움직이는 대상은 현재 위치를 따라간다.
            Vector3 aim = shot.subject.transform.position + Vector3.up * shot.aimHeight;
            view.transform.SetPositionAndRotation(shot.eye, Quaternion.LookRotation(aim - shot.eye));
            view.fieldOfView = shot.fov;
        }
    }

    void StopReview(bool unlock)
    {
        running = false;
        FinalLabel.Focus = null;
        FinalLabel.Visible = false;
        if (view)
        {
            view.transform.SetPositionAndRotation(previousPose.position, previousPose.rotation);
            view.fieldOfView = previousFov;
        }
        if (body) body.enabled = true;
        if (walk) walk.enabled = true;
        Cursor.lockState = unlock ? CursorLockMode.None : previousLock;
    }

    void OnDisable()
    {
        if (running) StopReview(true);
    }
}
