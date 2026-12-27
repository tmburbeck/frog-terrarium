using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>One ball-shaped bit of an outfit, in the frog's own space (see <see cref="FrogOutfits"/>).</summary>
    public struct OutfitPiece
    {
        /// <summary>Middle, as a share of the body's box: x and z from -0.5 to 0.5, y from -0.5 (belly) to 0.5 (back).</summary>
        public V3 At;
        /// <summary>Size across, up and along <see cref="Along"/>, in frog lengths.</summary>
        public V3 Size;
        /// <summary>Which way its length points, and which way its top faces (unit).</summary>
        public V3 Along, Up;
        /// <summary>Its colour compared to the outfit's (1 = the same).</summary>
        public float Shade;
    }

    /// <summary>
    /// The shapes of what sparked frogs wear (see <see cref="Wearable"/>): a few squashed balls each,
    /// cheap enough for a tank full of dressed-up frogs. The renderer draws them on the body, so they
    /// breathe and squash with it.
    /// </summary>
    public static class FrogOutfits
    {
        private static readonly OutfitPiece[][] Pieces = Make();

        private static readonly OutfitPiece[][] Fitted = new OutfitPiece[(CultureState.Wearables + 1) * FrogBuild.Count][];

        /// <summary>The pieces of an outfit (none for <see cref="Wearable.None"/>), cut to fit a build of frog (in frog units, from the middle of the body).</summary>
        public static OutfitPiece[] Of(Wearable w, int build)
        {
            int k = build * (CultureState.Wearables + 1) + (int)w;
            return Fitted[k] ?? (Fitted[k] = FrogSculpt.Fit(Pieces[(int)w], FrogBuild.At(build), false));
        }

        private static OutfitPiece P(V3 at, V3 size, V3 along, V3 up, float shade) =>
            new OutfitPiece { At = at, Size = size, Along = along.Normalised, Up = up.Normalised, Shade = shade };

        private static OutfitPiece[][] Make()
        {
            var ahead = new V3(0f, 0f, 1f);
            var top = new V3(0f, 1f, 0f);
            var all = new OutfitPiece[CultureState.Wearables + 1][];
            all[0] = new OutfitPiece[0];

            // A broad leaf worn like a sun hat, tipped back, with a smaller leaf and its stalk on top.
            all[(int)Wearable.LeafHat] = new[]
            {
                P(new V3(0f, 0.52f, 0.2f), new V3(0.56f, 0.06f, 0.66f), new V3(0f, 0.18f, 1f), top, 1f),
                P(new V3(0.02f, 0.57f, 0.17f), new V3(0.34f, 0.12f, 0.4f), new V3(0.25f, 0.2f, 1f), top, 0.78f),
                P(new V3(0f, 0.68f, 0.1f), new V3(0.05f, 0.05f, 0.2f), new V3(0.1f, 1f, -0.5f), ahead, 0.6f),
            };

            // Tufts of moss round the neck, with one end hanging down in front.
            var scarf = new List<OutfitPiece>();
            for (int k = 0; k <= 8; k++)
            {
                float az = (-0.18f + 1.36f * k / 8f) * (float)Math.PI;
                float x = (float)Math.Cos(az), y = (float)Math.Sin(az);
                scarf.Add(P(new V3(0.47f * x, 0.45f * y, 0.1f), new V3(0.17f, 0.19f, 0.2f), new V3(-y, x, 0f), ahead, k % 2 == 0 ? 1f : 0.82f));
            }
            scarf.Add(P(new V3(0.36f, -0.22f, 0.24f), new V3(0.13f, 0.12f, 0.24f), new V3(-0.1f, -1f, 0.3f), ahead, 0.92f));
            all[(int)Wearable.MossScarf] = scarf.ToArray();

            // Petals in a ring on top of the head.
            var crown = new List<OutfitPiece>();
            for (int k = 0; k < 7; k++)
            {
                float az = k * 2f * (float)Math.PI / 7f;
                var outward = new V3((float)Math.Cos(az), 0.75f, (float)Math.Sin(az));
                crown.Add(P(new V3(0.17f * outward.X, 0.56f, 0.18f + 0.13f * outward.Z), new V3(0.15f, 0.05f, 0.22f), outward, new V3(-outward.X, 1f, -outward.Z), k % 2 == 0 ? 1f : 0.86f));
            }
            all[(int)Wearable.PetalCrown] = crown.ToArray();

            // A snail shell on a string of seeds.
            var pendant = new List<OutfitPiece>();
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < 5; k++)
                {
                    float t = k / 4f;
                    pendant.Add(P(new V3(side * (0.12f + 0.36f * (float)Math.Sin(t * 1.5f)), -0.1f + 0.36f * t, 0.45f - 0.26f * t), new V3(0.06f, 0.06f, 0.06f), ahead, top, 0.5f));
                }
            pendant.Add(P(new V3(0f, -0.17f, 0.46f), new V3(0.2f, 0.09f, 0.2f), top, ahead, 1f));
            pendant.Add(P(new V3(0.02f, -0.15f, 0.49f), new V3(0.11f, 0.08f, 0.11f), top, ahead, 0.8f));
            all[(int)Wearable.ShellPendant] = pendant.ToArray();
            return all;
        }
    }
}
