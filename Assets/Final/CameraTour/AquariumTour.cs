using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Splines;

// 기존 보행 카메라를 잠시 빌려서 같은 조명과 후처리로 관람한다.
[RequireComponent(typeof(SplineContainer)), DisallowMultipleComponent]
[DefaultExecutionOrder(-50)]
public sealed class AquariumTour : MonoBehaviour
{
    [Header("T 시작 / 복귀    Space 일시정지    ← → 5초 이동")]
    public Camera view;
    [Min(1f)] public float duration = 90f;
    public bool startOnPlay;

    [Header("경로 진행률과 구도 (가로축은 원본 영상의 초)")]
    public AnimationCurve travel;
    public AnimationCurve yaw;
    public AnimationCurve pitch;
    public AnimationCurve fieldOfView;

    SplineContainer path;
    AquariumWalk walk;
    CharacterController body;
    Pose previousPose;
    float previousFov;
    CursorLockMode previousLock;
    bool touring, paused;
    float elapsed;

    void Start()
    {
        path = GetComponent<SplineContainer>();
        if (!view || !view.TryGetComponent(out walk) || path.Spline == null ||
            path.Spline.Count < 2 || travel.length < 2)
        {
            Debug.LogWarning("Aquarium Tour: check the camera, spline and timing.", this);
            enabled = false;
            return;
        }
        if (startOnPlay) Begin();
    }

    void Begin()
    {
        if (!walk.enabled) return;
        previousPose = new Pose(view.transform.position, view.transform.rotation);
        previousFov = view.fieldOfView;
        previousLock = Cursor.lockState;
        // AquariumWalk.Awake에서 생성한 컨트롤러가 카메라를 바닥으로 끌지 않게 한다.
        body = view.GetComponent<CharacterController>();
        if (body && !body.enabled) body = null;
        if (body) body.enabled = false;
        walk.enabled = false;
        touring = true;
        paused = false;
        elapsed = 0f;
        Frame();
    }

    void Update()
    {
        var keys = Keyboard.current;
        if (!touring)
        {
            if (keys != null && keys.tKey.wasPressedThisFrame) Begin();
            return;
        }

        float jump = 0f;
        if (keys != null)
        {
            if (keys.escapeKey.wasPressedThisFrame || keys.tKey.wasPressedThisFrame ||
                keys.wKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame ||
                keys.sKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame)
            {
                Restore(keys.escapeKey.wasPressedThisFrame);
                return;
            }
            if (keys.spaceKey.wasPressedThisFrame) paused = !paused;
            if (keys.leftArrowKey.wasPressedThisFrame) jump = -5f;
            if (keys.rightArrowKey.wasPressedThisFrame) jump = 5f;
        }

        if (paused && jump == 0f) return;
        elapsed = Mathf.Clamp(elapsed + (jump != 0f ? jump : Time.deltaTime), 0f, duration);
        Frame();
        // 녹화가 끝날 때 입구로 튀지 않도록 마지막 구도를 유지한다.
        if (elapsed >= duration) paused = true;
    }

    void Frame()
    {
        float t = elapsed / Mathf.Max(1f, duration) * travel[travel.length - 1].time;
        // 이동 접선과 시선을 분리해 옆으로 움직이면서도 수조를 바라본다.
        Vector3 position = path.EvaluatePosition(travel.Evaluate(t));
        var rotation = transform.rotation * Quaternion.Euler(pitch.Evaluate(t), yaw.Evaluate(t), 0f);
        view.transform.SetPositionAndRotation(position, rotation);
        view.fieldOfView = fieldOfView.Evaluate(t);
    }

    void Restore(bool unlock)
    {
        touring = false;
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
        if (touring) Restore(true);
    }
}
