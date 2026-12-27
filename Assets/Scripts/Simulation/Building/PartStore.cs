using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Every building and decoration part in the tank, and the rules for placing them:
    ///
    /// * A part must sit fully inside the tank and must not overlap another part at the same height
    ///   (touching is fine).
    /// * A part dropped onto a stackable part (a slab, hide, pillar or platform) sits on top of it.
    /// * Parts with snap points (walls, slabs, platforms, logs...) snap to a matching snap point of a
    ///   nearby part, turning to line up with it. Grid placement also rounds the spot to 25 cm and the
    ///   turn to 45°; free placement keeps any spot and any angle.
    ///
    /// Parts also change the tank: shady parts keep the ground under them cooler, plants and moss
    /// pads dampen the air, cover (hides, logs, plants, platforms) calms frogs, and tree frogs like
    /// perches (logs, branches, plants, ramps). Saved (version 7).
    /// </summary>
    public sealed class PartStore
    {
        /// <summary>The most parts one tank can hold, so a huge build can never stall the game.</summary>
        public const int MaxParts = 600;

        private readonly List<PlacedPart> _parts = new List<PlacedPart>();
        private int _nextId = 1;

        /// <summary>Every part, in placing order. (A <see cref="PartList"/>, so a foreach over it makes no garbage.)</summary>
        public PartList All => new PartList(_parts);
        public int Count => _parts.Count;
        public int NextId => _nextId;
        /// <summary>Goes up by one whenever a part is added, removed or changed.</summary>
        public int Version { get; private set; }

        private readonly Dictionary<int, PlacedPart> _byId = new Dictionary<int, PlacedPart>();
        private int _byIdVersion = -1;

        /// <summary>
        /// The part with this id, or null. Uses a lookup table rebuilt only when parts change, since
        /// the frog brains ask hundreds of times a tick (a heavy tank has up to 600 parts).
        /// </summary>
        public PlacedPart Find(int id)
        {
            if (id == 0) return null;
            if (_byIdVersion != Version)
            {
                _byId.Clear();
                foreach (var p in _parts) _byId[p.Id] = p;
                _byIdVersion = Version;
            }
            if (_byId.TryGetValue(id, out var found) && found.Id == id) return found;
            // Someone changed a part's id without telling the store: fall back to looking at every part.
            foreach (var p in _parts) if (p.Id == id) return p;
            return null;
        }

        /// <summary>
        /// Places a part if the spot is allowed (see <see cref="Check"/>). The part gets a new id.
        /// Returns null and the reason if not.
        /// </summary>
        public PlacedPart Place(PlacedPart candidate, TerrainGrid terrain, out string why)
        {
            var p = candidate.Clone();
            p.Id = 0;
            p.Scale = Parts.ClampScale(p.Scale);
            p.Rotation = Parts.NormaliseAngle(p.Rotation);
            if (!Check(p, terrain, out why)) return null;
            p.Id = _nextId++;
            _parts.Add(p);
            Version++;
            return p;
        }

        /// <summary>
        /// Removes a part. Anything stacked on it drops down onto whatever it was standing on.
        /// Returns false if there is no such part.
        /// </summary>
        public bool Remove(int id)
        {
            int i = _parts.FindIndex(p => p.Id == id);
            if (i < 0) return false;
            int below = _parts[i].OnPartId;
            _parts.RemoveAt(i);
            foreach (var p in _parts) if (p.OnPartId == id) p.OnPartId = below;
            Version++;
            return true;
        }

        /// <summary>
        /// Moves, turns or resizes a placed part to match <paramref name="target"/> (its X, Z, Rotation,
        /// Scale and OnPartId, usually set by <see cref="Snap"/>). Everything stacked on the part comes
        /// along, keeping its place on top. If anything would not fit, nothing changes and the reason
        /// is given.
        /// </summary>
        public bool Move(int id, PlacedPart target, TerrainGrid terrain, out string why)
        {
            why = "";
            var p = Find(id);
            if (p == null) { why = "That part is gone."; return false; }
            var group = new List<PlacedPart> { p };
            foreach (var q in _parts) if (q != p && IsAbove(q, p)) group.Add(q);
            if (target.OnPartId != 0)
            {
                var below = Find(target.OnPartId);
                if (below == null || group.Contains(below)) { why = "A part cannot stand on itself."; return false; }
            }
            var saved = new List<PlacedPart>(group.Count);
            foreach (var q in group) saved.Add(q.Clone());

            float scale = Parts.ClampScale(target.Scale);
            float rotation = Parts.NormaliseAngle(target.Rotation);
            float turn = rotation - p.Rotation;
            float oldX = p.X, oldZ = p.Z;
            foreach (var q in group)
            {
                if (q == p) continue;
                Parts.DirToWorld(turn, q.X - oldX, q.Z - oldZ, out float ox, out float oz);
                q.X = target.X + ox;
                q.Z = target.Z + oz;
                q.Rotation = Parts.NormaliseAngle(q.Rotation + turn);
            }
            p.X = target.X; p.Z = target.Z; p.Rotation = rotation; p.Scale = scale; p.OnPartId = target.OnPartId;
            Version++;

            foreach (var q in group)
            {
                if (Check(q, terrain, out why)) continue;
                for (int k = 0; k < group.Count; k++)
                {
                    var g = group[k];
                    var o = saved[k];
                    g.X = o.X; g.Z = o.Z; g.Rotation = o.Rotation; g.Scale = o.Scale; g.OnPartId = o.OnPartId;
                }
                Version++;
                if (q != p) why = "The " + q.Info.Name.ToLowerInvariant() + " on top would not fit: " + why;
                return false;
            }
            return true;
        }

        /// <summary>The part and everything stacked on it (the part itself first).</summary>
        public List<PlacedPart> StackFrom(int id)
        {
            var list = new List<PlacedPart>();
            var p = Find(id);
            if (p == null) return list;
            list.Add(p);
            foreach (var q in _parts) if (q != p && IsAbove(q, p)) list.Add(q);
            return list;
        }

        public void Clear()
        {
            _parts.Clear();
            _nextId = 1;
            Version++;
        }

        /// <summary>Call after changing a placed part's colour or size, so the tank effects are worked out again.</summary>
        public void Changed() => Version++;

        /// <summary>The height a part's bottom sits at: the ground under its centre, or the top of the part it is on.</summary>
        public float BaseHeight(PlacedPart p, TerrainGrid terrain)
        {
            float extra = 0f;
            var cur = p;
            for (int depth = 0; depth < 32; depth++)
            {
                var below = cur.OnPartId != 0 ? Find(cur.OnPartId) : null;
                if (below == null || below == p) return GroundUnder(cur, terrain) + extra;
                extra += below.SizeY;
                cur = below;
            }
            return GroundUnder(cur, terrain) + extra;
        }

        /// <summary>How far in front of a retaining wall the ground it stands on is measured, in metres.</summary>
        public const float FrontGap = 0.15f;

        /// <summary>
        /// The ground a part stands on: under its middle, or for a path the average under its middle
        /// and corners (so it lies along a slope instead of floating off it). A boardwalk stays at
        /// least at the water's surface.
        /// </summary>
        public static float GroundUnder(PlacedPart p, TerrainGrid terrain)
        {
            var info = p.Info;
            if (p.Kind == PartKind.RetainingWall)
            {
                // A retaining wall stands on the ground in front of it, so filling the terrace behind
                // it never lifts the wall itself.
                Parts.ToWorld(p, 0f, -0.5f * info.SizeZ - FrontGap / p.Scale, out float fx, out float fz);
                return terrain.HeightAt(fx, fz);
            }
            if (MadeShapes.IsBridge(p.Kind))
            {
                // A bridge rests on its two ends (the banks), and never lower than the water.
                Parts.ToWorld(p, 0f, 0.45f * info.SizeZ, out float ax, out float az);
                Parts.ToWorld(p, 0f, -0.45f * info.SizeZ, out float bx, out float bz);
                float ends = 0.5f * (terrain.HeightAt(ax, az) + terrain.HeightAt(bx, bz));
                return Math.Max(ends, terrain.WaterLevel);
            }
            float h = terrain.HeightAt(p.X, p.Z);
            // A longship floats: its keel sits a little under the water line, or on the ground if beached.
            if (p.Kind == PartKind.Longship) return Math.Max(h, terrain.WaterLevel - MadeShapes.LongshipDraught * p.Scale);
            if (!info.Path) return h;
            float sum = h;
            for (int cx = -1; cx <= 1; cx += 2)
                for (int cz = -1; cz <= 1; cz += 2)
                {
                    Parts.ToWorld(p, cx * 0.45f * info.SizeX, cz * 0.45f * info.SizeZ, out float wx, out float wz);
                    sum += terrain.HeightAt(wx, wz);
                }
            h = sum / 5f;
            if (p.Kind == PartKind.Boardwalk && h < terrain.WaterLevel) h = terrain.WaterLevel;
            return h;
        }

        /// <summary>
        /// Whether a part may go where it is: inside the tank, under the part limit, on a stackable part
        /// if it is stacked, and not overlapping another part at the same height. Gives the reason if not.
        /// </summary>
        public bool Check(PlacedPart p, TerrainGrid terrain, out string why)
        {
            why = "";
            if (p.Id == 0 && _parts.Count >= MaxParts) { why = "The tank holds at most " + MaxParts + " parts."; return false; }
            if (p.Scale < Parts.MinScale - 1e-4f || p.Scale > Parts.MaxScale + 1e-4f) { why = "That size is not allowed."; return false; }
            var xs = new float[4];
            var zs = new float[4];
            Parts.Corners(p, xs, zs);
            for (int k = 0; k < 4; k++)
                if (!terrain.Inside(xs[k], zs[k], -1e-3f))
                {
                    why = "It would stick out of the tank.";
                    return false;
                }
            if (p.Info.OnBackWall && !OnTheBackWall(p, terrain)) { why = "It hangs on the back wall, facing out."; return false; }
            if (p.OnPartId != 0)
            {
                var below = Find(p.OnPartId);
                if (below == null || below.Id == p.Id) { why = "The part underneath is gone."; return false; }
                if (!below.Info.Stackable) { why = "Nothing can stand on " + Words.A(below.Info.Name.ToLowerInvariant()) + "."; return false; }
                if (!RestsOn(p, below)) { why = "It would fall off the " + below.Info.Name.ToLowerInvariant() + "."; return false; }
            }
            float bottom = BaseHeight(p, terrain), top = bottom + p.SizeY;
            foreach (var q in _parts)
            {
                if (q.Id == p.Id || q.Id == p.OnPartId) continue;
                if (GateOverPath(p, q)) continue; // a gate stands across a path, a lamp beside one
                float qb = BaseHeight(q, terrain), qt = qb + q.SizeY;
                if (top - Parts.Touch <= qb || qt - Parts.Touch <= bottom) continue; // one is above the other
                if (Parts.FootprintsOverlap(p, q)) { why = "It would overlap the " + q.Info.Name.ToLowerInvariant() + "."; return false; }
            }
            return true;
        }

        /// <summary>
        /// Moves a part being placed to where it would snap: onto the highest stackable part under its
        /// centre, then (for parts with snap points) against the nearest matching snap point within
        /// <see cref="Parts.SnapRadius"/>, turning to line up. With grid on, the spot and turn are also
        /// rounded to the grid first. Returns true if it snapped to another part.
        /// </summary>
        public bool Snap(PlacedPart p, TerrainGrid terrain, bool grid)
        {
            if (grid)
            {
                float x = p.X, z = p.Z, r = p.Rotation;
                Parts.ToGrid(ref x, ref z, ref r);
                p.X = x; p.Z = z; p.Rotation = r;
            }

            // Climbing wall pieces hang on the back wall: facing out, their back against the glass.
            var info = p.Info;
            p.OnPartId = 0;
            if (info.OnBackWall) ToBackWall(p, terrain);

            // Stacking: the highest stackable part under the centre, or else under a corner (so a
            // platform or roof can span several columns or pillars).
            for (int pass = 0; pass < 2 && p.OnPartId == 0 && !info.OnBackWall; pass++)
            {
                float bestTop = float.MinValue;
                foreach (var q in _parts)
                {
                    if (q.Id == p.Id || !q.Info.Stackable) continue;
                    if (pass == 0 ? !Parts.Contains(q, p.X, p.Z) : !RestsOn(p, q)) continue;
                    if (IsAbove(q, p)) continue; // never stack a part on something resting on it
                    float top = BaseHeight(q, terrain) + q.SizeY;
                    if (top > bestTop) { bestTop = top; p.OnPartId = q.Id; }
                }
            }

            // (On a round tank's curved wall two pieces side by side would cut into each other, so they don't snap together.)
            if (info.Sockets.Length == 0 || (info.OnBackWall && terrain.Round)) return p.OnPartId != 0;
            float myBase = BaseHeight(p, terrain);
            float bestD = Parts.SnapRadius;
            bool snapped = false;
            float bx = p.X, bz = p.Z, br = p.Rotation;
            foreach (var q in _parts)
            {
                if (q.Id == p.Id || q.Id == p.OnPartId) continue; // never snap sideways to the part it stands on
                var qi = q.Info;
                if (qi.Sockets.Length == 0 || qi.OnBackWall != info.OnBackWall) continue; // wall pieces line up only with each other
                if (Math.Abs(BaseHeight(q, terrain) - myBase) > 0.05f) continue; // only parts at the same level
                foreach (var b in qi.Sockets)
                {
                    Parts.ToWorld(q, b.X, b.Z, out float sx, out float sz);
                    Parts.DirToWorld(q.Rotation, b.DirX, b.DirZ, out float ddx, out float ddz);
                    foreach (var s in info.Sockets)
                    {
                        // Where this socket is now, and how far from the other one.
                        Parts.ToWorld(p, s.X, s.Z, out float ax, out float az);
                        float d = (float)Math.Sqrt((ax - sx) * (ax - sx) + (az - sz) * (az - sz));
                        if (d >= bestD) continue;
                        // Turn so the sockets face each other, then move so they meet.
                        float rot = Parts.NormaliseAngle(Heading(-ddx, -ddz) - Heading(s.DirX, s.DirZ));
                        var trial = p.Clone();
                        trial.Rotation = rot;
                        trial.X = 0f; trial.Z = 0f;
                        Parts.ToWorld(trial, s.X, s.Z, out float ox, out float oz);
                        bestD = d;
                        bx = sx - ox; bz = sz - oz; br = rot;
                        snapped = true;
                    }
                }
            }
            if (snapped) { p.X = bx; p.Z = bz; p.Rotation = br; }
            if (info.OnBackWall) ToBackWall(p, terrain);
            return snapped || p.OnPartId != 0;
        }

        /// <summary>Turns a climbing wall piece to face out and pushes it back against the back glass.</summary>
        public static void ToBackWall(PlacedPart p, TerrainGrid terrain)
        {
            p.OnPartId = 0;
            if (terrain.Round) { RoundShapes.ToWall(p, terrain.HalfSizeX, (float)Math.Atan2(p.X, p.Z)); return; }
            p.Rotation = 0f;
            p.Z = terrain.HalfSizeZ - 0.5f * p.SizeZ;
        }

        /// <summary>True if a climbing wall piece is facing out with its back against the back glass.</summary>
        public static bool OnTheBackWall(PlacedPart p, TerrainGrid terrain) =>
            terrain.Round ? OnTheRoundWall(p, terrain) :
            Math.Abs(Parts.NormaliseAngle(p.Rotation + 0.5f) - 0.5f) < 0.01f && p.OnPartId == 0
            && Math.Abs(p.Z + 0.5f * p.SizeZ - terrain.HalfSizeZ) < 0.02f;

        private static bool OnTheRoundWall(PlacedPart p, TerrainGrid terrain)
        {
            var there = p.Clone();
            ToBackWall(there, terrain);
            return p.OnPartId == 0 && Math.Abs(p.X - there.X) < 0.02f && Math.Abs(p.Z - there.Z) < 0.02f
                && Math.Abs(Parts.NormaliseAngle(p.Rotation - there.Rotation + 180f) - 180f) < 0.5f;
        }

        /// <summary>How far in from a part's corners it still counts as resting on what is under them.</summary>
        private const float CornerInset = 0.85f;

        /// <summary>True if a part's middle, or one of its corners (a little way in), is over <paramref name="below"/>.</summary>
        private static bool RestsOn(PlacedPart p, PlacedPart below)
        {
            if (Parts.Contains(below, p.X, p.Z)) return true;
            float hx = 0.5f * p.Info.SizeX * CornerInset, hz = 0.5f * p.Info.SizeZ * CornerInset;
            for (int cx = -1; cx <= 1; cx += 2)
                for (int cz = -1; cz <= 1; cz += 2)
                {
                    Parts.ToWorld(p, cx * hx, cz * hz, out float x, out float z);
                    if (Parts.Contains(below, x, z)) return true;
                }
            return false;
        }

        /// <summary>True if <paramref name="part"/> rests (directly or further up) on <paramref name="maybeBelow"/>.</summary>
        private bool IsAbove(PlacedPart part, PlacedPart maybeBelow)
        {
            var cur = part;
            for (int depth = 0; depth < 32 && cur.OnPartId != 0; depth++)
            {
                if (cur.OnPartId == maybeBelow.Id) return true;
                cur = Find(cur.OnPartId);
                if (cur == null) return false;
            }
            return false;
        }

        /// <summary>Compass heading of a ground direction in degrees: 0 forward (+Z), 90 right (+X).</summary>
        private static float Heading(float dx, float dz) => (float)(Math.Atan2(dx, dz) * 180.0 / Math.PI);

        /// <summary>Gates (and torii gates) and lights may stand on a path piece (a gate across it, a lamp at its edge).</summary>
        private static bool GateOverPath(PlacedPart a, PlacedPart b) => StandsOnPaths(a) && b.Info.Path || StandsOnPaths(b) && a.Info.Path;

        private static bool StandsOnPaths(PlacedPart p) => p.Kind == PartKind.Gate || p.Kind == PartKind.ToriiGate || p.Info.LightRange > 0f;

        private readonly List<PlacedPart> _bridges = new List<PlacedPart>();
        private int _bridgeVersion = -1;
        private bool[] _deckMap = new bool[0];
        private int _deckW, _deckH;
        private float _deckHalfX, _deckHalfZ;

        /// <summary>The pieces animals cross water on: the bridges and the boardwalk.</summary>
        public static bool IsDeck(PartKind kind) => kind == PartKind.Boardwalk || MadeShapes.IsBridge(kind);

        /// <summary>Lists the decks, and marks the map cells near one (a long boardwalk is many pieces, and this is asked for every animal).</summary>
        private void FindDecks(TerrainGrid terrain)
        {
            _bridges.Clear();
            foreach (var p in _parts) if (IsDeck(p.Kind)) _bridges.Add(p);
            _bridgeVersion = Version;
            _deckHalfX = terrain.HalfSizeX; _deckHalfZ = terrain.HalfSizeZ;
            _deckW = (int)(2f * _deckHalfX / MapCell) + 1;
            _deckH = (int)(2f * _deckHalfZ / MapCell) + 1;
            if (_deckMap.Length != _deckW * _deckH) _deckMap = new bool[_deckW * _deckH];
            else Array.Clear(_deckMap, 0, _deckMap.Length);
            foreach (var p in _bridges)
            {
                float reach = 0.5f * (float)Math.Sqrt(p.SizeX * p.SizeX + p.SizeZ * p.SizeZ);
                int x0 = DeckCell(p.X - reach, _deckHalfX, _deckW), x1 = DeckCell(p.X + reach, _deckHalfX, _deckW);
                int z0 = DeckCell(p.Z - reach, _deckHalfZ, _deckH), z1 = DeckCell(p.Z + reach, _deckHalfZ, _deckH);
                for (int cz = z0; cz <= z1; cz++)
                    for (int cx = x0; cx <= x1; cx++) _deckMap[cz * _deckW + cx] = true;
            }
        }

        private static int DeckCell(float x, float half, int cells) => Math.Max(0, Math.Min(cells - 1, (int)((x + half) / MapCell)));

        /// <summary>
        /// The height of the deck (of a bridge or a boardwalk) under (x, z), or float.MinValue if none
        /// is there. Frogs and insects walking over a bridge stand on its deck.
        /// </summary>
        public float BridgeTop(TerrainGrid terrain, float x, float z)
        {
            lock (_bridges)
            {
                if (_bridgeVersion != Version || _deckHalfX != terrain.HalfSizeX || _deckHalfZ != terrain.HalfSizeZ) FindDecks(terrain);
                float best = float.MinValue;
                if (_bridges.Count == 0 || !_deckMap[DeckCell(z, _deckHalfZ, _deckH) * _deckW + DeckCell(x, _deckHalfX, _deckW)]) return best;
                foreach (var p in _bridges)
                {
                    // Quick test first: outside the circle round the bridge, it cannot be under (x, z).
                    float dx = x - p.X, dz = z - p.Z, sx = p.SizeX, sz = p.SizeZ;
                    if (4f * (dx * dx + dz * dz) > sx * sx + sz * sz) continue;
                    if (!Parts.Contains(p, x, z)) continue;
                    float top = Walker.TopAt(p, BaseHeight(p, terrain), x, z);
                    if (top > best) best = top;
                }
                return best;
            }
        }

        private readonly List<PlacedPart> _lights = new List<PlacedPart>();
        private int _lightVersion = -1;

        /// <summary>The light pieces in the tank (lamp posts, path lights...). Rebuilt only when parts change.</summary>
        public PartList Lights
        {
            get
            {
                lock (_lights)
                {
                    if (_lightVersion != Version)
                    {
                        _lights.Clear();
                        foreach (var p in _parts) if (p.Info.LightRange > 0f) _lights.Add(p);
                        _lightVersion = Version;
                    }
                    return new PartList(_lights);
                }
            }
        }

        /// <summary>
        /// The light nearest (x, z) whose glow reaches within <paramref name="extra"/> metres of the
        /// spot (its range at its size, plus extra), or null.
        /// </summary>
        public PlacedPart LightNear(float x, float z, float extra)
        {
            var lights = Lights;
            PlacedPart best = null;
            float bestD2 = float.MaxValue;
            for (int k = 0; k < lights.Count; k++)
            {
                var p = lights[k];
                float reach = p.Info.LightRange * p.Scale + extra;
                float dx = p.X - x, dz = p.Z - z, d2 = dx * dx + dz * dz;
                if (d2 < reach * reach && d2 < bestD2) { bestD2 = d2; best = p; }
            }
            return best;
        }

        /// <summary>True if a piece would stand across a path piece (at about the same level).</summary>
        public bool CrossesPath(PlacedPart p, TerrainGrid terrain)
        {
            float bottom = BaseHeight(p, terrain);
            foreach (var q in _parts)
            {
                if (q.Id == p.Id || !q.Info.Path) continue;
                if (Math.Abs(BaseHeight(q, terrain) - bottom) > 0.2f) continue;
                if (Parts.FootprintsOverlap(p, q)) return true;
            }
            return false;
        }

        /// <summary>True for the pieces that mark the edge of a frog's territory: fences, hedges and walls (not gates or arches, which let frogs through).</summary>
        public static bool IsBoundary(PartKind kind)
            => kind == PartKind.Wall || kind == PartKind.TallWall || kind == PartKind.RetainingWall || kind == PartKind.RuinedWall || kind == PartKind.GreatWall || kind == PartKind.PaintedWall || Parts.Info(kind).Fence;

        private readonly List<PlacedPart> _boundaries = new List<PlacedPart>();
        private int _boundaryVersion = -1;

        /// <summary>
        /// True if a fence, hedge or wall stands across the straight line from (x0, z0) to (x1, z1).
        /// Territorial frogs use it: a rival on the far side of a fence is not in their patch.
        /// </summary>
        public bool FenceBetween(float x0, float z0, float x1, float z1)
        {
            lock (_boundaries)
            {
                if (_boundaryVersion != Version)
                {
                    _boundaries.Clear();
                    foreach (var p in _parts) if (IsBoundary(p.Kind)) _boundaries.Add(p);
                    _boundaryVersion = Version;
                }
                for (int k = 0; k < _boundaries.Count; k++)
                    if (SegmentCrosses(_boundaries[k], x0, z0, x1, z1)) return true;
                return false;
            }
        }

        /// <summary>True if the line from (x0, z0) to (x1, z1) passes through a part's footprint.</summary>
        public static bool SegmentCrosses(PlacedPart p, float x0, float z0, float x1, float z1)
        {
            double a = -p.Rotation * Math.PI / 180.0;
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            float ax = (x0 - p.X) * c + (z0 - p.Z) * s, az = -(x0 - p.X) * s + (z0 - p.Z) * c;
            float bx = (x1 - p.X) * c + (z1 - p.Z) * s, bz = -(x1 - p.X) * s + (z1 - p.Z) * c;
            float hx = 0.5f * p.SizeX, hz = 0.5f * p.SizeZ;
            float t0 = 0f, t1 = 1f;
            return Clip(ax, bx - ax, -hx, hx, ref t0, ref t1) && Clip(az, bz - az, -hz, hz, ref t0, ref t1);
        }

        private static bool Clip(float o, float d, float lo, float hi, ref float t0, ref float t1)
        {
            if (Math.Abs(d) < 1e-9f) return o >= lo && o <= hi;
            float u0 = (lo - o) / d, u1 = (hi - o) / d;
            if (u0 > u1) { float t = u0; u0 = u1; u1 = t; }
            if (u0 > t0) t0 = u0;
            if (u1 < t1) t1 = u1;
            return t0 <= t1;
        }

        /// <summary>The part whose footprint is under (x, z), topmost first, or null.</summary>
        public PlacedPart PartAt(float x, float z, TerrainGrid terrain, float margin = 0.05f)
        {
            PlacedPart best = null;
            float bestTop = float.MinValue;
            foreach (var p in _parts)
            {
                if (!Parts.Contains(p, x, z, margin)) continue;
                float top = BaseHeight(p, terrain) + p.SizeY;
                if (top > bestTop) { bestTop = top; best = p; }
            }
            return best;
        }

        // ------------------------------------------------------------------ effects on frogs

        /// <summary>Size of the cells of the cover and perch maps, in metres.</summary>
        public const float MapCell = 0.5f;
        /// <summary>A frog this close to a cover or perch part counts as under it or on it, in metres.</summary>
        public const float NearMargin = 0.25f;

        private byte[] _map;
        private int _mapVersion = -1, _mapW, _mapH;
        private float _mapHalfX, _mapHalfZ;
        private const byte CoverBit = 1, PerchBit = 2, DrinkBit = 4;

        /// <summary>How far in front of a wall waterfall a frog can still drink from its basin.</summary>
        public const float DrinkReach = 0.4f;

        private readonly List<PlacedPart> _drinks = new List<PlacedPart>();
        private int _drinksVersion = -1;

        private List<PlacedPart> DrinkParts()
        {
            if (_drinksVersion != Version)
            {
                _drinks.Clear();
                foreach (var p in _parts) if (p.Info.Drink) _drinks.Add(p);
                _drinksVersion = Version;
            }
            return _drinks;
        }

        /// <summary>True if a frog here can drink from a part (right in front of a wall waterfall's basin).</summary>
        public bool DrinkAt(float x, float z, float halfSizeX, float halfSizeZ)
        {
            if (_parts.Count == 0 || (MapAt(x, z, halfSizeX, halfSizeZ) & DrinkBit) == 0) return false; // quick check first
            foreach (var p in DrinkParts()) if (Parts.Contains(p, x, z, DrinkReach)) return true;
            return false;
        }

        /// <summary>The spots in front of the parts frogs drink from (wall waterfall basins), added to the lists given.</summary>
        public void DrinkSpots(List<float> xs, List<float> zs)
        {
            foreach (var p in DrinkParts())
            {
                if (!p.Info.Drink) continue;
                // In front of the basin, whichever way the part faces (wall pieces face -Z).
                double a = p.Rotation * Math.PI / 180.0;
                float fwd = 0.5f * p.SizeZ + 0.15f;
                xs.Add(p.X - (float)Math.Sin(a) * fwd);
                zs.Add(p.Z - (float)Math.Cos(a) * fwd);
            }
        }

        /// <summary>True if a spot is under or right next to cover (a hide, log, plant, fern or platform).</summary>
        public bool CoverAt(float x, float z, float halfSizeX, float halfSizeZ) => (MapAt(x, z, halfSizeX, halfSizeZ) & CoverBit) != 0;

        /// <summary>True if a spot is on or right next to a perch (a log, branch, plant or ramp).</summary>
        public bool PerchAt(float x, float z, float halfSizeX, float halfSizeZ) => (MapAt(x, z, halfSizeX, halfSizeZ) & PerchBit) != 0;

        /// <summary>Size (metres) of the cells of the shade map (finer than the cover map, so a single fern casts its own cool spot).</summary>
        public const float ShadeCell = 0.25f;

        private byte[] _shade;
        private int _shadeVersion = -1, _shadeW, _shadeH;
        private float _shadeHalfX, _shadeHalfZ;

        /// <summary>
        /// 0 to 1: how much shade parts cast on the ground at a spot (the strongest part over it). Used by
        /// <see cref="MicroClimate"/>: the ground under a fern is cooler and damper than open ground.
        /// </summary>
        public float ShadeAt(float x, float z, float halfX, float halfZ)
        {
            if (_parts.Count == 0) return 0f;
            if (_shade == null || _shadeVersion != Version || _shadeHalfX != halfX || _shadeHalfZ != halfZ) BuildShade(halfX, halfZ);
            int cx = (int)((x + halfX) / ShadeCell), cz = (int)((z + halfZ) / ShadeCell);
            if (cx < 0 || cz < 0 || cx >= _shadeW || cz >= _shadeH) return 0f;
            return _shade[cz * _shadeW + cx] * (1f / 255f);
        }

        private void BuildShade(float halfX, float halfZ)
        {
            _shadeHalfX = halfX; _shadeHalfZ = halfZ;
            _shadeW = Math.Max(1, (int)Math.Ceiling(2f * halfX / ShadeCell));
            _shadeH = Math.Max(1, (int)Math.Ceiling(2f * halfZ / ShadeCell));
            if (_shade == null || _shade.Length != _shadeW * _shadeH) _shade = new byte[_shadeW * _shadeH];
            else Array.Clear(_shade, 0, _shade.Length);
            foreach (var p in _parts)
            {
                float s = p.Info.Shade;
                if (s <= 0f) continue;
                byte b = (byte)(Math.Min(1f, s) * 255f + 0.5f);
                float reach = 0.5f * (float)Math.Sqrt(p.SizeX * p.SizeX + p.SizeZ * p.SizeZ);
                int x0 = Math.Max(0, (int)((p.X - reach + halfX) / ShadeCell)), x1 = Math.Min(_shadeW - 1, (int)((p.X + reach + halfX) / ShadeCell));
                int z0 = Math.Max(0, (int)((p.Z - reach + halfZ) / ShadeCell)), z1 = Math.Min(_shadeH - 1, (int)((p.Z + reach + halfZ) / ShadeCell));
                for (int cz = z0; cz <= z1; cz++)
                    for (int cx = x0; cx <= x1; cx++)
                    {
                        int k = cz * _shadeW + cx;
                        if (_shade[k] >= b) continue;
                        float mx = -halfX + (cx + 0.5f) * ShadeCell, mz = -halfZ + (cz + 0.5f) * ShadeCell;
                        if (Parts.Contains(p, mx, mz, 0.05f)) _shade[k] = b;
                    }
            }
            _shadeVersion = Version;
        }

        private byte MapAt(float x, float z, float halfX, float halfZ)
        {
            if (_parts.Count == 0) return 0;
            if (_map == null || _mapVersion != Version || _mapHalfX != halfX || _mapHalfZ != halfZ) BuildMap(halfX, halfZ);
            int cx = (int)((x + halfX) / MapCell), cz = (int)((z + halfZ) / MapCell);
            if (cx < 0 || cz < 0 || cx >= _mapW || cz >= _mapH) return 0;
            return _map[cz * _mapW + cx];
        }

        private void BuildMap(float halfX, float halfZ)
        {
            _mapHalfX = halfX; _mapHalfZ = halfZ;
            _mapW = Math.Max(1, (int)Math.Ceiling(2f * halfX / MapCell));
            _mapH = Math.Max(1, (int)Math.Ceiling(2f * halfZ / MapCell));
            if (_map == null || _map.Length != _mapW * _mapH) _map = new byte[_mapW * _mapH];
            else Array.Clear(_map, 0, _map.Length);
            foreach (var p in _parts)
            {
                var info = p.Info;
                byte bits = (byte)((info.Cover ? CoverBit : 0) | (info.Perch ? PerchBit : 0) | (info.Drink ? DrinkBit : 0));
                if (bits == 0) continue;
                float reach = 0.5f * (float)Math.Sqrt(p.SizeX * p.SizeX + p.SizeZ * p.SizeZ) + (info.Drink ? DrinkReach + MapCell : NearMargin);
                int x0 = Math.Max(0, (int)((p.X - reach + halfX) / MapCell)), x1 = Math.Min(_mapW - 1, (int)((p.X + reach + halfX) / MapCell));
                int z0 = Math.Max(0, (int)((p.Z - reach + halfZ) / MapCell)), z1 = Math.Min(_mapH - 1, (int)((p.Z + reach + halfZ) / MapCell));
                for (int cz = z0; cz <= z1; cz++)
                    for (int cx = x0; cx <= x1; cx++)
                    {
                        float mx = -halfX + (cx + 0.5f) * MapCell, mz = -halfZ + (cz + 0.5f) * MapCell;
                        if (Parts.Contains(p, mx, mz, NearMargin)) _map[cz * _mapW + cx] |= bits;
                        else if (info.Drink && Parts.Contains(p, mx, mz, DrinkReach + MapCell)) _map[cz * _mapW + cx] |= DrinkBit;
                    }
            }
            _mapVersion = Version;
        }

        private readonly List<PlacedPart> _play = new List<PlacedPart>();
        private int _playVersion = -1;

        private readonly Dictionary<PlacedPart, PlacedPart> _partners = new Dictionary<PlacedPart, PlacedPart>();
        private int _partnersVersion = -1;

        /// <summary>A teleporter pad's partner pad, or null (see <see cref="Playground.PartnerOf"/>). Remembered until parts change.</summary>
        internal PlacedPart TeleportPartner(PlacedPart pad)
        {
            if (_partnersVersion != Version)
            {
                _partners.Clear();
                _partnersVersion = Version;
            }
            if (!_partners.TryGetValue(pad, out var partner))
            {
                partner = Playground.FindPartner(this, pad);
                _partners[pad] = partner;
            }
            return partner;
        }

        /// <summary>The playground pieces in the tank (slides, staircases, tunnels), in placing order.</summary>
        public PartList PlayPieces
        {
            get
            {
                if (_playVersion != Version)
                {
                    _play.Clear();
                    foreach (var p in _parts) if (Playground.IsPiece(p.Kind)) _play.Add(p);
                    _playVersion = Version;
                }
                return new PartList(_play);
            }
        }

        /// <summary>Used by the save loader.</summary>
        internal void Restore(PlacedPart p)
        {
            _parts.Add(p);
            if (p.Id >= _nextId) _nextId = p.Id + 1;
            Version++;
        }

        internal void SetNextId(int nextId) => _nextId = Math.Max(_nextId, nextId);

        /// <summary>Gives back ids handed out to parts that were taken away again straight after.</summary>
        internal void ResetNextId(int nextId)
        {
            foreach (var p in _parts) if (p.Id >= nextId) return;
            _nextId = Math.Max(1, nextId);
        }
    }

    /// <summary>
    /// A read-only view of a list of parts. It works like IReadOnlyList, but a foreach over it uses
    /// the list's own enumerator, so walking the parts every tick makes no garbage (garbage makes the
    /// game pause now and then to clean up, which shows as a stutter).
    /// </summary>
    public readonly struct PartList : IReadOnlyList<PlacedPart>
    {
        private readonly List<PlacedPart> _list;

        internal PartList(List<PlacedPart> list) { _list = list; }

        public int Count => _list.Count;
        public PlacedPart this[int index] => _list[index];
        public List<PlacedPart>.Enumerator GetEnumerator() => _list.GetEnumerator();
        IEnumerator<PlacedPart> IEnumerable<PlacedPart>.GetEnumerator() => _list.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _list.GetEnumerator();
    }
}
