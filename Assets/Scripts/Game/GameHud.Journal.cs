using System.IO;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// The album's Photo journal page: the wanted shots at the top, then one page per species, mutation,
    /// moment and landmark set (and what awakened frogs get up to) with the best photo of it so far (an empty frame until you catch it).
    /// </summary>
    public sealed partial class GameHud
    {
        private const float JournalThumbW = 196f, JournalThumbH = 110f;

        private void DrawJournal(World world)
        {
            EnsureBookStyles();
            var j = Journal;
            int filled = 0;
            var pages = PhotoJournal.AllPages();
            // The Awakening chapter only turns up once there is something to put in it, so as not to spoil it.
            bool awakening = world.Awakening.On || pages.Exists(p => p.StartsWith("awakening:", System.StringComparison.Ordinal) && j.Best.ContainsKey(p));
            if (!awakening) pages.RemoveAll(p => p.StartsWith("awakening:", System.StringComparison.Ordinal));
            foreach (var p in pages) if (j.Best.ContainsKey(p)) filled++;

            GUILayout.BeginHorizontal();
            GUILayout.Label("Wanted shots", _labelStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label(filled + " of " + pages.Count + " pages filled.   Wanted shots finished: " + j.WantedFinished, _smallStyle);
            GUILayout.EndHorizontal();
            GUILayout.Label("Get one of these with at least " + PhotoJournal.WantedStars + " stars"
                + (world.Economy.Enabled ? " for " + Economy.Format(PhotoJournal.WantedReward) + " each." : "."), _smallStyle);
            GUILayout.BeginHorizontal();
            foreach (var w in j.Wanted)
            {
                GUILayout.BeginVertical(_bookCard, GUILayout.Width(272f), GUILayout.MinHeight(58f));
                GUILayout.Label(PhotoJudge.PageName(w), _bookTitle);
                GUILayout.Label(PageHint(w), _bookSmall);
                GUILayout.EndVertical();
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);

            DrawJournalSection(j, "Species", "species:");
            DrawJournalSection(j, "Mutations", "mutation:");
            DrawJournalSection(j, "Moments", "moment:");
            DrawJournalSection(j, "Landmark postcards", "landmark:");
            if (awakening) DrawJournalSection(j, "Awakening", "awakening:");
        }

        private void DrawJournalSection(PhotoJournal j, string title, string prefix)
        {
            GUILayout.Label(title, _labelStyle);
            const int perRow = 4;
            int col = 0;
            GUILayout.BeginHorizontal();
            foreach (var page in PhotoJournal.AllPages())
            {
                if (!page.StartsWith(prefix, System.StringComparison.Ordinal)) continue;
                if (col == perRow) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); col = 0; }
                col++;
                j.Best.TryGetValue(page, out var entry);
                GUILayout.BeginVertical(GUILayout.Width(JournalThumbW + 8f));
                var rect = GUILayoutUtility.GetRect(JournalThumbW, JournalThumbH, GUILayout.Width(JournalThumbW), GUILayout.Height(JournalThumbH));
                Texture2D tex = entry != null ? Thumb(Path.Combine(AlbumFolder, entry.Photo)) : null;
                if (tex != null)
                {
                    GUI.DrawTexture(rect, tex, ScaleMode.ScaleAndCrop);
                    DrawStarRow(new Rect(rect.x + 6f, rect.yMax - 22f, 16f, 16f), entry.Stars);
                }
                else
                {
                    // An empty frame with a question mark, and how to fill it on hover.
                    var oldBg = GUI.backgroundColor;
                    GUI.backgroundColor = new Color(0.9f, 0.88f, 0.82f);
                    GUI.Box(rect, new GUIContent("?", "How to get it\n" + PageHint(page)), _bookCard);
                    GUI.backgroundColor = oldBg;
                }
                GUILayout.Label(PhotoJudge.PageName(page), _smallStyle, GUILayout.Width(JournalThumbW));
                GUILayout.EndVertical();
                GUILayout.Space(6f);
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);
        }

        private static string PageHint(string page)
        {
            int colon = page.IndexOf(':');
            string kind = colon > 0 ? page.Substring(0, colon) : "";
            string what = colon > 0 ? page.Substring(colon + 1) : page;
            if (kind == "moment" && System.Enum.TryParse(what, out ShotMoment m)) return PhotoJudge.MomentHint(m);
            if (kind == "mutation") return "A frog that shows " + PhotoJudge.PageName(page).ToLowerInvariant() + ".";
            if (kind == "landmark" && int.TryParse(what, out int set) && set >= 0 && set < ThemeSets.Count)
                return "A frog on or beside a landmark from the " + ThemeSets.All[set].Name + " set.";
            if (kind == "awakening" && int.TryParse(what, out int shot)) return AwakeShots.Hint((AwakeShot)shot);
            return "A good, close shot of a " + PhotoJudge.PageName(page).ToLowerInvariant() + ".";
        }
    }
}
