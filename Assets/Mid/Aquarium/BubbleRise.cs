using UnityEngine;

public class BubbleRise : MonoBehaviour
{
    [Min(0.01f)] public float riseSpeed = 0.5f;
    public float bottomHeight = 0.1f;
    public float topHeight = 2.5f;
    [Min(0.01f)] public float bottomScale = 0.7f;
    [Min(0.01f)] public float topScale = 1.3f;

    private Vector3 initialPosition;
    private Vector3 initialScale;
    private float height;

    void Start()
    {
        // 기존 기포의 배치와 크기를 기준으로 사용한다.
        initialPosition = transform.localPosition;
        initialScale = transform.localScale;
        height = initialPosition.y;
        ApplyTransform();
    }

    void Update()
    {
        float range = Mathf.Max(0.001f, topHeight - bottomHeight);
        height = bottomHeight + Mathf.Repeat(
            height - bottomHeight + riseSpeed * Time.deltaTime, range);
        ApplyTransform();
    }

    void ApplyTransform()
    {
        // 상승할수록 기포가 팽창한다.
        float progress = Mathf.InverseLerp(bottomHeight, topHeight, height);
        float factor = Mathf.Lerp(bottomScale, topScale, progress);

        // S: 크기 변환, T: 이동 변환. T * S는 크기 변환 후 이동을 뜻한다.
        Matrix4x4 S = Matrix4x4.Scale(initialScale * factor);
        Matrix4x4 T = Matrix4x4.Translate(
            new Vector3(initialPosition.x, height, initialPosition.z));
        Matrix4x4 model = T * S;

        // 결합 행렬로부터 위치와 크기를 구해 실제 오브젝트에 적용한다.
        transform.localPosition = model.MultiplyPoint3x4(Vector3.zero);
        transform.localScale = model.MultiplyVector(Vector3.one);
    }
}
