using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Scrapbook window (step 1.4): Regulars (their pages and stories), Moments (newspaper clippings) and Photos.
    public static partial class GameWindows
    {
        public const string Scrapbook = "scrapbook";

        private static string _sbRegular = "okafor";   // the page that is open
        private static bool _sbOldestFirst;            // Moments sort order
        private static string _sbPhoto;                // file name of the photo in the big view, or null
        private static bool _sbConfirmDelete;

        private static void RegisterScrapbook(WindowManager wm)
        {
            WindowDef sb = new WindowDef { Id = Scrapbook, Title = "Scrapbook", Icon = "book", Wide = true, Help = "Scrapbook: your regulars' stories, newspaper clippings and the photos you took." };
            sb.Subtitle = () => "Stories " + TotalStoryParts() + " of " + StoryPartCount() + ", " + Sim.Scrapbook.Clips.Count + " clippings, " + Sim.Scrapbook.Photos.Count + " photos";
            sb.Tab("regulars", "Regulars", BuildScrapbookRegulars, SigScrapbookRegulars);
            sb.Tab("moments", "Moments", BuildScrapbookMoments, SigScrapbookMoments);
            sb.Tab("photos", "Photos", BuildScrapbookPhotos, SigScrapbookPhotos);
            sb.Tab("franchises", "Franchises", BuildScrapbookFranchises, SigScrapbookFranchises).Available = () => Sim.State.Franchise.List.Count > 0;   // step 5.5
            wm.Register(sb);
        }

        private static int TotalStoryParts()
        {
            int n = 0;
            for (int i = 0; i < StoryCatalog.All.Length; i++) n += Sim.StoryLevel(StoryCatalog.All[i].RegularId);
            for (int i = 0; i < RegularCatalog.All.Length; i++) n += Sim.StreetStoryLines(RegularCatalog.All[i].Id);   // step 4.5b
            return n;
        }

        private static int StoryPartCount()
        {
            int n = StoryCatalog.All.Length * Balance.Scrapbook.StoryParts;
            for (int i = 0; i < RegularCatalog.All.Length; i++) if (RegularCatalog.All[i].Story != null) n += RegularCatalog.All[i].Story.Length;
            return n;
        }

        /// <summary>Step 4.5b: the Scrapbook lists the corner five always, a street regular once you have met them.</summary>
        private static bool InScrapbook(Regular r) { return r.Def.Street == null || r.Met; }

        // ------------------------------------------------------------------ Regulars

        private static string SigScrapbookRegulars()
        {
            Simulation sim = Sim;
            StringBuilder sb = new StringBuilder(_sbRegular).Append('|');
            for (int i = 0; i < sim.State.Regulars.All.Count; i++)
            {
                Regular r = sim.State.Regulars.All[i];
                sb.Append(r.Met ? 'm' : 'u').Append(r.Hearts).Append('s').Append(sim.StoryLevel(r.Def.Id)).Append('p').Append(sim.PinnedPhotos(r.Def.Id).Count).Append(',');
            }
            return sb.ToString();
        }

        private static void BuildScrapbookRegulars(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            VisualElement row = Ui.Row();
            row.style.alignItems = Align.FlexStart;
            row.style.marginTop = 8;

            VisualElement list = Ui.Col("sb-list");
            for (int i = 0; i < sim.State.Regulars.All.Count; i++)
            {
                Regular r = sim.State.Regulars.All[i];
                if (!InScrapbook(r)) continue;
                string id = r.Def.Id;
                Button b = new Button();
                b.AddToClassList("btn");
                b.AddToClassList("sb-pick");
                b.text = "";
                Label name = new Label(r.Met ? r.Name : "???");
                name.AddToClassList("btn-label");
                name.pickingMode = PickingMode.Ignore;
                b.Add(name);
                b.EnableInClassList("on", id == _sbRegular);
                b.clicked += () => { Ui.Click(); _sbRegular = id; UiRoot.MarkDirty(); };
                list.Add(b);
            }
            row.Add(list);

            VisualElement page = Ui.Col("grow");
            Regular reg = sim.State.Regulars.Get(_sbRegular) ?? sim.State.Regulars.All[0];
            StoryDef story = StoryCatalog.ForRegular(reg.Def.Id);
            VisualElement card = Ui.Card();
            if (!reg.Met)
            {
                card.Add(Ui.BoldText("???", "t-big"));
                card.Add(Ui.Text("You have not met this person yet. Keep the stand open and they may walk up.", "t-soft", "t-wrap"));
                page.Add(card);
                row.Add(page);
                root.Add(row);
                return;
            }
            card.Add(Ui.BoldText(reg.Name, "t-big"));
            card.Add(Ui.Text(reg.Def.Blurb, "t-soft", "t-wrap"));
            VisualElement hearts = Ui.Hearts(reg.Hearts, Balance.Regulars.MaxHearts);
            hearts.style.marginTop = 6;
            hearts.style.marginBottom = 6;
            card.Add(hearts);
            Ui.KeyValue(card, "Usual order", sim.UsualText(reg.Def), "What they ask for when they walk up.");
            if (reg.Def.WeekendsOnly) Ui.KeyValue(card, "Comes", "weekends", "Only on days 6 and 7 of each week.");   // step 4.5b
            Ui.KeyValue(card, "Cares about", RegularCatalog.CaresText(reg.Def.Cares), "What matters most to them.");
            Ui.KeyValue(card, "Favourite seat", sim.FavSeatText(reg.Def), "Where they like to sit.");
            page.Add(card);

            page.Add(Ui.SectionTitle("Their story"));
            int level = sim.StoryLevel(reg.Def.Id);
            if (story == null)   // step 4.5b: a street regular: three lines and no keepsake
            {
                int lines = sim.StreetStoryLines(reg.Def.Id);
                for (int p = 0; p < reg.Def.Story.Length; p++)
                {
                    VisualElement line = Ui.Card("card-sunken", "sb-part");
                    line.Add(Ui.BoldText("Part " + (p + 1), "t-small", "t-soft"));
                    if (p < lines) line.Add(Ui.Text("“" + reg.Def.Story[p] + "”", "sb-quote"));
                    else line.Add(Ui.Text("Unlocks at " + Balance.Regulars.StreetStoryHearts[p] + " hearts", "t-faint"));
                    page.Add(line);
                }
            }
            for (int p = 1; story != null && p <= Balance.Scrapbook.StoryParts; p++)
            {
                VisualElement part = Ui.Card("card-sunken", "sb-part");
                part.Add(Ui.BoldText("Part " + p, "t-small", "t-soft"));
                if (p <= level) part.Add(Ui.Text("“" + story.Parts[p - 1] + "”", "sb-quote"));
                else part.Add(Ui.Text("Unlocks at " + p + (p == 1 ? " heart" : " hearts"), "t-faint"));
                page.Add(part);
            }

            if (story != null) page.Add(Ui.SectionTitle("Keepsake"));
            VisualElement keep = Ui.Card("card-sunken");
            if (story != null && level >= Balance.Scrapbook.StoryParts)
            {
                keep.Add(Ui.BoldText(story.KeepsakeName, "t-wrap"));
                keep.Add(Ui.Text("It " + story.KeepsakeSpot + ". Just for the look: it changes nothing in the game.", "t-soft", "t-wrap"));
            }
            else keep.Add(Ui.Text("Hear all 5 parts of their story to get a keepsake.", "t-faint", "t-wrap"));
            if (story != null) page.Add(keep);

            page.Add(Ui.SectionTitle("Photos"));
            List<PhotoRecord> pinned = sim.PinnedPhotos(reg.Def.Id);
            if (pinned.Count == 0) page.Add(Ui.Note("No photos pinned yet. Take a photo (P) and pin it from the Photos tab."));
            else
            {
                VisualElement thumbs = Ui.El("sb-thumbs");
                for (int i = 0; i < pinned.Count; i++)
                {
                    string file = pinned[i].File;
                    Image img = MakeImage(file, "sb-thumb", false);
                    img.RegisterCallback<ClickEvent>(ev => { _sbPhoto = file; _sbConfirmDelete = false; _ui.Windows.Open(Scrapbook, "photos"); });
                    thumbs.Add(img);
                }
                page.Add(thumbs);
            }
            row.Add(page);
            root.Add(row);
        }

        // ------------------------------------------------------------------ Moments

        private static string SigScrapbookMoments()
        {
            List<Clipping> clips = Sim.Scrapbook.Clips;
            return clips.Count + "|" + _sbOldestFirst + "|" + (clips.Count > 0 ? clips[clips.Count - 1].Day.ToString() : "");
        }

        private static void BuildScrapbookMoments(UiCtx c, VisualElement root)
        {
            List<Clipping> clips = c.Sim.Scrapbook.Clips;
            VisualElement bar = Ui.Row();
            bar.style.marginTop = 8;
            bar.Add(Ui.Segmented(null, new[] { "Newest first", "Oldest first" }, i => (i == 1) == _sbOldestFirst, i => _sbOldestFirst = i == 1, true));
            root.Add(bar);
            if (clips.Count == 0)
            {
                root.Add(Ui.Note("No clippings yet. Big moments from the evening paper are saved here: the grand opening, the critic's visit, milestones, new suppliers, holidays and the year in review."));
                return;
            }
            for (int k = 0; k < clips.Count; k++)
            {
                Clipping cl = clips[_sbOldestFirst ? k : clips.Count - 1 - k];
                VisualElement el = Ui.El("clip");
                VisualElement top = Ui.Row();
                top.Add(Ui.BoldText(cl.Section.ToUpperInvariant(), "clip-section"));
                top.Add(Ui.Spacer());
                top.Add(Ui.BoldText("Day " + cl.Day, "t-small", "t-soft"));
                el.Add(top);
                el.Add(Ui.Bold(Ui.Text(cl.Headline, "clip-head")));
                if (!string.IsNullOrEmpty(cl.Text)) el.Add(Ui.Text(cl.Text, "clip-text"));
                root.Add(el);
            }
        }

        // ------------------------------------------------------------------ Photos

        private static string SigScrapbookPhotos()
        {
            StringBuilder sb = new StringBuilder(_sbPhoto ?? "-").Append(_sbConfirmDelete ? "!" : "").Append('|');
            List<PhotoRecord> list = Sim.Scrapbook.Photos;
            for (int i = 0; i < list.Count; i++) sb.Append(list[i].File).Append(list[i].PinnedTo ?? "").Append(',');
            return sb.ToString();
        }

        private static PhotoRecord FindPhoto(string file)
        {
            if (file == null) return null;
            List<PhotoRecord> list = Sim.Scrapbook.Photos;
            for (int i = 0; i < list.Count; i++) if (list[i].File == file) return list[i];
            return null;
        }

        /// <summary>A picture element for a photo file (a grey box when the file is gone).</summary>
        private static Image MakeImage(string file, string cls, bool big)
        {
            Image img = new Image();
            img.AddToClassList(cls);
            img.scaleMode = ScaleMode.ScaleToFit;
            Texture2D t = big ? PhotoStore.Big(file) : PhotoStore.Thumb(file);
            if (t != null) img.image = t;
            return img;
        }

        private static string PhotoInfo(PhotoRecord p)
        {
            string s = "Day " + p.Day + ", " + GameClock.Format(p.Minute) + ", filter: " + PhotoFilters.NameOf(p.Filter);
            if (p.PinnedTo != null)
            {
                RegularDef d = RegularCatalog.ById(p.PinnedTo);
                if (d != null) s += ", pinned to " + d.Name;
            }
            return s;
        }

        private static void BuildScrapbookPhotos(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            PhotoRecord sel = FindPhoto(_sbPhoto);
            if (sel == null) _sbPhoto = null;
            if (sel != null) { BuildPhotoBig(c, root, sel); return; }

            List<PhotoRecord> shown = sim.ShownPhotos();
            root.Add(Ui.Note(sim.PhotoModeUnlocked
                ? "Press P to take photos. This page shows the latest " + Balance.Scrapbook.ShownPhotos + " and every photo you pinned. Click one to see it large."
                : "Photo mode opens when the tutorial is finished or skipped, or on day " + Balance.Scrapbook.PhotoUnlockDay + "."));
            if (shown.Count == 0) { root.Add(Ui.Text("No photos yet.", "t-faint")); return; }
            VisualElement grid = Ui.El("photo-grid");
            for (int i = 0; i < shown.Count; i++)
            {
                PhotoRecord p = shown[i];
                VisualElement card = Ui.Card("photo-card");
                Image img = MakeImage(p.File, "photo-img", false);
                string file = p.File;
                img.RegisterCallback<ClickEvent>(ev => { _sbPhoto = file; _sbConfirmDelete = false; UiRoot.MarkDirty(); });
                card.Add(img);
                card.Add(Ui.Text("Day " + p.Day + ", " + GameClock.Format(p.Minute), "t-small", "t-soft"));
                if (p.PinnedTo != null)
                {
                    RegularDef d = RegularCatalog.ById(p.PinnedTo);
                    if (d != null) card.Add(Ui.Chip(d.Name, "heart", "warm"));
                }
                grid.Add(card);
            }
            root.Add(grid);
        }

        private static void BuildPhotoBig(UiCtx c, VisualElement root, PhotoRecord p)
        {
            Simulation sim = c.Sim;
            VisualElement top = Ui.Row();
            top.style.marginTop = 8;
            top.Add(Ui.Btn("All photos", () => { _sbPhoto = null; _sbConfirmDelete = false; }, "", "back"));
            Label info = Ui.Text(PhotoInfo(p), "t-soft");
            info.style.marginLeft = 10;
            top.Add(info);
            root.Add(top);

            Image big = MakeImage(p.File, "photo-big", true);
            big.style.marginTop = 8;
            root.Add(big);
            if (big.image == null) root.Add(Ui.Note("The picture file is missing (it was probably moved or deleted outside the game)."));

            root.Add(Ui.SectionTitle("Pin to..."));
            VisualElement pins = Ui.Row("wrap");
            for (int i = 0; i < sim.State.Regulars.All.Count; i++)
            {
                Regular r = sim.State.Regulars.All[i];
                if (!InScrapbook(r)) continue;
                string id = r.Def.Id;
                Button b = Ui.Btn(r.Met ? r.Name : "???", () => sim.PinPhoto(p, id), p.PinnedTo == id ? "primary" : "");
                b.style.marginRight = 6;
                b.style.marginBottom = 4;
                b.SetEnabled(r.Met);
                pins.Add(b);
            }
            root.Add(pins);
            root.Add(Ui.Note("A photo can be pinned to one regular. It then shows on their page."));

            VisualElement actions = Ui.Row();
            actions.style.marginTop = 8;
            Button unpin = Ui.Btn("Unpin", () => sim.UnpinPhoto(p));
            unpin.SetEnabled(p.PinnedTo != null);
            actions.Add(unpin);
            Button del = Ui.Btn(_sbConfirmDelete ? "Really delete?" : "Delete", () =>
            {
                if (!_sbConfirmDelete) { _sbConfirmDelete = true; return; }
                string file = p.File;
                if (sim.DeletePhoto(p)) PhotoStore.Delete(file);   // the copy in Pictures stays
                _sbPhoto = null;
                _sbConfirmDelete = false;
            }, "danger");
            del.style.marginLeft = 8;
            Tooltip.Add(del, "Removes the photo from the Scrapbook and from the game's own Photos folder. A copy saved in your Pictures folder is not touched.");
            actions.Add(del);
            root.Add(actions);
        }
    }
}
