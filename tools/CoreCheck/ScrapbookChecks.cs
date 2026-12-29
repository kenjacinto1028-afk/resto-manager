using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Step 1.4: scrapbook and photo mode (spec docs/specs/1.4-scrapbook-photo.md section 7).</summary>
    internal static partial class Program
    {
        private static void CheckScrapbook()
        {
            CheckStoryText();
            CheckStoryUnlocks();
            CheckStoryAchievements();
            CheckClippings();
            CheckPhotoUnlock();
            CheckPhotoRecords();
            CheckScrapbookSaves();
            CheckReviewFixes();
            CheckScrapbookBot();
        }

        private static void RaiseHearts(Simulation sim, string id, int hearts)
        {
            Regular r = sim.State.Regulars.Get(id);
            r.Met = true;
            r.Hearts = hearts;
            sim.StoryHearts(r);
        }

        // ------------------------------------------------------------------ text

        private static void CheckStoryText()
        {
            bool five = StoryCatalog.All.Length == RegularBook.NewGame().CornerCount;   // step 4.5b: the corner five have the 5-part stories
            bool filled = true;
            for (int i = 0; i < StoryCatalog.All.Length; i++)
            {
                StoryDef d = StoryCatalog.All[i];
                if (RegularCatalog.ById(d.RegularId) == null || d.Parts.Length != Balance.Scrapbook.StoryParts || string.IsNullOrEmpty(d.KeepsakeId) || string.IsNullOrEmpty(d.KeepsakeName)) filled = false;
                for (int k = 0; k < d.Parts.Length; k++) if (string.IsNullOrWhiteSpace(d.Parts[k])) filled = false;
            }
            Check("Every regular has a story with 5 non-empty parts and a keepsake", five && filled, "");
            Check("Scrapbook numbers: 5 parts, 200 clippings, 50 shown photos, 500 kept photos, photo mode from day 3",
                Balance.Scrapbook.StoryParts == 5 && Balance.Scrapbook.MaxClips == 200 && Balance.Scrapbook.ShownPhotos == 50 && Balance.Scrapbook.MaxPhotos == 500 && Balance.Scrapbook.PhotoUnlockDay == 3, "");
            Check("Mrs. Okafor's part 3 and Nina's part 5 are the final text",
                StoryCatalog.ForRegular("okafor").Parts[2] == "My husband Tunde ran a newsstand on this very corner. I brought him lunch every day. Now you feed me. It's only fair."
                && StoryCatalog.ForRegular("nina").Parts[4] == "The ward chipped in for this. A little lantern, so the night shift can always find you.", "");
        }

        // ------------------------------------------------------------------ unlocking

        private static void CheckStoryUnlocks()
        {
            Simulation sim = FreshSim(9400);
            List<string> notes = new List<string>();
            sim.Events.Notice += delegate (string t) { notes.Add(t); };
            Check("A new game: no story parts, no keepsakes", sim.StoryLevel("okafor") == 0 && sim.StoryPart("okafor", 1) == null && !sim.HasKeepsake("okafor") && sim.StoriesFinished == 0, "");

            for (int h = 1; h <= 5; h++)
            {
                RaiseHearts(sim, "okafor", h);
                Check("Hearts " + h + ": part " + h + " is unlocked, part " + (h + 1) + " is not",
                    sim.StoryLevel("okafor") == h && sim.StoryPart("okafor", h) == StoryCatalog.ForRegular("okafor").Parts[h - 1] && sim.StoryPart("okafor", h + 1) == null, "");
            }
            Check("Each part told the player: \"Mrs. Okafor told you something. See Guests, Scrapbook.\" (5 times)",
                notes.FindAll(n => n == "Mrs. Okafor told you something. See Guests, Scrapbook.").Count == 5, notes.Count.ToString());
            Check("Part 5 gives the keepsake (sign) and says where it goes", sim.HasKeepsake("okafor") && notes.Contains("Tunde's newsstand sign now hangs above the window."), "");
            Check("The day report lists the new parts, e.g. \"New story: Mrs. Okafor, part 3\"",
                sim.Stats.NewStories.Count == 5 && sim.Stats.NewStories[2] == "New story: Mrs. Okafor, part 3", sim.Stats.NewStories.Count.ToString());

            // hearts drop: the parts stay, and climbing back unlocks nothing new until above the old level
            Regular r = sim.State.Regulars.Get("okafor");
            r.Hearts = 1;
            sim.StoryHearts(r);
            Check("Hearts drop to 1: all 5 parts and the keepsake stay", sim.StoryLevel("okafor") == 5 && sim.HasKeepsake("okafor") && sim.StoryPart("okafor", 5) != null, "");
            int before = notes.Count;
            r.Hearts = 2; sim.StoryHearts(r);
            Check("...and hearts climbing back up unlock nothing again", notes.Count == before && sim.StoryLevel("okafor") == 5, "");

            // a later regular, dropping in the middle
            Simulation s2 = FreshSim(9401);
            for (int h = 1; h <= 3; h++) RaiseHearts(s2, "dev", h);
            s2.State.Regulars.Get("dev").Hearts = 1;
            s2.StoryHearts(s2.State.Regulars.Get("dev"));
            RaiseHearts(s2, "dev", 2);
            RaiseHearts(s2, "dev", 3);
            Check("Dev at 3 hearts, down to 1, back to 3: still level 3, one notice per new part", s2.StoryLevel("dev") == 3 && s2.Stats.NewStories.Count == 3, s2.Stats.NewStories.Count.ToString());
            RaiseHearts(s2, "dev", 4);
            Check("...then 4 hearts unlocks part 4", s2.StoryLevel("dev") == 4 && s2.StoryPart("dev", 4) != null && !s2.HasKeepsake("dev"), "");
        }

        private static void CheckStoryAchievements()
        {
            AchievementDef keeper = ProgressCatalog.Achievement("storykeeper");
            AchievementDef family = ProgressCatalog.Achievement("family");
            Check("Achievements: Story keeper and Part of the family exist with the final story lines",
                keeper != null && family != null && keeper.Story == "has heard a regular's whole story" && family.Story == "is now part of the neighbourhood family" && keeper.Available && family.Available, "");
            Simulation sim = FreshSim(9410);
            RaiseHearts(sim, "dev", 4);
            Check("4 hearts is not enough for Story keeper", !keeper.Check(sim) && !family.Check(sim), "");
            RaiseHearts(sim, "dev", 5);
            Check("Hearing one whole story earns Story keeper (not the family one)", keeper.Check(sim) && !family.Check(sim), "");
            RaiseHearts(sim, "okafor", 5); RaiseHearts(sim, "pip", 5); RaiseHearts(sim, "sal", 5);
            Check("Four stories: still no family", !family.Check(sim) && sim.StoriesFinished == 4, "");
            RaiseHearts(sim, "nina", 5);
            Check("All five stories earn Part of the family", family.Check(sim) && sim.StoriesFinished == 5, "");
            sim.State.Progress.Check(sim);
            Check("The achievements are earned through the normal check", sim.State.Progress.AchievementsToday.Contains("storykeeper") && sim.State.Progress.AchievementsToday.Contains("family"), "");
        }

        // ------------------------------------------------------------------ clippings

        private static Clipping ClipOf(Simulation sim, string section)
        {
            for (int i = 0; i < sim.Scrapbook.Clips.Count; i++) if (sim.Scrapbook.Clips[i].Section == section) return sim.Scrapbook.Clips[i];
            return null;
        }

        private static void CheckClippings()
        {
            // day 1: grand opening and the critic's corner are clipped, the forecast is not
            Simulation sim = FreshSim(9420);
            RunDay(sim, null);
            List<Clipping> clips = sim.Scrapbook.Clips;
            bool onlyListed = true;
            for (int i = 0; i < clips.Count; i++) if (clips[i].Section != "Grand opening" && clips[i].Section != "Critic's corner" && clips[i].Section != "Milestones" && clips[i].Section != "Around town" && clips[i].Section != "Year in review" && clips[i].Section != "Holiday") onlyListed = false;
            Check("Day 1 night: the Grand opening and Critic's corner stories are clipped (day 1)",
                ClipOf(sim, "Grand opening") != null && ClipOf(sim, "Grand opening").Day == 1 && ClipOf(sim, "Critic's corner") != null && onlyListed, string.Join(",", clips.ConvertAll(c => c.Section).ToArray()));
            Check("Tomorrow's forecast, the rival, seasons are not clipped", ClipOf(sim, "Tomorrow") == null && ClipOf(sim, "Across the street") == null && ClipOf(sim, "Seasons") == null, "");
            Clipping g = ClipOf(sim, "Grand opening");
            NewsStory paperGrand = sim.LastReport.News.Find(n => n.Section == "Grand opening");
            Check("A clipping copies the paper's headline and text", g.Headline == paperGrand.Headline && g.Text == paperGrand.Text, "");

            // milestones and a new supplier
            Simulation m = FreshSim(9421);
            m.State.Day = 2;
            m.State.Progress.Check(m);
            RunDay(m, null);
            DayReport rep = m.LastReport;
            int newsClips = 0;
            for (int i = 0; i < rep.News.Count; i++) if (rep.News[i].Section == "Milestones" || rep.News[i].Section == "Around town") newsClips++;
            int saved = 0;
            for (int i = 0; i < m.Scrapbook.Clips.Count; i++) if (m.Scrapbook.Clips[i].Section == "Milestones" || m.Scrapbook.Clips[i].Section == "Around town") saved++;
            Check("Milestones and Around town stories are all clipped", newsClips == saved, newsClips + " vs " + saved);

            Simulation ch = FreshSim(9422);
            ch.State.Day = 5;
            ch.State.ChaptersCompleted = 0;
            ch.State.Progress.ChaptersToday.Add("Street stand");
            ch.State.ChaptersCompleted = 1;
            RunDay(ch, null);
            Check("A chapter finished tonight gives a Milestones clipping and a new supplier an Around town clipping",
                ClipOf(ch, "Milestones") != null && (ch.LastReport.News.Find(n => n.Section == "Around town") == null || ClipOf(ch, "Around town") != null), "");

            // holiday: Spring street fair on day 9
            Simulation hol = SimOnDay(9423, 8);
            RunDay(hol, null);
            Check("A normal evening has no holiday clipping", ClipOf(hol, "Holiday") == null, "");
            hol.StartNextDay();
            RunDay(hol, null);
            Clipping hc = ClipOf(hol, "Holiday");
            Check("Evening of the Spring street fair: a clipping \"Spring street fair at the corner: N guests served\"",
                hc != null && hc.Day == 9 && hc.Headline == "Spring street fair at the corner: " + hol.LastReport.Served + (hol.LastReport.Served == 1 ? " guest" : " guests") + " served", hc == null ? "none" : hc.Headline);

            // year in review
            Simulation ye = SimOnDay(9424, 56);
            RunDay(ye, null);
            Check("New Year's Eve (day 56): the Year in review is clipped", ClipOf(ye, "Year in review") != null, "");

            // cap
            Simulation cap = FreshSim(9425);
            for (int i = 0; i < 210; i++) cap.Scrapbook.Clips.Add(new Clipping { Day = i + 1, Section = "Milestones", Headline = "h" + i, Text = "t" });
            RunDay(cap, null);
            int fresh = cap.LastReport.News.FindAll(n => n.Section == "Grand opening" || n.Section == "Critic's corner" || n.Section == "Milestones" || n.Section == "Around town").Count;
            Check("Only the latest 200 clippings are kept (oldest dropped, tonight's last)",
                cap.Scrapbook.Clips.Count == 200 && cap.Scrapbook.Clips[0].Headline == "h" + (210 + fresh - 200) && cap.Scrapbook.Clips[199].Day == 1, cap.Scrapbook.Clips.Count + " first " + cap.Scrapbook.Clips[0].Headline);
        }

        private static void CheckReviewFixes()
        {
            // 1: every heart gain opens the next story part (greet, moments, gifts and ratings all use GainHeart)
            Simulation sim = FreshSim(9460);
            Regular r = sim.State.Regulars.Get("pip");
            r.Met = true;
            for (int h = 1; h <= 6; h++) sim.GainHeart(r);
            Check("GainHeart: each heart opens the next part, stops at 5 hearts / 5 parts", r.Hearts == 5 && sim.StoryLevel("pip") == 5 && sim.HasKeepsake("pip") && sim.Stats.NewStories.Count == 5, sim.Stats.NewStories.Count.ToString());

            // 5: a new photo is never the one dropped; pinned ones survive while anything else is left
            Simulation a = FreshSim(9461);
            for (int i = 0; i < 500; i++) a.AddPhoto("a" + i + ".png", "none");
            for (int i = 0; i < 500; i++) a.PinPhoto(a.Scrapbook.Photos[i], "sal");
            PhotoRecord fresh = a.AddPhoto("new.png", "none");
            Check("500 pinned photos and a new one: the new one stays, the oldest pinned goes", a.Scrapbook.Photos.Count == 500 && a.Scrapbook.Photos.Contains(fresh) && a.Scrapbook.Photos[0].File == "a1.png", a.Scrapbook.Photos[0].File);
            Simulation b = FreshSim(9462);
            for (int i = 0; i < 500; i++) b.AddPhoto("b" + i + ".png", "none");
            b.PinPhoto(b.Scrapbook.Photos[0], "dev");
            PhotoRecord keep = b.AddPhoto("newb.png", "none");
            Check("Old pinned photo and an unpinned one: the unpinned goes, the new one stays", b.Scrapbook.Photos.Contains(keep) && b.Scrapbook.Photos[0].File == "b0.png" && !b.Scrapbook.Photos.Exists(x => x.File == "b1.png"), "");
            // load: 505 records, the oldest pinned, must keep that pin
            System.Text.StringBuilder ph = new System.Text.StringBuilder();
            for (int i = 0; i < 505; i++) ph.Append(i == 0 ? "" : ",").Append("{\"file\":\"l").Append(i).Append(".png\"").Append(i == 0 ? ",\"pinnedTo\":\"nina\"" : "").Append("}");
            SaveService svc = new SaveService(new MemorySaveStore());
            Simulation l = Simulation.FromSave(svc.FromJson("{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"scrapbook\":{\"photos\":[" + ph + "]}}}").State);
            Check("Load with 505 records: capped at 500, the pinned oldest one is kept", l.Scrapbook.Photos.Count == 500 && l.Scrapbook.Photos[0].File == "l0.png" && l.Scrapbook.Photos[0].PinnedTo == "nina", l.Scrapbook.Photos.Count.ToString());
        }

        // ------------------------------------------------------------------ photos

        private static void CheckPhotoUnlock()
        {
            Simulation a = FreshSim(9430);
            Check("Day 1 with the tutorial running: photo mode is locked", a.State.Tutorial.On && a.Day == 1 && !a.PhotoModeUnlocked, "");
            a.State.Day = 2;
            Check("Day 2, tutorial still on: locked", !a.PhotoModeUnlocked, "");
            a.State.Day = 3;
            Check("From day 3: unlocked", a.PhotoModeUnlocked, "");
            Simulation b = FreshSim(9431);
            b.State.Tutorial.End(b);
            Check("Tutorial ended (skipped): unlocked on day 1", !b.State.Tutorial.On && b.PhotoModeUnlocked, "");
            Simulation c = FreshSim(9432);
            while (c.State.Tutorial.On) c.State.Tutorial.Advance(c, true);
            Check("Tutorial finished: unlocked on day 1", c.PhotoModeUnlocked, "");
            Simulation old = Simulation.FromSave(new SaveService(new MemorySaveStore()).FromJson("{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":6}}").State);
            Check("An old save past day 1: unlocked", old.PhotoModeUnlocked, "");
        }

        private static void CheckPhotoRecords()
        {
            Simulation sim = FreshSim(9440);
            sim.Clock.Minute = 13 * 60 + 5;
            PhotoRecord p = sim.AddPhoto("photo_day1_1305_0.png", "warm");
            Check("Add a photo: record has file, day, minute, filter and no pin", p != null && p.File == "photo_day1_1305_0.png" && p.Day == 1 && p.Minute == 785 && p.Filter == "warm" && p.PinnedTo == null && sim.Scrapbook.Photos.Count == 1, "");
            Check("An unknown filter becomes none, an empty file name is refused", sim.AddPhoto("x.png", "sparkle").Filter == "none" && sim.AddPhoto("", "none") == null, "");

            Check("Pin to a regular (one regular per photo), unknown regular refused", sim.PinPhoto(p, "pip") && p.PinnedTo == "pip" && !sim.PinPhoto(p, "nobody") && p.PinnedTo == "pip", "");
            Check("Pinning again moves the photo to the new regular", sim.PinPhoto(p, "sal") && sim.PinnedPhotos("sal").Count == 1 && sim.PinnedPhotos("pip").Count == 0, "");
            Check("Unpin", sim.UnpinPhoto(p) && p.PinnedTo == null && !sim.UnpinPhoto(p), "");
            Check("Delete removes the record", sim.DeletePhoto(p) && sim.Scrapbook.Photos.Count == 1 && !sim.DeletePhoto(p), "");

            // list: latest 50 + every pinned
            Simulation big = FreshSim(9441);
            for (int i = 0; i < 80; i++) big.AddPhoto("p" + i + ".png", "none");
            Check("80 photos: the page shows the latest 50, newest first", big.ShownPhotos().Count == 50 && big.ShownPhotos()[0].File == "p79.png" && big.ShownPhotos()[49].File == "p30.png", big.ShownPhotos().Count.ToString());
            big.PinPhoto(big.Scrapbook.Photos[3], "nina");
            big.PinPhoto(big.Scrapbook.Photos[10], "nina");
            List<PhotoRecord> shown = big.ShownPhotos();
            Check("...plus every pinned one (52 now), pinned old ones after the recent ones", shown.Count == 52 && shown[50].File == "p10.png" && shown[51].File == "p3.png", shown.Count.ToString());

            // cap 500
            Simulation cap = FreshSim(9442);
            for (int i = 0; i < 510; i++) cap.AddPhoto("c" + i + ".png", "none");
            Check("Records are capped at 500 (oldest dropped)", cap.Scrapbook.Photos.Count == 500 && cap.Scrapbook.Photos[0].File == "c10.png", cap.Scrapbook.Photos.Count.ToString());
            Simulation cap2 = FreshSim(9443);
            for (int i = 0; i < 500; i++) cap2.AddPhoto("d" + i + ".png", "none");
            cap2.PinPhoto(cap2.Scrapbook.Photos[0], "pip");
            cap2.AddPhoto("d500.png", "none");
            Check("Over the cap, older unpinned photos drop first: the pinned oldest stays", cap2.Scrapbook.Photos.Count == 500 && cap2.Scrapbook.Photos[0].File == "d0.png" && cap2.Scrapbook.Photos[1].File == "d2.png" && cap2.ShownPhotos().Count == 51, cap2.ShownPhotos().Count.ToString());
        }

        // ------------------------------------------------------------------ saves

        private static void CheckScrapbookSaves()
        {
            Func<string> fixedTime = delegate { return "2026-12-07T10:00:00Z"; };
            Simulation sim = FreshSim(9450);
            RunDay(sim, null);   // a save is a morning snapshot
            RaiseHearts(sim, "okafor", 3);
            RaiseHearts(sim, "nina", 5);
            sim.AddPhoto("a.png", "film");
            PhotoRecord pinned = sim.AddPhoto("b.png", "polaroid");
            sim.PinPhoto(pinned, "dev");
            sim.StartNextDay();
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, fixedTime);
            svc.Save("slot1", sim);
            string json1 = mem.Read("slot1");
            Simulation loaded = svc.Load("slot1");
            SaveService svc2 = new SaveService(new MemorySaveStore(), fixedTime);
            svc2.Save("slot1", loaded);
            string json2 = ((MemorySaveStore)GetStore(svc2)).Read("slot1");
            Check("Scrapbook save: save -> load -> save gives identical JSON, with a scrapbook block", json1 == json2 && json1.Contains("\"scrapbook\""), "");
            Check("Load keeps story levels, clippings, photos and the pin",
                loaded.StoryLevel("okafor") == 3 && loaded.StoryLevel("nina") == 5 && loaded.HasKeepsake("nina") && loaded.Scrapbook.Clips.Count == sim.Scrapbook.Clips.Count && loaded.Scrapbook.Clips.Count > 0
                && loaded.Scrapbook.Photos.Count == 2 && loaded.Scrapbook.Photos[1].PinnedTo == "dev" && loaded.Scrapbook.Photos[0].Filter == "film", "");

            Simulation fresh = FreshSim(9451);
            SaveService svc3 = new SaveService(new MemorySaveStore(), fixedTime);
            svc3.Save("slot1", fresh);
            Check("An empty scrapbook writes no block (no version bump)", !((MemorySaveStore)GetStore(svc3)).Read("slot1").Contains("\"scrapbook\""), "");

            // old save: levels from hearts for met regulars
            string old = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":9,\"regulars\":{\"people\":[{\"id\":\"okafor\",\"hearts\":4,\"met\":true},{\"id\":\"dev\",\"hearts\":2,\"met\":true},{\"id\":\"pip\",\"hearts\":0,\"met\":true},{\"id\":\"sal\",\"hearts\":3,\"met\":false}]}}}";
            Simulation o = Simulation.FromSave(svc.FromJson(old).State);
            Check("Old save: storyLevel = hearts for each met regular (4, 2, 0), unmet gets nothing, no clippings or photos",
                o.StoryLevel("okafor") == 4 && o.StoryLevel("dev") == 2 && o.StoryLevel("pip") == 0 && o.StoryLevel("sal") == 0 && o.Scrapbook.Clips.Count == 0 && o.Scrapbook.Photos.Count == 0, "");

            // silly values
            System.Text.StringBuilder photos = new System.Text.StringBuilder();
            for (int i = 0; i < 520; i++) photos.Append(i == 0 ? "" : ",").Append("{\"file\":\"s").Append(i).Append(".png\",\"day\":-4,\"minute\":99999,\"filter\":\"sparkle\",\"pinnedTo\":\"ghost\"}");
            System.Text.StringBuilder clips = new System.Text.StringBuilder();
            for (int i = 0; i < 230; i++) clips.Append(i == 0 ? "" : ",").Append("{\"day\":").Append(i + 1).Append(",\"section\":\"Milestones\",\"headline\":\"h").Append(i).Append("\",\"text\":\"t\"}");
            string silly = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"scrapbook\":{\"stories\":{\"okafor\":99,\"dev\":-3,\"ghost\":4},\"clips\":[" + clips + ",{\"day\":1,\"headline\":\"\"}],\"photos\":[" + photos + ",{\"file\":\"\"},{\"file\":\"ok.png\",\"filter\":\"bw\",\"pinnedTo\":\"pip\"}]}}}";
            Simulation s = Simulation.FromSave(svc.FromJson(silly).State);
            Check("Silly scrapbook: level 99 -> 5, -3 -> 0, unknown regular dropped", s.StoryLevel("okafor") == 5 && s.StoryLevel("dev") == 0 && s.StoryLevel("ghost") == 0 && s.Scrapbook.StoryLevel.ContainsKey("ghost") == false, "");
            Check("...clippings capped at 200 (newest kept) and empty ones dropped", s.Scrapbook.Clips.Count == 200 && s.Scrapbook.Clips[199].Headline == "h229", s.Scrapbook.Clips.Count.ToString());
            PhotoRecord last = s.Scrapbook.Photos[s.Scrapbook.Photos.Count - 1];
            PhotoRecord first = s.Scrapbook.Photos[0];
            Check("...photos capped at 500, bad filter -> none, unknown pin cleared, day/minute clamped, empty file dropped",
                s.Scrapbook.Photos.Count == 500 && last.File == "ok.png" && last.Filter == "bw" && last.PinnedTo == "pip" && first.Filter == "none" && first.PinnedTo == null && first.Day == 1 && first.Minute == 24 * 60 - 1, s.Scrapbook.Photos.Count.ToString());
        }

        // ------------------------------------------------------------------ bot

        private static void CheckScrapbookBot()
        {
            int bestClips = 0, bestParts = 0, days = 0; bool fine = true;
            for (uint seed = 1; seed <= 3; seed++)
            {
                Simulation sim = Simulation.NewGame(seed * 7919);
                BotState bot = new BotState();
                sim.State.Staff.People.Add(new Employee { Id = "h1", Name = "Theo", Quirk = "", Wage = 3, Cook = 3, Service = 3, Charm = 3 });
                for (int h = 9; h < 17; h++) sim.SetShift(Stations.Counter, h, "h1");
                for (int d = 1; d <= 60; d++)
                {
                    RunBotDay(sim, bot);
                    days++;
                    if (sim.IsGameOver) break;
                    if (sim.Scrapbook.Clips.Count > Balance.Scrapbook.MaxClips) fine = false;
                }
                int parts = 0;
                for (int i = 0; i < StoryCatalog.All.Length; i++) parts += sim.StoryLevel(StoryCatalog.All[i].RegularId);
                bestClips = Math.Max(bestClips, sim.Scrapbook.Clips.Count);
                bestParts = Math.Max(bestParts, parts);
            }
            Console.WriteLine("Scrapbook bot: " + days + " days, up to " + bestClips + " clippings, up to " + bestParts + " story parts");
            Check("60-day bot ends with clippings and at least one story part unlocked", bestClips > 0 && bestParts >= 1 && fine, bestClips + " clips, " + bestParts + " parts");
        }
    }
}
