using System.Collections.Generic;
using System.Threading.Tasks;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The tank's sounds, all made by <see cref="SoundSynth"/> when the game starts (no recordings,
    /// so nothing to license). Adult males call now and then in their own species' voice (and the
    /// throat sac swells in time, see <see cref="ThroatOf"/>); frogs splash into water; eggs
    /// plop; crickets chirp; and each playground piece has its own sound. Eating is silent: a sound
    /// at every bite, however soft, wears thin.
    ///
    /// Sounds come from where they happen in the tank, so they get quieter as you zoom out. Volume
    /// and background level are in Settings. Pausing the game pauses the sound.
    /// It only reads the simulation; it never changes it.
    /// </summary>
    public sealed class FrogAudio : MonoBehaviour
    {
        public SimulationRunner runner;

        /// <summary>At most this many frogs call at once, so a big tank is a chorus, not a din.</summary>
        public const int MaxCallers = 4;
        /// <summary>Roughly how often a calm adult male calls, per second.</summary>
        public const float CallChance = 1f / 15f;
        /// <summary>How much likelier other males of the same species are to answer, just after one calls (frogs call in choruses).</summary>
        public const float ChorusBoost = 6f;
        /// <summary>Roughly how often any awake grown frog gives a single short croak, per second.</summary>
        public const float CroakChance = 1f / 70f;
        /// <summary>
        /// How keen a male is to call right now, as a share of normal. Real frogs call most in their
        /// active hours (night for tree frogs), when it is warm enough to be lively, and when the air is
        /// damp; a cold or dried-out frog stays quiet.
        /// </summary>
        public static float CallMood(World world, int i, FrogSpecies sp)
        {
            var a = world.Agents;
            float rain = Rain.At(world, a.PosX[i], a.PosZ[i]);
            // Rain brings on a chorus, whatever the time of day.
            float chorus = (1f + Rain.Chorus * rain) * (1f - 0.8f * Physiology.RestTime(world, sp) * (1f - Rain.Wakes * rain));
            if (world.Has(SandboxRules.PerfectClimate)) return chorus;
            MicroClimate.OfAgent(world, a, i, out float temp, out float damp);
            float lively = Physiology.Performance(sp, a.Genes[i], temp);
            if (lively < 0.4f) return 0f;
            float wet = damp >= 70f ? 1.3f : damp < 40f ? 0.5f : 1f;
            return chorus * lively * wet;
        }

        /// <summary>How many slightly different takes of each other sound are made, so repeats don't sound identical.</summary>
        private const int SoundTakes = 3;
        /// <summary>Sounds further than this from the camera are not played at all.</summary>
        public const float Hearing = 30f;
        private const int Voices = 12;

        private readonly AudioSource[] _sources = new AudioSource[Voices];
        private int _next;
        private AudioClip[][] _sounds;
        /// <summary>Every take of every kind of call, per species: clips [kind][take] and the notes per second of each.</summary>
        private sealed class Voice
        {
            public AudioClip[][] Clips = new AudioClip[SoundSynth.CallKindCount][];
            public float[][] Rates = new float[SoundSynth.CallKindCount][];
            /// <summary>The takes being worked out on a helper thread, per kind, until they become clips.</summary>
            public Task<CallTake[]>[] Making = new Task<CallTake[]>[SoundSynth.CallKindCount];
        }
        private static int _voicesFrame = -1, _voicesMade;
        private readonly Dictionary<FrogSpecies, Voice> _voices = new Dictionary<FrogSpecies, Voice>();
        private readonly float[] _chorusUntil = new float[256];
        private float _nextSqueak;

        private sealed class Heard
        {
            public bool InWater;
            public int Ride;
            public float CallStart = -100f, CallLength, CallRate = 1f;
            public bool Scared;
            public int SeenFrame;
            public float LastX, LastZ;
        }
        private readonly Dictionary<int, Heard> _frogs = new Dictionary<int, Heard>();
        private int _frame, _newestSeen = int.MaxValue;
        private float _clock, _nextCricket, _nextPlop, _nextCroak;
        private World _world;
        // Phase 8 part 9: living sound (see TankSounds).
        private float _nextRustle, _nextRustleCheck, _nextCricketRustle, _nextDrip, _nextRoom = 30f;
        private int _watchedCricket = -1;
        private float _watchedX, _watchedZ, _watchedAt;

        /// <summary>How many single croaks and chuckles have been heard since the game began (for tests).</summary>
        public int CroaksHeard { get; private set; }
        /// <summary>How many calls of each kind have been heard (for tests).</summary>
        public readonly int[] KindsHeard = new int[SoundSynth.CallKindCount];
        /// <summary>How many calls have started since the game began (for tests).</summary>
        public int CallsStarted { get; private set; }
        /// <summary>How many calls near enough to hear have started (the music dips a little under each).</summary>
        public int AudibleCalls { get; private set; }
        /// <summary>How many sounds of each kind have played (for tests).</summary>
        public readonly int[] Played = new int[SoundSynth.KindCount];

        private void Awake()
        {
            _sounds = new AudioClip[SoundSynth.KindCount][];
            for (int k = 0; k < _sounds.Length; k++)
            {
                _sounds[k] = new AudioClip[SoundTakes];
                for (int t = 0; t < SoundTakes; t++) _sounds[k][t] = ToClip(SoundSynth.Make((SoundKind)k, (uint)(t + 1)), (SoundKind)k + " " + (t + 1));
            }
            for (int k = 0; k < Voices; k++)
            {
                var go = new GameObject("Sound " + k);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.minDistance = 2f;
                src.maxDistance = 40f;
                src.dopplerLevel = 0f;
                _sources[k] = src;
            }
        }

        public static AudioClip ToClip(float[] samples, string name)
        {
            var clip = AudioClip.Create(name, Mathf.Max(1, samples.Length), 1, SoundSynth.SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// A call clip for a species: one of a few different takes of that kind of call, picked at
        /// random, so a frog never says exactly the same thing twice in a row. Hybrids get their
        /// own blended voice.
        /// </summary>
        public AudioClip CallOf(FrogSpecies sp, CallKind kind = CallKind.Song) => CallTakesOf(sp, kind)[Random.Range(0, SoundSynth.CallTakes)];

        /// <summary>Every take of one kind of a species' call, made the first time it is needed and then reused.</summary>
        public AudioClip[] CallTakesOf(FrogSpecies sp, CallKind kind = CallKind.Song) => VoiceOf(sp, kind, true).Clips[(int)kind];

        /// <summary>
        /// Starts working out every kind of call for a species on a helper thread, if that isn't
        /// done or under way yet. Making a species' calls takes tens of milliseconds, which used to
        /// happen the first time one of its frogs called and showed as a stutter; now it is done
        /// in the background as soon as a frog of that kind (or a new hybrid) is in the tank.
        /// </summary>
        public void PrepareVoice(FrogSpecies sp)
        {
            if (_voices.ContainsKey(sp)) return;
            var voice = new Voice();
            _voices[sp] = voice;
            for (int k = 0; k < SoundSynth.CallKindCount; k++) StartMaking(voice, sp, (CallKind)k);
        }

        /// <summary>Whether this species' calls have been started (or finished) being worked out.</summary>
        public bool VoiceStarted(FrogSpecies sp) => _voices.ContainsKey(sp);

        /// <summary>Whether the helper thread has finished every kind of call for this species, so none of them will make a frame wait.</summary>
        public bool VoiceWorkedOut(FrogSpecies sp)
        {
            if (!_voices.TryGetValue(sp, out var voice)) return false;
            foreach (var job in voice.Making) if (job != null && !job.IsCompleted) return false;
            return true;
        }

        private static void StartMaking(Voice voice, FrogSpecies sp, CallKind kind)
        {
            voice.Making[(int)kind] = Task.Run(() =>
            {
                var takes = new CallTake[SoundSynth.CallTakes];
                for (int t = 0; t < takes.Length; t++) takes[t] = SoundSynth.Call(sp, kind, (uint)(t + 1));
                return takes;
            });
        }

        /// <summary>
        /// A species' voice with this kind of call ready to play, or null if it is still being
        /// worked out and <paramref name="wait"/> is false (the frog then just keeps quiet this once).
        /// </summary>
        private Voice VoiceOf(FrogSpecies sp, CallKind kind, bool wait)
        {
            PrepareVoice(sp);
            var voice = _voices[sp];
            int k = (int)kind;
            if (voice.Clips[k] != null) return voice;
            var job = voice.Making[k];
            if (job == null) { StartMaking(voice, sp, kind); job = voice.Making[k]; }
            if (!job.IsCompleted && !wait) return null;
            CallTake[] takes;
            if (job.Status == TaskStatus.RanToCompletion || (wait && WaitFor(job))) takes = job.Result;
            else
            {
                // The helper thread failed (or isn't allowed here): make them right now instead.
                takes = new CallTake[SoundSynth.CallTakes];
                for (int t = 0; t < takes.Length; t++) takes[t] = SoundSynth.Call(sp, kind, (uint)(t + 1));
            }
            voice.Making[k] = null;
            voice.Clips[k] = new AudioClip[takes.Length];
            voice.Rates[k] = new float[takes.Length];
            for (int t = 0; t < takes.Length; t++)
            {
                voice.Clips[k][t] = ToClip(takes[t].Samples, sp.Name + " " + kind + " " + (t + 1));
                voice.Rates[k][t] = takes[t].Rate;
            }
            if (_voicesFrame != Time.frameCount) { _voicesFrame = Time.frameCount; _voicesMade = 0; }
            _voicesMade++;
            return voice;
        }

        private static bool WaitFor(Task<CallTake[]> job)
        {
            try { job.Wait(); return job.Status == TaskStatus.RanToCompletion; }
            catch (System.AggregateException) { return false; }
        }

        /// <summary>How many sets of call clips were turned into sound in the given frame (the speed test reports it for its worst frame).</summary>
        public static int VoicesMadeIn(int frame) => _voicesFrame == frame ? _voicesMade : 0;

        /// <summary>How full this frog's throat sac is right now (0 to 1): it swells with each note of a call.</summary>
        public float ThroatOf(int id) =>
            _frogs.TryGetValue(id, out var h) ? FrogMoves.Throat(_clock - h.CallStart, h.CallLength, h.CallRate) : 0f;

        private void Update()
        {
            if (runner == null || runner.Sim == null) return;
            AudioListener.volume = GameSettings.Volume;
            bool paused = runner.Sim.TimeScale == 0f;
            AudioListener.pause = paused;
            if (paused) return;
            var world = runner.Sim.World;
            if (world != _world)
            {
                // A new game or a load: start listening afresh, without a burst of sounds for everything already there.
                _world = world;
                _frogs.Clear();
                _newestSeen = int.MaxValue;
                StopAllGigs();
                _matchEvents.Clear();
                _saidUpTo = 0;
            }
            FadeOldParts();
            float dt = Time.deltaTime * runner.Sim.TimeScale;
            _clock += dt;
            _frame++;
            var cam = Camera.main;
            Vector3 ear = cam != null ? cam.transform.position : Vector3.zero;
            float hear2 = Hearing * Hearing;
            var a = world.Agents;

            int calling = 0;
            foreach (var h in _frogs.Values) if (_clock - h.CallStart < h.CallLength) calling++;

            int newest = _newestSeen == int.MaxValue ? -1 : _newestSeen;
            int insects = 0, maxId = newest;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] == AgentKind.Insect) { insects++; continue; }
                int id = a.Id[i];
                if (id > maxId) maxId = id;
                var pos = new Vector3(a.PosX[i], a.PosY[i], a.PosZ[i]);
                bool near = (pos - ear).sqrMagnitude < hear2;
                var stage = a.Stage[i];

                if (stage == LifeStage.Egg)
                {
                    // A newly laid egg: a little plop (one per moment, however big the clutch).
                    if (_newestSeen != int.MaxValue && id > _newestSeen && near && _clock > _nextPlop)
                    {
                        Play(SoundKind.Plop, pos, 0.5f, Random.Range(0.9f, 1.2f));
                        _nextPlop = _clock + 0.4f;
                    }
                    continue;
                }
                if (stage == LifeStage.Tadpole) continue;
                if (world.Beyond.IsLight(id))
                {
                    // Light doesn't croak or splash. It chimes: once as it turns, and now and then after that.
                    bool turned = world.Beyond.SinceLight(world, id) < 1.5f && _lastTurned != id;
                    if (turned) _lastTurned = id;
                    if (near && (turned || (_clock > _nextGlow && Random.value < 0.4f * dt)))
                    {
                        Play(SoundKind.Glow, pos, turned ? 0.5f : 0.22f, Random.Range(0.98f, 1.02f) * (turned ? 1f : 1.5f));
                        _nextGlow = _clock + 2.5f;
                    }
                    continue;
                }

                bool fresh = !_frogs.TryGetValue(id, out var heard);
                if (fresh) { heard = new Heard(); _frogs[id] = heard; }
                heard.SeenFrame = _frame;
                var sp = SpeciesCatalog.FrogOf(a, i);
                if (fresh) PrepareVoice(sp); // its calls are ready by the time it first calls
                float size = sp.AdultSize * sp.SizeFraction(a.Growth[i]) * a.Genes[i].Size;
                bool water = a.RidePart[i] == 0 && world.Terrain.WaterDepthAt(pos.x, pos.z) > size * 0.3f;
                int ride = a.RidePart[i];
                if (!fresh && near)
                {
                    if (water && !heard.InWater) Play(SoundKind.Splash, pos, Mathf.Clamp(size * 3.5f, 0.3f, 1f), Random.Range(0.85f, 1.15f) * Mathf.Clamp(0.25f / Mathf.Max(0.05f, size), 0.7f, 1.6f));
                    if (ride != 0 && heard.Ride != ride)
                    {
                        var part = world.Parts.Find(ride);
                        if (part != null) PlayRide(part.Kind, pos);
                    }
                }
                heard.InWater = water;
                heard.Ride = ride;

                // Pushing through a plant or leaf litter rustles the leaves.
                if (!fresh && near && !water && ride == 0 && dt > 0f && _clock > _nextRustle && _clock > _nextRustleCheck)
                {
                    float dx = pos.x - heard.LastX, dz = pos.z - heard.LastZ;
                    float speed = Mathf.Sqrt(dx * dx + dz * dz) / dt;
                    float loud = TankSounds.RustleVolume(speed, size);
                    if (loud > 0f)
                    {
                        _nextRustleCheck = _clock + 0.15f;
                        if (TankSounds.LeafyAt(world, pos.x, pos.z) != null) Rustle(pos, loud);
                    }
                }
                heard.LastX = pos.x;
                heard.LastZ = pos.z;

                // A frog that's just been startled may squeak.
                bool scared = a.Goal[i] == Goal.Flee || a.Goal[i] == Goal.Escape || (a.Goal[i] == Goal.Hide && a.Alarm[i] > 0f);
                if (scared && !heard.Scared && !fresh && near && (stage == LifeStage.Adult || stage == LifeStage.Elder || stage == LifeStage.Juvenile)
                    && _clock > _nextSqueak && Random.value < 0.4f)
                {
                    Speak(a, i, heard, sp, CallKind.Squeak, 0.55f, 2.5f);
                    _nextSqueak = _clock + 2f;
                }
                heard.Scared = scared;

                // Calling: settled adult males call now and then, in their species' voice. Once one
                // calls, others of his kind are likelier to answer for a few seconds (a chorus).
                bool grown = stage == LifeStage.Adult || stage == LifeStage.Elder;
                bool awake = a.Goal[i] != Goal.Sleep && a.Goal[i] != Goal.Flee && a.Goal[i] != Goal.Escape && ride == 0;
                bool quiet = _clock - heard.CallStart > heard.CallLength + 3f;
                bool canCall = a.Sex[i] == Sex.Male && grown && awake && quiet && a.Comfort[i] > 0.35f;
                float chance = CallChance * (_clock < _chorusUntil[a.Species[i]] ? ChorusBoost : 1f) * CallMood(world, i, sp);
                // Warm frogs call much more often, cool ones less (see TankSounds.ChorusTempo).
                // (The temperature is only looked up for a frog whose dice could make him call at all.)
                float roll = Random.value;
                if (canCall && calling < MaxCallers && roll < chance * TankSounds.MaxTempo * dt
                    && roll < chance * TankSounds.ChorusTempo(MicroClimate.TemperatureOf(world, a, i)) * dt)
                {
                    // Answering a rival close in time, he sometimes breaks into a fast trill instead of his song.
                    var kind = chance > CallChance && Random.value < 0.35f ? CallKind.Trill : CallKind.Song;
                    StartCall(a, i, heard, sp, near, kind);
                    calling++;
                }
                // Any awake grown or half-grown frog nearby gives a single short croak (or a soft chuckle) now and then.
                else if (near && awake && quiet && (grown || stage == LifeStage.Juvenile) && _clock > _nextCroak
                    && calling < MaxCallers && Random.value < CroakChance * dt)
                {
                    float young = Mathf.Clamp(sp.AdultSize / Mathf.Max(0.02f, size), 1f, 1.5f);
                    Speak(a, i, heard, sp, Random.value < 0.4f ? CallKind.Chuckle : CallKind.Croak, 0.5f, 2.5f, young);
                    CroaksHeard++;
                    _nextCroak = _clock + 1.5f;
                }
            }
            if (maxId > newest) _newestSeen = maxId;
            else if (_newestSeen == int.MaxValue) _newestSeen = maxId;

            // Crickets chirp from somewhere in the tank, more often the more there are. Like real
            // crickets they sing mostly at night, and faster the warmer it is (Dolbear's law); in a
            // cold tank they fall silent.
            if (insects > 0 && _clock > _nextCricket)
            {
                int pick = PickInsect(a, insects);
                float keen = 1f;
                if (pick >= 0)
                {
                    float warmth = Physiology.ChirpRate(MicroClimate.TemperatureOf(world, a, pick)) / Physiology.ChirpRate(26f);
                    keen = warmth * (1f - 0.75f * Physiology.RestTime(world, SpeciesCatalog.Insect.Nocturnal));
                    var pos = new Vector3(a.PosX[pick], a.PosY[pick], a.PosZ[pick]);
                    if (keen > 0.05f && (pos - ear).sqrMagnitude < hear2)
                        Play(SoundKind.Cricket, pos, 0.35f * GameSettings.Ambience, Random.Range(0.92f, 1.08f) * Mathf.Lerp(0.9f, 1.1f, Mathf.Clamp01(warmth - 0.5f)));
                }
                _nextCricket = _clock + Mathf.Lerp(6f, 1.2f, Mathf.Clamp01(insects / 60f)) * Random.Range(0.6f, 1.4f) / Mathf.Max(0.2f, keen);
            }

            HearTalk(world, ear, hear2);
            UpdateLivingSound(world, ear, hear2, insects);
            UpdateGatherings(world, ear, hear2);

            if (_frame % 300 == 0)
            {
                var gone = new List<int>();
                foreach (var kv in _frogs) if (_frame - kv.Value.SeenFrame > 60) gone.Add(kv.Key);
                foreach (int id in gone) _frogs.Remove(id);
            }
        }

        // ------------------------------------------------------------------ frog band and rec room

        /// <summary>One band playing: a looping source for each instrument on its stage.</summary>
        private sealed class Gig
        {
            public uint Seed;
            public Song Song;
            public readonly AudioSource[] Parts = new AudioSource[4];
            public int SeenFrame;
        }

        private readonly Dictionary<int, Gig> _gigs = new Dictionary<int, Gig>();
        private readonly Dictionary<long, AudioClip> _stems = new Dictionary<long, AudioClip>();
        private readonly Dictionary<long, Task<float[]>> _stemTasks = new Dictionary<long, Task<float[]>>();
        private readonly Queue<long> _stemOrder = new Queue<long>();
        private readonly Dictionary<int, int> _matchEvents = new Dictionary<int, int>();
        private readonly List<int> _gone = new List<int>();
        private static readonly float[] PartVolume = { 0.6f, 0.42f, 0.6f, 0.55f };

        /// <summary>How many bands are playing music right now (for tests).</summary>
        public int GigsPlaying => _gigs.Count;
        /// <summary>How many band parts (stems) have been made since the game began (for tests).</summary>
        public int StemsMade { get; private set; }

        public static BandPart PartOf(PartKind kind) =>
            kind == PartKind.Microphone ? BandPart.Vocals : kind == PartKind.Guitar ? BandPart.Guitar : kind == PartKind.BassGuitar ? BandPart.Bass : BandPart.Drums;

        /// <summary>
        /// Bands play their song (each instrument on the stage is its own track, so a band without a
        /// bass has no bass line), in time with the simulation, from the stage. Rec room games click,
        /// clack and swish as their matches go (see <see cref="MatchScript"/>).
        /// </summary>
        private void UpdateGatherings(World world, Vector3 ear, float hear2)
        {
            var pieces = world.Parts.PlayPieces;
            float speed = runner.Sim.TimeScale;
            for (int n = 0; n < pieces.Count; n++)
            {
                var p = pieces[n];
                var info = Playground.InfoOf(p.Kind);
                if (!info.Gathering) continue;
                var s = Gatherings.State(world, p);
                if (!s.Playing) { _matchEvents.Remove(p.Id); continue; }
                float baseY = world.Parts.BaseHeight(p, world.Terrain);
                if (info.Band)
                {
                    Playground.GroupCentre(world.Parts, p, out float gx, out float gz);
                    var at = new Vector3(gx, baseY + 0.3f, gz);
                    // (The same seed can turn into techno the moment the frogs switch on their dynamo.)
                    if (!_gigs.TryGetValue(s.GroupId, out var gig) || gig.Seed != s.Seed || gig.Song.Genre != Gatherings.SongFor(s.Seed).Genre)
                    {
                        if (gig != null) StopGig(gig);
                        gig = new Gig { Seed = s.Seed, Song = Gatherings.SongFor(s.Seed) };
                        _gigs[s.GroupId] = gig;
                    }
                    gig.SeenFrame = _frame;
                    var part = PartOf(p.Kind);
                    var src = gig.Parts[(int)part];
                    if (src == null)
                    {
                        // Recorded instruments take a moment to make (on another thread): join in when ready.
                        var clip = StemFor(world, gig.Song, part, p);
                        if (clip == null) continue;
                        src = NewLoopSource("Band " + part);
                        src.clip = clip;
                        gig.Parts[(int)part] = src;
                    }
                    src.transform.position = at;
                    // Fast-forward plays the band faster (and higher): frogs on helium. Too fast, and it goes quiet.
                    src.pitch = Mathf.Clamp(speed, 0.25f, 3f);
                    src.volume = speed > 3f ? 0f : PartVolume[(int)part];
                    float expected = Mathf.Repeat(s.Time, src.clip.length);
                    if (!src.isPlaying)
                    {
                        src.time = Mathf.Min(expected, src.clip.length - 0.01f);
                        src.Play();
                    }
                    else
                    {
                        float drift = Mathf.Abs(src.time - expected);
                        if (drift > 0.25f && drift < src.clip.length - 0.25f) src.time = Mathf.Min(expected, src.clip.length - 0.01f);
                    }
                }
                else
                {
                    var m = Gatherings.MatchFor(p, s).At(s.Time);
                    bool heardBefore = _matchEvents.TryGetValue(p.Id, out int before);
                    _matchEvents[p.Id] = m.Events;
                    if (!heardBefore || m.Events <= before) continue;
                    var kind = SoundSynth.For(m.LastSound);
                    var pos = new Vector3(p.X, baseY + 0.2f, p.Z);
                    if (kind.HasValue && (pos - ear).sqrMagnitude < hear2)
                        Play(kind.Value, pos, kind.Value == SoundKind.Swish || kind.Value == SoundKind.Button ? 0.5f : 0.35f, Random.Range(0.94f, 1.06f));
                }
            }

            _gone.Clear();
            foreach (var kv in _gigs) if (kv.Value.SeenFrame != _frame) _gone.Add(kv.Key);
            foreach (int id in _gone) { StopGig(_gigs[id]); _gigs.Remove(id); }
            foreach (var kv in _gigs)
                for (int k = 0; k < kv.Value.Parts.Length; k++)
                {
                    // An instrument whose frog has gone (or that was taken away) falls silent.
                    var src = kv.Value.Parts[k];
                    if (src != null && !StillPlaying(world, kv.Key, (BandPart)k)) { FadeOut(src); kv.Value.Parts[k] = null; }
                }
        }

        private static bool StillPlaying(World world, int groupId, BandPart part)
        {
            foreach (var p in world.Parts.PlayPieces)
            {
                if (!Playground.IsGathering(p.Kind) || !Playground.InfoOf(p.Kind).Band || PartOf(p.Kind) != part) continue;
                int group = Playground.StageOf(world.Parts, p);
                if ((group != 0 ? group : p.Id) == groupId) return true;
            }
            return false;
        }

        /// <summary>A band part, made the first time it is needed. The singer's part uses the singer's own voice.</summary>
        private AudioClip StemFor(World world, Song song, BandPart part, PlacedPart instrument)
        {
            float pitch = 1000f, purity = 0.5f;
            if (part == BandPart.Vocals)
            {
                var a = world.Agents;
                for (int i = 0; i < a.Count; i++)
                    if (a.RidePart[i] == instrument.Id)
                    {
                        var sp = SpeciesCatalog.FrogOf(a, i);
                        pitch = sp.CallPitch;
                        purity = sp.CallPurity;
                        break;
                    }
            }
            long key = ((long)song.Genre << 56) ^ ((long)song.Seed << 20) ^ ((long)part << 16) ^ (long)(pitch / 50f) << 4 ^ (long)(purity * 8f);
            if (_stems.TryGetValue(key, out var clip) && clip != null) return clip;
            var bank = part == BandPart.Vocals ? null : GameMusic.Bank;
            float[] samples;
            if (bank == null) samples = MusicSynth.Render(song, part, pitch, purity);
            else
            {
                // Guitar, bass and drums on recorded instruments, made away from the main thread.
                if (!_stemTasks.TryGetValue(key, out var task))
                {
                    _stemTasks[key] = Task.Run(() => MusicSynth.Render(song, part, pitch, purity, bank));
                    return null;
                }
                if (!task.IsCompleted) return null;
                _stemTasks.Remove(key);
                if (task.Status != TaskStatus.RanToCompletion) samples = MusicSynth.Render(song, part, pitch, purity);
                else samples = task.Result;
            }
            clip = ToClip(samples, song.Title + " " + part);
            StemsMade++;
            _stems[key] = clip;
            _stemOrder.Enqueue(key);
            while (_stemOrder.Count > 16)
            {
                long old = _stemOrder.Dequeue();
                if (_stems.TryGetValue(old, out var c) && !InUse(c)) { _stems.Remove(old); Destroy(c); }
                else if (_stems.ContainsKey(old)) _stemOrder.Enqueue(old);
                if (_stemOrder.Count > 32) break;
            }
            return clip;
        }

        private bool InUse(AudioClip clip)
        {
            foreach (var g in _gigs.Values)
                foreach (var src in g.Parts)
                    if (src != null && src.clip == clip) return true;
            foreach (var src in _fading) if (src.clip == clip) return true;
            return false;
        }

        private AudioSource NewLoopSource(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = 3f;
            src.maxDistance = 45f;
            src.dopplerLevel = 0f;
            return src;
        }

        private void StopGig(Gig gig)
        {
            for (int k = 0; k < gig.Parts.Length; k++)
                if (gig.Parts[k] != null) { FadeOut(gig.Parts[k]); gig.Parts[k] = null; }
        }

        /// <summary>Band parts that have stopped and are fading out: cut off in the middle of a note, they would click.</summary>
        private readonly List<AudioSource> _fading = new List<AudioSource>();
        /// <summary>How long a stopped band part takes to fade out, in seconds.</summary>
        private const float PartFade = 0.25f;

        private void FadeOut(AudioSource src)
        {
            src.loop = false;
            _fading.Add(src);
        }

        private void FadeOldParts()
        {
            for (int k = _fading.Count - 1; k >= 0; k--)
            {
                var src = _fading[k];
                src.volume -= Time.unscaledDeltaTime / PartFade;
                if (src.volume > 0f && src.isPlaying) continue;
                Destroy(src.gameObject);
                _fading.RemoveAt(k);
            }
        }

        /// <summary>Frogs of light (Alternative reality, stage 7): when the next may chime, and the last one heard turning.</summary>
        private float _nextGlow;
        private int _lastTurned;

        /// <summary>The last thing a frog said that was given a croak.</summary>
        private int _saidUpTo;

        /// <summary>A soft croak with each subtitle (Alternative reality, stage 4). A word always comes at the same pitch.</summary>
        private void HearTalk(World world, Vector3 ear, float hear2)
        {
            var a = world.Agents;
            foreach (var u in world.Language.Speaking)
            {
                if (u.Id <= _saidUpTo) continue;
                _saidUpTo = u.Id;
                int i = a.IndexOf(u.Frog);
                if (i < 0 || !_frogs.TryGetValue(u.Frog, out var heard) || _clock - heard.CallStart < heard.CallLength) continue;
                var pos = new Vector3(a.PosX[i], a.PosY[i], a.PosZ[i]);
                if ((pos - ear).sqrMagnitude < hear2)
                    Speak(a, i, heard, SpeciesCatalog.FrogOf(a, i), CallKind.Croak, 0.45f, 2.5f, 0.9f + 0.05f * ((int)u.First * 5 % 7));
            }
        }

        private void StopAllGigs()
        {
            foreach (var g in _gigs.Values) StopGig(g);
            _gigs.Clear();
        }

        /// <summary>Makes a frog call right now (the throat swells and, if the camera is near enough, it is heard).</summary>
        public void CallNow(int index)
        {
            var a = runner.Sim.World.Agents;
            int id = a.Id[index];
            if (!_frogs.TryGetValue(id, out var heard)) { heard = new Heard { SeenFrame = _frame }; _frogs[id] = heard; }
            StartCall(a, index, heard, SpeciesCatalog.FrogOf(a, index), true, CallKind.Song, true);
        }

        private void StartCall(AgentStore a, int i, Heard heard, FrogSpecies sp, bool audible, CallKind kind = CallKind.Song, bool wait = false)
        {
            bool loud = Mutations.Shows(a.Genes[i].Visible, Mutation.LoudCall);
            _chorusUntil[a.Species[i]] = _clock + 5f;
            CallsStarted++;
            if (audible) AudibleCalls++;
            Speak(a, i, heard, sp, kind, loud ? 1f : 0.85f, loud ? 4f : 3f, 1f, audible, wait);
        }

        /// <summary>
        /// One call of this kind from frog <paramref name="i"/>: a random take, in the frog's own voice
        /// (each frog is a little higher or lower than others of its kind, and bigger ones deeper),
        /// with the throat swelling in time with its notes.
        /// </summary>
        private void Speak(AgentStore a, int i, Heard heard, FrogSpecies sp, CallKind kind, float volume, float minDistance, float pitch = 1f, bool audible = true, bool wait = false)
        {
            var voice = VoiceOf(sp, kind, wait);
            if (voice == null) return; // still being worked out in the background: he keeps quiet this once
            int take = Random.Range(0, SoundSynth.CallTakes);
            var clip = voice.Clips[(int)kind][take];
            // A warm frog's voice is a little higher, a cool one's lower (see TankSounds.ChorusPitch).
            float warmth = _world != null ? TankSounds.ChorusPitch(MicroClimate.TemperatureOf(_world, a, i)) : 1f;
            float play = pitch * warmth * SoundSynth.VoiceOf(a.Id[i]) * Random.Range(0.98f, 1.02f) / Mathf.Sqrt(Mathf.Clamp(a.Genes[i].Size, 0.6f, 1.6f));
            heard.CallStart = _clock;
            heard.CallLength = clip.length / play;
            heard.CallRate = voice.Rates[(int)kind][take] * play;
            if (!audible) return;
            KindsHeard[(int)kind]++;
            PlayClip(clip, new Vector3(a.PosX[i], a.PosY[i], a.PosZ[i]), volume, play, minDistance);
        }

        private static int PickInsect(AgentStore a, int insects)
        {
            int target = Random.Range(0, insects);
            for (int i = 0; i < a.Count; i++)
                if (a.Kind[i] == AgentKind.Insect && target-- == 0) return i;
            return -1;
        }

        /// <summary>How many leaf rustles, drips and room sounds have played (for tests).</summary>
        public int Rustles => Played[(int)SoundKind.Rustle];
        public int Drips => Played[(int)SoundKind.Drip];

        private void Rustle(Vector3 pos, float loud)
        {
            Play(SoundKind.Rustle, pos, 0.35f * loud * GameSettings.Ambience, Random.Range(0.85f, 1.2f));
            _nextRustle = _clock + 0.35f;
        }

        /// <summary>
        /// Phase 8 part 9: crickets rustling through leaves, water dripping where it really falls,
        /// and now and then a muffled sound from the room outside the glass. Each plays only when
        /// something happens, through the same few voices as every other tank sound.
        /// </summary>
        private void UpdateLivingSound(World world, Vector3 ear, float hear2, int insects)
        {
            // Crickets: watch one at a time, and if it is scuttling through leaves, rustle.
            if (insects > 0 && _clock > _nextCricketRustle)
            {
                var a = world.Agents;
                int i = _watchedCricket >= 0 && _watchedCricket < a.Count && a.Kind[_watchedCricket] == AgentKind.Insect ? _watchedCricket : -1;
                if (i >= 0 && _clock > _watchedAt)
                {
                    var pos = new Vector3(a.PosX[i], a.PosY[i], a.PosZ[i]);
                    float gap = _clock - _watchedAt + 0.3f;
                    float dx = pos.x - _watchedX, dz = pos.z - _watchedZ;
                    float loud = TankSounds.RustleVolume(Mathf.Sqrt(dx * dx + dz * dz) / gap, 0.08f);
                    if (loud > 0f && _clock > _nextRustle && (pos - ear).sqrMagnitude < hear2 && TankSounds.LeafyAt(world, pos.x, pos.z) != null)
                        Rustle(pos, loud);
                    i = -1;
                }
                if (i < 0)
                {
                    i = PickInsect(a, insects);
                    if (i >= 0) { _watchedX = a.PosX[i]; _watchedZ = a.PosZ[i]; }
                    _watchedAt = _clock + 0.3f;
                }
                _watchedCricket = i;
                _nextCricketRustle = _clock + 0.3f;
            }

            // Drips where water falls: waterfalls, misters spraying, streaming glass, soaked leaves.
            if (_clock > _nextDrip)
            {
                int places = TankSounds.CountDrips(world);
                if (places > 0 && TankSounds.FindDrip(world, Random.value, Random.value, out float x, out float y, out float z) != TankSounds.DripSource.None)
                {
                    var pos = new Vector3(x, y, z);
                    if ((pos - ear).sqrMagnitude < hear2)
                        Play(SoundKind.Drip, pos, 0.3f * GameSettings.Ambience, Random.Range(0.8f, 1.25f));
                }
                _nextDrip = _clock + TankSounds.DripGap(places) * Random.Range(0.6f, 1.4f);
            }

            // The room outside, muffled by the glass: from behind the camera, not inside the tank.
            if (_clock > _nextRoom)
            {
                if (!FirstPersonCamera.Active)
                {
                    var cam = Camera.main;
                    var behind = cam != null ? ear - cam.transform.forward * 4f + Random.insideUnitSphere * 2f : ear;
                    Play(SoundKind.Room, behind, 0.25f * GameSettings.Ambience, Random.Range(0.85f, 1.1f));
                }
                _nextRoom = _clock + TankSounds.RoomGap(world.Night, Random.value);
            }
        }

        private void PlayRide(PartKind kind, Vector3 pos)
        {
            switch (kind)
            {
                case PartKind.Slide: Play(SoundKind.Slide, pos, 0.55f, Random.Range(0.9f, 1.2f)); break;
                case PartKind.SpiralStairs: Play(SoundKind.Stairs, pos, 0.4f, Random.Range(0.9f, 1.15f)); break;
                case PartKind.AirTunnel: Play(SoundKind.Tunnel, pos, 0.5f, Random.Range(0.95f, 1.1f)); break;
                case PartKind.Elevator: Play(SoundKind.Lift, pos, 0.45f, 1f); break;
                case PartKind.Teleporter: Play(SoundKind.Teleport, pos, 0.55f, Random.Range(0.95f, 1.1f)); break;
            }
        }

        private void Play(SoundKind kind, Vector3 pos, float volume, float pitch)
        {
            Played[(int)kind]++;
            var takes = _sounds[(int)kind];
            PlayClip(takes[Random.Range(0, takes.Length)], pos, volume, pitch, 2f);
        }

        private void PlayClip(AudioClip clip, Vector3 pos, float volume, float pitch, float minDistance)
        {
            // Only a voice that has finished: cutting a sound off part-way clicks. If all of them are
            // busy, there is plenty to hear already, so this sound is left out.
            AudioSource src = null;
            for (int k = 0; k < _sources.Length && src == null; k++)
            {
                if (!_sources[_next].isPlaying) src = _sources[_next];
                _next = (_next + 1) % _sources.Length;
            }
            if (src == null) return;
            src.transform.position = pos;
            src.clip = clip;
            src.volume = volume;
            src.pitch = pitch;
            src.minDistance = minDistance;
            src.Play();
        }
    }
}
