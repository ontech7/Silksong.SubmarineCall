using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SubmarineCall
{
    internal sealed class FrameLayout
    {
        public const int Columns = 6;
        private const int Padding = 4;

        public IReadOnlyList<Frame> Frames { get; }
        public int CellWidth { get; }
        public int CellHeight { get; }
        public int Rows { get; }
        public int SheetWidth => CellWidth * Columns;
        public int SheetHeight => CellHeight * Rows;

        private readonly Rect _bounds;
        private readonly float _pixelsPerUnit;

        private FrameLayout(List<Frame> frames, float pixelsPerUnit)
        {
            Frames = frames;
            _pixelsPerUnit = pixelsPerUnit;
            _bounds = Rect.MinMaxRect(
                frames.Min(f => f.Min.x), frames.Min(f => f.Min.y),
                frames.Max(f => f.Max.x), frames.Max(f => f.Max.y));
            CellWidth = Mathf.CeilToInt(_bounds.width * pixelsPerUnit) + 2 * Padding;
            CellHeight = Mathf.CeilToInt(_bounds.height * pixelsPerUnit) + 2 * Padding;
            Rows = Mathf.CeilToInt(frames.Count / (float)Columns);
        }

        public static FrameLayout Build(tk2dSpriteCollectionData collection, Texture atlas, string namePrefix)
        {
            var texelSize = new Vector2(atlas.width, atlas.height);

            var frames = collection.spriteDefinitions
                .Where(d => d != null && d.name != null && d.name.StartsWith(namePrefix))
                .Where(d => d.material != null && d.material.mainTexture == atlas)
                .Select(Frame.FromDefinition)
                .Where(f => f != null)
                .OrderBy(f => f.Name, System.StringComparer.Ordinal)
                .ToList();
            if (frames.Count == 0) return null;

            var densities = frames.Select(f => Vector2.Scale(f.UvRight, texelSize).magnitude / f.Size.x).OrderBy(d => d).ToList();
            return new FrameLayout(frames, densities[densities.Count / 2]);
        }

        public Vector2Int CellOrigin(int index)
        {
            int column = index % Columns;
            int row = index / Columns;
            return new Vector2Int(column * CellWidth, (Rows - 1 - row) * CellHeight);
        }

        public Vector2 LocalToCell(Vector2 local) => (local - _bounds.min) * _pixelsPerUnit + Vector2.one * Padding;

        public Vector2 CellToLocal(Vector2 cell) => _bounds.min + (cell - Vector2.one * Padding) / _pixelsPerUnit;

        internal sealed class Frame
        {
            public string Name { get; private set; }
            public Vector2 Min { get; private set; }
            public Vector2 Max { get; private set; }
            public Vector2 UvOrigin { get; private set; }
            public Vector2 UvRight { get; private set; }
            public Vector2 UvUp { get; private set; }
            public Vector2 Size => Max - Min;

            public static Frame FromDefinition(tk2dSpriteDefinition definition)
            {
                var positions = definition.positions;
                var uvs = definition.uvs;
                if (positions == null || uvs == null || positions.Length != 4 || uvs.Length != 4) return null;

                var min = new Vector2(positions.Min(p => p.x), positions.Min(p => p.y));
                var max = new Vector2(positions.Max(p => p.x), positions.Max(p => p.y));
                if (max.x - min.x < 1e-4f || max.y - min.y < 1e-4f) return null;

                Vector2? bottomLeft = null, bottomRight = null, topLeft = null;
                for (int i = 0; i < 4; i++)
                {
                    bool left = Mathf.Approximately(positions[i].x, min.x);
                    bool bottom = Mathf.Approximately(positions[i].y, min.y);
                    if (left && bottom) bottomLeft = uvs[i];
                    else if (bottom) bottomRight = uvs[i];
                    else if (left) topLeft = uvs[i];
                }
                if (bottomLeft == null || bottomRight == null || topLeft == null) return null;

                return new Frame
                {
                    Name = definition.name,
                    Min = min,
                    Max = max,
                    UvOrigin = bottomLeft.Value,
                    UvRight = bottomRight.Value - bottomLeft.Value,
                    UvUp = topLeft.Value - bottomLeft.Value,
                };
            }

            public bool Contains(Vector2 local) =>
                local.x >= Min.x && local.x <= Max.x && local.y >= Min.y && local.y <= Max.y;

            public Vector2 LocalToUv(Vector2 local)
            {
                var t = new Vector2((local.x - Min.x) / Size.x, (local.y - Min.y) / Size.y);
                return UvOrigin + t.x * UvRight + t.y * UvUp;
            }

            public bool TryUvToLocal(Vector2 uv, out Vector2 local)
            {
                local = default;
                float det = UvRight.x * UvUp.y - UvUp.x * UvRight.y;
                if (Mathf.Abs(det) < 1e-12f) return false;

                var d = uv - UvOrigin;
                float tx = (UvUp.y * d.x - UvUp.x * d.y) / det;
                float ty = (UvRight.x * d.y - UvRight.y * d.x) / det;
                if (tx < 0f || tx > 1f || ty < 0f || ty > 1f) return false;

                local = Min + new Vector2(tx * Size.x, ty * Size.y);
                return true;
            }

            public RectInt TexelBounds(int width, int height)
            {
                var corners = new[] { UvOrigin, UvOrigin + UvRight, UvOrigin + UvUp, UvOrigin + UvRight + UvUp };
                int xMin = Mathf.Clamp(Mathf.FloorToInt(corners.Min(c => c.x) * width), 0, width);
                int xMax = Mathf.Clamp(Mathf.CeilToInt(corners.Max(c => c.x) * width), 0, width);
                int yMin = Mathf.Clamp(Mathf.FloorToInt(corners.Min(c => c.y) * height), 0, height);
                int yMax = Mathf.Clamp(Mathf.CeilToInt(corners.Max(c => c.y) * height), 0, height);
                return new RectInt(xMin, yMin, xMax - xMin, yMax - yMin);
            }
        }
    }
}
