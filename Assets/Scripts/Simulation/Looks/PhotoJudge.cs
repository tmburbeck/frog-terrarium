using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>What a frog in a photo is caught doing. Each one is a page in the photo journal.</summary>
    public enum ShotMoment : byte
    {
        /// <summary>Just sitting nicely for the camera.</summary>
        Portrait = 0,
        Eating = 1,
        /// <summary>In the air, partway through a hop.</summary>
        Leaping = 2,
        Sleeping = 3,
        Swimming = 4,
        /// <summary>Riding a slide, an elevator or another playground piece.</summary>
        Playing = 5,
        /// <summary>Two or more frogs close together in the shot.</summary>
        Together = 6,
        /// <summary>After dark, by a lamp post, path light or string lights.</summary>
        NightLights = 7,
        Tadpoles = 8,
        /// <summary>A male chasing a rival off his patch.</summary>
        Chase = 9,
    }

    /// <summary>What only awakened frogs do in a photo (Alternative reality). Each is a page in the journal's Awakening chapter.</summary>
    public enum AwakeShot : byte
    {
        /// <summary>Wearing something it made.</summary>
        DressedUp = 0,
        /// <summary>Making something.</summary>
        AtWork = 1,
        /// <summary>In its place at a fashion show.</summary>
        Catwalk = 2,
        /// <summary>Beside a frog-made piece.</summary>
        ByArt = 3,
        /// <summary>Sitting with other sparked frogs at night.</summary>
        NightCircle = 4,
        /// <summary>Saying something (stage 4).</summary>
        Talking = 5,
        /// <summary>Walking on its back legs (stage 5).</summary>
        Upright = 6,
        /// <summary>Beside something frogs built (stage 5).</summary>
        Inventor = 7,
    }

    /// <summary>Spots and names what awakened frogs do in a photo.</summary>
    public static class AwakeShots
    {
        public const int Count = 8;

        /// <summary>How many of them can be seen in a tank at its stage (they are listed in the order they turn up).</summary>
        public static int CountIn(World w) => TechState.Active(w) && w.Tech.Age >= TechAge.Iron ? Count : LanguageState.Active(w) ? 6 : 5;

        private const float Beside = 0.6f, CircleWidth = 1.5f, InPlace = 0.3f;

        /// <summary>Everything this frog is doing that only awakened frogs do, one bit per <see cref="AwakeShot"/>.</summary>
        public static byte Of(World w, int i)
        {
            var a = w.Agents;
            if (!w.Awakening.On || !a.IsLandFrog(i)) return 0;
            int bits = 0;
            var c = w.Culture;
            int id = a.Id[i];
            if (c.Dressed.ContainsKey(id)) bits |= 1 << (int)AwakeShot.DressedUp;
            if (c.PlaceFor(id, out float x, out float z, out _, out _) && Near(a.PosX[i] - x, a.PosZ[i] - z, InPlace))
                bits |= 1 << (int)(c.ShowOn ? AwakeShot.Catwalk : AwakeShot.AtWork);
            foreach (var art in c.Works)
            {
                var p = w.Parts.Find(art.PartId);
                if (p == null || !Near(a.PosX[i] - p.X, a.PosZ[i] - p.Z, Beside + 0.5f * p.SizeX)) continue;
                bits |= 1 << (int)AwakeShot.ByArt;
                break;
            }
            if (w.Night > 0.5f && Sitting(a, i))
            {
                int others = 0;
                for (int j = 0; j < a.Count; j++)
                    if (j != i && Sitting(a, j) && Near(a.PosX[i] - a.PosX[j], a.PosZ[i] - a.PosZ[j], CircleWidth)) others++;
                if (others + 1 >= BrainSystem.CircleMin) bits |= 1 << (int)AwakeShot.NightCircle;
            }
            if (w.Language.SaidBy(id) != null) bits |= 1 << (int)AwakeShot.Talking;
            if (FrogMoves.StandsUp(w, i)) bits |= 1 << (int)AwakeShot.Upright;
            foreach (var b in w.Tech.Built)
            {
                var p = w.Parts.Find(b.PartId);
                if (p == null || !Near(a.PosX[i] - p.X, a.PosZ[i] - p.Z, Beside + 0.5f * p.SizeX)) continue;
                bits |= 1 << (int)AwakeShot.Inventor;
                break;
            }
            return (byte)bits;
        }

        private static bool Near(float dx, float dz, float d) => dx * dx + dz * dz <= d * d;

        private static bool Sitting(AgentStore a, int i) =>
            a.IsLandFrog(i) && a.Goal[i] == Goal.Wander && a.RidePart[i] == 0 && a.Stage[i] >= LifeStage.Juvenile && AwakeningState.HasSpark(a, i);

        public static string Page(AwakeShot s) => "awakening:" + (int)s;

        public static string Name(AwakeShot s)
        {
            switch (s)
            {
                case AwakeShot.DressedUp: return "Dressed up";
                case AwakeShot.AtWork: return "The artist at work";
                case AwakeShot.Catwalk: return "On the catwalk";
                case AwakeShot.ByArt: return "Art lover";
                case AwakeShot.Talking: return "In its own words";
                case AwakeShot.Upright: return "On two legs";
                case AwakeShot.Inventor: return "The inventor";
                default: return "The night circle";
            }
        }

        /// <summary>The end of "Take a photo of".</summary>
        public static string Wanted(AwakeShot s)
        {
            switch (s)
            {
                case AwakeShot.DressedUp: return "a dressed-up frog";
                case AwakeShot.AtWork: return "a frog making something";
                case AwakeShot.Catwalk: return "a model at a fashion show";
                case AwakeShot.ByArt: return "a frog beside a frog-made piece";
                case AwakeShot.Talking: return "a frog that is talking";
                case AwakeShot.Upright: return "a frog walking upright";
                case AwakeShot.Inventor: return "a frog beside something frogs built";
                default: return "the night circle";
            }
        }

        public static string Hint(AwakeShot s)
        {
            switch (s)
            {
                case AwakeShot.DressedUp: return "A frog wearing something. You can order an outfit in Culture.";
                case AwakeShot.AtWork: return "Order something in Culture, then watch who sets to work.";
                case AwakeShot.Catwalk: return "Hold a fashion show, and wait for the models to take their places.";
                case AwakeShot.ByArt: return "Any frog close to a frog-made piece.";
                case AwakeShot.Talking: return "Snap a frog while its subtitle is showing (the language stage).";
                case AwakeShot.Upright: return "From the Iron age on, some frogs walk on their back legs.";
                case AwakeShot.Inventor: return "Any frog close to a hut, a forge or anything else frogs built.";
                default: return "At night, three or more frogs with the Spark sit in a circle.";
            }
        }
    }

    /// <summary>One frog (or tadpole) in a photo, as the camera saw it.</summary>
    public struct PhotoSubject
    {
        public int Id;
        public byte Species;
        public ushort Mutations;
        public bool Hybrid;
        public LifeStage Stage;
        /// <summary>Where it is in the frame, 0 to 1 from the left and from the bottom.</summary>
        public float X, Y;
        /// <summary>How tall it is compared with the whole frame (0.3 = a third of the picture).</summary>
        public float Size;
        public ShotMoment Doing;
        /// <summary>Near a glowing light at night.</summary>
        public bool ByLight;
        /// <summary>The landmark theme set of a landmark it is on or beside, plus one (see <see cref="ThemeSets.SetAt"/>); 0 = none.</summary>
        public byte Landmark;
        /// <summary>What it does that only awakened frogs do, one bit per <see cref="AwakeShot"/>.</summary>
        public byte Awake;
    }

    /// <summary>What the judge thought of a photo.</summary>
    public sealed class PhotoResult
    {
        /// <summary>0 (no frog to speak of) to 3 (a great shot).</summary>
        public int Stars;
        /// <summary>How good, before it is rounded into stars (about 0 to 1.5).</summary>
        public float Points;
        /// <summary>The star of the photo, or -1.</summary>
        public int Main = -1;
        /// <summary>The journal pages this photo counts for ("species:0", "mutation:3", "moment:Leaping").</summary>
        public readonly List<string> Pages = new List<string>();
        /// <summary>A few plain words about the shot ("a white's tree frog in mid-leap").</summary>
        public string Caption = "";
    }

    /// <summary>
    /// Grades a photo the way a nature photographer would: one frog that is big in the frame and near
    /// the middle is a good start; catching it doing something (eating, leaping, playing, chasing)
    /// or two frogs together makes it better; a rare mutation makes it special. No randomness.
    /// </summary>
    public static class PhotoJudge
    {
        /// <summary>A frog smaller than this (share of the frame's height) is too far away to count.</summary>
        public const float SmallestSubject = 0.035f;
        /// <summary>A frog this big fills the shot nicely.</summary>
        public const float FullSize = 0.33f;
        public const float TwoStars = 0.65f, ThreeStars = 1.1f;
        /// <summary>How close (in frame widths) two frogs must be to count as together.</summary>
        public const float TogetherDistance = 0.25f;

        public static readonly int MomentCount = Enum.GetValues(typeof(ShotMoment)).Length;

        /// <summary>The extra for a frog posing at a landmark: a postcard shot.</summary>
        public const float LandmarkBonus = 0.15f;
        /// <summary>The extra for a frog doing something only awakened frogs do.</summary>
        public const float AwakeBonus = 0.15f;

        public static PhotoResult Judge(IList<PhotoSubject> subjects)
        {
            var result = new PhotoResult();
            float best = -1f;
            for (int k = 0; k < subjects.Count; k++)
            {
                var s = subjects[k];
                if (s.Size < SmallestSubject || s.X < 0f || s.X > 1f || s.Y < 0f || s.Y > 1f) continue;
                float p = Score(subjects, k);
                if (p > best) { best = p; result.Main = k; }
            }
            if (result.Main < 0) return result;

            result.Points = best;
            result.Stars = best >= ThreeStars ? 3 : best >= TwoStars ? 2 : 1;
            var main = subjects[result.Main];
            // Pages: the main frog's species, mutations and what it is doing, and being together.
            if (main.Stage > LifeStage.Tadpole) result.Pages.Add(SpeciesPage(main.Species));
            for (int m = 0; m < Mutations.Count; m++)
                if ((main.Mutations & (1 << m)) != 0) result.Pages.Add(MutationPage(m));
            result.Pages.Add(MomentPage(main.Doing));
            if (main.Doing != ShotMoment.Together && HasCompany(subjects, result.Main)) result.Pages.Add(MomentPage(ShotMoment.Together));
            if (main.ByLight && main.Doing != ShotMoment.NightLights) result.Pages.Add(MomentPage(ShotMoment.NightLights));
            if (main.Landmark > 0 && main.Landmark <= ThemeSets.Count) result.Pages.Add(LandmarkPage(main.Landmark - 1));
            for (int k = 0; k < AwakeShots.Count; k++)
                if ((main.Awake & (1 << k)) != 0) result.Pages.Add(AwakeShots.Page((AwakeShot)k));
            result.Caption = Caption(main, HasCompany(subjects, result.Main));
            return result;
        }

        /// <summary>How good a shot this frog makes, with the rest of the frame around it.</summary>
        public static float Score(IList<PhotoSubject> subjects, int k)
        {
            var s = subjects[k];
            float size = Math.Min(1f, s.Size / FullSize);
            float dx = s.X - 0.5f, dy = s.Y - 0.5f;
            float centre = Math.Max(0f, 1f - (float)Math.Sqrt(dx * dx + dy * dy) * 2f);
            // Too big (cut off by the edges) is a little worse than just right.
            if (s.Size > FullSize * 1.8f) size = Math.Max(0.5f, 1f - (s.Size - FullSize * 1.8f));
            float points = 0.55f * size + 0.45f * centre + Bonus(s.Doing);
            if (s.Mutations != 0) points += 0.1f;
            if (s.Hybrid) points += 0.05f;
            if (s.ByLight) points += 0.1f;
            if (s.Landmark > 0) points += LandmarkBonus;
            if (s.Awake != 0) points += AwakeBonus;
            if (HasCompany(subjects, k)) points += 0.15f;
            return points;
        }

        /// <summary>The extra for catching it doing something.</summary>
        public static float Bonus(ShotMoment m)
        {
            switch (m)
            {
                case ShotMoment.Leaping: return 0.35f;
                case ShotMoment.Eating: case ShotMoment.Playing: case ShotMoment.Chase: return 0.3f;
                case ShotMoment.Sleeping: case ShotMoment.Swimming: case ShotMoment.Tadpoles: return 0.15f;
                case ShotMoment.NightLights: return 0.2f;
                default: return 0f;
            }
        }

        private static bool HasCompany(IList<PhotoSubject> subjects, int k)
        {
            var s = subjects[k];
            for (int j = 0; j < subjects.Count; j++)
            {
                if (j == k) continue;
                var o = subjects[j];
                if (o.Size < SmallestSubject || o.Stage <= LifeStage.Tadpole || s.Stage <= LifeStage.Tadpole) continue;
                float dx = o.X - s.X, dy = o.Y - s.Y;
                if (dx * dx + dy * dy <= TogetherDistance * TogetherDistance) return true;
            }
            return false;
        }

        public static string SpeciesPage(int species) => "species:" + species;
        public static string MutationPage(int mutation) => "mutation:" + mutation;
        public static string MomentPage(ShotMoment m) => "moment:" + m;
        /// <summary>A postcard page: a frog at a landmark from one theme set.</summary>
        public static string LandmarkPage(int set) => "landmark:" + set;

        /// <summary>The name of a journal page, for its card.</summary>
        public static string PageName(string page)
        {
            int colon = page.IndexOf(':');
            if (colon < 0) return page;
            string kind = page.Substring(0, colon), what = page.Substring(colon + 1);
            if (kind == "species" && int.TryParse(what, out int sp) && sp >= 0 && sp < SpeciesCatalog.Frogs.Length) return SpeciesCatalog.Frogs[sp].Name;
            if (kind == "mutation" && int.TryParse(what, out int m) && m >= 0 && m < Mutations.Count) return Mutations.All[m].Name;
            if (kind == "moment" && Enum.TryParse(what, out ShotMoment moment)) return MomentName(moment);
            if (kind == "landmark" && int.TryParse(what, out int set) && set >= 0 && set < ThemeSets.Count) return "Postcard: " + ThemeSets.All[set].Name;
            if (kind == "awakening" && int.TryParse(what, out int shot) && shot >= 0 && shot < AwakeShots.Count) return AwakeShots.Name((AwakeShot)shot);
            return what;
        }

        public static string MomentName(ShotMoment m)
        {
            switch (m)
            {
                case ShotMoment.Portrait: return "Portrait";
                case ShotMoment.Eating: return "Snack time";
                case ShotMoment.Leaping: return "Mid-leap";
                case ShotMoment.Sleeping: return "Fast asleep";
                case ShotMoment.Swimming: return "Going for a swim";
                case ShotMoment.Playing: return "Playtime";
                case ShotMoment.Together: return "Two's company";
                case ShotMoment.NightLights: return "Under the lights";
                case ShotMoment.Tadpoles: return "Tadpoles";
                case ShotMoment.Chase: return "Off my patch!";
                default: return m.ToString();
            }
        }

        /// <summary>How to get the shot, for an empty journal page or a wanted shot.</summary>
        public static string MomentHint(ShotMoment m)
        {
            switch (m)
            {
                case ShotMoment.Portrait: return "A frog big and centred in the frame.";
                case ShotMoment.Eating: return "Catch a frog stalking a cricket.";
                case ShotMoment.Leaping: return "Snap a frog in the air, mid-hop.";
                case ShotMoment.Sleeping: return "A sleeping frog, eyes shut.";
                case ShotMoment.Swimming: return "A frog in the water.";
                case ShotMoment.Playing: return "A frog riding a slide or another playground piece.";
                case ShotMoment.Together: return "Two frogs close together.";
                case ShotMoment.NightLights: return "A frog by a lamp after dark.";
                case ShotMoment.Tadpoles: return "Tadpoles in the pond.";
                case ShotMoment.Chase: return "A male chasing a rival off his patch.";
                default: return "";
            }
        }

        private static string Caption(PhotoSubject s, bool company)
        {
            string who = s.Stage <= LifeStage.Tadpole ? "tadpoles"
                : (s.Hybrid ? "a hybrid " : "a ") + SpeciesCatalog.FrogOf(s.Species).Name.ToLowerInvariant();
            string doing;
            switch (s.Doing)
            {
                case ShotMoment.Eating: doing = " going for a snack"; break;
                case ShotMoment.Leaping: doing = " in mid-leap"; break;
                case ShotMoment.Sleeping: doing = " fast asleep"; break;
                case ShotMoment.Swimming: doing = " having a swim"; break;
                case ShotMoment.Playing: doing = " having fun on the playground"; break;
                case ShotMoment.Chase: doing = " chasing off a rival"; break;
                case ShotMoment.NightLights: doing = " under the lights"; break;
                default:
                    doing = (s.Awake & (1 << (int)AwakeShot.Catwalk)) != 0 ? " on the catwalk"
                        : (s.Awake & (1 << (int)AwakeShot.AtWork)) != 0 ? " making something"
                        : (s.Awake & (1 << (int)AwakeShot.NightCircle)) != 0 ? " in the night circle"
                        : (s.Awake & (1 << (int)AwakeShot.Talking)) != 0 ? " having a word"
                        : (s.Awake & (1 << (int)AwakeShot.Upright)) != 0 ? " on two legs"
                        : (s.Awake & (1 << (int)AwakeShot.DressedUp)) != 0 ? ", dressed up" : "";
                    break;
            }
            string with = company && s.Doing != ShotMoment.Together ? ", with a friend" : "";
            string where = s.Landmark > 0 && s.Landmark <= ThemeSets.Count ? " " + ThemeSets.All[s.Landmark - 1].Place : "";
            string text = who + doing + where + with;
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }
    }
}
