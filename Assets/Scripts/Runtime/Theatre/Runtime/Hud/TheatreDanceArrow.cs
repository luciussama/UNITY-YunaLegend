using UnityEngine;
using UnityEngine.UI;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>Font-independent UI arrow. The light silhouette keeps the black down arrow readable.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TheatreDanceArrow : MaskableGraphic
    {
        public TheatreDanceDirection Direction { get; set; }
        private bool showArrow = true;
        private float illumination;

        public bool ShowArrow
        {
            get => showArrow;
            set
            {
                if (showArrow == value)
                {
                    return;
                }
                showArrow = value;
                SetVerticesDirty();
            }
        }

        public float Illumination
        {
            get => illumination;
            set
            {
                if (Mathf.Approximately(illumination, value))
                {
                    return;
                }
                illumination = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            if (!showArrow)
            {
                return;
            }
            if (illumination > 0f)
            {
                Draw(vertices, 1.32f, new Color(1f, 0.96f, 0.83f, illumination * 0.45f));
            }
            Draw(vertices, 1.13f, new Color(1f, 0.96f, 0.83f, 1f));
            Draw(vertices, 1f, Color.Lerp(color, Color.white, illumination * 0.8f));
        }

        private void Draw(VertexHelper vertices, float scale, Color tint)
        {
            Vector2[] points =
            {
                new Vector2(-0.13f, -0.4f), new Vector2(0.13f, -0.4f),
                new Vector2(0.13f, 0.04f), new Vector2(-0.13f, 0.04f),
                new Vector2(-0.4f, 0f), new Vector2(0.4f, 0f), new Vector2(0f, 0.42f)
            };
            float angle = Direction == TheatreDanceDirection.Left ? 90f
                : Direction == TheatreDanceDirection.Right ? -90f
                : Direction == TheatreDanceDirection.Down ? 180f : 0f;
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
            Rect rect = rectTransform.rect;
            float size = Mathf.Min(rect.width, rect.height) * scale;
            int start = vertices.currentVertCount;
            foreach (Vector2 point in points)
            {
                Vector3 vertex = rotation * (Vector3)(point * size);
                vertex += (Vector3)rect.center;
                vertices.AddVert(vertex, tint, Vector2.zero);
            }
            vertices.AddTriangle(start, start + 1, start + 2);
            vertices.AddTriangle(start, start + 2, start + 3);
            vertices.AddTriangle(start + 4, start + 5, start + 6);
        }
    }
}
