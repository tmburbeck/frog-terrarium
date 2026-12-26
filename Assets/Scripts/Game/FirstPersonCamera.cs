using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// First-person build mode: walk around inside the tank at frog or builder size and build
    /// Minecraft-style. F goes in and out (Esc also leaves). The mouse looks around, WASD walks,
    /// Shift runs, Space hops (twice quickly to fly; in the air Space goes up and Shift down),
    /// V switches size, E frees the mouse for the menus. The crosshair aims the Build tool:
    /// left click places, right click removes, middle click copies the piece you look at.
    /// 1-9 or the scroll wheel pick from the hotbar. Holding the left button and walking
    /// lays a run of paths or walls.
    ///
    /// Only the camera moves: nothing here is saved, and the simulation never knows.
    /// </summary>
    public sealed class FirstPersonCamera : MonoBehaviour
    {
        public SimulationRunner runner;
        public ToolController tools;

        /// <summary>The one in the game, if any.</summary>
        public static FirstPersonCamera Instance { get; private set; }
        /// <summary>True while the player is walking around inside the tank.</summary>
        public static bool Active => Instance != null && Instance._active;
        /// <summary>True while the mouse turns the head and the crosshair aims the tools (false while E has freed the mouse).</summary>
        public static bool Looking => Active && !Instance._mouseFree;
        /// <summary>The frame on which first-person mode was last left, so Esc there does nothing else.</summary>
        public static int LeftOnFrame { get; private set; } = -1;
        /// <summary>The frame on which a right click picked the mouse back up, so that click removes nothing.</summary>
        public static int RelockedOnFrame { get; private set; } = -1;

        /// <summary>How far the crosshair reaches, in metres.</summary>
        public const float Reach = 6f;
        public const int HotbarSlots = 9;

        public readonly Walker Body = new Walker();
        public float Yaw, Pitch;
        /// <summary>The parts on the number keys. Middle click puts the piece you look at in the current slot.</summary>
        public readonly PartKind[] Hotbar =
        {
            PartKind.Wall, PartKind.Pillar, PartKind.Platform, PartKind.Ramp, PartKind.Slab,
            PartKind.PavedPath, PartKind.GravelPath, PartKind.PicketFence, PartKind.Plant,
        };
        public int HotbarSlot;

        private bool _active, _mouseFree;
        private OrbitCamera _orbit;
        private World _world;
        private float _eyeY;
        private float _lastHop = -1f;
        private GUIStyle _small, _slot;
        private int _stylesVersion = -1;

        private void Awake() { Instance = this; }
        private void OnDestroy() { if (Instance == this) Instance = null; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }

        /// <summary>Goes in or out of first-person mode.</summary>
        public void SetActive(bool on)
        {
            if (on == _active || runner == null || runner.Sim == null) return;
            _orbit = GetComponent<OrbitCamera>();
            var world = runner.Sim.World;
            if (on)
            {
                _world = world;
                // Start where the orbit camera was looking, facing the same way.
                var at = _orbit != null ? _orbit.target : Vector3.zero;
                Body.Ceiling = TankLooks.GlassHeight(world) - 0.15f;
                Body.Place(world.Parts, world.Terrain, at.x, at.z);
                Yaw = _orbit != null ? _orbit.yaw : 0f;
                Pitch = 10f;
                _eyeY = Body.EyeY;
                if (_orbit != null) { _orbit.following = false; _orbit.enabled = false; }
                _active = true;
                _mouseFree = false;
                if (tools != null && !tools.IsPlacing) tools.ChooseBuildPart(Hotbar[HotbarSlot]);
                if (tools != null) tools.LastAction = "First person: WASD walk, Space hop, mouse look, left click build, right click remove. F or Esc to leave.";
            }
            else
            {
                _active = false;
                LeftOnFrame = Time.frameCount;
                if (_orbit != null)
                {
                    // Hand back to the orbit camera, looking at where you were standing.
                    _orbit.enabled = true;
                    _orbit.target = new Vector3(Body.X, Body.Y + 0.3f, Body.Z);
                    _orbit.yaw = Yaw;
                    _orbit.pitch = 35f;
                    _orbit.distance = Mathf.Clamp(_orbit.distance, 3f, 8f);
                }
            }
            ApplyCursor();
        }

        private void ApplyCursor()
        {
            bool lockIt = _active && !_mouseFree;
            Cursor.lockState = lockIt ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockIt;
        }

        private void Update()
        {
            if (runner == null || runner.Sim == null) return;
#if ENABLE_LEGACY_INPUT_MANAGER
            bool typing = GUIUtility.keyboardControl != 0 || GameSettings.Capturing;
            if (!typing && GameSettings.Pressed(GameAction.FirstPerson)) SetActive(!_active);
            if (!_active) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { SetActive(false); return; }
            var world = runner.Sim.World;
            if (world != _world) { _world = world; Body.Place(world.Parts, world.Terrain, Body.X, Body.Z); } // a game was loaded

            if (!typing && GameSettings.Pressed(GameAction.FreeMouse)) { _mouseFree = !_mouseFree; ApplyCursor(); }
            // Clicking back into the tank after using a menu picks the mouse up again.
            if (_mouseFree && Input.GetMouseButtonDown(1)) { _mouseFree = false; RelockedOnFrame = Time.frameCount; ApplyCursor(); }
            if (!_mouseFree && Cursor.lockState != CursorLockMode.Locked && Application.isFocused) ApplyCursor();

            if (!_mouseFree)
            {
                float turn = 2f * GameSettings.OrbitSpeed;
                Yaw += Input.GetAxis("Mouse X") * turn;
                Pitch -= Input.GetAxis("Mouse Y") * turn * (GameSettings.InvertY ? -1f : 1f);
                Pitch = Mathf.Clamp(Pitch, -89f, 89f);
            }

            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            bool hopHeld = !typing && GameSettings.Held(GameAction.Hop);
            bool hopPressed = !typing && GameSettings.Pressed(GameAction.Hop);
            if (hopPressed)
            {
                // Two quick hops switch flying on or off.
                if (Time.unscaledTime - _lastHop < 0.3f) { Body.Flying = !Body.Flying; Body.VelocityY = 0f; _lastHop = -1f; }
                else _lastHop = Time.unscaledTime;
            }
            if (!typing && GameSettings.Pressed(GameAction.BodySize))
            {
                Body.Body = Body.Body == WalkerBody.Builder ? WalkerBody.Frog : WalkerBody.Builder;
                Body.Place(world.Parts, world.Terrain, Body.X, Body.Z);
                tools.LastAction = Body.Body == WalkerBody.Frog ? "Frog size: the world is huge." : "Builder size.";
            }

            Vector3 keys = Vector3.zero;
            if (!typing)
                keys = new Vector3(
                    (GameSettings.Held(GameAction.PanRight) ? 1f : 0f) - (GameSettings.Held(GameAction.PanLeft) ? 1f : 0f), 0f,
                    (GameSettings.Held(GameAction.PanForward) ? 1f : 0f) - (GameSettings.Held(GameAction.PanBack) ? 1f : 0f));
            if (keys.sqrMagnitude > 1f) keys.Normalize();
            float speed = Body.Flying ? Body.Body.Walk * Walker.FlyFactor * (shift ? 1f : 1.5f)
                        : shift ? Body.Body.Run : Body.Body.Walk;
            var move = Quaternion.Euler(0f, Yaw, 0f) * keys * speed;
            Body.Step(world.Parts, world.Terrain, Time.unscaledDeltaTime, move.x, move.z,
                      hopPressed, hopHeld, Body.Flying && shift);

            HandleHotbar();
#endif
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        private void HandleHotbar()
        {
            if (tools == null || GUIUtility.keyboardControl != 0) return;
            int pick = -1;
            for (int k = 0; k < HotbarSlots; k++) if (Input.GetKeyDown(KeyCode.Alpha1 + k)) pick = k;
            if (!_mouseFree)
            {
                float scroll = Input.mouseScrollDelta.y;
                if (scroll < -0.01f) pick = (HotbarSlot + 1) % HotbarSlots;
                else if (scroll > 0.01f) pick = (HotbarSlot + HotbarSlots - 1) % HotbarSlots;
            }
            if (pick >= 0) { HotbarSlot = pick; tools.ChooseBuildPart(Hotbar[pick]); }
        }
#endif

        /// <summary>Called by the tools when middle click copies a piece: it goes in the current slot.</summary>
        public void TookPiece(PartKind kind) => Hotbar[HotbarSlot] = kind;

        private void LateUpdate()
        {
            if (!_active) return;
            // Stepping up a slab or path glides the eyes up instead of jumping.
            float eye = Body.EyeY;
            _eyeY = Mathf.Abs(eye - _eyeY) > 1f ? eye : Mathf.Lerp(_eyeY, eye, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            if (Body.VelocityY != 0f || Body.Flying) _eyeY = eye;
            transform.SetPositionAndRotation(new Vector3(Body.X, _eyeY, Body.Z), Quaternion.Euler(Pitch, Yaw, 0f));
            if (_orbit != null)
            {
                // The rest of the game (which animals think in detail, the sounds) follows where you stand.
                _orbit.target = new Vector3(Body.X, Body.Y, Body.Z);
                _orbit.distance = 2f;
            }
        }

        private void OnGUI()
        {
            if (!_active || tools == null) return;
            HudSkin.Apply();
            EnsureStyles();
            float scale = Mathf.Max(1f, Screen.height / 1080f) * GameSettings.UiScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale, h = Screen.height / scale;

            if (!_mouseFree)
            {
                // Crosshair: green when the piece fits, red when it doesn't.
                var c = tools.IsPlacing && tools.HasCursor && !tools.GhostValid ? new Color(1f, 0.4f, 0.35f) : Color.white;
                var old = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.5f);
                GUI.DrawTexture(new Rect(w * 0.5f - 11f, h * 0.5f - 2f, 22f, 4f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(w * 0.5f - 2f, h * 0.5f - 11f, 4f, 22f), Texture2D.whiteTexture);
                GUI.color = c;
                GUI.DrawTexture(new Rect(w * 0.5f - 10f, h * 0.5f - 1f, 20f, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(w * 0.5f - 1f, h * 0.5f - 10f, 2f, 20f), Texture2D.whiteTexture);
                GUI.color = old;
            }

            // The hotbar, above the tool bar.
            const float slotW = 104f, slotH = 44f;
            float x0 = (w - HotbarSlots * (slotW + 4f)) * 0.5f, y = h - GameHud.BuildBarSpace - slotH - 10f;
            var eco = runner.Sim.World.Economy;
            for (int k = 0; k < HotbarSlots; k++)
            {
                var info = Parts.Info(Hotbar[k]);
                bool on = k == HotbarSlot && tools.CurrentTool == Tool.Build && tools.BuildKind == Hotbar[k];
                string label = (k + 1) + "  " + info.Name + (eco.PartUnlocked(Hotbar[k]) ? "" : " (locked)");
                var r = new Rect(x0 + k * (slotW + 4f), y, slotW, slotH);
                if (GUI.Toggle(r, on, label, _slot) && !on) { HotbarSlot = k; tools.ChooseBuildPart(Hotbar[k]); }
            }
            string hint = (Body.Flying ? "Flying (Space up, Shift down, Space twice to land)" : Body.Swimming ? "Swimming" : "Walking")
                + " · " + Body.Body.Name + " size (" + Key(GameAction.BodySize) + ")"
                + " · Left click build, right click remove, middle click copy"
                + " · " + Key(GameAction.FreeMouse) + (_mouseFree ? ": back to looking (or right click)" : ": free the mouse for menus")
                + " · " + Key(GameAction.FirstPerson) + " or Esc: leave";
            GUI.Label(new Rect(0f, y - 24f, w, 22f), hint, _small);
            if (tools.IsPlacing && tools.HasCursor && !tools.GhostValid && !string.IsNullOrEmpty(tools.GhostWhy))
                GUI.Label(new Rect(0f, h * 0.5f + 18f, w, 22f), "Can't build here: " + tools.GhostWhy, _small);
            GUI.matrix = Matrix4x4.identity;
        }

        private static string Key(GameAction a) => GameSettings.KeyFor(a);

        private void EnsureStyles()
        {
            if (_small != null && _stylesVersion == HudSkin.Version) return;
            _stylesVersion = HudSkin.Version;
            _small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 13 };
            _small.normal.textColor = Color.white;
            _slot = new GUIStyle(GUI.skin.button) { fontSize = 12, wordWrap = true };
        }
    }
}
