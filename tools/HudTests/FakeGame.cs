// Stand-ins for the parts of the game that only draw the tank or play sound, so the menus can run without them.
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    public sealed class FrogRenderer
    {
        public FrogRenderer(params Material[] m) { }
        public bool Ready => false;
        public int WatchedId, Skipped, Simpler;
        public bool IsAirborne(int id) => id % 7 == 0;
        public void Draw(World w, float s, float d) { }
    }

    public sealed class InsectRenderer
    {
        public InsectRenderer(Material m) { }
        public bool Ready => false;
        public int Skipped, Simpler;
        public void Draw(AgentStore a, float t, bool gpu, float dt = 0f) { }
        public void DrawCrew(World w, Vector3 c, float t) { }
        public void DrawFlies(World w, Vector3 c, float t) { }
    }

    public static class GameMaterials { public static Material Load(string name) => new Material { name = name }; }

    public enum TerrainViewMode { Normal, Temperature, Humidity }
    public sealed class TerrainView : MonoBehaviour
    {
        public SimulationRunner runner;
        public TerrainViewMode mode;
        public static Color TemperatureColour(float c) => Color.Lerp(new Color(0.15f, 0.3f, 0.85f), new Color(0.9f, 0.2f, 0.1f), Mathf.InverseLerp(15f, 35f, c));
        public static Color HumidityColour(float p) => Color.Lerp(new Color(0.8f, 0.68f, 0.42f), new Color(0.1f, 0.25f, 0.8f), Mathf.InverseLerp(20f, 100f, p));
    }

    public sealed class DeviceView : MonoBehaviour
    {
        public void DrawRing(TerrainGrid t, float x, float z, float r) { }
        public void DrawWallRing(World world, float x, float y, float r) { }
    }

    public sealed class PartView : MonoBehaviour { public int PartsSkipped; }

    public static class TankVisuals { public const float WallHeight = 5.2f, GlassGap = 0.03f; }

    public static class GraphicsSafety
    {
        public const int Full = 0, NoMsaa = 1, NoHdr = 2, Simple = 3;
        public static int Level;
        public static string LevelName(int level) => level == Full ? "full" : "simple";
        public static void Apply(Camera c) { }
    }

    public static class AutoSharpness { public static int Step; public static float Scale = 1f; public static bool EffectsOff; }

    public sealed class PerformanceBenchmark : MonoBehaviour
    {
        public static bool AnyRunning;
        public bool Running;
        public int Begun;
        public string Status = "";
        public void Begin() => Begun++;
    }

    public static class GameMusic { public static void Cheer(Sting kind = Sting.Milestone) { } }

    public static class FrogAudio { public static AudioClip ToClip(float[] samples, string name) => new AudioClip { name = name }; }
}
