using System.Collections;
using System.Collections.Generic;
using System.IO;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Photo mode and the frog album (Phase 6, part 3). A photo hides the menus for one frame and
    /// saves the screen as a picture in the album folder. The Album window shows the photos, the
    /// collection (species, mutations, hybrids and new species found in this tank), the star frogs
    /// and the hall of fame.
    /// </summary>
    public sealed partial class GameHud
    {
        /// <summary>Whether the Album window is showing.</summary>
        public bool ShowAlbum;
        private int _albumTab;
        /// <summary>Which page of the album is open (0 photos, 1 collection, 2 star frogs).</summary>
        public int AlbumTab { get => _albumTab; set => _albumTab = value; }
        private Vector2 _albumScroll;
        private string _albumMessage = "";
        private List<string> _photos;
        private readonly Dictionary<string, Texture2D> _thumbs = new Dictionary<string, Texture2D>();
        private bool _hideForPhoto;

        /// <summary>The photos number this many at most on the Photos page (newest first).</summary>
        private const int MaxThumbs = 24;

        public static string AlbumFolder => Path.Combine(Application.persistentDataPath, "album");

        /// <summary>Photos taken since the game started (for tests). Not saved.</summary>
        public int PhotosTaken { get; private set; }

        public void OpenAlbum(bool open)
        {
            ShowAlbum = open;
            if (!open) { FreeThumbs(); return; }
            if (ShowFiles) OpenFiles(false);
            if (ShowSettings) OpenSettings(false);
            if (ShowNewGame) OpenNewGame(false);
            if (ShowMastery) OpenMastery(false);
            _photos = null;
            _albumMessage = "";
        }

        /// <summary>Takes a photo of the tank without the menus.</summary>
        public void TakePhoto()
        {
            if (!_hideForPhoto) StartCoroutine(PhotoRoutine());
        }

        private IEnumerator PhotoRoutine()
        {
            _hideForPhoto = true;
            yield return null; // one frame drawn without the menus
            yield return new WaitForEndOfFrame();
            string message;
            try
            {
                var shot = ScreenCapture.CaptureScreenshotAsTexture();
                byte[] png = shot.EncodeToPNG();
                Destroy(shot);
                Directory.CreateDirectory(AlbumFolder);
                string path = Path.Combine(AlbumFolder, "frog-photo-" + System.DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".png");
                File.WriteAllBytes(path, png);
                PhotosTaken++;
                _photos = null;
                message = "Photo saved to the album.";
            }
            catch (System.Exception e)
            {
                message = "Could not take the photo: " + e.Message;
                Debug.LogWarning(message);
            }
            _hideForPhoto = false;
            if (tools != null) tools.LastAction = message;
            _albumMessage = message;
        }

        private void FreeThumbs()
        {
            foreach (var t in _thumbs.Values) if (t != null) Destroy(t);
            _thumbs.Clear();
        }

        private Texture2D Thumb(string path)
        {
            if (_thumbs.TryGetValue(path, out var t)) return t;
            t = null;
            try
            {
                var tex = new Texture2D(2, 2);
                if (tex.LoadImage(File.ReadAllBytes(path))) t = tex;
                else Destroy(tex);
            }
            catch (System.Exception) { t = null; }
            _thumbs[path] = t;
            return t;
        }

        private void DrawAlbum(World world, float w, float h)
        {
            const float pw = 900f;
            float ph = Mathf.Min(680f, h - 120f);
            var r = Panel(new Rect((w - pw) * 0.5f, Mathf.Max(BelowTopBar, (h - ph) * 0.5f - 30f), pw, ph));
            AnchorRect("panel:album", r);
            GUILayout.BeginArea(new Rect(r.x + 12f, r.y + 10f, r.width - 24f, r.height - 20f));
            GUILayout.BeginHorizontal();
            GUILayout.Label("Frog album", _headerStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Take a photo (" + GameSettings.KeyFor(GameAction.Photo) + ")", GUILayout.Width(170f)))
            {
                OpenAlbum(false);
                TakePhoto();
            }
            if (HudSkin.CloseButton()) OpenAlbum(false);
            GUILayout.EndHorizontal();
            if (!ShowAlbum) { GUILayout.EndArea(); return; }
            _albumTab = GUILayout.Toolbar(_albumTab, new[] { "Photos", "Collection", "Star frogs" });
            GUILayout.Space(4f);
            _albumScroll = GUILayout.BeginScrollView(_albumScroll);
            if (_albumTab == 0) DrawPhotos();
            else if (_albumTab == 1) DrawCollection(world);
            else DrawStars(world);
            GUILayout.EndScrollView();
            if (_albumMessage.Length > 0) GUILayout.Label(_albumMessage, _smallStyle);
            GUILayout.EndArea();
        }

        private void DrawPhotos()
        {
            if (_photos == null)
            {
                _photos = new List<string>();
                if (Directory.Exists(AlbumFolder)) _photos.AddRange(Directory.GetFiles(AlbumFolder, "*.png"));
                _photos.Sort((a, b) => string.CompareOrdinal(b, a)); // newest first (names carry the time)
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label(_photos.Count == 0 ? "No photos yet. Frame a nice moment and press " + GameSettings.KeyFor(GameAction.Photo) + " (the menus hide for the picture)."
                                              : _photos.Count + " photos. They are ordinary pictures you can share.", _smallStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Open folder", GUILayout.Width(100f)))
            {
                Directory.CreateDirectory(AlbumFolder);
                SharedFiles.OpenFolder(AlbumFolder);
            }
            GUILayout.EndHorizontal();
            const int perRow = 4;
            const float tw = 200f, th = 112f;
            int shown = Mathf.Min(_photos.Count, MaxThumbs);
            for (int k = 0; k < shown; k += perRow)
            {
                GUILayout.BeginHorizontal();
                for (int j = k; j < Mathf.Min(k + perRow, shown); j++)
                {
                    var tex = Thumb(_photos[j]);
                    var rect = GUILayoutUtility.GetRect(tw, th, GUILayout.Width(tw), GUILayout.Height(th));
                    if (tex != null) GUI.DrawTexture(rect, tex, ScaleMode.ScaleAndCrop);
                    else GUI.Label(rect, "(can't open)", _smallStyle);
                    GUILayout.Space(8f);
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(6f);
            }
        }

        /// <summary>A small face with its name under it, for the collection pages.</summary>
        private void CollectionFace(Texture2D face, string name)
        {
            GUILayout.BeginVertical(GUILayout.Width(84f));
            GUILayout.Label(face, GUIStyle.none, GUILayout.Width(72f), GUILayout.Height(72f));
            GUILayout.Label(name, _smallStyle, GUILayout.Width(84f));
            GUILayout.EndVertical();
        }

        private void DrawCollection(World world)
        {
            var m = world.Moments;
            EnsureBookStyles();
            int seen = 0, muts = 0;
            for (int s = 0; s < SpeciesCatalog.Frogs.Length; s++) if ((m.SpeciesSeen & (1u << s)) != 0) seen++;
            GUILayout.Label("Species grown in this tank: " + seen + " of " + SpeciesCatalog.Frogs.Length, _labelStyle);
            GUILayout.BeginHorizontal();
            for (int s = 0; s < SpeciesCatalog.Frogs.Length; s++)
            {
                bool got = (m.SpeciesSeen & (1u << s)) != 0;
                CollectionFace(got ? SpeciesFace((byte)s, 0, 0f, 0) : UnknownFace(), got ? SpeciesCatalog.Frogs[s].ShortName : "???");
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);

            for (int k = 0; k < Mutations.Count; k++) if ((world.DiscoveredMutations & (1 << k)) != 0) muts++;
            GUILayout.Label("Mutations found: " + muts + " of " + Mutations.Count, _labelStyle);
            GUILayout.BeginHorizontal();
            for (int k = 0; k < Mutations.Count; k++)
            {
                bool got = (world.DiscoveredMutations & (1 << k)) != 0;
                CollectionFace(got ? SpeciesFace(0, 0, 0f, (ushort)(1 << k)) : UnknownFace(), got ? Mutations.All[k].Name : "???");
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);

            int hybrids = TankBuild.Bits(world.DiscoveredHybrids);
            GUILayout.Label("Hybrids found: " + hybrids + ".   New species registered: " + world.Registered.Count + ".", _labelStyle);
            foreach (var reg in world.Registered) GUILayout.Label("• " + reg.Name, _smallStyle);
            GUILayout.Space(6f);
            GUILayout.Label("Requests finished: " + world.Requests.Completed + ".   Tank build: " + world.Build.Badge + ".", _smallStyle);
            var story = world.Story;
            if (story != null && story.Marks[Story.MarkFair] != 0)
                GUILayout.Label(story.Marks[Story.MarkFair] == 1 ? "Gold trophy, regional Frog Fair" : "Silver trophy, regional Frog Fair", _labelStyle);
            if (world.Chaos) GUILayout.Label("Chaos mode is on.", _smallStyle);
        }

        private void DrawStars(World world)
        {
            var m = world.Moments;
            var stars = m.Stars(world);
            GUILayout.Label("Frogs that do notable things (rides, shows, families, new mutations, fights, escapes) become stars. "
                + "Pick a favourite and visitors come to see it.", _smallStyle);
            if (stars.Count == 0) GUILayout.Label("No stars yet.", _labelStyle);
            foreach (var r in stars)
            {
                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical(GUILayout.Width(620f));
                GUILayout.Label((m.Favourite == r.Id ? "♥ " : "★ ") + MomentBoard.StarName(r), _labelStyle);
                GUILayout.Label("This frog " + r.Log + ".", _smallStyle);
                GUILayout.EndVertical();
                if (GUILayout.Button("Find", GUILayout.Width(56f)))
                {
                    int i = world.Agents.IndexOf(r.Id);
                    if (i >= 0 && Orbit != null)
                    {
                        tools.SelectedAgentId = r.Id;
                        Orbit.Focus(RenderClock.PositionOf(world.Agents, i));
                        Orbit.following = true;
                        OpenAlbum(false);
                    }
                }
                bool fav = m.Favourite == r.Id;
                if (GUILayout.Button(fav ? "Unfavourite" : "Favourite", GUILayout.Width(96f))) m.SetFavourite(world, fav ? 0 : r.Id, out _);
                GUILayout.EndHorizontal();
                if (!ShowAlbum) return;
            }
            if (m.HallOfFame.Count > 0)
            {
                GUILayout.Space(8f);
                GUILayout.Label("Hall of fame", _labelStyle);
                for (int k = m.HallOfFame.Count - 1; k >= 0; k--) GUILayout.Label("• " + m.HallOfFame[k], _smallStyle);
            }
        }
    }
}
