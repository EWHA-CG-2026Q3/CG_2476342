using UnityEngine;

// 각 개체가 조금씩 다른 시점에 같은 굽이를 지나면서 앞에서 뒤로 방향 전환이 이어진다.
[DisallowMultipleComponent]
public sealed class SardineSchool : MonoBehaviour
{
    [Min(8f)] public float lapSeconds = 18.4f;
    [HideInInspector] public Transform[] fish;
    [HideInInspector] public bool reversedMesh;

    // 경로 위의 시차(라디안), 좌우 폭, 높이, 몸길이(m). 회전할 때도 간격이 남도록 지정했다.
    static readonly Vector4[] Formation = {
        new Vector4(0.61000f, -0.01000f, 0.03200f, 0.31700f),
        new Vector4(0.58493f, 0.12294f, -0.03572f, 0.30470f),
        new Vector4(0.47514f, -0.00795f, -0.13959f, 0.33371f),
        new Vector4(0.39770f, 0.07184f, 0.15197f, 0.29666f),
        new Vector4(0.38968f, -0.17353f, -0.00304f, 0.32910f),
        new Vector4(0.27930f, -0.04391f, 0.22454f, 0.32317f),
        new Vector4(0.22983f, 0.11449f, -0.10692f, 0.27390f),
        new Vector4(0.19683f, 0.19413f, 0.04617f, 0.32281f),
        new Vector4(0.12642f, 0.05646f, 0.03768f, 0.27368f),
        new Vector4(0.10791f, 0.12277f, 0.18953f, 0.32597f),
        new Vector4(0.08343f, -0.14093f, 0.09148f, 0.31270f),
        new Vector4(0.04241f, -0.14497f, -0.18645f, 0.27629f),
        new Vector4(-0.03401f, 0.04717f, -0.24163f, 0.32872f),
        new Vector4(-0.08346f, -0.01404f, -0.04139f, 0.33358f),
        new Vector4(-0.12275f, -0.05690f, 0.22188f, 0.27089f),
        new Vector4(-0.14581f, 0.15683f, -0.15712f, 0.32040f),
        new Vector4(-0.16419f, 0.14060f, 0.02826f, 0.30493f),
        new Vector4(-0.31210f, -0.19650f, 0.04152f, 0.32048f),
        new Vector4(-0.31618f, -0.04480f, -0.17949f, 0.27420f),
        new Vector4(-0.43195f, 0.06071f, 0.18226f, 0.30523f),
        new Vector4(-0.44064f, -0.08266f, 0.08796f, 0.30367f),
        new Vector4(-0.45813f, 0.10430f, -0.10994f, 0.28291f),
        new Vector4(-0.47183f, 0.16295f, 0.03981f, 0.31661f),
        new Vector4(-0.64000f, 0.02000f, -0.02900f, 0.29400f)
    };
    public static int Count => Formation.Length;
    float elapsed;

    void Update()
    {
        elapsed += Time.deltaTime;
        Pose(elapsed);
    }

    static Vector3 Position(float time, float rate, Vector4 slot)
    {
        float a = time * rate + 2.2f + slot.x + .014f * Mathf.Sin(2f*time + 3f*slot.x + slot.y);
        float s = Mathf.Sin(a), c = Mathf.Cos(a);
        float radius = 1f + slot.y + .017f * Mathf.Sin(3f*a + 4.2f*slot.z);
        // 가오리가 올라오는 앞쪽에서 무리 전체가 위로 솟았다가 반대편에서 낮아진다.
        float y = .128f*c + .14f*s + .075f*Mathf.Cos(2f*(a-.78f)) + slot.z
                + .02f * Mathf.Cos(4f*a + 7f*slot.y);
        return new Vector3(radius * 1.80f*c, y, radius * (1.68f*s - .80f*c));
    }

    public void Pose(float seconds)
    {
        if (fish == null) return;
        float rate = 2f*Mathf.PI / Mathf.Max(8f, lapSeconds);
        Quaternion correction = reversedMesh ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
        for (int i = 0; i < Mathf.Min(fish.Length, Count); i++)
        {
            Transform tr = fish[i];
            if (!tr) continue;
            Vector4 slot = Formation[i];
            Vector3 p = Position(seconds, rate, slot);
            Vector3 tangent = Position(seconds+.02f, rate, slot) - Position(seconds-.02f, rate, slot);
            Vector3 ahead = Position(seconds+.32f, rate, slot) - p;
            float bank = Mathf.Clamp(-Vector3.SignedAngle(tangent, ahead, Vector3.up)*1.8f, -16f, 16f);
            bank += 3.8f * Mathf.Sin(seconds*2.8f + i*2.4f);
            Quaternion rotation = Quaternion.LookRotation(tangent) * Quaternion.Euler(0,0,bank);
            tr.SetLocalPositionAndRotation(p, rotation * correction);
        }
    }

    public void SetInitialPose()
    {
        for (int i = 0; i < Count; i++)
            fish[i].localScale = Vector3.one * Formation[i].w;
        Pose(0f);
    }
}
