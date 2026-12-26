using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The paint frogs of a faction wear: stripes across the back in the faction's colour, one for a
    /// member, two for an elder and three for the leader (see <see cref="FactionState"/>). They sit
    /// behind the head, so a hat or a scarf does not hide them. The renderer draws them like outfits.
    /// </summary>
    public static class FactionMarks
    {
        /// <summary>Pieces in one stripe; the first is the middle of the back.</summary>
        public const int PerStripe = 5;
        private static readonly OutfitPiece[][] Pieces = { new OutfitPiece[0], Make(1), Make(2), Make(3) };

        private static readonly OutfitPiece[][] Fitted = new OutfitPiece[4 * FrogBuild.Count][];

        /// <summary>The stripes of a role, lying on the back of a build of frog (in frog units, from the middle of the body).</summary>
        public static OutfitPiece[] Of(FactionRole role, int build)
        {
            int k = build * 4 + (int)role;
            return Fitted[k] ?? (Fitted[k] = FrogSculpt.Fit(Pieces[(int)role], FrogBuild.At(build), true));
        }

        private static OutfitPiece[] Make(int stripes)
        {
            var all = new List<OutfitPiece>();
            for (int s = 0; s < stripes; s++)
            {
                float z = -0.08f - 0.11f * s;
                // The middle first, so a frog far away can be drawn with that piece alone.
                foreach (int k in new[] { 0, -1, 1, -2, 2 })
                {
                    // Round the body from the middle of the back to halfway down each side.
                    float turn = k * 0.38f, sin = (float)Math.Sin(turn), cos = (float)Math.Cos(turn);
                    float round = (float)Math.Sqrt(1f - 4f * z * z);
                    all.Add(new OutfitPiece
                    {
                        At = new V3(0.5f * round * sin, 0.5f * round * cos, z),
                        Size = new V3(0.17f, 0.03f, 0.085f),
                        Along = new V3(0f, 0f, 1f),
                        // Which way the skin faces, with the body being flatter than it is wide.
                        Up = new V3(sin * 0.6f, cos, 0f).Normalised,
                        Shade = 1f,
                    });
                }
            }
            return all.ToArray();
        }
    }
}
