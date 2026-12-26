using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Free 3D orbit camera. Right mouse drag to orbit, middle drag or WASD to pan,
    /// scroll to zoom from a whole-tank view down to a single frog, toward whatever is under the
    /// mouse pointer. Double-clicking (see ToolController) glides the camera to a new centre.
    /// Speeds, the vertical direction and the pan keys come from the player's settings.
    /// </summary>
    public sealed class OrbitCamera : MonoBehaviour
    {
        public Vector3 target = Vector3.zero;
        public float distance = 18f;
        public float minDistance = 0.5f;
        public float maxDistance = 60f;
        public float yaw = 0f;
        public float pitch = 45f;
        public float orbitSpeed = 4f;
        public float panSpeed = 1f;
        public float zoomSpeed = 0.15f;

        /// <summary>Set by the frog inspector's Follow button: the camera keeps this point centred.</summary>
        public bool following;
        /// <summary>While true the mouse and keys don't move the camera (the title screen flies it).</summary>
        public bool inputLocked;
        /// <summary>Slides the camera right and up, in distances, without turning it, so the target sits off centre (the title screen puts the tank up to the right).</summary>
        public Vector2 frameShift;
        public Vector3 followPoint;
        /// <summary>For finding what is under the pointer, and which part of the screen is menus (both optional).</summary>
        public SimulationRunner runner;
        public GameHud hud;

        /// <summary>As close as Focus and a double-click come when the camera is far out.</summary>
        public const float CloseUp = 7f;
        private const float GlideRate = 7f;
        private bool _gliding;
        private Vector3 _glideTarget;
        private float _glideDistance;

        /// <summary>Moves the camera to look at a point, zooming in if it is far out.</summary>
        public void Focus(Vector3 point)
        {
            _gliding = false;
            target = point;
            distance = Mathf.Min(distance, CloseUp);
        }

        /// <summary>Glides to a new centre and distance (or jumps there, if the player switched menu motion off).</summary>
        public void GlideTo(Vector3 point, float toDistance)
        {
            _glideTarget = point;
            _glideDistance = Mathf.Clamp(toDistance, minDistance, maxDistance);
            _gliding = GameSettings.MenuMotion;
            if (_gliding) return;
            target = _glideTarget;
            distance = _glideDistance;
        }

        /// <summary>Glides out to see the whole tank.</summary>
        public void GlideToWholeTank()
        {
            var world = runner != null && runner.Sim != null ? runner.Sim.World : null;
            float halfX = world != null ? world.HalfSizeX : 10f, halfZ = world != null ? world.HalfSizeZ : 6f;
            float glass = world != null ? TankLooks.GlassHeight(world) : TankLooks.GlassHeights[0];
            GlideTo(new Vector3(0f, CameraMoves.WholeTankHeight(glass), 0f), CameraMoves.WholeTankDistance(halfX, halfZ, glass));
        }

        /// <summary>The spot in the tank a ray from the camera meets first: a building part, the ground or the back wall.</summary>
        public bool PointAlong(Ray ray, out Vector3 point)
        {
            point = default;
            if (runner == null || runner.Sim == null) return false;
            var world = runner.Sim.World;
            Vector3 o = ray.origin, d = ray.direction;
            float reach = 200f;
            bool hit = world.Terrain.Raycast(o.x, o.y, o.z, d.x, d.y, d.z, reach, out float x, out float y, out float z);
            if (hit) { point = new Vector3(x, y, z); reach = Vector3.Distance(o, point); }
            if (Walker.RayPart(world.Parts, world.Terrain, o.x, o.y, o.z, d.x, d.y, d.z, reach, out float along) != null)
            {
                point = o + d * along;
                return true;
            }
            return hit || (!world.BackWallHidden && ToolController.WallPoint(world, o, d, out point));
        }

        private void OnDisable() => _gliding = false;

        private void LateUpdate()
        {
            if (following) target = Vector3.Lerp(target, followPoint, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!inputLocked) HandleInput();
#endif
            if (inputLocked) _gliding = false;
            if (_gliding) Glide(1f - Mathf.Exp(-GlideRate * Time.unscaledDeltaTime));
            Place();
        }

        private void Glide(float share)
        {
            if (!following) target = Vector3.Lerp(target, _glideTarget, share); // following already moves the target
            distance = Mathf.Lerp(distance, _glideDistance, share);
            _gliding = Mathf.Abs(distance - _glideDistance) > 0.01f || (!following && (target - _glideTarget).sqrMagnitude > 1e-4f);
        }

        private void Place()
        {
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            var shift = (rot * Vector3.right * frameShift.x + rot * Vector3.up * frameShift.y) * distance;
            transform.SetPositionAndRotation(target - rot * Vector3.forward * distance + shift, rot);
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        private void HandleInput()
        {
            if (Input.GetMouseButton(1))
            {
                float turn = orbitSpeed * GameSettings.OrbitSpeed;
                yaw += Input.GetAxis("Mouse X") * turn;
                pitch -= Input.GetAxis("Mouse Y") * turn * (GameSettings.InvertY ? -1f : 1f);
            }
            pitch = Mathf.Clamp(pitch, 5f, 89f);

            var flatRight = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            var flatForward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            float panScale = panSpeed * GameSettings.PanSpeed * distance * 0.05f;
            if (Input.GetMouseButton(2))
                target -= (flatRight * Input.GetAxis("Mouse X") + flatForward * Input.GetAxis("Mouse Y")) * panScale;
            var keys = new Vector3(
                (GameSettings.Held(GameAction.PanRight) ? 1f : 0f) - (GameSettings.Held(GameAction.PanLeft) ? 1f : 0f), 0f,
                (GameSettings.Held(GameAction.PanForward) ? 1f : 0f) - (GameSettings.Held(GameAction.PanBack) ? 1f : 0f));
            if (Input.GetMouseButton(2) || keys.sqrMagnitude > 0f) { following = false; _gliding = false; } // panning takes over
            target += (flatRight * keys.x + flatForward * keys.z) * panScale * 10f * Time.unscaledDeltaTime;

            float scroll = Input.mouseScrollDelta.y;
            // Over a menu the wheel scrolls the menu, not the camera.
            if (scroll != 0f && (hud == null || !hud.IsPointerOverMenu(Input.mousePosition)))
                Zoom(1f - Mathf.Clamp(scroll * zoomSpeed * GameSettings.ZoomSpeed, -0.9f, 0.9f), Input.mousePosition);
        }
#endif

        /// <summary>
        /// Zooms by a factor (under 1 = closer), keeping what is at a screen position where it is on
        /// screen. While following a frog, or with the setting off, it zooms on the middle instead.
        /// </summary>
        public void Zoom(float factor, Vector3 screenPosition)
        {
            _gliding = false;
            var cam = GetComponent<Camera>();
            if (following || !GameSettings.ZoomToPointer || cam == null || runner == null || runner.Sim == null
                || !cam.pixelRect.Contains(new Vector2(screenPosition.x, screenPosition.y)))
            {
                distance = Mathf.Clamp(distance * factor, minDistance, maxDistance);
                return;
            }
            Place(); // the camera may have turned or moved this frame
            var ray = cam.ScreenPointToRay(screenPosition);
            var forward = transform.forward;
            // Nothing there (the room behind the tank): use the spot as deep as what the camera looks at.
            if (!PointAlong(ray, out var p)) p = ray.GetPoint(distance / Mathf.Max(0.1f, Vector3.Dot(ray.direction, forward)));
            var world = runner.Sim.World;
            CameraMoves.ZoomToward(ref target.x, ref target.y, ref target.z, ref distance, forward.x, forward.y, forward.z,
                p.x, p.y, p.z, factor, minDistance, maxDistance, world.HalfSizeX, world.HalfSizeZ, TankLooks.GlassHeight(world));
        }
    }
}
