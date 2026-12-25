using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>A sudden movement or bump in the tank that may startle frogs nearby (not saved).</summary>
    public struct Disturbance
    {
        public float X, Z, Radius, Strength;
        /// <summary>A frog touched directly (its id), or 0 for a disturbance at a spot.</summary>
        public int FrogId;
        /// <summary>Alarm spread by a frog that bolted: it only reaches frogs of this species (id + 1), and does not spread again.</summary>
        public int SpreadSpecies;
    }

    /// <summary>
    /// How frogs react to a scare (realistic behaviour part 3). Frogs are prey animals, and the
    /// reactions follow what is known of real ones:
    /// <list type="bullet">
    /// <item>Their first defence is to freeze: a still frog is hard to see. After a moment it slips
    /// away into cover; fire-bellied and yellow-bellied toads head for water instead.</item>
    /// <item>Mossy frogs curl up and play dead for much longer, and horned frogs blow themselves up and
    /// stand their ground (see <see cref="Defence"/>). Dart frogs, with their warning colours, are hard to scare.</item>
    /// <item>A frozen Bombina toad arches its back and lifts its legs to show
    /// its bright belly (the "unken reflex", a warning that its skin is poisonous). Red-eyed tree
    /// frogs snap their eyes wide open (startle colouration).</item>
    /// <item>Shy frogs startle more easily than bold ones, and a frog woken by a scare reacts a little less.</item>
    /// <item>A frog that bolts can set off others of its kind close by (alarm spreads).</item>
    /// <item>Frogs get used to harmless disturbances (habituation): every scare that comes to nothing
    /// makes the next one matter less. Left alone for a long time, they slowly go wild again.</item>
    /// <item>Each scare adds a little stress, and stressed frogs lose their appetite (stress hormones
    /// suppress feeding) and prefer to sit under cover.</item>
    /// </list>
    /// </summary>
    public static class Alarm
    {
        /// <summary>A disturbance this strong (after distance, tameness and temperament) startles a frog.</summary>
        public const float StartleAbove = 0.25f;
        /// <summary>Seconds a startled frog freezes: this much, plus up to <see cref="FreezeExtra"/> for a big scare.</summary>
        public const float FreezeSeconds = 1.5f, FreezeExtra = 2f;
        /// <summary>After freezing, the frog keeps to its refuge for this many seconds (unless a need is urgent).</summary>
        public const float HideSeconds = 10f;
        /// <summary>Stress added by a full-strength scare.</summary>
        public const float StartleStress = 0.06f;
        /// <summary>Tameness gained from a full-strength scare that came to nothing.</summary>
        public const float Habituation = 0.1f;
        /// <summary>A fully tame frog notices this share of a scare less.</summary>
        public const float TameCalm = 0.85f;
        /// <summary>Seconds for a fully tame frog to go wild again if nothing happens (it forgets slowly).</summary>
        public const float ForgetSeconds = 7200f;
        /// <summary>A frog that bolts alarms frogs of its kind within this distance...</summary>
        public const float SpreadRadius = 1.5f;
        /// <summary>...with a disturbance this strong.</summary>
        public const float SpreadStrength = 1f;
        /// <summary>A frozen Bombina toad shows its warning belly while it has more than this many seconds of freezing left.</summary>
        public const float UnkenFor = 1f;
        /// <summary>A frog that plays dead stays frozen this many times longer than others.</summary>
        public const float PlayDeadLonger = 2.5f;

        /// <summary>
        /// How much a disturbance of a given strength, at a given distance, scares this frog: falls off
        /// with distance, less for a tame or bold frog, a little less if it was asleep.
        /// </summary>
        public static float Effect(AgentStore a, int i, float strength, float distance, float radius)
        {
            if (radius <= 0f || distance >= radius) return 0f;
            float near = 1f - distance / radius;
            float temperament = 1.5f - a.Genes[i].Boldness; // shy frogs 1.5, bold ones 0.5
            float tame = 1f - TameCalm * a.Tame[i];
            float sleepy = a.Goal[i] == Goal.Sleep ? 0.7f : 1f;
            return strength * near * temperament * tame * sleepy * SpeciesCatalog.FrogOf(a, i).Skittish;
        }

        /// <summary>True for the Bombina toads (fire-bellied, yellow-bellied), which flash their bellies and dive into water.</summary>
        public static bool ShowsBelly(FrogSpecies sp) => sp.Defence == Defence.ShowBelly;

        /// <summary>True while a frog is frozen with fright and showing its warning belly (for the renderer).</summary>
        public static bool Unken(AgentStore a, int i) =>
            a.Kind[i] == AgentKind.Frog && a.Goal[i] == Goal.Hide && a.Alarm[i] > UnkenFor && ShowsBelly(SpeciesCatalog.FrogOf(a, i));

        /// <summary>True while a frog is frozen with fright and this is what its kind does about it.</summary>
        public static bool Showing(AgentStore a, int i, Defence defence) =>
            a.Kind[i] == AgentKind.Frog && a.Goal[i] == Goal.Hide && a.Alarm[i] > 0f && SpeciesCatalog.FrogOf(a, i).Defence == defence;
    }
}
