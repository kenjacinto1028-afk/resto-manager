using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Scrapbook and photo mode (step 1.4, spec docs/specs/1.4-scrapbook-photo.md): the regulars' stories and keepsakes,
    /// newspaper clippings and the photo records. Taking and filtering the picture is Unity's job; Core keeps the records.
    /// </summary>
    public sealed partial class Simulation
    {
        public ScrapbookState Scrapbook { get { return State.Scrapbook; } }

        // ---------- stories ----------

        /// <summary>How many story parts of this regular are unlocked (0-5).</summary>
        public int StoryLevel(string regularId) { return State.Scrapbook.Level(regularId); }

        /// <summary>The text of a part (1-5) if it is unlocked, else null.</summary>
        public string StoryPart(string regularId, int part)
        {
            StoryDef d = StoryCatalog.ForRegular(regularId);
            if (d == null || part < 1 || part > d.Parts.Length || StoryLevel(regularId) < part) return null;
            return d.Parts[part - 1];
        }

        /// <summary>The keepsake of this regular is at the stand (part 5 heard).</summary>
        public bool HasKeepsake(string regularId) { return StoryCatalog.ForRegular(regularId) != null && StoryLevel(regularId) >= Balance.Scrapbook.StoryParts; }

        /// <summary>Step 4.5b: how many of a street regular's 3 story lines are unlocked (0 for the corner five).</summary>
        public int StreetStoryLines(string regularId)
        {
            RegularDef d = RegularCatalog.ById(regularId);
            return d == null || d.Story == null ? 0 : LinesAt(StoryLevel(regularId));
        }

        private static int LinesAt(int hearts)
        {
            int n = 0;
            for (int i = 0; i < Balance.Regulars.StreetStoryHearts.Length; i++) if (hearts >= Balance.Regulars.StreetStoryHearts[i]) n++;
            return n;
        }

        public int StoriesFinished
        {
            get { int n = 0; for (int i = 0; i < StoryCatalog.All.Length; i++) if (HasKeepsake(StoryCatalog.All[i].RegularId)) n++; return n; }
        }

        /// <summary>The one way a regular gains a heart (max 5): opens the next story part. Every heart gain must go through here.</summary>
        internal void GainHeart(Regular r)
        {
            if (r.Hearts >= Balance.Regulars.MaxHearts) return;
            r.Hearts++;
            StoryHearts(r);
        }

        /// <summary>Called when a regular's hearts went up: unlocks the next part once (never again after hearts drop and rise).</summary>
        internal void StoryHearts(Regular reg)
        {
            int level = State.Scrapbook.Level(reg.Def.Id);
            int hearts = Math.Min(Balance.Scrapbook.StoryParts, reg.Hearts);
            if (hearts <= level) return;
            State.Scrapbook.StoryLevel[reg.Def.Id] = hearts;
            if (reg.Def.Street != null)   // step 4.5b: three lines, no keepsake
            {
                if (LinesAt(hearts) == LinesAt(level)) return;
                Stats.NewStories.Add("New story: " + reg.Name + ", part " + LinesAt(hearts));
                Events.RaiseNotice(reg.Name + " told you something new. See Guests, Scrapbook.");
                return;
            }
            Stats.NewStories.Add("New story: " + reg.Name + ", part " + hearts);
            Events.RaiseNotice(reg.Name + " told you something. See Guests, Scrapbook.");
            if (hearts >= Balance.Scrapbook.StoryParts)
            {
                StoryDef d = StoryCatalog.ForRegular(reg.Def.Id);
                if (d != null) Events.RaiseNotice(d.KeepsakeName + " now " + d.KeepsakeSpot + ".");
            }
        }

        // ---------- clippings ----------

        private static bool IsClipSection(string section)
        {
            return section == "Grand opening" || section == "Critic's corner" || section == "Milestones" || section == "Around town" || section == "Year in review" || section == "Cook-off";
        }

        /// <summary>Midnight: keep the listed stories of tonight's paper, plus a holiday clipping.</summary>
        private void ClipPaper(DayReport r)
        {
            List<Clipping> clips = State.Scrapbook.Clips;
            for (int i = 0; i < r.News.Count; i++)
            {
                NewsStory n = r.News[i];
                if (!IsClipSection(n.Section)) continue;
                clips.Add(new Clipping { Day = r.Day, Section = n.Section, Headline = n.Headline, Text = n.Text });
            }
            EventDef h = Holiday;
            if (h != null)
            {
                clips.Add(new Clipping
                {
                    Day = r.Day, Section = "Holiday",
                    Headline = h.HolidayName + " at the corner: " + r.Served + (r.Served == 1 ? " guest" : " guests") + " served",
                    Text = h.Text
                });
            }
            if (Stats.FirstMastered != null)   // step 11.2
            {
                clips.Add(new Clipping
                {
                    Day = r.Day, Section = "Milestones", Headline = "First Mastered dish: " + Stats.FirstMastered,
                    Text = "After " + Balance.Mastery.Sold[MasteryState.MaxLevel].ToString("#,##0", System.Globalization.CultureInfo.InvariantCulture) + " plates, the kitchen has mastered it."
                });
            }
            while (clips.Count > Balance.Scrapbook.MaxClips) clips.RemoveAt(0);
        }

        // ---------- photos ----------

        /// <summary>Photo mode is open once the tutorial is finished or skipped, or from day 3.</summary>
        public bool PhotoModeUnlocked { get { return !State.Tutorial.On || DaysPlayed >= Balance.Scrapbook.PhotoUnlockDay; } }

        /// <summary>Record a photo the Unity side just saved. An unknown filter becomes "none".</summary>
        public PhotoRecord AddPhoto(string file, string filter)
        {
            if (string.IsNullOrEmpty(file)) return null;
            List<PhotoRecord> list = State.Scrapbook.Photos;
            PhotoRecord p = new PhotoRecord { File = file, Day = State.Day, Minute = (int)Math.Floor(State.Clock.Minute) % (24 * 60), Filter = ScrapbookState.IsFilter(filter) ? filter : "none", Pet = PetHere };
            list.Add(p);
            ScrapbookState.TrimPhotos(list, p);
            return p;
        }

        /// <summary>Pin a photo to one regular's page (replaces an earlier pin).</summary>
        public bool PinPhoto(PhotoRecord p, string regularId)
        {
            if (p == null || RegularCatalog.ById(regularId) == null || !State.Scrapbook.Photos.Contains(p)) return false;
            p.PinnedTo = regularId;
            return true;
        }

        public bool UnpinPhoto(PhotoRecord p)
        {
            if (p == null || p.PinnedTo == null) return false;
            p.PinnedTo = null;
            return true;
        }

        /// <summary>Remove the record (the Unity side deletes the file in the game's own folder).</summary>
        public bool DeletePhoto(PhotoRecord p) { return p != null && State.Scrapbook.Photos.Remove(p); }

        /// <summary>The Photos page, newest first: the latest 50 plus every pinned photo.</summary>
        public List<PhotoRecord> ShownPhotos()
        {
            List<PhotoRecord> list = State.Scrapbook.Photos;
            List<PhotoRecord> shown = new List<PhotoRecord>();
            int recent = 0;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (recent < Balance.Scrapbook.ShownPhotos) { shown.Add(list[i]); recent++; }
                else if (list[i].PinnedTo != null) shown.Add(list[i]);
            }
            return shown;
        }

        /// <summary>A regular's pinned photos, newest first.</summary>
        public List<PhotoRecord> PinnedPhotos(string regularId)
        {
            List<PhotoRecord> list = State.Scrapbook.Photos;
            List<PhotoRecord> shown = new List<PhotoRecord>();
            for (int i = list.Count - 1; i >= 0; i--) if (list[i].PinnedTo == regularId) shown.Add(list[i]);
            return shown;
        }
    }
}
