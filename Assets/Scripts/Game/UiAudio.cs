using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Plays the menus' sounds (<see cref="UiSounds"/>) flat, not from a place in the tank, and only
    /// when "Menu sounds" is on in Settings. The overall volume is the game's (the audio listener's).
    /// </summary>
    public sealed class UiAudio : MonoBehaviour
    {
        private static UiAudio _instance;
        private AudioSource _source;
        private AudioClip[] _clips;
        private readonly float[] _lastPlayed = new float[UiSounds.Count];

        /// <summary>How many of each sound have played (for tests).</summary>
        public static readonly int[] Played = new int[UiSounds.Count];

        /// <summary>Makes sure there is one, on <paramref name="host"/>.</summary>
        public static void Ensure(GameObject host)
        {
            if (_instance != null || host == null) return;
            _instance = host.GetComponent<UiAudio>();
            if (_instance == null) _instance = host.AddComponent<UiAudio>();
        }

        private void Awake()
        {
            _instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = 0.6f;
            _clips = new AudioClip[UiSounds.Count];
            for (int k = 0; k < _clips.Length; k++) _clips[k] = FrogAudio.ToClip(UiSounds.Make((UiSound)k), "UI " + (UiSound)k);
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        /// <summary>Plays a menu sound (the same one at most every 60 ms, so a burst doesn't rattle).</summary>
        public static void Play(UiSound sound)
        {
            if (_instance == null || !GameSettings.MenuSounds) return;
            int k = (int)sound;
            float now = Time.unscaledTime;
            if (now - _instance._lastPlayed[k] < 0.06f) return;
            _instance._lastPlayed[k] = now;
            Played[k]++;
            _instance._source.PlayOneShot(_instance._clips[k]);
        }
    }
}
