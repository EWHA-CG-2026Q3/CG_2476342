using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_EDITOR
using UnityEditor;
#endif

// 수업 S30_Final/FinalLabel.cs 기반. L로 전체 표시 전환, Scene 뷰에서는 Gizmos로 확인.
[DisallowMultipleComponent]
public class FinalLabel : MonoBehaviour
{
    [SerializeField] string label = "코드 메시: 별 기둥";
    [SerializeField] Vector3 offset = new Vector3(0f, 1.5f, 0f);
    [SerializeField, Min(0)] float maxDistance = 0f;

    public static bool Visible { get; set; }
    public static FinalLabel Focus { get; set; }
    static int lastToggleFrame, layoutFrame;
    static readonly List<Rect> occupied = new List<Rect>();
    GUIStyle gameStyle;

    // 도메인 리로드가 꺼져 있어도 매번 L을 한 번 눌러 확인을 시작한다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetDisplay()
    {
        Visible = false;
        Focus = null;
        lastToggleFrame = layoutFrame = -1;
        occupied.Clear();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame
            && lastToggleFrame != Time.frameCount)
        {
            Visible = !Visible;
            lastToggleFrame = Time.frameCount;
        }
    }

    void OnGUI()
    {
        if (!Visible || (Focus && Focus != this) || Event.current.type != EventType.Repaint) return;
        Camera cam = Camera.main;
        if (!cam) return;

        Vector3 anchor = transform.position + offset;
        if (!Focus && maxDistance > 0 && (anchor - cam.transform.position).sqrMagnitude > maxDistance * maxDistance)
            return;
        Vector3 p = cam.WorldToScreenPoint(anchor);
        if (p.z < cam.nearClipPlane || p.x < 0 || p.x > Screen.width || p.y < 0 || p.y > Screen.height)
            return;

        if (layoutFrame != Time.frameCount)
        {
            layoutFrame = Time.frameCount;
            occupied.Clear();
        }

        if (gameStyle == null) gameStyle = MakeStyle(GUI.skin.label);
        int font = Mathf.Clamp(Mathf.RoundToInt(Screen.height * .028f), 13, 48);
        gameStyle.fontSize = font;
        var content = new GUIContent(label);
        Vector2 size = gameStyle.CalcSize(content);
        float margin = font * .6f;
        float width = Mathf.Min(size.x + font, Screen.width - 2 * margin);
        float height = size.y + font * .4f;
        float x = Mathf.Clamp(p.x - width / 2, margin, Screen.width - width - margin);
        float y = Mathf.Clamp(Screen.height - p.y - height / 2, margin, Screen.height - height - margin);

        // 가까운 두 대상은 기준 위치에서 위아래로 한 줄씩 빈 자리를 찾는다.
        for (int i = 0; i <= occupied.Count * 2; ++i)
        {
            int row = (i % 2 == 0) ? i / 2 : -(i + 1) / 2;
            var rect = new Rect(x, y + row * (height + margin / 2), width, height);
            if (rect.yMin < margin || rect.yMax > Screen.height - margin || Overlaps(rect)) continue;
            occupied.Add(rect);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                new Color(.015f, .04f, .09f, .86f), 0, font * .32f);
            GUI.Label(rect, content, gameStyle);
            break;
        }
    }

    static bool Overlaps(Rect rect)
    {
        foreach (var other in occupied)
            if (other.Overlaps(rect)) return true;
        return false;
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        // Game 뷰에서 Gizmos가 켜져 있어도 L을 끄면 이름표가 남지 않는다.
        if (Camera.current && Camera.current.cameraType == CameraType.SceneView)
            Handles.Label(transform.position + offset, label, MakeStyle(EditorStyles.boldLabel));
    }
#endif

    static GUIStyle MakeStyle(GUIStyle baseStyle)
    {
        GUIStyle style = new GUIStyle(baseStyle);
        style.fontSize = 18;
        style.normal.textColor = Color.white;
        style.alignment = TextAnchor.MiddleCenter;
        return style;
    }
}
