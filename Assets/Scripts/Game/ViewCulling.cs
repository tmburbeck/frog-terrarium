using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// What the camera can see this frame, so pieces and frogs outside the view are not drawn at all
    /// (on a laptop, drawing every piece and frog in full every frame cost 25 ms of a 43 ms frame).
    /// Worked out once per frame from the main camera. With no camera, everything counts as visible.
    /// </summary>
    public static class ViewCulling
    {
        private static readonly Plane[] Planes = new Plane[6];
        private static int _frame = -1;
        private static bool _have;

        /// <summary>Set false to draw everything (handy when hunting a drawing bug).</summary>
        public static bool Enabled = true;

        private static void Refresh()
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;
            var cam = Camera.main;
            _have = Enabled && cam != null;
            if (_have) GeometryUtility.CalculateFrustumPlanes(cam, Planes);
        }

        /// <summary>True if any of the box can be on screen.</summary>
        public static bool Visible(Bounds b)
        {
            Refresh();
            return !_have || GeometryUtility.TestPlanesAABB(Planes, b);
        }

        /// <summary>True if any of the ball can be on screen.</summary>
        public static bool Visible(Vector3 centre, float radius)
        {
            Refresh();
            if (!_have) return true;
            for (int k = 0; k < 6; k++)
                if (Planes[k].GetDistanceToPoint(centre) < -radius) return false;
            return true;
        }

        /// <summary>The box round a mesh once moved, turned and sized by m.</summary>
        public static Bounds Transform(Bounds local, Matrix4x4 m)
        {
            var c = m.MultiplyPoint3x4(local.center);
            var e = local.extents;
            var ext = new Vector3(
                Mathf.Abs(m.m00) * e.x + Mathf.Abs(m.m01) * e.y + Mathf.Abs(m.m02) * e.z,
                Mathf.Abs(m.m10) * e.x + Mathf.Abs(m.m11) * e.y + Mathf.Abs(m.m12) * e.z,
                Mathf.Abs(m.m20) * e.x + Mathf.Abs(m.m21) * e.y + Mathf.Abs(m.m22) * e.z);
            return new Bounds(c, ext * 2f);
        }
    }
}
