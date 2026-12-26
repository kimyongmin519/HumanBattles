using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace KimLib.Helpers
{
    public class ColliderGizmo : MonoBehaviour
    {
        [SerializeField] private bool drawGizmos = true;
        [SerializeField] private Color gizmoColor = Color.green;

#if UNITY_EDITOR
        private readonly PhysicsShapeGroup2D _shapeGroup = new();

        private void OnDrawGizmos()
        {
            if (!drawGizmos) return;

            Matrix4x4 previousMatrix = Handles.matrix;
            Color previousColor = Handles.color;
            Handles.color = gizmoColor;

            foreach (Collider2D target in GetComponents<Collider2D>())
            {
                int shapeCount = target.GetShapes(_shapeGroup);
                Handles.matrix = _shapeGroup.localToWorldMatrix;
                for (int i = 0; i < shapeCount; i++) DrawShape(i);
            }

            Handles.matrix = previousMatrix;
            Handles.color = previousColor;
        }

        private void DrawShape(int shapeIndex)
        {
            PhysicsShape2D shape = _shapeGroup.GetShape(shapeIndex);
            if (shape.shapeType == PhysicsShapeType2D.Circle)
            {
                Handles.DrawWireDisc(_shapeGroup.GetShapeVertex(shapeIndex, 0), Vector3.forward, shape.radius);
                return;
            }

            if (shape.shapeType == PhysicsShapeType2D.Capsule)
            {
                DrawCapsule(_shapeGroup.GetShapeVertex(shapeIndex, 0), _shapeGroup.GetShapeVertex(shapeIndex, 1), shape.radius);
                return;
            }

            bool closed = shape.shapeType == PhysicsShapeType2D.Polygon;
            int edgeCount = closed ? shape.vertexCount : shape.vertexCount - 1;
            for (int i = 0; i < edgeCount; i++)
            {
                Vector2 start = _shapeGroup.GetShapeVertex(shapeIndex, i);
                Vector2 end = _shapeGroup.GetShapeVertex(shapeIndex, (i + 1) % shape.vertexCount);
                if (shape.radius == 0f)
                {
                    Handles.DrawLine(start, end);
                    continue;
                }

                if (!closed)
                {
                    DrawCapsule(start, end, shape.radius);
                    continue;
                }

                Vector2 direction = (end - start).normalized;
                Vector2 normal = new Vector2(direction.y, -direction.x);
                Vector2 previous = _shapeGroup.GetShapeVertex(shapeIndex, (i + shape.vertexCount - 1) % shape.vertexCount);
                Vector2 previousDirection = (start - previous).normalized;
                Vector2 previousNormal = new Vector2(previousDirection.y, -previousDirection.x);
                Handles.DrawLine(start + normal * shape.radius, end + normal * shape.radius);
                Handles.DrawWireArc(start, Vector3.forward, previousNormal, Vector2.SignedAngle(previousNormal, normal), shape.radius);
            }
        }

        private static void DrawCapsule(Vector2 start, Vector2 end, float radius)
        {
            if (start == end)
            {
                Handles.DrawWireDisc(start, Vector3.forward, radius);
                return;
            }

            Vector2 direction = (end - start).normalized;
            Vector2 normal = new Vector2(-direction.y, direction.x);
            Handles.DrawLine(start + normal * radius, end + normal * radius);
            Handles.DrawLine(start - normal * radius, end - normal * radius);
            Handles.DrawWireArc(start, Vector3.forward, normal, 180f, radius);
            Handles.DrawWireArc(end, Vector3.forward, -normal, 180f, radius);
        }
#endif
    }
}
