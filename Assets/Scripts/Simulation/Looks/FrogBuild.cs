using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The proportions of one kind of frog, in frog units (a grown frog's body is about 1.3 long). The
    /// middle of the body is the origin, +Z is ahead and +Y is up; paired things are given for the
    /// right-hand side. <see cref="FrogSculpt"/> turns these numbers into a body, <see cref="FrogLimbs"/>
    /// into legs, and the renderer uses them to place the eyes and joints.
    /// Hybrids only happen inside a genus, so there is one build per genus.
    /// </summary>
    public sealed class FrogBuild
    {
        public string Genus;
        /// <summary>Half width, half height and half length of the trunk, and how high its middle is.</summary>
        public float TrunkW = 0.30f, TrunkH = 0.215f, TrunkL = 0.44f, TrunkY = -0.02f;
        /// <summary>Half width and height across the hips, and the hump over them.</summary>
        public float HipW = 0.205f, HipH = 0.15f, Hump = 0.03f;
        /// <summary>The head: half width at the jaw, half height, and the shape of the snout.</summary>
        public float HeadW = 0.285f, HeadH = 0.14f, HeadY = 0.03f, SnoutW = 0.18f, SnoutH = 0.11f, SnoutY = 0.03f, SnoutZ = 0.61f;
        /// <summary>Middle of the right eye, its radius, and which way it looks.</summary>
        public V3 Eye = new V3(0.188f, 0.112f, 0.37f), Gaze = new V3(0.88f, 0.14f, 0.46f);
        public float EyeR = 0.082f;
        /// <summary>How far the upper lid comes down over the eye (0 wide open, 1 half shut).</summary>
        public float Hood = 0.3f;
        /// <summary>The mouth line: height at the tip of the snout, how far it sags, and where its corner is.</summary>
        public float MouthY = -0.012f, MouthSag = 0.045f, MouthEnd = 0.2f;
        /// <summary>The eardrum behind the eye.</summary>
        public V3 Ear = new V3(0.27f, 0.045f, 0.2f);
        public float EarR = 0.042f;
        /// <summary>The fold of skin that runs from the eye over the eardrum to the shoulder, and the ridge from eye to nostril.</summary>
        public float Fold = 0.7f, Canthus = 0.35f;
        /// <summary>The nostril.</summary>
        public V3 Nose = new V3(0.062f, 0.095f, 0.575f);
        /// <summary>Where the back and front legs join the body.</summary>
        public V3 Hip = new V3(0.13f, -0.055f, -0.43f), Shoulder = new V3(0.2f, -0.09f, 0.12f);
        /// <summary>Thickness of the legs, and the size of the pads on the toes (1 = big sticky discs).</summary>
        public float ThighR = 0.115f, ArmR = 0.066f, Pads = 1f, ToeR = 0.017f;
        /// <summary>How far along the toes the web reaches, on the back and front feet.</summary>
        public float Web = 0.6f, HandWeb = 0.3f;

        private static readonly FrogBuild[] All =
        {
            // White's and white-lipped tree frogs: sturdy, with a broad blunt head and big toe pads.
            new FrogBuild { Genus = "Litoria" },
            // Red-eyed and Morelet's tree frogs: slender, narrow waist, long thin legs and very big eyes.
            new FrogBuild
            {
                Genus = "Agalychnis", TrunkW = 0.225f, TrunkH = 0.165f, TrunkL = 0.44f, HipW = 0.15f, HipH = 0.115f, Hump = 0.02f,
                HeadW = 0.235f, HeadH = 0.12f, SnoutW = 0.13f, SnoutH = 0.085f, SnoutZ = 0.63f,
                Eye = new V3(0.172f, 0.112f, 0.375f), Gaze = new V3(0.88f, 0.12f, 0.46f), EyeR = 0.096f, Hood = 0.05f,
                MouthY = -0.015f, MouthSag = 0.035f, MouthEnd = 0.23f, Ear = new V3(0.225f, 0.03f, 0.215f), EarR = 0.03f, Fold = 0.25f, Canthus = 0.6f,
                Nose = new V3(0.05f, 0.075f, 0.6f), Hip = new V3(0.1f, -0.04f, -0.43f), Shoulder = new V3(0.165f, -0.075f, 0.14f),
                ThighR = 0.078f, ArmR = 0.043f, ToeR = 0.0145f, Pads = 1f, Web = 0.55f, HandWeb = 0.35f,
            },
            // Fire-bellied and yellow-bellied toads: flat, rounded and short-snouted, eyes set high, no pads and no eardrum.
            new FrogBuild
            {
                Genus = "Bombina", TrunkW = 0.315f, TrunkH = 0.18f, TrunkL = 0.45f, HipW = 0.21f, HipH = 0.13f, Hump = 0.02f,
                HeadW = 0.25f, HeadH = 0.115f, SnoutW = 0.15f, SnoutH = 0.08f, SnoutZ = 0.6f,
                Eye = new V3(0.15f, 0.13f, 0.375f), Gaze = new V3(0.74f, 0.45f, 0.5f), EyeR = 0.07f, Hood = 0.35f,
                MouthY = -0.01f, MouthSag = 0.03f, MouthEnd = 0.24f, EarR = 0f, Fold = 0f, Canthus = 0.2f,
                Nose = new V3(0.045f, 0.085f, 0.565f), ThighR = 0.1f, ArmR = 0.062f, ToeR = 0.017f, Pads = 0f, Web = 0.75f, HandWeb = 0.1f,
            },
            // Dart frogs: compact and high-backed with a rounded snout, thin legs and little paired toe pads.
            new FrogBuild
            {
                Genus = "Dendrobates", TrunkW = 0.235f, TrunkH = 0.2f, TrunkL = 0.44f, TrunkY = 0f, HipW = 0.17f, HipH = 0.135f, Hump = 0.055f,
                HeadW = 0.2f, HeadH = 0.13f, HeadY = 0.035f, SnoutW = 0.13f, SnoutH = 0.1f, SnoutY = 0.035f, SnoutZ = 0.615f,
                Eye = new V3(0.16f, 0.11f, 0.4f), Gaze = new V3(0.9f, 0.12f, 0.42f), EyeR = 0.076f, Hood = 0.2f,
                MouthY = -0.012f, MouthSag = 0.025f, MouthEnd = 0.27f, Ear = new V3(0.2f, 0.035f, 0.25f), EarR = 0.026f, Fold = 0f, Canthus = 0.35f,
                Nose = new V3(0.05f, 0.075f, 0.585f), Hip = new V3(0.11f, -0.05f, -0.42f), Shoulder = new V3(0.16f, -0.085f, 0.15f),
                ThighR = 0.078f, ArmR = 0.047f, ToeR = 0.014f, Pads = 0.75f, Web = 0f, HandWeb = 0f,
            },
            // Mossy and pied warty frogs: flattened, wide-headed tree frogs with bulging eyes.
            new FrogBuild
            {
                Genus = "Theloderma", TrunkW = 0.255f, TrunkH = 0.17f, TrunkL = 0.44f, HipW = 0.175f, HipH = 0.125f, Hump = 0.025f,
                HeadW = 0.265f, HeadH = 0.12f, SnoutW = 0.15f, SnoutH = 0.085f, SnoutZ = 0.63f,
                Eye = new V3(0.185f, 0.13f, 0.375f), Gaze = new V3(0.84f, 0.25f, 0.48f), EyeR = 0.09f, Hood = 0.15f,
                MouthY = -0.015f, MouthSag = 0.035f, MouthEnd = 0.21f, Ear = new V3(0.25f, 0.035f, 0.21f), EarR = 0.036f, Fold = 0.5f, Canthus = 0.6f,
                Nose = new V3(0.055f, 0.08f, 0.6f), Hip = new V3(0.115f, -0.045f, -0.43f), Shoulder = new V3(0.185f, -0.08f, 0.14f),
                ThighR = 0.09f, ArmR = 0.053f, Pads = 0.95f, Web = 0.6f, HandWeb = 0.1f,
            },
            // Horned frogs: nearly round, with a huge deep head that is mostly mouth, and short thick legs.
            new FrogBuild
            {
                Genus = "Ceratophrys", TrunkW = 0.315f, TrunkH = 0.235f, TrunkL = 0.42f, TrunkY = -0.01f, HipW = 0.215f, HipH = 0.15f, Hump = 0f,
                HeadW = 0.325f, HeadH = 0.175f, HeadY = 0.02f, SnoutW = 0.2f, SnoutH = 0.125f, SnoutY = 0.02f, SnoutZ = 0.56f,
                Eye = new V3(0.165f, 0.185f, 0.335f), Gaze = new V3(0.72f, 0.45f, 0.53f), EyeR = 0.068f, Hood = 0.3f,
                MouthY = 0.005f, MouthSag = 0.085f, MouthEnd = 0.1f, Ear = new V3(0.3f, 0.06f, 0.12f), EarR = 0f, Fold = 0.2f, Canthus = 0.3f,
                Nose = new V3(0.05f, 0.105f, 0.525f), Shoulder = new V3(0.235f, -0.13f, 0.1f),
                ThighR = 0.105f, ArmR = 0.075f, ToeR = 0.02f, Pads = 0f, Web = 0.45f, HandWeb = 0f,
            },
        };

        public static int Count => All.Length;
        public static FrogBuild At(int k) => All[k];

        /// <summary>Which build a species has (White's tree frog's, for a genus nobody has described).</summary>
        public static int IndexOf(string genus)
        {
            for (int k = 0; k < All.Length; k++) if (All[k].Genus == genus) return k;
            return 0;
        }

        /// <summary>How high the mouth line is at a point along the head.</summary>
        public float MouthAt(float z)
        {
            float t = (SnoutZ - z) / (SnoutZ - MouthEnd);
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return MouthY - MouthSag * t * (1.6f - 0.6f * t * t);
        }
    }
}
