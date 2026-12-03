using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UIの角丸矩形を、Canvas用のメッシュとして描画する。
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class RoundedRectGraphic : MaskableGraphic
{
    [SerializeField] private float radius = 20f;
    [SerializeField, Range(2, 32)] private int cornerSegments = 8;

    public float Radius
    {
        get => radius;
        set
        {
            radius = Mathf.Max(0f, value);
            SetVerticesDirty();
        }
    }

    public int CornerSegments
    {
        get => cornerSegments;
        set
        {
            cornerSegments = Mathf.Clamp(value, 2, 32);
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = rectTransform.rect;

        float width = rect.width;
        float height = rect.height;

        if (width <= 0 || height <= 0)
            return;

        // 狭い矩形でも両側の角が重ならないよう、半径を短辺の半分以下にする。
        float r = Mathf.Min(radius, width * 0.5f, height * 0.5f);

        AddRoundedRect(vh, rect, r, cornerSegments);
    }

    private void AddRoundedRect(VertexHelper vh, Rect rect, float r, int segments)
    {
        Vector2 center = rect.center;

        int centerIndex = vh.currentVertCount;
        vh.AddVert(center, color, Vector2.zero);

        float left = rect.xMin + r;
        float right = rect.xMax - r;
        float bottom = rect.yMin + r;
        float top = rect.yMax - r;

        System.Collections.Generic.List<int> outerVerts = new();

        AddCorner(vh, outerVerts, new Vector2(right, top), 0f, 90f, r, segments);
        AddCorner(vh, outerVerts, new Vector2(left, top), 90f, 180f, r, segments);
        AddCorner(vh, outerVerts, new Vector2(left, bottom), 180f, 270f, r, segments);
        AddCorner(vh, outerVerts, new Vector2(right, bottom), 270f, 360f, r, segments);

        // 中心と隣り合う外周の2点で三角形を作り、最後の点を先頭につないで閉じる。
        for (int i = 0; i < outerVerts.Count; i++)
        {
            int next = (i + 1) % outerVerts.Count;

            vh.AddTriangle(
                centerIndex,
                outerVerts[i],
                outerVerts[next]
            );
        }
    }

    private void AddCorner(
        VertexHelper vh,
        System.Collections.Generic.List<int> indices,
        Vector2 cornerCenter,
        float startAngle,
        float endAngle,
        float radius,
        int segments)
    {
        // 角の円弧を指定数に分割し、両端を含めて外周の頂点を追加する。
        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;
            float angle = Mathf.Lerp(startAngle, endAngle, t) * Mathf.Deg2Rad;

            Vector2 pos = cornerCenter +
                new Vector2(
                    Mathf.Cos(angle),
                    Mathf.Sin(angle)
                ) * radius;

            indices.Add(vh.currentVertCount);
            vh.AddVert(pos, color, Vector2.zero);
        }
    }
}
