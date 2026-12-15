using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Themed landmarks part 12: a Western frontier town. Weathered timber buildings with tall false
    /// fronts: a saloon with swinging doors and a balcony, a general store and sheriff's office, a water
    /// tower on a trestle, a hitching rail on a plank boardwalk and a little white frontier chapel.
    /// Shapes are built at scale 1, door or front at -Z.
    /// </summary>
    public static partial class MadeShapes
    {
        private static readonly V3 OldTimber = new V3(0.62f, 0.5f, 0.38f);
        private static readonly V3 DarkTimber = new V3(0.36f, 0.27f, 0.2f);
        private static readonly V3 Tin = new V3(0.5f, 0.5f, 0.48f);

        /// <summary>A plank porch with a roof on posts across the front of a building, from x0 to x1, at depth z (its front edge).</summary>
        private static void Porch(ShapeBuilder b, float x0, float x1, float wallZ, float depth, float roofY)
        {
            float cx = (x0 + x1) * 0.5f, w = x1 - x0, z = wallZ - depth * 0.5f;
            b.Box(new V3(cx, 0.03f, z), new V3(w, 0.04f, depth), Surface.Planks, OldTimber * 0.9f, 0f, 0, 0.02f);
            int posts = Math.Max(2, (int)(w / 0.3f) + 1);
            for (int k = 0; k < posts; k++)
            {
                float x = x0 + 0.02f + (w - 0.04f) * k / (posts - 1);
                b.Box(new V3(x, (roofY + 0.05f) * 0.5f, wallZ - depth + 0.02f), new V3(0.025f, roofY - 0.05f, 0.025f), Surface.Planks, DarkTimber, 0f, 1);
            }
            // A sloping tin roof.
            var low = new V3(cx, roofY, wallZ - depth - 0.02f);
            var high = new V3(cx, roofY + 0.06f, wallZ);
            var along = (high - low).Normalised;
            var up = V3.Cross(along, new V3(1f, 0f, 0f));
            if (up.Y < 0f) up = up * -1f;
            b.Box((low + high) * 0.5f, new V3(1f, 0f, 0f), up, along, new V3(w * 0.5f + 0.02f, 0.008f, (high - low).Length * 0.5f), Surface.Metal, Tin, 0f, 0);
        }

        /// <summary>A tall flat false front above a building's roof, with a plain sign board and a cornice.</summary>
        private static void FalseFront(ShapeBuilder b, float cx, float halfW, float z, float y0, float top, V3 sign)
        {
            b.Box(new V3(cx, (y0 + top) * 0.5f, z), new V3(halfW * 2f, top - y0, 0.03f), Surface.Planks, White, 1f, 1, 0.02f);
            b.Box(new V3(cx, top + 0.01f, z - 0.01f), new V3(halfW * 2f + 0.04f, 0.02f, 0.05f), Surface.Planks, DarkTimber, 0f, 1);
            b.Box(new V3(cx, (y0 + top) * 0.5f + 0.01f, z - 0.018f), new V3(halfW * 1.4f, (top - y0) * 0.45f, 0.006f), Surface.Planks, sign, 0f, 1);
        }

        // ---- Saloon ----

        /// <summary>The saloon's balcony floor, at scale 1.</summary>
        public const float SaloonBalcony = 0.46f;

        /// <summary>
        /// A two-storey timber saloon with a tall false front, a porch with swinging half-doors, a
        /// balcony with a railing along the upper floor and a stair up its side. Frogs climb the stair
        /// and sit on the balcony; shy ones shelter inside.
        /// </summary>
        public static MeshData Saloon(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f - 0.18f, hz = sz * 0.5f - 0.04f, front = -hz + 0.24f, roof = 0.82f;
            b.Box(new V3(0f, roof * 0.5f, (front + hz) * 0.5f), new V3(hx * 2f, roof, hz - front), Surface.Planks, White, 1f, 1, 0.02f);
            b.Box(new V3(0f, roof + 0.01f, (front + hz) * 0.5f), new V3(hx * 2f + 0.02f, 0.02f, hz - front + 0.02f), Surface.Metal, Tin, 0f, 1);
            FalseFront(b, 0f, hx + 0.02f, front - 0.015f, roof - 0.02f, sy - 0.03f, new V3(0.55f, 0.15f, 0.1f));
            // The porch and the swinging doors.
            Porch(b, -hx, hx, front, 0.2f, 0.38f);
            Opening(b, new V3(0f, 0.05f, front - 0.004f), new V3(0f, 0f, -1f), 0.14f, 0.24f, 0);
            for (int s = -1; s <= 1; s += 2)
                b.Box(new V3(s * 0.034f, 0.15f, front - 0.012f), new V3(0.064f, 0.1f, 0.008f), Surface.Planks, DarkTimber * 1.3f, 0f, 1);
            for (int s = -1; s <= 1; s += 2)
                Opening(b, new V3(s * hx * 0.6f, 0.12f, front - 0.004f), new V3(0f, 0f, -1f), 0.12f, 0.14f, 0);
            // Upper floor windows and the balcony on the porch roof.
            for (int k = -1; k <= 1; k++)
                Opening(b, new V3(k * hx * 0.6f, SaloonBalcony + 0.06f, front - 0.004f), new V3(0f, 0f, -1f), 0.08f, 0.16f, 0);
            float bz = front - 0.1f;
            b.Box(new V3(0f, SaloonBalcony - 0.01f, bz), new V3(hx * 2f, 0.02f, 0.2f), Surface.Planks, OldTimber, 0f, 0);
            b.Box(new V3(0f, SaloonBalcony + 0.08f, front - 0.19f), new V3(hx * 2f, 0.012f, 0.012f), Surface.Planks, DarkTimber, 0f, 1);
            for (int k = 0; k <= 12; k++)
            {
                float x = -hx + 2f * hx * k / 12f;
                b.Box(new V3(x, SaloonBalcony + 0.04f, front - 0.19f), new V3(0.01f, 0.08f, 0.01f), Surface.Planks, DarkTimber, 0f, 1);
            }
            // The stair up the right side to the balcony.
            const int steps = 7;
            for (int k = 0; k < steps; k++)
            {
                float y = SaloonBalcony * (k + 1) / steps;
                b.Box(new V3(hx + 0.08f, y - 0.01f, front + 0.4f - 0.4f * (k + 1) / steps), new V3(0.12f, 0.02f, 0.07f), Surface.Planks, OldTimber, 0f, 0);
            }
            b.Box(new V3(hx + 0.08f, SaloonBalcony - 0.01f, front - 0.06f), new V3(0.14f, 0.02f, 0.12f), Surface.Planks, OldTimber, 0f, 0);
            // Barrels by the door and a lamp that glows at night.
            for (int s = -1; s <= 1; s += 2)
                Lathe(b, new V3(s * (hx - 0.08f), 0.05f, front - 0.1f), new[] { 0f, 0.04f, 0.08f, 0.12f }, new[] { 0.04f, 0.048f, 0.048f, 0.04f }, 12, Surface.Planks, OldTimber, 0f, 0f, true);
            Bead(b, new V3(0.12f, 0.33f, front - 0.04f), new V3(0.015f, 0.022f, 0.015f), Surface.Glow, new V3(1f, 0.8f, 0.5f), 0f, NightGlow + 1f);
            return b.Build();
        }

        // ---- General store and sheriff's office ----

        /// <summary>The top of the barrels on the store's porch, at scale 1.</summary>
        public const float BarrelTop = 0.17f;

        /// <summary>
        /// Two timber shops side by side under their own false fronts: a general store with crates and
        /// barrels on its porch, and a sheriff's office with a barred window and a star on its sign. Frogs
        /// hop up onto the barrels and sit there; shy ones shelter inside.
        /// </summary>
        public static MeshData GeneralStore(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f - 0.03f, hz = sz * 0.5f - 0.04f, front = -hz + 0.24f, roof = 0.5f;
            float mid = -hx * 0.15f;
            // The store (left) and the office (right), a little lower.
            b.Box(new V3((-hx + mid) * 0.5f, roof * 0.5f, (front + hz) * 0.5f), new V3(mid + hx, roof, hz - front), Surface.Planks, White, 1f, 1, 0.02f);
            b.Box(new V3((mid + hx) * 0.5f, (roof - 0.06f) * 0.5f, (front + hz) * 0.5f), new V3(hx - mid - 0.02f, roof - 0.06f, hz - front), Surface.Planks, White * 0.85f, 1f, 1, 0.02f);
            FalseFront(b, (-hx + mid) * 0.5f, (mid + hx) * 0.5f, front - 0.015f, roof - 0.02f, sy - 0.03f, new V3(0.2f, 0.35f, 0.25f));
            FalseFront(b, (mid + hx) * 0.5f, (hx - mid) * 0.5f - 0.01f, front - 0.015f, roof - 0.08f, sy - 0.18f, new V3(0.55f, 0.45f, 0.3f));
            // The sheriff's star on the office sign.
            var star = new V3((mid + hx) * 0.5f, (roof - 0.08f + sy - 0.18f) * 0.5f + 0.01f, front - 0.036f);
            for (int k = 0; k < 5; k++)
            {
                double a = Math.PI * 2 * k / 5;
                var dir = new V3((float)Math.Sin(a), (float)Math.Cos(a), 0f);
                b.Box(star + dir * 0.02f, dir, V3.Cross(new V3(0f, 0f, -1f), dir), new V3(0f, 0f, -1f), new V3(0.022f, 0.008f, 0.003f), Surface.Metal, Gold, 0f, 1);
            }
            Porch(b, -hx, hx, front, 0.22f, 0.36f);
            // Doors and windows: a big shop window, and a barred window by the office door.
            Opening(b, new V3(mid - 0.12f, 0.05f, front - 0.004f), new V3(0f, 0f, -1f), 0.12f, 0.24f, 0);
            Opening(b, new V3((-hx + mid) * 0.5f - 0.08f, 0.1f, front - 0.004f), new V3(0f, 0f, -1f), 0.24f, 0.16f, 0);
            Opening(b, new V3(mid + 0.12f, 0.05f, front - 0.004f), new V3(0f, 0f, -1f), 0.11f, 0.22f, 0);
            float wx = (mid + hx) * 0.5f + 0.12f;
            Opening(b, new V3(wx, 0.12f, front - 0.004f), new V3(0f, 0f, -1f), 0.12f, 0.12f, 0);
            for (int k = -2; k <= 2; k++)
                b.Box(new V3(wx + k * 0.022f, 0.18f, front - 0.01f), new V3(0.006f, 0.12f, 0.006f), Surface.Metal, new V3(0.2f, 0.2f, 0.2f), 0f, 1);
            // Barrels and crates on the store's porch.
            for (int k = 0; k < 2; k++)
                Lathe(b, new V3(-hx + 0.08f + k * 0.11f, 0.05f, front - 0.1f), new[] { 0f, 0.04f, 0.08f, BarrelTop - 0.05f }, new[] { 0.045f, 0.052f, 0.052f, 0.045f }, 12, Surface.Planks, OldTimber, 0f, 0f, true);
            b.Box(new V3(mid - 0.3f, 0.1f, front - 0.08f), new V3(0.1f, 0.1f, 0.1f), Surface.Planks, OldTimber * 1.1f, 0f, 1);
            b.Box(new V3(mid - 0.3f, 0.19f, front - 0.08f), new V3(0.08f, 0.08f, 0.08f), Surface.Planks, OldTimber, 0f, 1);
            return b.Build();
        }

        // ---- Water tower ----

        /// <summary>The walkway round the bottom of the water tower's tank, at scale 1.</summary>
        public const float TankWalk = 0.78f;

        /// <summary>
        /// A railroad water tower: a round wooden tank bound with iron hoops, on a timber trestle of four
        /// braced legs, with a conical roof, a ladder up to the walkway round the tank and a swinging spout.
        /// Frogs climb the ladder to the walkway.
        /// </summary>
        public static MeshData WaterTower(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float legs = sx * 0.5f - 0.1f, tankR = sx * 0.5f - 0.1f, tankTop = sy - 0.28f;
            // The trestle: four legs leaning in a little, with cross braces.
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    Rod(b, new V3(i * legs, 0.012f, j * legs), new V3(i * legs * 0.8f, TankWalk, j * legs * 0.8f), 0.025f, Surface.Planks, DarkTimber, 0f, 6);
            for (int f = 0; f < 4; f++)
            {
                double a = Math.PI * 0.5 * f;
                var n = new V3((float)Math.Sin(a), 0f, -(float)Math.Cos(a));
                var t = new V3(-n.Z, 0f, n.X);
                for (int k = 0; k < 2; k++)
                {
                    float y0 = Math.Max(0.012f, k * TankWalk * 0.5f), y1 = k * TankWalk * 0.5f + TankWalk * 0.5f;
                    float s0 = legs * (1f - 0.2f * y0 / TankWalk), s1 = legs * (1f - 0.2f * y1 / TankWalk);
                    Rod(b, n * s0 + t * s0 + new V3(0f, y0, 0f), n * s1 - t * s1 + new V3(0f, y1, 0f), 0.01f, Surface.Planks, DarkTimber, 0f, 5);
                    Rod(b, n * s0 - t * s0 + new V3(0f, y0, 0f), n * s1 + t * s1 + new V3(0f, y1, 0f), 0.01f, Surface.Planks, DarkTimber, 0f, 5);
                }
            }
            // The walkway, the tank and its hoops, and the roof.
            Lathe(b, new V3(0f, TankWalk - 0.03f, 0f), new[] { 0f, 0.03f, 0.03f }, new[] { tankR + 0.07f, tankR + 0.07f, 0f }, 18, Surface.Planks, OldTimber, 0f, 0f, true);
            Lathe(b, new V3(0f, TankWalk, 0f), new[] { 0f, tankTop - TankWalk }, new[] { tankR, tankR }, 20, Surface.Planks, White, 1f, 0.02f);
            for (int k = 1; k <= 4; k++)
                Ring(b, new V3(0f, TankWalk + (tankTop - TankWalk) * k / 5f, 0f), new V3(1f, 0f, 0f), new V3(0f, 0f, 1f), tankR + 0.004f, 0.006f, Surface.Metal, new V3(0.18f, 0.18f, 0.18f), 0f);
            Lathe(b, new V3(0f, tankTop, 0f), new[] { 0f, 0.02f, sy - tankTop - 0.01f }, new[] { tankR + 0.05f, tankR + 0.04f, 0.01f }, 20, Surface.Planks, DarkTimber, 0f, 0f, true);
            // The ladder up the front leg line, and the spout swung to the side.
            float lz = -legs - 0.02f;
            for (int i = -1; i <= 1; i += 2)
                Rod(b, new V3(i * 0.05f, 0.008f, lz), new V3(i * 0.05f, TankWalk, -tankR - 0.06f), 0.006f, Surface.Planks, DarkTimber, 0f, 5);
            for (int k = 1; k < 8; k++)
            {
                float f = k / 8f;
                b.Box(new V3(0f, TankWalk * f, lz + (-tankR - 0.06f - lz) * f), new V3(0.1f, 0.01f, 0.018f), Surface.Planks, DarkTimber, 0f, 1);
            }
            var spout = new V3(tankR * 0.7f, TankWalk + 0.04f, -tankR * 0.7f);
            Rod(b, spout, spout + new V3(0.12f, -0.08f, -0.08f), 0.02f, Surface.Metal, Tin * 0.8f, 0f, 8);
            _ = sz;
            return b.Build();
        }

        // ---- Hitching rail ----

        /// <summary>
        /// A length of plank boardwalk with a hitching rail along its front edge, as outside every shop in
        /// a frontier town. Drag it out in runs along the street.
        /// </summary>
        public static MeshData HitchingRail(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.5f, hz = sz * 0.5f;
            const int planks = 8;
            for (int k = 0; k < planks; k++)
            {
                float x = -hx + sx * (k + 0.5f) / planks;
                b.Box(new V3(x, 0.025f, 0.02f), new V3(sx / planks - 0.006f, 0.03f, sz - 0.06f), Surface.Planks, OldTimber * (0.9f + 0.05f * (k % 3)), 1f, 0, 0.02f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(new V3(s * (hx - 0.06f), sy * 0.5f, -hz + 0.02f), new V3(0.03f, sy, 0.03f), Surface.Planks, DarkTimber, 0f, 1);
            }
            b.Box(new V3(0f, sy - 0.03f, -hz + 0.02f), new V3(sx - 0.08f, 0.025f, 0.025f), Surface.Planks, DarkTimber * 1.15f, 0f, 1);
            return b.Build();
        }

        // ---- Frontier chapel ----

        /// <summary>
        /// A little white clapboard chapel of the frontier: a steep shingle roof, a square bell tower
        /// over the door with a pointed steeple and a cross, plank steps and tall windows. Shy frogs
        /// shelter inside.
        /// </summary>
        public static MeshData FrontierChapel(float sx, float sy, float sz)
        {
            var b = new ShapeBuilder();
            float hx = sx * 0.4f, hz = sz * 0.5f - 0.04f, front = -hz + 0.13f, wall = 0.42f, ridge = wall + 0.26f;
            b.Box(new V3(0f, 0.03f, 0.02f), new V3(hx * 2f + 0.04f, 0.06f, hz * 2f - 0.04f), Surface.Planks, OldTimber, 0f, 1);
            b.Box(new V3(0f, 0.06f + (wall - 0.06f) * 0.5f, (front + hz) * 0.5f), new V3(hx * 2f, wall - 0.06f, hz - front), Surface.Planks, White, 1f, 1, 0.02f);
            Gable(b, hx + 0.05f, front - 0.03f, hz + 0.03f, wall - 0.02f, ridge, Surface.Planks, DarkTimber, 0f, 0.02f);
            GableEnd(b, hx, hz - 0.005f, wall, ridge - 0.03f, Surface.Planks, White, 1f);
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                    Opening(b, new V3(s * (hx + 0.004f), 0.16f, front + 0.15f + k * (hz - front - 0.25f) / 2f), new V3(s, 0f, 0f), 0.06f, 0.18f, 2);
            // The tower over the door: square, then a belfry, then the steeple and the cross.
            float tw = 0.13f, tz = front + tw * 0.5f - 0.02f, towerTop = ridge + 0.1f;
            b.Box(new V3(0f, (0.06f + towerTop) * 0.5f, tz), new V3(tw * 2f, towerTop - 0.06f, tw * 2f), Surface.Planks, White, 1f, 1, 0.02f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(new V3(s * (tw - 0.015f), towerTop + 0.07f, tz), new V3(0.03f, 0.14f, tw * 2f), Surface.Planks, White, 1f, 1);
                b.Box(new V3(0f, towerTop + 0.07f, tz + s * (tw - 0.015f)), new V3(tw * 2f, 0.14f, 0.03f), Surface.Planks, White, 1f, 1);
            }
            Lathe(b, new V3(0f, towerTop + 0.07f - 0.04f, tz), new[] { 0f, 0.01f, 0.04f, 0.055f, 0.06f }, new[] { 0.04f, 0.036f, 0.026f, 0.02f, 0f }, 12, Surface.Metal, Bronze, 0f, 0f, true);
            Opening(b, new V3(0f, towerTop + 0.02f, tz - tw - 0.004f), new V3(0f, 0f, -1f), 0.1f, 0.1f, 1);
            float steepleBase = towerTop + 0.14f, crossH = 0.12f;
            Frustum(b, 0f, tz, steepleBase, sy - crossH, tw + 0.02f, tw + 0.02f, 0.008f, 0.008f, Surface.Planks, DarkTimber, 0f);
            LatinCross(b, new V3(0f, sy - crossH, tz), crossH, new V3(0.92f, 0.9f, 0.86f));
            // The door and steps.
            Opening(b, new V3(0f, 0.06f, tz - tw - 0.004f), new V3(0f, 0f, -1f), 0.1f, 0.2f, 2);
            for (int k = 0; k < 2; k++)
                b.Box(new V3(0f, 0.015f + k * 0.02f, tz - tw - 0.06f + k * 0.03f), new V3(0.18f, 0.03f + k * 0.02f, 0.06f), Surface.Planks, OldTimber, 0f, 1);
            return b.Build();
        }
    }
}
