using System.Diagnostics;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Times how long the game's own code takes each frame: from the first script's Update to the
    /// last script's LateUpdate. Whatever is left of a frame is drawing, the graphics driver and the
    /// engine. The speed test uses it to tell whether a slow frame was the game's code or the drawing.
    /// </summary>
    [DefaultExecutionOrder(-32000)]
    public sealed class FrameClock : MonoBehaviour
    {
        private const int Kept = 8;
        private static readonly Stopwatch Watch = Stopwatch.StartNew();
        private static readonly long[] Starts = new long[Kept];
        private static readonly double[] Scripts = new double[Kept];
        private static readonly int[] Frames = new int[Kept];

        private void Update()
        {
            int f = Time.frameCount, k = f % Kept;
            Frames[k] = f;
            Starts[k] = Watch.ElapsedTicks;
            Scripts[k] = -1;
        }

        internal static void EndOfScripts()
        {
            int f = Time.frameCount, k = f % Kept;
            if (Frames[k] != f) return;
            Scripts[k] = (Watch.ElapsedTicks - Starts[k]) * 1000.0 / Stopwatch.Frequency;
        }

        /// <summary>Milliseconds the game's scripts took in that frame, or -1 if it wasn't timed (too long ago, or no clock running).</summary>
        public static double ScriptMsOf(int frame)
        {
            int k = frame % Kept;
            return Frames[k] == frame ? Scripts[k] : -1;
        }
    }

    /// <summary>The other end of <see cref="FrameClock"/>: runs after every other script's LateUpdate.</summary>
    [DefaultExecutionOrder(32000)]
    public sealed class FrameClockEnd : MonoBehaviour
    {
        private void LateUpdate() => FrameClock.EndOfScripts();
    }
}
