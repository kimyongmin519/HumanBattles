using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    [RequireComponent(typeof(GridLayoutGroup))]
    public class UnitCardGridUI : MonoBehaviour
    {
        private GridLayoutGroup _grid;
        private RectTransform _rect;
        private float _width = -1f;

        private void Awake()
        {
            _grid = GetComponent<GridLayoutGroup>();
            _rect = (RectTransform)transform;
        }

        private void LateUpdate()
        {
            float width = _rect.rect.width;
            if (Mathf.Approximately(_width, width)) return;
            _width = width;
            float cellWidth = (width - _grid.padding.horizontal - (_grid.constraintCount - 1) * _grid.spacing.x) / _grid.constraintCount;
            _grid.cellSize = new Vector2(Mathf.Max(1f, cellWidth), _grid.cellSize.y);
        }
    }
}
