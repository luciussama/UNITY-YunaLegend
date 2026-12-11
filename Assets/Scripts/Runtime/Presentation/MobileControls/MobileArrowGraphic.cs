using UnityEngine;
using UnityEngine.UI;

namespace YunaLegend.Presentation
{
    /// <summary>Resolution-independent arrow, with no font or texture dependency.</summary>
    public sealed class MobileArrowGraphic : MaskableGraphic
    {
        public bool Right;

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            Rect rect = rectTransform.rect;
            float size = Mathf.Min(rect.width, rect.height);
            float sign = Right ? 1f : -1f;
            Vector2 center = rect.center;
            Vector2[] points =
            {
                new Vector2(-0.42f, -0.13f),
                new Vector2(0.02f, -0.13f),
                new Vector2(0.02f, 0.13f),
                new Vector2(-0.42f, 0.13f),
                new Vector2(-0.04f, -0.38f),
                new Vector2(0.42f, 0f),
                new Vector2(-0.04f, 0.38f)
            };
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 point = center + new Vector2(points[i].x * sign, points[i].y) * size;
                helper.AddVert(point, color, Vector2.zero);
            }
            helper.AddTriangle(0, 1, 2);
            helper.AddTriangle(0, 2, 3);
            helper.AddTriangle(4, 5, 6);
        }
    }
}
