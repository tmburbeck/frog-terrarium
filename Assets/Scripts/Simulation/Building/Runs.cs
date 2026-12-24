using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Drawing a run (infrastructure part 2): press on the ground with a path or wall picked, drag,
    /// and let go. The pieces are laid end to end along the line, each turned to follow it and
    /// sitting on the ground under it, so a path climbs a hill by itself. No Unity code.
    /// </summary>
    public static class Runs
    {
        /// <summary>The most pieces one run lays (a little over the length of the biggest tank).</summary>
        public const int MaxPieces = 80;

        /// <summary>The parts that can be drawn in runs: paths, walls, fences, gates and lights.</summary>
        public static bool Takes(PartKind kind)
        {
            var i = Parts.Info(kind);
            return kind == PartKind.Wall || MadeShapes.IsWallKind(kind) || kind == PartKind.Gate || kind == PartKind.MoonGate || kind == PartKind.GreatWall || kind == PartKind.PaintedWall || kind == PartKind.HitchingRail || kind == PartKind.Cloister || i.Path || i.Fence || (i.LightRange > 0f && kind != PartKind.Campfire && !Parts.FrogsOnly(kind));
        }

        /// <summary>
        /// Turns the pieces of a fence run that would cross a path into gates, so the path stays open.
        /// Returns how many it turned.
        /// </summary>
        public static int AddGates(PartStore store, TerrainGrid terrain, List<PlacedPart> pieces)
        {
            int n = 0;
            foreach (var p in pieces)
                if (p.Info.Fence && store.CrossesPath(p, terrain))
                {
                    p.Kind = PartKind.Gate;
                    PartMaterials.Clean(p);
                    n++;
                }
            return n;
        }

        /// <summary>How far apart the pieces of a run are: the piece's long side at its size (lamps a little further).</summary>
        public static float Step(PartKind kind, float scale)
        {
            var i = Parts.Info(kind);
            float step = Math.Max(i.SizeX, i.SizeZ);
            // Lamps stand apart, so their pools of light just meet (string lights and papel picado hang pole to pole).
            if (i.LightRange > 0f && kind != PartKind.StringLights && kind != PartKind.PapelPicado) step = Math.Max(step, i.LightRange * 0.8f);
            return step * Parts.ClampScale(scale);
        }

        /// <summary>
        /// The turn (degrees) that lines a piece's long side up with a direction on the ground.
        /// Walls are long along their own X; paths along their own Z.
        /// </summary>
        public static float TurnFor(PartKind kind, float dx, float dz)
        {
            var i = Parts.Info(kind);
            // Rotation r takes local +Z to (sin r, cos r) and local +X to (cos r, -sin r).
            double r = i.SizeX > i.SizeZ ? Math.Atan2(-dz, dx) : Math.Atan2(dx, dz);
            return Parts.NormaliseAngle((float)(r * 180.0 / Math.PI));
        }

        /// <summary>
        /// The pieces of a run from (x0, z0) to (x1, z1), copied from the template (kind, size,
        /// colour, material). With the grid on, the start goes to the grid and the direction to the
        /// nearest 45°, so runs line up with grid builds. Always gives at least one piece.
        /// </summary>
        public static List<PlacedPart> Lay(PlacedPart template, float x0, float z0, float x1, float z1, bool grid)
        {
            var list = new List<PlacedPart>();
            float step = Step(template.Kind, template.Scale);
            float dx = x1 - x0, dz = z1 - z0;
            float length = (float)Math.Sqrt(dx * dx + dz * dz);
            if (grid)
            {
                float ignore = 0f;
                Parts.ToGrid(ref x0, ref z0, ref ignore);
                if (length > 1e-4f)
                {
                    double a = Math.Round(Math.Atan2(dz, dx) / (Math.PI / 4.0)) * (Math.PI / 4.0);
                    dx = (float)Math.Cos(a) * length;
                    dz = (float)Math.Sin(a) * length;
                }
            }
            float ux = 0f, uz = 1f;
            if (length > 1e-4f) { ux = dx / length; uz = dz / length; }
            float turn = length > 1e-4f ? TurnFor(template.Kind, ux, uz) : template.Rotation;
            int n = Math.Min(MaxPieces, 1 + (int)Math.Floor(length / step + 0.35f));
            for (int k = 0; k < n; k++)
            {
                var p = template.Clone();
                p.Id = 0;
                p.OnPartId = 0;
                p.X = x0 + ux * step * k;
                p.Z = z0 + uz * step * k;
                p.Rotation = turn;
                list.Add(p);
            }
            return list;
        }

        /// <summary>
        /// Places a run's pieces. Pieces that would not fit (a rock in the way, the glass) are left
        /// out and the rest still go in, so a path flows round what is already there. Stops early
        /// when the tank is full or the money runs out (spend is asked first for each piece and
        /// returns false to stop). Returns the number placed and how many were left out.
        /// </summary>
        public static int Place(PartStore store, TerrainGrid terrain, List<PlacedPart> pieces, Func<PlacedPart, bool> spend, out int skipped)
        {
            skipped = 0;
            int placed = 0;
            AddGates(store, terrain, pieces);
            foreach (var piece in pieces)
            {
                if (store.Count >= PartStore.MaxParts) { skipped += pieces.Count - placed - skipped; break; }
                if (!store.Check(piece, terrain, out _)) { skipped++; continue; }
                if (spend != null && !spend(piece)) { skipped += pieces.Count - placed - skipped; break; }
                if (store.Place(piece, terrain, out _) != null) placed++;
                else skipped++;
            }
            return placed;
        }
    }
}
