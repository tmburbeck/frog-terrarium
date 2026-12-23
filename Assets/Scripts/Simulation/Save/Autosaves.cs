using System;
using System.IO;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The automatic saves: ordinary save files that sit beside the quick save and never touch it.
    /// The first is the tank being played, written over again and again. When a different tank takes
    /// its place, the earlier files each move down one, so the last few tanks can still be opened.
    /// </summary>
    public sealed class Autosaves
    {
        /// <summary>How many files are kept: the current tank and the ones before it.</summary>
        public const int Kept = 3;
        private readonly string _folder;

        public Autosaves(string folder) { _folder = folder; }

        /// <summary>The file for the current tank (0) or an earlier one (1, 2).</summary>
        public string PathOf(int k) => Path.Combine(_folder, k == 0 ? "autosave.ftsv" : "autosave-" + (k + 1) + ".ftsv");

        /// <summary>
        /// Saves the current tank. With <paramref name="newTank"/> the earlier files move down first, and
        /// the oldest goes. The new file is fully written before anything else is touched, so a full disk
        /// or a crash never costs an earlier save.
        /// </summary>
        public void Write(byte[] save, bool newTank)
        {
            Directory.CreateDirectory(_folder);
            string path = PathOf(0), tmp = path + ".tmp";
            File.WriteAllBytes(tmp, save);
            if (newTank && File.Exists(path))
            {
                for (int k = Kept - 1; k > 0; k--)
                {
                    if (!File.Exists(PathOf(k - 1))) continue;
                    if (File.Exists(PathOf(k))) File.Delete(PathOf(k));
                    File.Move(PathOf(k - 1), PathOf(k));
                }
            }
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }

        /// <summary>The most recent save among the automatic ones and <paramref name="quickSave"/>, or null if there is none.</summary>
        public string Newest(string quickSave)
        {
            string best = File.Exists(quickSave) ? quickSave : null;
            for (int k = 0; k < Kept; k++)
            {
                string p = PathOf(k);
                if (File.Exists(p) && (best == null || File.GetLastWriteTimeUtc(p) > File.GetLastWriteTimeUtc(best))) best = p;
            }
            return best;
        }
    }
}
