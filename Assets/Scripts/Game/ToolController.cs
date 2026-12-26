using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    public enum Tool
    {
        Select,
        Raise,
        Lower,
        Smooth,
        Paint,
        PlaceHeater,
        PlaceMister,
        PlaceFeeder,
        AddFrog,
        AddCrickets,
        Remove,
        /// <summary>Place building parts (the Build menu).</summary>
        Build,
        /// <summary>Move the selected part (and whatever stands on it).</summary>
        MovePart,
        /// <summary>Place a whole saved blueprint.</summary>
        PlaceBlueprint,
        /// <summary>Place a smart controller.</summary>
        PlaceController,
        /// <summary>Shape the back wall with the wall brush (buildable backdrop part 2).</summary>
        SculptWall,
        /// <summary>Dig a hole with a heaped rim (Phase 8 part 8).</summary>
        Dig,
        /// <summary>Pack the ground hard and flat, so frogs leave no prints (Phase 8 part 8).</summary>
        Pack,
    }

    /// <summary>
    /// Turns mouse and keyboard input into player commands: sculpting, painting, placing and
    /// selecting devices, undo and redo. This is the one place where Unity code changes the
    /// simulation, and it only does so between simulation ticks, on the main thread.
    ///
    /// Left mouse uses the current tool. Right and middle mouse stay with the camera.
    /// With the Select tool, a double-click centres the camera on a frog or spot.
    /// Ctrl+Z undo, Ctrl+Y redo, [ and ] change brush size, Esc goes back to Select.
    /// Building (see ToolController.Build.cs): R turns the part (Shift+R the other way), G switches
    /// grid placement, Delete removes the selected part.
    /// </summary>
    public sealed partial class ToolController : MonoBehaviour
    {
        public SimulationRunner runner;
        public GameHud hud;
        public DeviceView deviceView;

        public Tool CurrentTool = Tool.Select;
        public GroundLayer PaintLayer = GroundLayer.Moss;
        /// <summary>What the wall brush does (push out, carve, smooth or erase).</summary>
        public WallBrush WallBrushMode = WallBrush.PushOut;
        /// <summary>The wall brush is on the back wall: <see cref="CursorPoint"/> is the spot on it (x along, y up, z at the back glass).</summary>
        public bool OnWall { get; private set; }
        public float BrushRadius = 1.2f;
        /// <summary>0..1. Raise and lower move at up to 1.5 m per second at full strength.</summary>
        public float BrushStrength = 0.5f;

        public const float MinBrushRadius = 0.3f, MaxBrushRadius = 4f;
        public const float SelectDistance = 0.7f;

        /// <summary>Which species the "+ Frog" tool adds (index into SpeciesCatalog.Frogs).</summary>
        public byte FrogSpecies;
        /// <summary>The "+ Frog" tool alternates female and male, so two clicks make a pair.</summary>
        private Sex _nextSex = Sex.Female;

        public int SelectedDeviceId { get; set; }
        /// <summary>Id of the frog shown in the inspector (0 = none).</summary>
        public int SelectedAgentId { get; set; }
        public bool HasCursor { get; private set; }
        /// <summary>First person: the part the crosshair is on (0 = none).</summary>
        public int LookPartId { get; private set; }
        public Vector3 CursorPoint { get; private set; }
        public TerrainHistory History { get; private set; }
        /// <summary>What the last command did (or why it was refused), shown in the menus for a few seconds.</summary>
        public string LastAction
        {
            get => _lastAction;
            set { _lastAction = value ?? ""; LastActionTime = Time.unscaledTime; }
        }
        public float LastActionTime { get; private set; } = float.NegativeInfinity;
        private string _lastAction = "";

        private World _world;
        private bool _stroking;

        public bool IsBrush(Tool t) => t == Tool.Raise || t == Tool.Lower || t == Tool.Smooth || t == Tool.Paint || t == Tool.Dig || t == Tool.Pack;

        public void SetTool(Tool tool)
        {
            EndStroke();
            CurrentTool = tool;
            _ghostKey = float.NaN;
        }

        private void Update()
        {
            if (runner == null || runner.Sim == null) return;
            var world = runner.Sim.World;
            if (world != _world || (History != null && History.Terrain != world.Terrain))
            {
                _world = world;
                History = new TerrainHistory(world.Terrain);
                _stroking = false;
                SelectedDeviceId = 0;
                SelectedAgentId = 0;
                SelectedPartId = 0;
                _ghostKey = float.NaN;
            }
            if (world.Devices.Find(SelectedDeviceId) == null) SelectedDeviceId = 0;
            if (SelectedAgentId != 0 && world.Agents.IndexOf(SelectedAgentId) < 0) SelectedAgentId = 0; // eaten, or rehomed
            if (SelectedPartId != 0 && world.Parts.Find(SelectedPartId) == null) SelectedPartId = 0;

#if ENABLE_LEGACY_INPUT_MANAGER
            HandleKeys();
            UpdateCursor(world);
            UpdateGhost(world);

            bool looking = FirstPersonCamera.Looking;
            bool overUi = !looking && hud != null && hud.IsPointerOverUi(Input.mousePosition);
            if (Input.GetMouseButtonDown(0))
            {
                if (IsDoubleClick(overUi)) CentreCamera(world);
                else if (!overUi && HasCursor) Press(world);
            }
            if (looking) FirstPersonClicks(world);
            if (_stroking)
            {
                if (Input.GetMouseButton(0)) Stroke(world, Time.unscaledDeltaTime);
                else EndStroke();
            }
            UpdateRun(world, Input.GetMouseButton(0));
#endif
        }

        private void LateUpdate()
        {
            if (deviceView == null || _world == null) return;
            if (HasCursor && IsBrush(CurrentTool))
                deviceView.DrawRing(_world.Terrain, CursorPoint.x, CursorPoint.z, BrushRadius);
            if (OnWall)
            {
                WallSpot(_world, CursorPoint, out float wallX, out float wallY);
                deviceView.DrawWallRing(_world, wallX, wallY, BrushRadius);
            }
            var selPart = _world.Parts.Find(SelectedPartId);
            if (selPart != null && CurrentTool != Tool.MovePart)
                deviceView.DrawRing(_world.Terrain, selPart.X, selPart.Z, 0.5f * Mathf.Max(selPart.SizeX, selPart.SizeZ) + 0.15f);
            if (runner != null && runner.Frogs != null) runner.Frogs.WatchedId = SelectedAgentId;
            int sel = SelectedAgentId != 0 ? _world.Agents.IndexOf(SelectedAgentId) : -1;
            if (sel >= 0)
            {
                var at = RenderClock.PositionOf(_world.Agents, sel);
                deviceView.DrawRing(_world.Terrain, at.x, at.z, 0.3f);
            }
        }

        private readonly DoubleClick _clicks = new DoubleClick();
        private int _firstClickFrame = -1, _doubleClickFrame = -1;
        /// <summary>How far the mouse may move between the two clicks, in pixels.</summary>
        private static float DoubleClickReach => Mathf.Max(6f, Screen.height * 0.008f);

        /// <summary>
        /// True if a press now is the second half of a double-click in the tank. The first click can open
        /// a frog's card right under the mouse; the menus leave that second press alone, so it never lands
        /// on a button such as Sell.
        /// </summary>
        public bool OwnsClick(Vector3 mouse) => _doubleClickFrame == Time.frameCount
            || (_firstClickFrame < Time.frameCount && CurrentTool == Tool.Select
                && _clicks.WouldComplete(Time.unscaledTime, mouse.x, mouse.y, DoubleClickReach));

        /// <summary>
        /// Centres the camera on the frog just clicked (and follows it until the camera is moved), or on
        /// the spot under the mouse. Outside the tank, it goes back to the view of the whole tank.
        /// </summary>
        public void CentreCamera(World world)
        {
            var cam = Camera.main;
            var orbit = cam != null ? cam.GetComponent<OrbitCamera>() : null;
            if (orbit == null) return;
            float close = Mathf.Min(orbit.distance, OrbitCamera.CloseUp);
            // Outside the tank (no cursor) the selected frog is from some earlier click.
            int frog = HasCursor && SelectedAgentId != 0 ? world.Agents.IndexOf(SelectedAgentId) : -1;
            orbit.following = frog >= 0;
            if (frog >= 0)
            {
                orbit.followPoint = RenderClock.PositionOf(world.Agents, frog);
                orbit.GlideTo(orbit.followPoint, close);
            }
#if ENABLE_LEGACY_INPUT_MANAGER
            else if (orbit.PointAlong(cam.ScreenPointToRay(Input.mousePosition), out var p)) orbit.GlideTo(p, close);
#endif
            else orbit.GlideToWholeTank();
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        private bool IsDoubleClick(bool overUi)
        {
            Vector3 m = Input.mousePosition;
            // Only while selecting: quick clicks with other tools place and sculpt.
            if (CurrentTool != Tool.Select || FirstPersonCamera.Active || (overUi && !OwnsClick(m))) { _clicks.Forget(); return false; }
            if (_clicks.Press(Time.unscaledTime, m.x, m.y, DoubleClickReach)) { _doubleClickFrame = Time.frameCount; return true; }
            _firstClickFrame = Time.frameCount;
            return false;
        }

        private void HandleKeys()
        {
            if (GameSettings.Capturing) return; // the Settings window is waiting for a key
            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)
                        || Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (ctrl && Input.GetKeyDown(KeyCode.Z)) { if (shift) Redo(); else Undo(); }
            if (ctrl && Input.GetKeyDown(KeyCode.Y)) Redo();
            if (GameSettings.Pressed(GameAction.BrushSmaller)) BrushRadius = Mathf.Max(MinBrushRadius, BrushRadius / 1.2f);
            if (GameSettings.Pressed(GameAction.BrushBigger)) BrushRadius = Mathf.Min(MaxBrushRadius, BrushRadius * 1.2f);
            bool escLeavesFirstPerson = FirstPersonCamera.Active || FirstPersonCamera.LeftOnFrame == Time.frameCount;
            if (Input.GetKeyDown(KeyCode.Escape) && !escLeavesFirstPerson) { SetTool(Tool.Select); SelectedDeviceId = 0; SelectedAgentId = 0; SelectedPartId = 0; }
            if (GameSettings.Pressed(GameAction.Delete) && SelectedDeviceId != 0) RemoveDevice(SelectedDeviceId);
            HandleBuildKeys(shift);
        }

        private void UpdateCursor(World world)
        {
            HasCursor = false;
            OnWall = false;
            LookPartId = 0;
            var cam = Camera.main;
            if (cam == null) return;
            bool looking = FirstPersonCamera.Looking;
            if (CurrentTool == Tool.SculptWall)
            {
                var r = looking ? cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)) : cam.ScreenPointToRay(Input.mousePosition);
                if (WallPoint(world, r.origin, r.direction, out var p)) { HasCursor = true; OnWall = true; CursorPoint = p; }
                return;
            }
            // In first person the crosshair in the middle of the screen aims, and only so far.
            var ray = looking ? cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)) : cam.ScreenPointToRay(Input.mousePosition);
            float reach = looking ? FirstPersonCamera.Reach : 200f;
            float hitDistance = float.PositiveInfinity;
            if (world.Terrain.Raycast(ray.origin.x, ray.origin.y, ray.origin.z, ray.direction.x, ray.direction.y, ray.direction.z,
                                      reach, out float x, out float y, out float z))
            {
                HasCursor = true;
                CursorPoint = new Vector3(x, y, z);
                hitDistance = Vector3.Distance(ray.origin, CursorPoint);
            }
            if (!looking) return;
            // Looking at a piece: aim just in front of the face you see, so a new piece goes against it
            // (or on top of it), and remember it for right click (remove) and middle click (copy).
            var part = Walker.RayPart(world.Parts, world.Terrain, ray.origin.x, ray.origin.y, ray.origin.z,
                                      ray.direction.x, ray.direction.y, ray.direction.z, Mathf.Min(reach, hitDistance), out float d);
            if (part == null) return;
            LookPartId = part.Id;
            HasCursor = true;
            CursorPoint = ray.origin + ray.direction * Mathf.Max(0f, d - 0.03f);
        }

        /// <summary>
        /// Where a ray meets the back wall: the plane of the back glass, within the wall's width and up
        /// to the top of the glass. The wall brush ignores the ground and everything in the tank.
        /// </summary>
        public static bool WallPoint(World world, Vector3 origin, Vector3 direction, out Vector3 point)
        {
            point = default;
            float glass = world.HalfSizeZ + TankVisuals.GlassGap, height = TankLooks.GlassHeight(world);
            if (world.Round)
            {
                // Where the ray leaves the round glass: on its back arc, that is the wall.
                if (!RoundShapes.LeavesAt(origin.x, origin.z, direction.x, direction.z, glass, out float leaves)) return false;
                point = origin + direction * leaves;
                return Mathf.Abs(Mathf.Atan2(point.x, point.z)) <= RoundShapes.WallArc && point.y >= 0f && point.y <= height;
            }
            if (direction.z <= 1e-4f) return false; // looking away from the back wall
            float t = (glass - origin.z) / direction.z;
            if (t <= 0f) return false;
            point = origin + direction * t;
            return Mathf.Abs(point.x) <= world.HalfSizeX + TankVisuals.GlassGap && point.y >= 0f && point.y <= height;
        }

        /// <summary>
        /// A point on the back wall in the wall brush's own space (see <see cref="WallSculpt"/>), which is
        /// stretched to cover a round tank's longer wall and taller glass.
        /// </summary>
        public static void WallSpot(World world, Vector3 point, out float x, out float y)
        {
            x = world.Round ? Mathf.Atan2(point.x, point.z) / RoundShapes.WallArc * world.HalfSizeX : point.x;
            y = point.y * WallSculpt.Height / TankLooks.GlassHeight(world);
        }

        /// <summary>The other way round: where a point of the wall brush's space is, just at the back glass.</summary>
        public static Vector3 WallSpotToTank(World world, float x, float y)
        {
            y *= TankLooks.GlassHeight(world) / WallSculpt.Height;
            float glass = world.HalfSizeZ + TankVisuals.GlassGap;
            if (!world.Round) return new Vector3(x, y, glass);
            float angle = x / world.HalfSizeX * RoundShapes.WallArc;
            return new Vector3(glass * Mathf.Sin(angle), y, glass * Mathf.Cos(angle));
        }

        /// <summary>First person: right click removes what the crosshair is on, middle click copies it to the hotbar.</summary>
        private void FirstPersonClicks(World world)
        {
            if (Input.GetMouseButtonDown(1) && !_runActive && FirstPersonCamera.RelockedOnFrame != Time.frameCount)
            {
                var d = HasCursor ? world.Devices.Nearest(CursorPoint.x, CursorPoint.z, SelectDistance * 0.6f) : null;
                if (LookPartId != 0) RemovePart(LookPartId);
                else if (d != null) RemoveDevice(d.Id);
            }
            if (Input.GetMouseButtonDown(2) && LookPartId != 0)
            {
                SelectedPartId = LookPartId;
                var kind = world.Parts.Find(LookPartId).Kind;
                CopySelectedPart();
                if (Parts.FrogsOnly(kind)) return;
                var fp = FirstPersonCamera.Instance;
                if (fp != null) fp.TookPiece(kind);
                LastAction = "Copied the " + Parts.Info(kind).Name.ToLowerInvariant() + " to the hotbar.";
            }
        }
#endif

        /// <summary>The part under a click: in first person the one the crosshair is on, otherwise the topmost one under the spot.</summary>
        private PlacedPart LookedAtPart(World world, float x, float z)
            => FirstPersonCamera.Looking ? world.Parts.Find(LookPartId) : world.Parts.PartAt(x, z, world.Terrain);

        /// <summary>How far round your hand (a tool used in the tank) frogs may be startled, in metres.</summary>
        public const float HandReach = 1.5f;

        private void Press(World world)
        {
            float x = CursorPoint.x, z = CursorPoint.z;
            // Your hand in the tank may startle frogs close by (see Alarm); picking one out touches just that frog.
            if (CurrentTool != Tool.Select && CurrentTool != Tool.SculptWall) world.Disturb(x, z, HandReach, 1f);
            switch (CurrentTool)
            {
                case Tool.Select:
                {
                    // Frogs first: they are what you usually want to click.
                    int frog = NearestFrog(world, x, z, 0.6f);
                    if (frog >= 0) world.Touch(world.Agents.Id[frog]);
                    var d = frog < 0 ? world.Devices.Nearest(x, z, SelectDistance) : null;
                    var part = frog < 0 && d == null ? LookedAtPart(world, x, z) : null;
                    SelectedAgentId = frog >= 0 ? world.Agents.Id[frog] : 0;
                    SelectedDeviceId = d != null ? d.Id : 0;
                    SelectedPartId = part != null ? part.Id : 0;
                    break;
                }
                case Tool.AddFrog:
                {
                    if (world.Terrain.IsWater(x, z) || world.Agents.Count >= World.MaxAgents) break;
                    var eco = world.Economy;
                    var buying = SpeciesCatalog.FrogOf(FrogSpecies);
                    if (!eco.SpeciesUnlocked(FrogSpecies)) { LastAction = buying.Name + "s need research first (Money menu)."; break; }
                    if (!eco.Spend(Economy.FrogCost(FrogSpecies), Words.A(Words.InText(buying.Name)), out string why)) { LastAction = why; break; }
                    int i = world.AddFrog(x, z, FrogSpecies, _nextSex);
                    SelectedAgentId = world.Agents.Id[i];
                    SelectedDeviceId = 0;
                    LastAction = "Added " + SpeciesCatalog.FrogName(SelectedAgentId) + ", a " + (_nextSex == Sex.Female ? "female " : "male ")
                               + Words.InText(SpeciesCatalog.FrogOf(FrogSpecies).Name);
                    _nextSex = _nextSex == Sex.Female ? Sex.Male : Sex.Female;
                    break;
                }
                case Tool.AddCrickets:
                {
                    if (!world.Economy.Spend(Economy.CricketsCost, "10 crickets", out string why)) { LastAction = why; break; }
                    var rng = world.Random.Get("player");
                    int added = 0;
                    for (int k = 0; k < 10 && world.Agents.Count < World.MaxAgents; k++)
                    {
                        world.FindDryGround(rng, x - 0.6f, x + 0.6f, z - 0.6f, z + 0.6f, out float cx, out float cz);
                        int i = world.AddInsect(cx, cz, rng);
                        world.Agents.Age[i] = SpeciesCatalog.Insect.AdultAge;
                        added++;
                    }
                    LastAction = "Released " + added + " crickets";
                    break;
                }
                case Tool.PlaceHeater:
                case Tool.PlaceMister:
                case Tool.PlaceFeeder:
                case Tool.PlaceController:
                {
                    var kind = CurrentTool == Tool.PlaceHeater ? DeviceKind.Heater
                             : CurrentTool == Tool.PlaceMister ? DeviceKind.Mister
                             : CurrentTool == Tool.PlaceController ? DeviceKind.Controller : DeviceKind.Feeder;
                    var eco = world.Economy;
                    string what = kind == DeviceKind.Controller ? "smart controller" : kind.ToString().ToLowerInvariant();
                    if (!eco.DeviceUnlocked(kind)) { LastAction = "The " + what + " needs research first (Money menu)."; break; }
                    if (!eco.Spend(Economy.DeviceCost(kind), "a " + what, out string why)) { LastAction = why; break; }
                    var d = world.Devices.Add(kind, x, z);
                    SelectedDeviceId = d.Id;
                    SelectedAgentId = 0;
                    LastAction = "Placed " + d.DisplayName;
                    SetTool(Tool.Select);
                    break;
                }
                case Tool.Remove:
                {
                    var d = world.Devices.Nearest(x, z, SelectDistance);
                    if (d != null) { RemoveDevice(d.Id); break; }
                    var part = LookedAtPart(world, x, z);
                    if (part != null) RemovePart(part.Id);
                    break;
                }
                case Tool.Build:
                case Tool.MovePart:
                case Tool.PlaceBlueprint:
                    PressBuild(world);
                    break;
                case Tool.SculptWall:
                    if (!OnWall || world.BackWallHidden) break;
                    if (!TankLooks.BuyWallSculpt(world, out string whyNot)) { LastAction = whyNot; break; }
                    world.WallSculpt.BeginStroke();
                    _stroking = true;
                    Stroke(world, Time.unscaledDeltaTime);
                    break;
                default:
                    if (IsBrush(CurrentTool))
                    {
                        History.BeginStroke();
                        _stroking = true;
                        Stroke(world, Time.unscaledDeltaTime);
                    }
                    break;
            }
        }

        private void Stroke(World world, float dt)
        {
            if (!HasCursor) return;
            if (CurrentTool == Tool.SculptWall)
            {
                if (!OnWall) return;
                WallSpot(world, CursorPoint, out float wallX, out float wallY);
                world.WallSculpt.Apply(WallBrushMode, wallX, wallY, BrushRadius, 1.6f * BrushStrength, Mathf.Min(dt, 0.05f));
                return;
            }
            BrushMode mode;
            float strength;
            switch (CurrentTool)
            {
                case Tool.Raise: mode = BrushMode.Raise; strength = 1.5f * BrushStrength; break;
                case Tool.Lower: mode = BrushMode.Lower; strength = 1.5f * BrushStrength; break;
                case Tool.Smooth: mode = BrushMode.Smooth; strength = 8f * BrushStrength; break;
                case Tool.Paint: mode = BrushMode.Paint; strength = 1f; break;
                case Tool.Dig: mode = BrushMode.Dig; strength = 1.5f * BrushStrength; break;
                case Tool.Pack: mode = BrushMode.Pack; strength = 6f * BrushStrength; break;
                default: return;
            }
            world.Disturb(CursorPoint.x, CursorPoint.z, BrushRadius + HandReach, 0.7f);
            // Cap the step so a stalled frame cannot dig a crater in one go.
            TerrainBrush.Apply(world.Terrain, mode, CursorPoint.x, CursorPoint.z, BrushRadius, strength, Mathf.Min(dt, 0.05f), PaintLayer);
        }

        private void EndStroke()
        {
            if (!_stroking) return;
            _stroking = false;
            History?.EndStroke();
            _world?.WallSculpt.EndStroke();
        }

        public void Undo()
        {
            EndStroke();
            if (CurrentTool == Tool.SculptWall && _world != null) { if (_world.WallSculpt.Undo()) LastAction = "Undo (back wall)"; return; }
            if (History != null && History.Undo()) LastAction = "Undo";
        }

        public void Redo()
        {
            EndStroke();
            if (CurrentTool == Tool.SculptWall && _world != null) { if (_world.WallSculpt.Redo()) LastAction = "Redo (back wall)"; return; }
            if (History != null && History.Redo()) LastAction = "Redo";
        }

        private static int NearestFrog(World world, float x, float z, float maxDistance)
        {
            var a = world.Agents;
            int best = -1;
            float bestD2 = maxDistance * maxDistance;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog) continue;
                float dx = a.PosX[i] - x, dz = a.PosZ[i] - z, d2 = dx * dx + dz * dz;
                if (!a.IsLandFrog(i)) d2 *= 2f; // grown frogs win over eggs and tadpoles under the same click
                if (d2 < bestD2) { bestD2 = d2; best = i; }
            }
            return best;
        }

        /// <summary>Takes a frog out of the tank (the inspector's Rehome button).</summary>
        public void RehomeFrog(int id)
        {
            if (_world == null) return;
            int i = _world.Agents.IndexOf(id);
            if (i < 0) return;
            LastAction = "Rehomed " + SpeciesCatalog.FrogName(id);
            _world.Rehome(i);
            if (SelectedAgentId == id) SelectedAgentId = 0;
        }

        /// <summary>Sells a frog (the inspector's Sell button).</summary>
        public void SellFrog(int id)
        {
            if (_world == null) return;
            int i = _world.Agents.IndexOf(id);
            if (i < 0) return;
            string name = SpeciesCatalog.FrogName(id);
            float value = _world.Sell(i);
            LastAction = "Sold " + name + " for " + Economy.Format(value);
            if (SelectedAgentId == id) SelectedAgentId = 0;
        }

        /// <summary>Gives a frog to a buyer's contract (the inspector's contract buttons).</summary>
        public void DeliverFrog(int contractId, int id)
        {
            if (_world == null) return;
            int i = _world.Agents.IndexOf(id);
            if (i < 0) return;
            string name = SpeciesCatalog.FrogName(id);
            var c = _world.Economy.Contracts.Find(x => x.Id == contractId);
            float reward = c != null ? _world.ContractPay(c) : 0f;
            bool last = c != null && c.Delivered + 1 >= c.Needed;
            if (!_world.Deliver(contractId, i, out string why)) { LastAction = why; return; }
            LastAction = last ? "Contract done! Paid " + Economy.Format(reward) + "." : "Handed over " + name + " for the contract.";
            if (SelectedAgentId == id) SelectedAgentId = 0;
        }

        /// <summary>Refills a feeder, paying for the crickets in money mode.</summary>
        public void RefillFeeder(Device d)
        {
            if (_world == null || d == null) return;
            if (!_world.Economy.Spend(_world.FeederRefillCost, "a feeder refill", out string why)) { LastAction = why; return; }
            d.Supply = DeviceStore.FeederCapacity;
            LastAction = "Refilled the feeder";
        }

        /// <summary>Changes a device's automation tier (Basic, Sensor or Smart).</summary>
        public void SetDeviceMode(Device d, DeviceMode mode)
        {
            if (_world == null || d == null) return;
            LastAction = _world.SetDeviceMode(d, mode, out string why)
                ? d.DisplayName + " set to " + DeviceStore.ModeName(d.Kind, mode) : why;
        }

        /// <summary>Changes how the tank gets cleaned.</summary>
        public void SetCleaning(DeviceMode mode)
        {
            if (_world == null) return;
            LastAction = _world.SetCleaning(mode, out string why) ? "Cleaning: " + World.CleaningName(mode) : why;
        }

        /// <summary>Cleans the tank now.</summary>
        public void CleanTank()
        {
            if (_world == null) return;
            LastAction = _world.CleanTank(out string why) ? "Cleaned the tank" : why;
        }

        /// <summary>Adds a culture of springtails or isopods to the soil (Phase 8 part 4, see SoilLife).</summary>
        public void AddCleanupCrew(bool isopods)
        {
            if (_world == null) return;
            LastAction = SoilLife.AddCulture(_world, isopods, out string why)
                ? (isopods ? "Added isopods: they spread through the damp soil and eat the waste" : "Added springtails: they spread through the damp soil and eat waste and mold")
                : why;
        }

        /// <summary>Puts a culture of fruit flies on every fruit dish (Phase 8 part 7, see FruitFlies).</summary>
        public void AddFruitFlies()
        {
            if (_world == null) return;
            LastAction = FruitFlies.AddCulture(_world, out string why) ? "Added fruit flies: they breed on the fruit and the frogs snap them up" : why;
        }

        /// <summary>Takes all frog eggs out of the water.</summary>
        public void CollectEggs()
        {
            if (_world == null) return;
            int n = _world.CollectEggs();
            LastAction = n == 0 ? "No eggs to collect" : "Collected " + n + (n == 1 ? " egg" : " eggs");
        }

        /// <summary>Rehomes the oldest frogs until the tank is down to its frog limit.</summary>
        public void RehomeExtras()
        {
            if (_world == null) return;
            int n = _world.RehomeExtras();
            LastAction = n == 0 ? "No frogs needed rehoming" : "Rehomed " + n + (n == 1 ? " frog" : " frogs");
            if (SelectedAgentId != 0 && _world.Agents.IndexOf(SelectedAgentId) < 0) SelectedAgentId = 0;
        }

        /// <summary>Switches the "+ Frog" tool to the next species.</summary>
        public void NextFrogSpecies()
        {
            FrogSpecies = (byte)((FrogSpecies + 1) % SpeciesCatalog.Frogs.Length);
            SetTool(Tool.AddFrog);
        }

        /// <summary>Picks the species the "+ Frog" tool adds, and the tool with it (the species book's button).</summary>
        public void ChooseFrogSpecies(byte species)
        {
            FrogSpecies = species;
            SetTool(Tool.AddFrog);
        }

        /// <summary>Puts every escaped frog back in the tank (the escape alert's Bring back button).</summary>
        public void BringBackEscapedFrogs()
        {
            if (_world == null) return;
            int n = _world.BringBackEscapedFrogs();
            LastAction = n == 1 ? "Brought 1 frog back" : "Brought " + n + " frogs back";
        }

        public void RemoveDevice(int id)
        {
            var d = _world?.Devices.Find(id);
            if (d == null) return;
            LastAction = "Removed " + d.DisplayName;
            _world.Economy.RefundHalf(Economy.DeviceCost(d.Kind));
            _world.Devices.Remove(id);
            if (SelectedDeviceId == id) SelectedDeviceId = 0;
        }
    }
}
