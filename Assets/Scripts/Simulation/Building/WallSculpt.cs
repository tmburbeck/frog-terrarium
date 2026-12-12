using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>What the wall brush does (see <see cref="WallSculpt.Apply"/>).</summary>
    public enum WallBrush : byte
    {
        /// <summary>Pushes the rock out towards the glass.</summary>
        PushOut,
        /// <summary>Carves hollows deeper into the wall.</summary>
        Carve,
        /// <summary>Softens bumps and sharp edges.</summary>
        Smooth,
        /// <summary>Puts the wall back the way its theme shapes it.</summary>
        Erase,
    }

    /// <summary>
    /// Buildable backdrop part 2: the player's own shaping of the back wall, painted on with the wall
    /// brush on top of the theme's relief. It is a grid of points across the whole back wall (all
    /// sections), <see cref="Cell"/> apart, each holding how far the rock there is pushed out towards
    /// the glass (up to +1) or carved back (down to -1). 0 everywhere means the wall as its theme
    /// makes it.
    ///
    /// In wall space x runs along the back glass (0 in the middle, like the tank) and y goes up from
    /// the bottom of the tank. Looks only: nothing in the simulation reads it.
    /// </summary>
    public sealed class WallSculpt
    {
        /// <summary>Distance between the grid's points.</summary>
        public const float Cell = 0.4f;
        /// <summary>How tall the grid reaches (the glass is a little lower).</summary>
        public const float Height = 5.2f;
        public const int Rows = 14; // (int)Math.Ceiling(Height / Cell) + 1
        /// <summary>The fewest and most columns a grid can have (the standard tank to past the room tank).</summary>
        public const int MinCols = 2, MaxCols = 256;
        /// <summary>The most undo steps kept.</summary>
        public const int MaxUndo = 30;

        public int Cols { get; }
        /// <summary>Each point's shaping, row by row from the bottom, -127 (carved) to 127 (pushed out).</summary>
        public sbyte[] Values { get; }
        /// <summary>Goes up by one at every change, so the picture knows to rebuild.</summary>
        public int Version { get; private set; }

        private readonly LinkedList<sbyte[]> _undo = new LinkedList<sbyte[]>();
        private readonly Stack<sbyte[]> _redo = new Stack<sbyte[]>();
        private sbyte[] _strokeStart;

        public WallSculpt(int cols)
        {
            if (cols < MinCols || cols > MaxCols) throw new ArgumentOutOfRangeException(nameof(cols));
            Cols = cols;
            Values = new sbyte[cols * Rows];
        }

        /// <summary>A flat grid covering a back wall <paramref name="halfX"/> each side of the middle.</summary>
        public static WallSculpt ForTank(float halfX) => new WallSculpt(ColsFor(halfX));

        /// <summary>How many columns cover a back wall <paramref name="halfX"/> each side of the middle.</summary>
        public static int ColsFor(float halfX) =>
            Math.Max(MinCols, Math.Min(MaxCols, (int)Math.Ceiling(halfX * 2f / Cell) + 3));

        /// <summary>The wall-space x of a column (the grid is centred on the middle of the wall).</summary>
        public float ColumnX(int col) => (col - (Cols - 1) * 0.5f) * Cell;

        /// <summary>True when nothing has been shaped.</summary>
        public bool IsFlat
        {
            get
            {
                foreach (var v in Values) if (v != 0) return false;
                return true;
            }
        }

        /// <summary>The shaping at (x, y) in wall space, -1 (carved) to 1 (pushed out), smoothly between points.</summary>
        public float At(float x, float y)
        {
            float fx = x / Cell + (Cols - 1) * 0.5f, fy = y / Cell;
            fx = Math.Max(0f, Math.Min(Cols - 1.001f, fx));
            fy = Math.Max(0f, Math.Min(Rows - 1.001f, fy));
            int c = (int)fx, r = (int)fy;
            float tx = fx - c, ty = fy - r;
            float a = Values[r * Cols + c] * (1f - tx) + Values[r * Cols + c + 1] * tx;
            float b = Values[(r + 1) * Cols + c] * (1f - tx) + Values[(r + 1) * Cols + c + 1] * tx;
            return (a * (1f - ty) + b * ty) / 127f;
        }

        /// <summary>
        /// Brushes the wall around (x, y) for <paramref name="dt"/> seconds: a soft round brush
        /// <paramref name="radius"/> across. <paramref name="strength"/> 1 pushes or carves the whole
        /// way in about a second at the brush's middle. Returns true if anything changed.
        /// </summary>
        public bool Apply(WallBrush brush, float x, float y, float radius, float strength, float dt)
        {
            radius = Math.Max(Cell * 0.75f, radius);
            float step = 127f * Math.Max(0f, strength) * Math.Max(0f, dt);
            int c0 = Math.Max(0, (int)Math.Floor((x - radius) / Cell + (Cols - 1) * 0.5f));
            int c1 = Math.Min(Cols - 1, (int)Math.Ceiling((x + radius) / Cell + (Cols - 1) * 0.5f));
            int r0 = Math.Max(0, (int)Math.Floor((y - radius) / Cell));
            int r1 = Math.Min(Rows - 1, (int)Math.Ceiling((y + radius) / Cell));
            sbyte[] before = brush == WallBrush.Smooth ? (sbyte[])Values.Clone() : null;
            bool changed = false;
            for (int r = r0; r <= r1; r++)
                for (int c = c0; c <= c1; c++)
                {
                    float dx = ColumnX(c) - x, dy = r * Cell - y;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy) / radius;
                    if (d >= 1f) continue;
                    float falloff = 1f - d * d;
                    falloff *= falloff; // soft edges
                    int i = r * Cols + c;
                    float v = Values[i], nv = v;
                    switch (brush)
                    {
                        case WallBrush.PushOut: nv = v + step * falloff; break;
                        case WallBrush.Carve: nv = v - step * falloff; break;
                        case WallBrush.Erase: nv = MoveTowards(v, 0f, step * 2f * falloff); break;
                        case WallBrush.Smooth:
                        {
                            float sum = 0f; int n = 0;
                            for (int rr = Math.Max(0, r - 1); rr <= Math.Min(Rows - 1, r + 1); rr++)
                                for (int cc = Math.Max(0, c - 1); cc <= Math.Min(Cols - 1, c + 1); cc++) { sum += before[rr * Cols + cc]; n++; }
                            float t = Math.Min(1f, 6f * Math.Max(0f, strength) * Math.Max(0f, dt) * falloff);
                            nv = v + (sum / n - v) * t;
                            break;
                        }
                    }
                    sbyte s = (sbyte)Math.Max(-127, Math.Min(127, (int)Math.Round(nv)));
                    // Make sure a slow, gentle stroke still moves at least one step.
                    if (s == Values[i] && Math.Abs(nv - v) > 0.05f) s = (sbyte)Math.Max(-127, Math.Min(127, Values[i] + Math.Sign(nv - v)));
                    if (s != Values[i]) { Values[i] = s; changed = true; }
                }
            if (changed) Version++;
            return changed;
        }

        private static float MoveTowards(float v, float target, float step) =>
            Math.Abs(target - v) <= step ? target : v + Math.Sign(target - v) * step;

        /// <summary>Flattens the whole wall back to its theme's shape (one undo step).</summary>
        public void Clear()
        {
            if (IsFlat) return;
            BeginStroke();
            Array.Clear(Values, 0, Values.Length);
            Version++;
            EndStroke();
        }

        /// <summary>Copies another grid's shaping in, lined up by the middle of the wall (for a tank that grew, and for loading).</summary>
        public void CopyFrom(WallSculpt other)
        {
            if (other == null) return;
            int shift = (Cols - other.Cols) / 2;
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    int oc = c - shift;
                    Values[r * Cols + c] = oc >= 0 && oc < other.Cols ? other.Values[r * other.Cols + oc] : (sbyte)0;
                }
            Version++;
        }

        // ---- Undo and redo (the wall brush's own, separate from the ground's) ----

        public int UndoCount => _undo.Count;
        public int RedoCount => _redo.Count;

        public void BeginStroke() => _strokeStart = (sbyte[])Values.Clone();

        /// <summary>Finishes a stroke. Strokes that changed nothing are not recorded.</summary>
        public void EndStroke()
        {
            if (_strokeStart == null) return;
            var before = _strokeStart;
            _strokeStart = null;
            if (Same(before, Values)) return;
            _undo.AddLast(before);
            if (_undo.Count > MaxUndo) _undo.RemoveFirst();
            _redo.Clear();
        }

        public bool Undo()
        {
            if (_undo.Count == 0) return false;
            _redo.Push((sbyte[])Values.Clone());
            var last = _undo.Last.Value;
            _undo.RemoveLast();
            Array.Copy(last, Values, Values.Length);
            Version++;
            return true;
        }

        public bool Redo()
        {
            if (_redo.Count == 0) return false;
            _undo.AddLast((sbyte[])Values.Clone());
            Array.Copy(_redo.Pop(), Values, Values.Length);
            Version++;
            return true;
        }

        private static bool Same(sbyte[] a, sbyte[] b)
        {
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }
}
