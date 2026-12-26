using UnityEngine;
using UnityEngine.UI;

namespace UI.Transitions
{
    [AddComponentMenu("UI/Iris Transition Graphic")]
    public class IrisTransitionGraphic : MaskableGraphic
    {
        [SerializeField, Range(0f, 1f)] private float openness = 1f;
        [SerializeField, Range(32, 256)] private int segments = 128;
        [SerializeField, Min(0f)] private float edgeSoftness = 2f;

        public float Openness
        {
            get => openness;
            set { openness = Mathf.Clamp01(value); SetVerticesDirty(); }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (openness >= 1f) return;

            Rect rect = GetPixelAdjustedRect();
            Color32 opaque = color;
            if (openness <= 0f)
            {
                AddQuad(vh, new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMin, rect.yMax),
                    new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMax, rect.yMin), opaque, opaque);
                return;
            }

            Vector2 center = rect.center;
            float openRadius = (rect.size.magnitude * 0.5f + edgeSoftness) / Mathf.Cos(Mathf.PI / segments);
            float radius = openRadius * openness;
            float outerRadius = openRadius + edgeSoftness + 2f;
            Color32 transparent = opaque;
            transparent.a = 0;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                float nextAngle = (i + 1) * Mathf.PI * 2f / segments;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 nextDirection = new Vector2(Mathf.Cos(nextAngle), Mathf.Sin(nextAngle));
                AddQuad(vh, center + direction * radius, center + direction * (radius + edgeSoftness),
                    center + nextDirection * (radius + edgeSoftness), center + nextDirection * radius, transparent, opaque);
                AddQuad(vh, center + direction * (radius + edgeSoftness), center + direction * outerRadius,
                    center + nextDirection * outerRadius, center + nextDirection * (radius + edgeSoftness), opaque, opaque);
            }
        }

        private static void AddQuad(VertexHelper vh, Vector2 inner, Vector2 outer, Vector2 nextOuter, Vector2 nextInner, Color32 innerColor, Color32 outerColor)
        {
            int index = vh.currentVertCount;
            vh.AddVert(inner, innerColor, Vector2.zero);
            vh.AddVert(outer, outerColor, Vector2.zero);
            vh.AddVert(nextOuter, outerColor, Vector2.zero);
            vh.AddVert(nextInner, innerColor, Vector2.zero);
            vh.AddTriangle(index, index + 1, index + 2);
            vh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
