using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One regular's story (5 parts, part N unlocks at N hearts) and the keepsake they give at part 5 (step 1.4).</summary>
    public sealed class StoryDef
    {
        public string RegularId;
        public string[] Parts;
        public string KeepsakeId;       // "sign", "mug", "painting", "spatula", "lantern"
        public string KeepsakeName;     // "Tunde's newsstand sign"
        public string KeepsakeSpot;     // where it goes at the stand
    }

    /// <summary>The five stories. The text is final (spec 1.4 section 1).</summary>
    public static class StoryCatalog
    {
        public static readonly StoryDef[] All =
        {
            new StoryDef
            {
                RegularId = "okafor", KeepsakeId = "sign", KeepsakeName = "Tunde's newsstand sign", KeepsakeSpot = "hangs above the window",
                Parts = new[]
                {
                    "I read the paper here every morning. Old habit. Biscuit waits for the crust, don't you, Biscuit?",
                    "I taught at the school on Elm Street for thirty-four years. Half this street learned their times tables from me. Your rival across the road included, I'm afraid.",
                    "My husband Tunde ran a newsstand on this very corner. I brought him lunch every day. Now you feed me. It's only fair.",
                    "When the newsstand closed, this corner went dark for years. I'm glad there's a light on here again.",
                    "I've kept Tunde's old sign in the garage all this time. It belongs on this corner. Will you hang it for me?"
                }
            },
            new StoryDef
            {
                RegularId = "dev", KeepsakeId = "mug", KeepsakeName = "Dev's lucky mug", KeepsakeSpot = "sits on the counter",
                Parts = new[]
                {
                    "Twenty-minute lunch. Your stand is exactly six minutes from my desk. I've timed it.",
                    "I work in accounting. I've run the numbers: you're the best value in a two-block radius.",
                    "Honestly? I don't love my job. Standing in this line is the only part of the day that feels like mine.",
                    "I've been planning my own business at night. Spreadsheets, mostly. Watching you makes it look possible.",
                    "I handed in my notice. I'm starting my own bookkeeping firm. Here, my old office mug. For luck. Yours now."
                }
            },
            new StoryDef
            {
                RegularId = "pip", KeepsakeId = "painting", KeepsakeName = "Pip's painting of the stand", KeepsakeSpot = "stands on an easel beside the stand",
                Parts = new[]
                {
                    "I sketch the people in your line. Don't worry, I make everyone look heroic.",
                    "My parents want me to study law. I'm studying painting. We don't talk much these days.",
                    "I have a show at the student gallery. Nobody's buying. Fries are my one luxury.",
                    "A gallery owner bought one of my sketches! It's of your stand at sunset. I should have asked. Sorry!",
                    "I painted you a proper one. It should be somewhere people can see it. Right here, maybe?"
                }
            },
            new StoryDef
            {
                RegularId = "sal", KeepsakeId = "spatula", KeepsakeName = "Sal's old spatula", KeepsakeSpot = "hangs on a hook by the grill",
                Parts = new[]
                {
                    "Sal's Diner. Right where the laundromat is now. Thirty years. Best patty melt in the city.",
                    "Your sausages are fine. Fine isn't great. The butcher on 4th, ask for Gino. Tell him Sal sent you.",
                    "I closed up when my Maria got sick. Never regretted it for a second. I miss the noise, though.",
                    "Watched you work the grill in that rush. You've got the hands for it. Took me ten years.",
                    "Here. My spatula. Thirty years of patty melts. Don't you dare frame it. Use it."
                }
            },
            new StoryDef
            {
                RegularId = "nina", KeepsakeId = "lantern", KeepsakeName = "Nina's lantern", KeepsakeSpot = "glows on the counter after dark",
                Parts = new[]
                {
                    "Twelve-hour shifts at St. Anne's. You're my last hot meal before the vending machine.",
                    "Some nights on the ward are hard. A warm hot dog and a 'see you tomorrow' helps more than you'd think.",
                    "I'm studying to become a nurse practitioner. Flashcards in one hand, soda in the other.",
                    "I passed my exams! And the first person I wanted to tell was... well, you were open.",
                    "The ward chipped in for this. A little lantern, so the night shift can always find you."
                }
            }
        };

        public static StoryDef ForRegular(string regularId)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].RegularId == regularId) return All[i];
            return null;
        }
    }

    /// <summary>A newspaper cutting saved in the Moments page.</summary>
    public sealed class Clipping
    {
        public int Day;
        public string Section;
        public string Headline;
        public string Text;
    }

    /// <summary>One photo the player took. The PNG itself lives on the Unity side; the game only keeps this record.</summary>
    public sealed class PhotoRecord
    {
        public string File;        // file name inside the game's Photos folder
        public int Day;
        public int Minute;         // minute of the day when it was taken
        public string Filter;      // one of ScrapbookState.Filters
        public string PinnedTo;    // regular id, or null
        public bool Pet;           // step 8.8: the pet was in the room
    }

    /// <summary>Story levels, clippings and photo records (step 1.4). Saved in the optional "scrapbook" block.</summary>
    public sealed class ScrapbookState
    {
        /// <summary>The photo filters, by id (the Unity side draws and applies them).</summary>
        public static readonly string[] Filters = { "none", "warm", "film", "bw", "polaroid" };

        /// <summary>Highest hearts ever reached, per regular (0-5). Part N is unlocked when this is N or more.</summary>
        public readonly Dictionary<string, int> StoryLevel = new Dictionary<string, int>();
        /// <summary>Oldest first.</summary>
        public readonly List<Clipping> Clips = new List<Clipping>();
        /// <summary>Oldest first.</summary>
        public readonly List<PhotoRecord> Photos = new List<PhotoRecord>();

        public bool IsDefault
        {
            get
            {
                foreach (KeyValuePair<string, int> kv in StoryLevel) if (kv.Value > 0) return false;
                return Clips.Count == 0 && Photos.Count == 0;
            }
        }

        public int Level(string regularId) { int n; return StoryLevel.TryGetValue(regularId, out n) ? n : 0; }

        /// <summary>Keep at most MaxPhotos records: drop the oldest unpinned one first, never <paramref name="keep"/>; only if nothing else is left, the oldest pinned.</summary>
        internal static void TrimPhotos(List<PhotoRecord> list, PhotoRecord keep)
        {
            while (list.Count > Balance.Scrapbook.MaxPhotos)
            {
                int drop = -1;
                for (int i = 0; i < list.Count && drop < 0; i++) if (list[i].PinnedTo == null && list[i] != keep) drop = i;
                for (int i = 0; i < list.Count && drop < 0; i++) if (list[i] != keep) drop = i;
                list.RemoveAt(drop < 0 ? 0 : drop);
            }
        }

        public static bool IsFilter(string id) { return Array.IndexOf(Filters, id) >= 0; }

        internal void Save(SaveState s)
        {
            if (IsDefault) { s.Scrapbook = null; return; }
            ScrapbookSave b = new ScrapbookSave();
            foreach (KeyValuePair<string, int> kv in StoryLevel) if (kv.Value > 0) b.Stories[kv.Key] = kv.Value;
            for (int i = 0; i < Clips.Count; i++) b.Clips.Add(new ClipSave { Day = Clips[i].Day, Section = Clips[i].Section, Headline = Clips[i].Headline, Text = Clips[i].Text });
            for (int i = 0; i < Photos.Count; i++)
            {
                PhotoRecord p = Photos[i];
                b.Photos.Add(new PhotoSave { File = p.File, Day = p.Day, Minute = p.Minute, Filter = p.Filter, PinnedTo = p.PinnedTo, Pet = p.Pet });
            }
            s.Scrapbook = b;
        }

        /// <summary>No block (an old save): everyone met keeps the story parts their hearts already earned.</summary>
        internal void Load(SaveState s, RegularBook regulars)
        {
            StoryLevel.Clear();
            Clips.Clear();
            Photos.Clear();
            if (s.Scrapbook == null)
            {
                for (int i = 0; i < regulars.All.Count; i++)
                {
                    Regular r = regulars.All[i];
                    if (r.Met && r.Hearts > 0) StoryLevel[r.Def.Id] = Math.Min(Balance.Scrapbook.StoryParts, r.Hearts);
                }
                return;
            }
            ScrapbookSave b = s.Scrapbook;
            if (b.Stories != null)
                foreach (KeyValuePair<string, int> kv in b.Stories)
                {
                    if (RegularCatalog.ById(kv.Key) == null) continue;   // unknown regular: dropped
                    StoryLevel[kv.Key] = Math.Max(0, Math.Min(Balance.Scrapbook.StoryParts, kv.Value));
                }
            if (b.Clips != null)
                for (int i = 0; i < b.Clips.Count; i++)
                {
                    ClipSave c = b.Clips[i];
                    if (c == null || string.IsNullOrEmpty(c.Headline)) continue;
                    Clips.Add(new Clipping { Day = Math.Max(1, c.Day), Section = c.Section ?? "", Headline = c.Headline, Text = c.Text ?? "" });
                }
            while (Clips.Count > Balance.Scrapbook.MaxClips) Clips.RemoveAt(0);
            if (b.Photos != null)
                for (int i = 0; i < b.Photos.Count; i++)
                {
                    PhotoSave p = b.Photos[i];
                    if (p == null || string.IsNullOrEmpty(p.File)) continue;
                    Photos.Add(new PhotoRecord
                    {
                        File = p.File, Day = Math.Max(1, p.Day), Minute = Math.Max(0, Math.Min(24 * 60 - 1, p.Minute)),
                        Filter = IsFilter(p.Filter) ? p.Filter : "none",
                        PinnedTo = !string.IsNullOrEmpty(p.PinnedTo) && RegularCatalog.ById(p.PinnedTo) != null ? p.PinnedTo : null,
                        Pet = p.Pet
                    });
                }
            TrimPhotos(Photos, null);
        }
    }
}
