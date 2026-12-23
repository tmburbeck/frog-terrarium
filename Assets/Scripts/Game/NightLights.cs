using System;
using System.Collections.Generic;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Night in the tank (infrastructure part 4). Works out how dark the room is from the
    /// computer's clock (or the Settings choice of always day or always night), tells the
    /// simulation (insects gather round lights at night), turns the lamps' glow up in the shader,
    /// dims the tank's own lamp a little, and lights the ground round the lamps nearest the camera
    /// with a few small point lights. Simple graphics keeps the glow but skips the point lights.
    /// </summary>
    public sealed class NightLights : MonoBehaviour
    {
        public SimulationRunner runner;
        public TankVisuals visuals;

        /// <summary>At most this many real lights at once, for Tim's laptop.</summary>
        public const int MaxLights = 4;
        /// <summary>True while the speed test measures the game without lamp lights.</summary>
        public static bool Off;
        /// <summary>How much the tank lamp dims at full night (when that setting is on).</summary>
        public const float NightDimming = 0.6f;

        private static readonly int NightId = Shader.PropertyToID("_FrogNight");
        private readonly List<Light> _pool = new List<Light>();
        private readonly List<PlacedPart> _nearest = new List<PlacedPart>();
        private float _night = -1f;
        private Vector3 _focus;
        private Comparison<PlacedPart> _byDistance;

        /// <summary>How dark it is now, 0 day to 1 night.</summary>
        public float Night => Mathf.Max(0f, _night);

        /// <summary>The hour the room and the tank use: the clock's, or noon / 11 pm when Settings fixes day or night.</summary>
        public static float Hour(DateTime now)
        {
            switch (GameSettings.TankNight)
            {
                case 1: return 12f;
                case 2: return 23f;
                default: return now.Hour + now.Minute / 60f;
            }
        }

        /// <summary>How dark the room is at a time, 0 to 1.</summary>
        public static float NightAt(DateTime now)
            => 1f - RoomLooks.DaylightAt(Hour(now), RoomLooks.SeasonOf(now.Month));

        private void Update()
        {
            if (runner == null || runner.Sim == null) return;
            var world = runner.Sim.World;
            float night = Mathf.Max(NightAt(DateTime.Now), world.Troubles.Dark); // a storm or a prowler brings the dark with it
            // Ease towards it, so switching the setting fades rather than snaps.
            _night = _night < 0f ? night : Mathf.MoveTowards(_night, night, Time.unscaledDeltaTime * 0.5f);
            world.Night = _night;
            world.DailyRhythm = GameSettings.FrogHours;
            Shader.SetGlobalFloat(NightId, _night);
            if (visuals != null) visuals.Dim = GameSettings.NightDims ? 1f - NightDimming * _night : 1f;
            UpdateLights(world);
        }

        private void UpdateLights(World world)
        {
            bool want = !Off && _night > 0.15f && GraphicsSafety.Level < GraphicsSafety.Simple
                        && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
            _nearest.Clear();
            if (want)
            {
                // The lamps nearest where the camera looks get the real lights.
                var cam = Camera.main;
                var orbit = cam != null ? cam.GetComponent<OrbitCamera>() : null;
                Vector3 focus = orbit != null ? orbit.target : (cam != null ? cam.transform.position : Vector3.zero);
                var lights = world.Parts.Lights;
                for (int k = 0; k < lights.Count; k++) _nearest.Add(lights[k]);
                _focus = focus;
                _nearest.Sort(_byDistance ??= (p, q) => Dist2(p, _focus).CompareTo(Dist2(q, _focus))); // made once: no garbage each frame
                if (_nearest.Count > MaxLights) _nearest.RemoveRange(MaxLights, _nearest.Count - MaxLights);
            }
            while (_pool.Count < _nearest.Count) _pool.Add(MakeLight(_pool.Count));
            for (int k = 0; k < _pool.Count; k++)
            {
                var l = _pool[k];
                bool on = k < _nearest.Count;
                if (l.enabled != on) l.enabled = on;
                if (!on) continue;
                var p = _nearest[k];
                var info = p.Info;
                float y = world.Parts.BaseHeight(p, world.Terrain) + info.LightY * p.Scale;
                l.transform.position = new Vector3(p.X, y, p.Z);
                l.range = info.LightRange * p.Scale * 1.3f;
                l.intensity = 1.6f * _night * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(info.LightRange / 2f));
                // The mushroom lamp glows in its own colour; the others are warm white.
                l.color = p.Kind == PartKind.MushroomLamp
                    ? Color.Lerp(new Color(p.R / 255f, p.G / 255f, p.B / 255f), Color.white, 0.35f)
                    : new Color(1f, 0.8f, 0.52f);
            }
        }

        private static float Dist2(PlacedPart p, Vector3 focus)
        {
            float dx = p.X - focus.x, dz = p.Z - focus.z;
            return dx * dx + dz * dz;
        }

        private Light MakeLight(int k)
        {
            var go = new GameObject("Lamp light " + k);
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.shadows = LightShadows.None; // shadows from point lights are too dear for the laptop
            l.enabled = false;
            return l;
        }

        private void OnDisable()
        {
            Shader.SetGlobalFloat(NightId, 0f);
            if (visuals != null) visuals.Dim = 1f;
        }
    }
}
