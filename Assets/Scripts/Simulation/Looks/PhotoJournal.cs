using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace FrogTerrarium.Simulation
{
    /// <summary>The best photo so far for one journal page.</summary>
    public sealed class JournalEntry
    {
        public string Page = "";
        /// <summary>The photo's file name in the album folder.</summary>
        public string Photo = "";
        public int Stars;
        public float Points;
    }

    /// <summary>What a new photo did for the journal.</summary>
    public sealed class JournalUpdate
    {
        /// <summary>Pages that had no photo before.</summary>
        public readonly List<string> NewPages = new List<string>();
        /// <summary>Pages where this photo beat the old best.</summary>
        public readonly List<string> Better = new List<string>();
        /// <summary>Wanted shots this photo ticked off.</summary>
        public readonly List<string> WantedDone = new List<string>();
    }

    /// <summary>
    /// The photo journal: one page for each species, each mutation and each moment (eating, mid-leap,
    /// asleep...), holding the best photo of it so far, plus a short list of wanted shots to go and
    /// get. Kept in a small text file beside the photos (the album is per computer, not per save), so
    /// it needs no save version. No randomness: the wanted list follows a fixed order.
    /// </summary>
    public sealed class PhotoJournal
    {
        /// <summary>How many wanted shots are on the list at once.</summary>
        public const int WantedCount = 3;
        /// <summary>A wanted shot needs at least this many stars.</summary>
        public const int WantedStars = 2;
        /// <summary>What a wanted shot pays in money mode.</summary>
        public const double WantedReward = 40.0;

        public readonly Dictionary<string, JournalEntry> Best = new Dictionary<string, JournalEntry>();
        /// <summary>Stars and caption for each photo taken (by file name).</summary>
        public readonly Dictionary<string, KeyValuePair<int, string>> Photos = new Dictionary<string, KeyValuePair<int, string>>();
        public readonly List<string> Wanted = new List<string>();
        /// <summary>Wanted shots finished, all time.</summary>
        public int WantedFinished;

        /// <summary>Every page, in the order the journal shows them: species, mutations, moments, landmark postcards, then the Awakening chapter.</summary>
        public static List<string> AllPages()
        {
            var pages = new List<string>();
            for (int s = 0; s < SpeciesCatalog.Frogs.Length; s++) pages.Add(PhotoJudge.SpeciesPage(s));
            for (int m = 0; m < Mutations.Count; m++) pages.Add(PhotoJudge.MutationPage(m));
            for (int m = 0; m < PhotoJudge.MomentCount; m++) pages.Add(PhotoJudge.MomentPage((ShotMoment)m));
            for (int t = 0; t < ThemeSets.Count; t++) pages.Add(PhotoJudge.LandmarkPage(t));
            for (int k = 0; k < AwakeShots.Count; k++) pages.Add(AwakeShots.Page((AwakeShot)k));
            return pages;
        }

        /// <summary>
        /// The pages a wanted shot can ask for: the moments and species (mutations are left out, as
        /// you may never breed some of them).
        /// </summary>
        public static List<string> WantablePages()
        {
            var pages = new List<string>();
            for (int m = 0; m < PhotoJudge.MomentCount; m++) pages.Add(PhotoJudge.MomentPage((ShotMoment)m));
            for (int s = 0; s < SpeciesCatalog.Frogs.Length; s++) pages.Add(PhotoJudge.SpeciesPage(s));
            return pages;
        }

        public int StarsOn(string page) => Best.TryGetValue(page, out var e) ? e.Stars : 0;

        /// <summary>Files a judged photo: best shot per page, and ticks off any wanted shots it gets.</summary>
        public JournalUpdate Record(PhotoResult result, string photo)
        {
            var update = new JournalUpdate();
            Photos[photo] = new KeyValuePair<int, string>(result.Stars, result.Caption);
            if (result.Stars <= 0) return update;
            foreach (var page in result.Pages)
            {
                if (!Best.TryGetValue(page, out var old)) update.NewPages.Add(page);
                else if (result.Points <= old.Points) continue;
                else update.Better.Add(page);
                Best[page] = new JournalEntry { Page = page, Photo = photo, Stars = result.Stars, Points = result.Points };
            }
            if (result.Stars >= WantedStars)
            {
                for (int k = Wanted.Count - 1; k >= 0; k--)
                {
                    if (!result.Pages.Contains(Wanted[k])) continue;
                    update.WantedDone.Add(Wanted[k]);
                    Wanted.RemoveAt(k);
                    WantedFinished++;
                }
            }
            FillWanted();
            return update;
        }

        /// <summary>
        /// Tops the wanted list up to <see cref="WantedCount"/>, preferring pages without a good photo
        /// yet. The order steps through the list in a fixed stride, so it feels mixed but never random.
        /// </summary>
        public void FillWanted()
        {
            var pages = WantablePages();
            int n = pages.Count;
            for (int pass = 0; pass < 2 && Wanted.Count < WantedCount; pass++)
            {
                for (int k = 0; k < n && Wanted.Count < WantedCount; k++)
                {
                    string page = pages[(WantedFinished * 3 + k * 7) % n];
                    if (Wanted.Contains(page)) continue;
                    if (pass == 0 && StarsOn(page) >= WantedStars) continue;
                    Wanted.Add(page);
                }
            }
        }

        // ------------------------------------------------------------------ the file

        public string ToText()
        {
            var sb = new StringBuilder("photo-journal 1\n");
            sb.Append("finished|").Append(WantedFinished).Append('\n');
            foreach (var w in Wanted) sb.Append("wanted|").Append(w).Append('\n');
            foreach (var e in Best.Values)
                sb.Append("best|").Append(e.Page).Append('|').Append(e.Stars).Append('|')
                  .Append(e.Points.ToString("0.###", CultureInfo.InvariantCulture)).Append('|').Append(e.Photo).Append('\n');
            foreach (var p in Photos)
                sb.Append("photo|").Append(p.Key).Append('|').Append(p.Value.Key).Append('|').Append(Clean(p.Value.Value)).Append('\n');
            return sb.ToString();
        }

        /// <summary>Reads a journal written by <see cref="ToText"/>. Broken lines are skipped, never fatal.</summary>
        public static PhotoJournal FromText(string text)
        {
            var j = new PhotoJournal();
            if (!string.IsNullOrEmpty(text))
            {
                foreach (var raw in text.Split('\n'))
                {
                    var f = raw.TrimEnd('\r').Split('|');
                    try
                    {
                        switch (f[0])
                        {
                            case "finished": j.WantedFinished = int.Parse(f[1], CultureInfo.InvariantCulture); break;
                            case "wanted": if (!j.Wanted.Contains(f[1]) && j.Wanted.Count < WantedCount) j.Wanted.Add(f[1]); break;
                            case "best":
                                j.Best[f[1]] = new JournalEntry
                                {
                                    Page = f[1], Stars = int.Parse(f[2], CultureInfo.InvariantCulture),
                                    Points = float.Parse(f[3], CultureInfo.InvariantCulture), Photo = f[4],
                                };
                                break;
                            case "photo": j.Photos[f[1]] = new KeyValuePair<int, string>(int.Parse(f[2], CultureInfo.InvariantCulture), f.Length > 3 ? f[3] : ""); break;
                        }
                    }
                    catch (Exception) { /* a damaged line: skip it */ }
                }
            }
            j.FillWanted();
            return j;
        }

        /// <summary>Forgets photos whose files are gone (deleted from the album folder).</summary>
        public void Forget(Predicate<string> stillThere)
        {
            var gone = new List<string>();
            foreach (var p in Photos.Keys) if (!stillThere(p)) gone.Add(p);
            foreach (var p in gone) Photos.Remove(p);
            gone.Clear();
            foreach (var e in Best.Values) if (!stillThere(e.Photo)) gone.Add(e.Page);
            foreach (var p in gone) Best.Remove(p);
        }

        private static string Clean(string s) => (s ?? "").Replace('|', ' ').Replace('\n', ' ').Replace('\r', ' ');
    }
}
