using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Keeps the game smooth on slower computers by trading a little sharpness for speed, only when
    /// frames are slow. It steps down a ladder: first the picture is drawn a touch smaller (and
    /// stretched to fit the screen), then the soft corner shading (ambient occlusion) and the High
    /// detail extras go, and only then does the picture get smaller again, because a small picture
    /// looks blurry and missing corner shading is hard to spot. When frames are quick again it tries the
    /// step back up, and remembers a step that proved too slow so it does not keep flickering.
    /// Tim's Snapdragon laptop went from 23 to 55 FPS in a heavy tank at half size. Switched off in
    /// Settings, or during the speed test, the game draws at full quality.
    /// </summary>
    public sealed class AutoSharpness : MonoBehaviour
    {
        /// <summary>Each step: how big the picture is drawn, and whether the costly effects stay on.</summary>
        private static readonly (float scale, bool effects)[] Ladder =
        {
            (1f, true), (0.9f, true), (0.9f, false), (0.8f, false), (0.7f, false), (0.6f, false), (0.5f, false),
        };

        /// <summary>Slower than this (about 55 FPS) for a second steps down.</summary>
        public const float SlowMs = 1000f / 55f;
        /// <summary>Quicker than this (about 58 FPS) for a few seconds tries a step up.</summary>
        public const float QuickMs = 1000f / 58f;
        public const float SlowFor = 1f, QuickFor = 4f, RetryAfter = 30f;

        /// <summary>The step in use now (0 = full quality).</summary>
        public static int Step { get; private set; }
        /// <summary>True while the step in use has switched the costly effects off (read by GraphicsSafety and TankVisuals).</summary>
        public static bool EffectsOff => Ladder[Step].effects == false;
        /// <summary>How big the picture is drawn now, 0.5 to 1.</summary>
        public static float Scale => Ladder[Step].scale;
        public static int Steps => Ladder.Length;

        private float _average = 16.7f, _slowTime, _quickTime, _sinceChange;
        private readonly float[] _failedAt = new float[Ladder.Length];
        private int _cameFrom = -1;
        private int _applied = -1;

        private void OnEnable()
        {
            for (int k = 0; k < _failedAt.Length; k++) _failedAt[k] = -1000f;
        }

        private void Update()
        {
            if (!GameSettings.AutoSharpness || PerformanceBenchmark.AnyRunning
                || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                // Full quality: switched off, or the speed test is measuring the real thing.
                Set(0);
                _slowTime = _quickTime = 0f;
                return;
            }
            float ms = Mathf.Min(Time.unscaledDeltaTime * 1000f, 250f); // a loading hitch is not slowness
            _average = Mathf.Lerp(_average, ms, 0.1f);
            _sinceChange += Time.unscaledDeltaTime;
            if (_sinceChange < 0.5f) return; // let a change settle before judging it

            _slowTime = _average > SlowMs ? _slowTime + Time.unscaledDeltaTime : 0f;
            _quickTime = _average < QuickMs ? _quickTime + Time.unscaledDeltaTime : 0f;
            if (_slowTime >= SlowFor && Step < Ladder.Length - 1)
            {
                // Slow straight after stepping up to here: this step is too much for now, so it is
                // not tried again for a while (no flickering between two sizes).
                if (_cameFrom == Step + 1 && _sinceChange < 3f) _failedAt[Step] = Time.unscaledTime;
                ChangeTo(Step + 1);
            }
            else if (_quickTime >= QuickFor && Step > 0 && Time.unscaledTime - _failedAt[Step - 1] > RetryAfter)
            {
                ChangeTo(Step - 1);
            }
        }

        private void ChangeTo(int step)
        {
            _cameFrom = Step;
            _sinceChange = 0f;
            _slowTime = _quickTime = 0f;
            Set(step);
        }

        private void Set(int step)
        {
            Step = Mathf.Clamp(step, 0, Ladder.Length - 1);
            if (_applied == Step) return;
            _applied = Step;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) urp.renderScale = Scale;
            GraphicsSafety.Apply(Camera.main); // ambient occlusion on or off with the step
        }

        private void OnDisable()
        {
            Step = 0;
            _applied = -1;
            // The pipeline is a shared asset: never leave it drawing small (in the editor it would stay so).
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) urp.renderScale = 1f;
        }
    }
}
