using System.Collections.Generic;
using System.IO;
using FrogTerrarium.Simulation;
using UnityEngine;

namespace FrogTerrarium.Game
{
    /// <summary>
    /// Snap mode and the photo journal. The photo key opens a camera viewfinder (the menus step aside,
    /// the camera still turns, moves and zooms); click or press the key again to take the picture. Every
    /// photo is graded by <see cref="PhotoJudge"/> from what was in the frame at that moment (which frogs,
    /// how big and central, what they were doing) and filed in the <see cref="PhotoJournal"/>: the best
    /// shot for each species, mutation and moment, plus a few wanted shots that pay a little in money mode.
    /// </summary>
    public sealed partial class GameHud
    {
        /// <summary>Whether the camera viewfinder is up.</summary>
        public bool SnapMode { get; private set; }

        private PhotoJournal _journal;
        private readonly List<PhotoSubject> _subjects = new List<PhotoSubject>();
        private PhotoResult _snapPreview;
        private float _snapPreviewAt = -1f, _flashAt = -10f;
        private GUIStyle _snapCaption;
        private int _snapStylesVersion = -1;

        /// <summary>How often the viewfinder re-judges the shot while you frame it.</summary>
        private const float PreviewEvery = 0.2f;

        public static string JournalPath => Path.Combine(AlbumFolder, "journal.txt");

        /// <summary>The photo journal (read from the album folder the first time it's needed).</summary>
        public PhotoJournal Journal
        {
            get
            {
                if (_journal != null) return _journal;
                string text = "";
                try { if (File.Exists(JournalPath)) text = File.ReadAllText(JournalPath); }
                catch (System.Exception e) { Debug.LogWarning("Could not read the photo journal: " + e.Message); }
                _journal = PhotoJournal.FromText(text);
                // Photos deleted from the folder by hand drop out of the journal.
                _journal.Forget(name => File.Exists(Path.Combine(AlbumFolder, name)));
                return _journal;
            }
        }

        private void SaveJournal()
        {
            try
            {
                Directory.CreateDirectory(AlbumFolder);
                File.WriteAllText(JournalPath, Journal.ToText());
            }
            catch (System.Exception e) { Debug.LogWarning("Could not save the photo journal: " + e.Message); }
        }

        public void OpenSnapMode(bool open)
        {
            SnapMode = open;
            _snapPreview = null;
            _snapPreviewAt = -1f;
            if (open)
            {
                ShowGameMenu = false;
                if (ShowAlbum) OpenAlbum(false);
            }
        }

        /// <summary>What the judge would make of the view right now (for tests and the viewfinder).</summary>
        public PhotoResult JudgeView() => runner != null && runner.Sim != null ? PhotoJudge.Judge(FindSubjects(runner.Sim.World)) : new PhotoResult();

        /// <summary>Every frog and tadpole the camera can see, and what each is up to.</summary>
        private List<PhotoSubject> FindSubjects(World world)
        {
            _subjects.Clear();
            var cam = Camera.main;
            if (cam == null) return _subjects;
            var a = world.Agents;
            var frogs = runner != null ? runner.Frogs : null;
            bool night = world.Night > 0.5f;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog || a.Stage[i] == LifeStage.Egg) continue;
                var sp = SpeciesCatalog.FrogOf(a, i);
                float size = sp.AdultSize * sp.SizeFraction(a.Growth[i]) * a.Genes[i].Size;
                var pos = RenderClock.PositionOf(a, i);
                var vp = cam.WorldToViewportPoint(pos);
                if (vp.z <= cam.nearClipPlane) continue;
                var top = cam.WorldToViewportPoint(pos + cam.transform.up * size * 0.7f);
                var s = new PhotoSubject
                {
                    Id = a.Id[i],
                    Species = a.Species[i],
                    Mutations = a.Genes[i].Visible,
                    Hybrid = a.Genes[i].IsHybrid,
                    Stage = a.Stage[i],
                    X = vp.x, Y = vp.y,
                    Size = Mathf.Abs(top.y - vp.y) * 1.6f,
                    ByLight = night && world.Parts.LightNear(a.PosX[i], a.PosZ[i], 0f) != null,
                };
                s.Doing = MomentOf(world, a, i, size, frogs, s.ByLight);
                s.Landmark = (byte)(ThemeSets.SetAt(world, a.PosX[i], a.PosZ[i], a.RidePart[i]) + 1);
                s.Awake = AwakeShots.Of(world, i);
                _subjects.Add(s);
            }
            return _subjects;
        }

        private static ShotMoment MomentOf(World world, AgentStore a, int i, float size, FrogRenderer frogs, bool byLight)
        {
            if (a.Stage[i] == LifeStage.Tadpole) return ShotMoment.Tadpoles;
            var goal = a.Goal[i];
            if (goal == Goal.Sleep) return ShotMoment.Sleeping;
            if (a.RidePart[i] != 0 && !WallWalks.IsWalking(world, i)) return ShotMoment.Playing;
            if (frogs != null && frogs.IsAirborne(a.Id[i])) return ShotMoment.Leaping;
            if (goal == Goal.Defend) return ShotMoment.Chase;
            if (goal == Goal.Eat && a.TargetId[i] > 0) return ShotMoment.Eating;
            if (MovementSystem.WaterDepth(world, a.PosX[i], a.PosZ[i]) > size * 0.3f) return ShotMoment.Swimming;
            if (goal == Goal.Play) return ShotMoment.Playing;
            if (byLight) return ShotMoment.NightLights;
            return ShotMoment.Portrait;
        }

        /// <summary>The viewfinder: corner marks, a centre mark, and a live guess at the stars.</summary>
        private void DrawSnapMode(World world, float w, float h)
        {
            if (_snapStylesVersion != HudSkin.Version || _snapCaption == null)
            {
                _snapStylesVersion = HudSkin.Version;
                _snapCaption = new GUIStyle(_labelStyle) { alignment = TextAnchor.MiddleCenter, font = HudSkin.BoldFont, fontSize = 16, wordWrap = true };
                _snapCaption.normal.textColor = Color.white;
            }
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0) { TakePhoto(); e.Use(); }
            else if (GUIUtility.keyboardControl == 0 && GameSettings.IsKeyEvent(e, GameAction.Photo)) { TakePhoto(); e.Use(); }

            float now = Time.unscaledTime;
            if (e.type == EventType.Layout && now - _snapPreviewAt > PreviewEvery)
            {
                _snapPreviewAt = now;
                _snapPreview = PhotoJudge.Judge(FindSubjects(world));
            }
            if (e.type != EventType.Repaint) return;

            // Soft dark edges, like looking through a camera.
            var old = GUI.color;
            float m = Mathf.Min(w, h) * 0.06f;
            var frame = new Rect(m, m, w - 2f * m, h - 2f * m);
            GUI.color = new Color(0f, 0f, 0f, 0.28f);
            GUI.DrawTexture(new Rect(0f, 0f, w, frame.y), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, frame.yMax, w, h - frame.yMax), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, frame.y, frame.x, frame.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(frame.xMax, frame.y, w - frame.xMax, frame.height), Texture2D.whiteTexture);

            // Corner marks and the centre cross.
            GUI.color = new Color(1f, 1f, 1f, 0.9f);
            float L = Mathf.Min(w, h) * 0.07f, t = 3f;
            foreach (var c in new[] { new Vector2(frame.x, frame.y), new Vector2(frame.xMax, frame.y), new Vector2(frame.x, frame.yMax), new Vector2(frame.xMax, frame.yMax) })
            {
                float sx = c.x < w * 0.5f ? 1f : -1f, sy = c.y < h * 0.5f ? 1f : -1f;
                GUI.DrawTexture(new Rect(sx > 0 ? c.x : c.x - L, sy > 0 ? c.y : c.y - t, L, t), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(sx > 0 ? c.x : c.x - t, sy > 0 ? c.y : c.y - L, t, L), Texture2D.whiteTexture);
            }
            float cx = w * 0.5f, cy = h * 0.5f, r = 14f;
            GUI.DrawTexture(new Rect(cx - r, cy - 1f, r * 2f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 1f, cy - r, 2f, r * 2f), Texture2D.whiteTexture);

            // A box round the star of the shot.
            if (_snapPreview != null && _snapPreview.Main >= 0 && _snapPreview.Main < _subjects.Count)
            {
                var s = _subjects[_snapPreview.Main];
                float bh = Mathf.Max(28f, s.Size * h * 1.3f), bw = bh * 1.2f;
                float bx = s.X * w - bw * 0.5f, by = (1f - s.Y) * h - bh * 0.6f;
                GUI.color = new Color(1f, 0.9f, 0.5f, 0.9f);
                GUI.DrawTexture(new Rect(bx, by, bw, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(bx, by + bh, bw, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(bx, by, 2f, bh), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(bx + bw, by, 2f, bh + 2f), Texture2D.whiteTexture);
            }

            // Bottom: the stars it would get, what's in the shot, and how to snap or leave.
            GUI.color = old;
            int stars = _snapPreview != null ? _snapPreview.Stars : 0;
            string caption = _snapPreview == null || _snapPreview.Main < 0 ? "No frog in the shot yet. Get closer!" : _snapPreview.Caption;
            float captionH = Mathf.Max(26f, _snapCaption.CalcHeight(new GUIContent(caption), 600f)); // a long one takes two lines
            float starSize = 30f, sy0 = frame.yMax - 70f - captionH;
            for (int k = 0; k < 3; k++)
            {
                GUI.color = k < stars ? old : new Color(old.r, old.g, old.b, 0.3f);
                GUI.DrawTexture(new Rect(cx - 1.5f * starSize - 6f + k * (starSize + 6f), sy0, starSize, starSize), Icon(UiIcon.Star));
            }
            GUI.color = old;
            DrawShadowed(new Rect(cx - 300f, sy0 + 34f, 600f, captionH), caption, _snapCaption);
            DrawShadowed(new Rect(cx - 300f, sy0 + 34f + captionH, 600f, 22f),
                "Click or press " + GameSettings.KeyFor(GameAction.Photo) + " to snap.   Right mouse turns the camera.   Esc to put the camera away.", _smallStyle, true);

            // The white flash after a photo.
            float since = now - _flashAt;
            if (since < 0.3f)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.75f * (1f - since / 0.3f));
                GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
                GUI.color = old;
            }
        }

        /// <summary>White writing with a dark shadow, readable over any part of the tank.</summary>
        private static void DrawShadowed(Rect r, string text, GUIStyle style, bool small = false)
        {
            var s = new GUIStyle(style) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            var c = s.normal.textColor;
            s.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, s);
            s.normal.textColor = small ? new Color(1f, 1f, 1f, 0.85f) : c;
            GUI.Label(r, text, s);
        }

        /// <summary>Grades the photo just taken and files it in the journal. Returns the note to show.</summary>
        private string FileInJournal(World world, PhotoResult result, string photoName)
        {
            var update = Journal.Record(result, photoName);
            SaveJournal();
            string stars = result.Stars == 0 ? "No frog in that one" : result.Stars + (result.Stars == 1 ? " star" : " stars");
            string text = stars + (result.Main >= 0 ? ": " + result.Caption + "." : ".");
            if (update.NewPages.Count > 0)
                text += " New journal page" + (update.NewPages.Count == 1 ? "" : "s") + ": " + JoinNames(update.NewPages) + "!";
            else if (update.Better.Count > 0)
                text += " Best shot yet of " + JoinNames(update.Better) + ".";
            if (update.WantedDone.Count > 0)
            {
                text += " Wanted shot done: " + JoinNames(update.WantedDone) + "!";
                if (world.Economy.Enabled)
                {
                    double pay = PhotoJournal.WantedReward * update.WantedDone.Count;
                    world.Economy.Earn(pay);
                    text += " +" + Economy.Format(pay);
                }
            }
            if (result.Main >= 0 && result.Main < _subjects.Count) world.Goals.NotePhoto(world, _subjects[result.Main].Doing, result.Stars, _subjects[result.Main].Awake);
            if (update.NewPages.Count > 0 || update.WantedDone.Count > 0 || result.Stars == 3) UiAudio.Play(UiSound.Done);
            return text;
        }

        private static string JoinNames(List<string> pages)
        {
            var names = new List<string>();
            foreach (var p in pages) names.Add(PhotoJudge.PageName(p));
            return string.Join(", ", names);
        }
    }
}
