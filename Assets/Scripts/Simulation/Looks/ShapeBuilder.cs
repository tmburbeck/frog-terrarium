using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Collects corners and triangles. Each corner carries a rough "which way is out" direction,
    /// and every triangle is turned to face that way, so no shape can come out inside out.
    /// Normals are smoothed within each piece, joining corners that sit in the same place (the
    /// repeated seam of a tube), but not across pieces (a log's cut end keeps a sharp rim).
    /// </summary>
    internal sealed class ShapeBuilder
    {
        private readonly List<V3> _pos = new List<V3>();
        private readonly List<V3> _hint = new List<V3>();
        private readonly List<V3> _tint = new List<V3>();
        private readonly List<float> _extra = new List<float>();
        private readonly List<float> _paint = new List<float>();
        private readonly List<int> _piece = new List<int>();
        private readonly List<int> _tri = new List<int>();
        private int _currentPiece;

        public int Count => _pos.Count;

        public void BeginPiece() => _currentPiece++;

        /// <param name="paint">1: the tint multiplies the part's colour; 0: the tint is the colour itself (metal rails stay grey on a red slide).</param>
        public int Add(V3 p, V3 outward, V3 tint, Surface surface, float u, float v, float w, float paint = 1f)
        {
            _pos.Add(p); _hint.Add(outward); _tint.Add(tint); _piece.Add(_currentPiece); _paint.Add(paint);
            _extra.Add((float)(int)surface); _extra.Add(u); _extra.Add(v); _extra.Add(w);
            return _pos.Count - 1;
        }

        public void Tri(int a, int b, int c)
        {
            var face = V3.Cross(_pos[b] - _pos[a], _pos[c] - _pos[a]);
            if (face.Length < 1e-12f) return; // squashed flat (the tip of a ball): nothing to draw
            var hint = _hint[a] + _hint[b] + _hint[c];
            if (V3.Dot(face, hint) < 0f) { _tri.Add(a); _tri.Add(c); _tri.Add(b); }
            else { _tri.Add(a); _tri.Add(b); _tri.Add(c); }
        }

        /// <summary>Triangles for corners laid out in rows, <paramref name="cols"/> to a row, starting at <paramref name="first"/>.</summary>
        public void Grid(int first, int rows, int cols)
        {
            for (int i = 0; i < rows - 1; i++)
                for (int j = 0; j < cols - 1; j++)
                {
                    int a = first + i * cols + j, b = a + 1, c = a + cols, d = c + 1;
                    Tri(a, c, b);
                    Tri(b, c, d);
                }
        }

        /// <summary>
        /// A box (its own piece per face, so the edges stay sharp), centred on <paramref name="centre"/>
        /// with its sides along three axes. Each face gets coordinates in metres: v along
        /// <paramref name="vAxis"/> (0, 1 or 2: the grain of a board, the height of a wall) where
        /// the face allows, u along the face's other side.
        /// </summary>
        public void Box(V3 centre, V3 ax, V3 ay, V3 az, V3 half, Surface surface, V3 tint, float paint = 1f, int vAxis = 2, float w = 0f)
        {
            var axes = new[] { ax, ay, az };
            float[] h = { half.X, half.Y, half.Z };
            for (int f = 0; f < 3; f++)
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var n = axes[f] * sign;
                    int a = (f + 1) % 3, b = (f + 2) % 3;
                    // Pick the face's v direction: the grain axis if it lies in this face.
                    int vA = vAxis != f ? vAxis : b;
                    int uA = vA == a ? b : a;
                    BeginPiece();
                    int first = Count;
                    for (int i = 0; i < 2; i++)
                        for (int j = 0; j < 2; j++)
                        {
                            var p = centre + n * h[f] + axes[a] * (h[a] * (i * 2 - 1)) + axes[b] * (h[b] * (j * 2 - 1));
                            Add(p, n, tint, surface, V3.Dot(p, axes[uA]), V3.Dot(p, axes[vA]), w, paint);
                        }
                    Grid(first, 2, 2);
                }
        }

        /// <summary>A box lined up with the shape's own axes.</summary>
        public void Box(V3 centre, V3 size, Surface surface, V3 tint, float paint = 1f, int vAxis = 2, float w = 0f) =>
            Box(centre, new V3(1f, 0f, 0f), new V3(0f, 1f, 0f), new V3(0f, 0f, 1f), size * 0.5f, surface, tint, paint, vAxis, w);

        /// <summary>Sets the tint of the last <paramref name="count"/> corners, and their v to how far along +Z they are (insect bands).</summary>
        public void ChitinLast(int count, V3 tint)
        {
            for (int k = _pos.Count - count; k < _pos.Count; k++)
            {
                _tint[k] = tint;
                _extra[k * 4 + 2] = _pos[k].Z + 0.5f;
            }
        }

        /// <summary>Sets the tint and paint of the last <paramref name="count"/> corners (for balls, which are made white and painted).</summary>
        public void TintLast(int count, V3 tint, float paint)
        {
            for (int k = _pos.Count - count; k < _pos.Count; k++)
            {
                _tint[k] = tint;
                _paint[k] = paint;
            }
        }

        public int TriangleCount => _tri.Count / 3;

        /// <summary>Moves every corner from number <paramref name="first"/> on.</summary>
        public void MoveFrom(int first, Func<V3, V3> move)
        {
            for (int k = first; k < _pos.Count; k++) _pos[k] = move(_pos[k]);
        }

        /// <summary>
        /// Lowers a grid of distances back (rows up from y = 0, columns from x = <paramref name="left"/>,
        /// <paramref name="step"/> apart) wherever a triangle from number <paramref name="first"/> on
        /// stands in front of it, so what is added next can go in front of those triangles.
        /// </summary>
        public void BringForward(float[,] grid, int first, float left, float step)
        {
            for (int t = first * 3; t < _tri.Count; t += 3)
            {
                V3 a = _pos[_tri[t]], b = _pos[_tri[t + 1]], c = _pos[_tri[t + 2]];
                float area = (b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y);
                if (Math.Abs(area) < 1e-9f) continue;
                int j0 = Math.Max(0, (int)Math.Floor((Math.Min(a.X, Math.Min(b.X, c.X)) - left) / step)), j1 = Math.Min(grid.GetLength(1) - 1, (int)Math.Ceiling((Math.Max(a.X, Math.Max(b.X, c.X)) - left) / step));
                int i0 = Math.Max(0, (int)Math.Floor(Math.Min(a.Y, Math.Min(b.Y, c.Y)) / step)), i1 = Math.Min(grid.GetLength(0) - 1, (int)Math.Ceiling(Math.Max(a.Y, Math.Max(b.Y, c.Y)) / step));
                for (int i = i0; i <= i1; i++)
                    for (int j = j0; j <= j1; j++)
                    {
                        float x = left + j * step - a.X, y = i * step - a.Y;
                        float u = (x * (c.Y - a.Y) - (c.X - a.X) * y) / area, v = ((b.X - a.X) * y - x * (b.Y - a.Y)) / area;
                        if (u < 0f || v < 0f || u + v > 1f) continue;
                        grid[i, j] = Math.Min(grid[i, j], a.Z + u * (b.Z - a.Z) + v * (c.Z - a.Z));
                    }
            }
        }

        public MeshData Build()
        {
            int n = _pos.Count;
            var pos = _pos.ToArray();
            var tri = _tri.ToArray();
            var acc = new V3[n];
            for (int k = 0; k < tri.Length; k += 3)
            {
                var face = V3.Cross(pos[tri[k + 1]] - pos[tri[k]], pos[tri[k + 2]] - pos[tri[k]]);
                acc[tri[k]] += face; acc[tri[k + 1]] += face; acc[tri[k + 2]] += face;
            }
            var joined = new Dictionary<(int, long, long, long), V3>();
            (int, long, long, long) Key(int k) => (_piece[k], (long)Math.Round(pos[k].X * 20000.0), (long)Math.Round(pos[k].Y * 20000.0), (long)Math.Round(pos[k].Z * 20000.0));
            for (int k = 0; k < n; k++)
            {
                var key = Key(k);
                joined[key] = joined.TryGetValue(key, out var sum) ? sum + acc[k] : acc[k];
            }
            var normals = new V3[n];
            for (int k = 0; k < n; k++)
            {
                var s = joined[Key(k)];
                normals[k] = s.Length > 1e-12f ? s.Normalised : _hint[k].Normalised;
            }
            return new MeshData
            {
                Positions = pos, Normals = normals, Triangles = tri,
                Tints = _tint.ToArray(), Extras = _extra.ToArray(), Paint = _paint.ToArray(),
            };
        }
    }
}
