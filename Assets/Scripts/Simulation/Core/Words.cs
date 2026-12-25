using System;
using System.IO;

namespace FrogTerrarium.Simulation
{
    /// <summary>Small helpers that keep the sentences in the menus reading like plain English.</summary>
    public static class Words
    {
        /// <summary>
        /// A name as it reads in the middle of a sentence: "red-eyed tree frog", but still
        /// "White's tree frog", because that one is named after a person.
        /// </summary>
        public static string InText(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            int space = name.IndexOf(' ');
            string first = space < 0 ? name : name.Substring(0, space);
            return first.EndsWith("'s", StringComparison.Ordinal) ? name : name.ToLowerInvariant();
        }

        /// <summary>The words with "a" or "an" in front: "a heater", "an elevator".</summary>
        public static string A(string words)
        {
            if (string.IsNullOrEmpty(words)) return "";
            return ("aeiou".IndexOf(char.ToLowerInvariant(words[0])) >= 0 ? "an " : "a ") + words;
        }

        /// <summary>
        /// Why something to do with a file went wrong, for the player to read. The system's own messages
        /// are full of paths and jargon; ours (see <see cref="SaveFormatException"/>) are already plain.
        /// </summary>
        public static string Why(Exception e)
        {
            if (e is SaveFormatException) return e.Message;
            if (e is FileNotFoundException || e is DirectoryNotFoundException) return "the file isn't there any more.";
            if (e is UnauthorizedAccessException) return "the computer won't let the game use that file or folder.";
            if (e is IOException) return "the file could not be read or written. The disk may be full, or another program may be using it.";
            return "something unexpected happened.";
        }
    }
}
