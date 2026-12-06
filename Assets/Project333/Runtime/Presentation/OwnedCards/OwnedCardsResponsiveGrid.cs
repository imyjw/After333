using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.OwnedCards
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(GridLayoutGroup))]
    public sealed class OwnedCardsResponsiveGrid : MonoBehaviour
    {
        [SerializeField] private Vector2 _maximumCellSize = new Vector2(240f, 355f);
        [SerializeField] private Vector2 _spacing = new Vector2(16f, 24f);
        [SerializeField] private int _columns = 5;
        [SerializeField] private int _rows = 2;

        // The controller sets the page shape (5x2 since 2026-12-02) and the largest card cell.
        public void Configure(int columns, int rows, Vector2 maximumCellSize)
        {
            _columns = Mathf.Max(1, columns);
            _rows = Mathf.Max(1, rows);
            _maximumCellSize = maximumCellSize;
        }

        public void Configure(int columns, int rows, Vector2 maximumCellSize, Vector2 spacing)
        {
            Configure(columns, rows, maximumCellSize);
            _spacing = Vector2.Max(Vector2.zero, spacing);
        }

        private void LateUpdate()
        {
            var grid = GetComponent<GridLayoutGroup>();
            var rect = ((RectTransform)transform).rect;
            var width = Mathf.Max(1f, rect.width - grid.padding.horizontal);
            var height = Mathf.Max(1f, rect.height - grid.padding.vertical);
            var maximum = Vector2.Max(Vector2.one, _maximumCellSize);
            var gap = Vector2.Max(Vector2.zero, _spacing);
            var columns = Mathf.Max(1, _columns);
            var rows = Mathf.Max(1, _rows);
            var scale = Mathf.Min(1f, width / (columns * maximum.x + (columns - 1) * gap.x),
                height / (rows * maximum.y + (rows - 1) * gap.y));
            var size = maximum * Mathf.Max(0.001f, scale);
            var spacing = gap * Mathf.Max(0.001f, scale);
            if ((grid.cellSize - size).sqrMagnitude < 0.01f && (grid.spacing - spacing).sqrMagnitude < 0.01f)
                return;
            grid.cellSize = size;
            grid.spacing = spacing;
        }
    }
}
