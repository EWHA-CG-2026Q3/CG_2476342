using UnityEngine;

public class FishSchoolSwim : MonoBehaviour
{
    [Min(1f)] public float lapSeconds = 12f;

    private Vector3 startPosition;
    private float angle;

    void Start()
    {
        startPosition = transform.position;
    }

    void Update()
    {
        angle += 2f * Mathf.PI * Time.deltaTime / lapSeconds;

        // 타원형 이동 경로 계산
        float x = 1.1f * (1f - Mathf.Cos(angle));
        float z = 1.6f * Mathf.Sin(angle);

        Vector3 position = startPosition
            + new Vector3(x, 0f, z);

        // 진행 방향 계산
        Vector3 direction = new Vector3(
            1.1f * Mathf.Sin(angle),
            0f,
            1.6f * Mathf.Cos(angle)
        );

        Quaternion rotation = Quaternion.LookRotation(direction);

        // 이동 행렬과 회전 행렬 생성
        Matrix4x4 T = Matrix4x4.Translate(position);
        Matrix4x4 R = Matrix4x4.Rotate(rotation);

        // 이동과 회전의 복합 변환
        Matrix4x4 M = T * R;

        // 결합된 행렬을 오브젝트에 적용
        transform.position = M.MultiplyPoint3x4(Vector3.zero);
        transform.rotation = M.rotation;
    }
}
