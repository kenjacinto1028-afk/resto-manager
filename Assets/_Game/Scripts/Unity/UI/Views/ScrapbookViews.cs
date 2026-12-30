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

        private static void RegisterScrapbook(WindowDef guests)
        {
            PageDef sb = guests.Page(Scrapbook, "Scrapbook");
            sb.Help = "Scrapbook: your regulars' stories, newspaper clippings and the photos you took.";
            sb.Subtitle = () => "Story parts " + TotalStoryParts() + " of " + StoryPartCount() + ", " + Sim.Scrapbook.Clips.Count + " clippings, " + Sim.Scrapbook.Photos.Count + " photos";
            sb.Tab("regulars", "Regulars", BuildScrapbookRegulars, SigScrapbookRegulars);
            sb.Tab("stories", "Stories", BuildStories, SigStories);   // step 8.1
            sb.Tab("moments", "Moments", BuildScrapbookMoments, SigScrapbookMoments);
            sb.Tab("photos", "Photos", BuildScrapbookPhotos, SigScrapbookPhotos);
            sb.Tab("cookoffs", "Cook-offs", BuildScrapbookCookOffs, SigScrapbookCookOffs).Available = () => Sim.CookOff.History.Count > 0;   // step 8.7
            sb.Tab("trips", "Trips", BuildScrapbookTrips, SigScrapbookTrips).Available = () => Sim.Trips.Postcards.Count > 0;   // step 11.3
            sb.Tab("pet", "Pet", BuildScrapbookPet, SigScrapbookPet).Available = () => Sim.HasPet;   // step 8.8
            sb.Tab("franchises", "Franchises", BuildScrapbookFranchises, SigScrapbookFranchises).Available = () => Sim.State.Franchise.List.Count > 0;   // step 5.5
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
            VisualElement row = Ui.Row("sb-split");

            VisualElement list = Ui.Col("sb-list");
            List<Regular> people = sim.State.Regulars.All.FindAll(InScrapbook);
            for (int pass = 0; pass < 2; pass++)
                foreach (Regular r in people)
                {
                    if (r.Met != (pass == 0)) continue;
                    string id = r.Def.Id;
                    Button b = Ui.Btn(r.Met ? r.Name : "???", () => _sbRegular = id);
                    b.AddToClassList("who-pick");
                    b.EnableInClassList("sel", id == _sbRegular);
                    VisualElement face = PersonTile(r.Def, r.Met);
                    face.AddToClassList("pic-small");
                    face.pickingMode = PickingMode.Ignore;
                    b.Insert(0, face);
                    list.Add(b);
                }
            row.Add(list);

            VisualElement page = Ui.Col("sb-page");
            Regular reg = sim.State.Regulars.Get(_sbRegular) ?? sim.State.Regulars.All[0];
            StoryDef story = StoryCatalog.ForRegular(reg.Def.Id);

            VisualElement card = Ui.Card("sb-head");
            VisualElement face2 = PersonTile(reg.Def, reg.Met);
            face2.AddToClassList("who-big");
            card.Add(face2);
            VisualElement who = Ui.Col("grow");
            who.Add(Ui.TitleText(reg.Met ? reg.Name : "???", "detail-title"));
            who.Add(Ui.Text(reg.Met ? reg.Def.Blurb : "You have not met this person yet. Keep the stand open and they may walk up.", "t-soft", "t-wrap"));
            if (reg.Met)
            {
                VisualElement hearts = Ui.Hearts(reg.Hearts, Balance.Regulars.MaxHearts);
                hearts.AddToClassList("hearts-big");
                who.Add(hearts);
            }
            card.Add(who);
            page.Add(card);
            row.Add(page);
            root.Add(row);
            if (!reg.Met) return;

            VisualElement facts = Ui.Row("sb-facts");
            Fact(facts, "Usual order", sim.UsualText(reg.Def), "What they ask for when they walk up.");
            Fact(facts, "Cares about", RegularCatalog.CaresText(reg.Def.Cares), "What matters most to them.");
            Fact(facts, "Favourite seat", sim.FavSeatText(reg.Def), "Where they like to sit.");
            if (reg.Def.WeekendsOnly) Fact(facts, "Comes", "Weekends", "Only on days 6 and 7 of each week.");   // step 4.5b
            page.Add(facts);

            page.Add(Ui.SectionTitle("Their story"));
            VisualElement parts = Ui.Row("sb-parts");
            int level = sim.StoryLevel(reg.Def.Id);
            if (story == null)   // step 4.5b: a street regular: three lines and no keepsake
            {
                int lines = sim.StreetStoryLines(reg.Def.Id);
                for (int p = 0; p < reg.Def.Story.Length; p++)
                    parts.Add(StoryPage(p + 1, p < lines ? reg.Def.Story[p] : null, Balance.Regulars.StreetStoryHearts[p]));
            }
            else
                for (int p = 1; p <= Balance.Scrapbook.StoryParts; p++)
                    parts.Add(StoryPage(p, p <= level ? story.Parts[p - 1] : null, p));
            if (story != null)
            {
                VisualElement keep = Ui.Card("sb-sheet", "card-tip");
                keep.Add(Ui.Text("Keepsake", "clip-section"));
                if (level >= Balance.Scrapbook.StoryParts)
                {
                    keep.Add(Ui.BoldText(story.KeepsakeName, "t-wrap"));
                    keep.Add(Ui.Text("It " + story.KeepsakeSpot + ". Just for the look: it changes nothing in the game.", "t-soft", "t-wrap"));
                }
                else keep.Add(Ui.Text("Hear all " + Balance.Scrapbook.StoryParts + " parts of their story to get a keepsake.", "t-soft", "t-wrap"));
                parts.Add(keep);
            }
            page.Add(parts);

            page.Add(Ui.SectionTitle("Photos"));
            List<PhotoRecord> pinned = sim.PinnedPhotos(reg.Def.Id);
            if (pinned.Count == 0) page.Add(Ui.Note("No photos pinned yet. Take a photo (" + KeyBinds.Label(KeyAction.Photo) + ") and pin it from the Photos tab."));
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
        }

        /// <summary>One part of a story as a page; a locked page says how many hearts it needs.</summary>
        private static VisualElement StoryPage(int number, string text, int hearts)
        {
            VisualElement page = Ui.Card("sb-sheet");
            if (text == null) page.AddToClassList("locked");
            page.Add(Ui.Text("Part " + number, "clip-section"));
            if (text != null) page.Add(Ui.Text("\u201C" + text + "\u201D", "sb-quote"));
            else
            {
                VisualElement need = Ui.Row();
                need.Add(Ui.Icon("lock", "icon-small", "icon-soft"));
                need.Add(Ui.Text("Needs " + Plural(hearts, "heart", "hearts"), "t-soft"));
                page.Add(need);
            }
            return page;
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
            if (clips.Count == 0)
            {
                EmptyBox(root, "news", "No clippings yet. Big moments from the evening paper are saved here: the grand opening, the critic's visit, milestones, new suppliers, holidays and the year in review.",
                    Ui.Btn("Back to the day", () => c.Root.Windows.Close(), "primary"));
                return;
            }
            VisualElement order = Ui.Segmented(null, new[] { "Newest first", "Oldest first" }, i => (i == 1) == _sbOldestFirst, i => _sbOldestFirst = i == 1, true);
            root.Add(order);
            VisualElement cols = Ui.Row("clip-cols");
            VisualElement left = Ui.Col("clip-col"), right = Ui.Col("clip-col");
            cols.Add(left);
            cols.Add(right);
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
                (k % 2 == 0 ? left : right).Add(el);
            }
            root.Add(cols);
        }

        /// <summary>An empty page: an icon, what to do next and the button for it.</summary>
        private static void EmptyBox(VisualElement root, string icon, string text, VisualElement next)
        {
            VisualElement box = Ui.Card("empty-box");
            box.Add(Ui.Icon(icon, "icon-big", "icon-soft"));
            box.Add(Ui.Text(text, "empty-text", "t-soft", "t-wrap"));
            box.Add(next);
            root.Add(box);
        }

        private static Button TakePhotosButton()
        {
            return Ui.Btn("Take photos (" + KeyBinds.Label(KeyAction.Photo) + ")", () => { if (PhotoMode.Instance != null) PhotoMode.Instance.Enter(); }, "primary", "camera");
        }

        private static string PhotoBlockReason(Simulation sim)
        {
            return !sim.PhotoModeUnlocked ? "Photo mode opens when the tutorial is finished or skipped, or on day " + Balance.Scrapbook.PhotoUnlockDay + "."
                : sim.Phase != DayPhase.Open ? "Photo mode works while the day is open." : sim.Asking ? "Answer the question first." : null;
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
            Button take = TakePhotosButton();
            VisualElement why = Ui.Why(c, take, () => PhotoBlockReason(c.Sim));
            if (shown.Count == 0)
            {
                EmptyBox(root, "camera", "No photos yet. Take one and it shows up here.", why);
                return;
            }
            VisualElement bar = Ui.Row("photo-tools");
            Label hint = Ui.Text("The latest " + Balance.Scrapbook.ShownPhotos + " and every pinned photo. Click one to see it large.", "t-soft", "t-wrap", "grow");
            bar.Add(hint);
            bar.Add(why);
            root.Add(bar);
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
                Button b = Ui.Btn(r.Met ? r.Name : "???", () => sim.PinPhoto(p, id), p.PinnedTo == id ? "warm" : "");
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
