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

        public static OutfitPiece[] Of(FactionRole role) => Pieces[(int)role];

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
                    float hump = 0.07f * FrogShapes.Bump(2f * z, -0.45f, 0.22f);
                    all.Add(new OutfitPiece
                    {
                        At = new V3(0.5f * round * sin * 1.06f, (0.5f + hump) * round * cos, z),
                        Size = new V3(0.24f, 0.05f, 0.085f),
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
