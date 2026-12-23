using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Regulars window (and the end-of-day Regulars tab): the corner five and the street regulars (step 4.5b).
    public static partial class GameWindows
    {
        // step 4.5b: the street filter
        private static readonly string[] RegStreetIds = { "", Balance.City.CornerId, "office", "lowrent", "nightlife", "park", "station", "theatre" };
        private static readonly string[] RegStreetNames = { "Every street", "Corner", "Office", "Lower-rent", "Nightlife", "Park", "Station", "Theatre" };
        private static string _regStreet = "";

        /// <summary>Find anything: select this regular, whatever the street filter said.</summary>
        public static void PickRegular(string id) { _regStreet = ""; DataTableState.SetPick("regulars", id); }

        private static string StreetOf(RegularDef d) { return d.Street ?? Balance.City.CornerId; }

        private static string StreetName(RegularDef d)
        {
            int i = Array.IndexOf(RegStreetIds, StreetOf(d));
            return i < 0 ? d.Street : RegStreetNames[i];
        }

        private static string SigRegulars()
        {
            Simulation sim = Sim;
            StringBuilder sb = new StringBuilder();
            List<Regular> all = sim.State.Regulars.All;
            for (int i = 0; i < all.Count; i++) sb.Append(all[i].Met ? 'm' : 'u').Append(all[i].Hearts).Append(sim.StreetStoryLines(all[i].Def.Id)).Append(sim.StoryLevel(all[i].Def.Id)).Append(',');
            sb.Append(sim.Phase).Append('|').Append(_regStreet);
            return sb.ToString();
        }

        private static string RegularToday(Regular r, bool endOfDay)
        {
            string today;
            if (r.Note.Length > 0) today = r.Note;
            else if (r.Plan && !r.Came) today = "Expected about " + GameClock.Format(r.ArriveAt);
            else today = r.Came ? "Here today" : "Not coming today";
            if (endOfDay && r.Note.Length == 0) today = r.Came ? "Came" : (r.Plan ? "Did not make it" : "Not today");
            return today;
        }

        // ------------------------------------------------------------------ pictures of people (also the Scrapbook and Rivals)

        /// <summary>The picture of a regular's character model (the same choice as GuestView makes for the street).</summary>
        private static string PersonPicName(RegularDef d)
        {
            CharacterLook look = CharacterLook.ForRegular(d.Id);
            if (look == null)
            {
                int seed = 0;
                if (d.Street != null) seed = Mathf.RoundToInt((float)d.Look * 1000f);
                else for (int i = 0; i < d.Id.Length; i++) seed += d.Id[i];
                look = CharacterLook.ForGuest(seed, Color.white);
            }
            return "person_" + look.Model.ToLowerInvariant();
        }

        /// <summary>A small portrait tile; a grey "?" for someone you have not met.</summary>
        internal static VisualElement PersonTile(RegularDef d, bool met)
        {
            if (met) return Ui.Pic(PersonPicName(d), "pink", "heart");
            VisualElement e = Ui.El("pic", "pic-tile", "who-unknown");
            e.Add(Ui.TitleText("?", "who-q"));
            return e;
        }

        /// <summary>A table cell: picture, bold name and a grey second line.</summary>
        private static VisualElement NameCell(UiCtx c, VisualElement pic, Func<string> name, Func<string> sub)
        {
            VisualElement row = Ui.Row("tbl-name");
            row.Add(pic);
            VisualElement col = Ui.Col();
            Label n = Ui.BoldText(name(), "t-wrap");
            c.Text(n, name);
            col.Add(n);
            if (sub != null)
            {
                Label s = Ui.Text(sub(), "tbl-sub");
                c.Text(s, sub);
                col.Add(s);
            }
            row.Add(col);
            return row;
        }

        /// <summary>A small grey key with its value under it (for the narrow detail card).</summary>
        private static Label Fact(VisualElement parent, string key, string value, string tip = null)
        {
            VisualElement r = Ui.Col("fact");
            r.Add(Ui.Text(key, "fact-key"));
            Label v = Ui.Text(value, "fact-val", "t-wrap");
            r.Add(v);
            if (tip != null) Tooltip.Add(r, tip);
            parent.Add(r);
            return v;
        }

        // ------------------------------------------------------------------ the card

        private static void BuildRegularCard(UiCtx c, Regular r, VisualElement root, bool endOfDay)
        {
            Simulation sim = c.Sim;
            RegularDef d = r.Def;
            root.Add(Ui.Hero(PersonTile(d, r.Met)));
            root.Add(Ui.TitleText(r.Met ? r.Name : "???", "detail-title"));
            if (!r.Met)
            {
                root.Add(Ui.Lead("You have not met this person yet. Serve them or greet them to get to know them."));
                Fact(root, "Street", StreetName(d), "Where you meet them.");
                Fact(root, "Comes", "about " + GameClock.Format(d.ArriveMinute) + (d.WeekendsOnly ? ", weekends" : ""));
                return;
            }
            root.Add(Ui.Lead(d.Blurb));
            VisualElement hearts = LiveHearts(c, () => r.Hearts, Balance.Regulars.MaxHearts);
            hearts.AddToClassList("hearts-big");
            root.Add(hearts);

            int have = d.Story == null ? sim.StoryLevel(d.Id) : sim.StreetStoryLines(d.Id);
            int parts = d.Story == null ? Balance.Scrapbook.StoryParts : d.Story.Length;
            if (have < parts)
            {
                int need = (d.Story == null ? have + 1 : Balance.Regulars.StreetStoryHearts[have]) - r.Hearts;
                if (need > 0) root.Add(Ui.Text(Plural(need, "more heart", "more hearts") + " for the next story part", "t-small", "t-soft", "t-wrap"));
            }
            root.Add(Ui.Big3(c, ("Visits", () => r.Visits.ToString()), ("Comes", () => "~" + GameClock.Format(d.ArriveMinute)), ("Street", () => StreetName(d).Replace("Lower-rent", "Low-rent"))));
            string away = sim.AwayText(d.Id);   // step 8.1
            if (away != null) Fact(root, "Away", "\u201C" + away + "\u201D", "What you said when they left. Their hearts and their seat wait for them.");
            if (d.WeekendsOnly) Fact(root, "Days", "Weekends only", "Only on days 6 and 7 of each week.");
            c.Text(Fact(root, "Usual", sim.UsualText(d), "What they would ask for right now."), () => sim.UsualText(d));
            Fact(root, "Cares about", RegularCatalog.CaresText(d.Cares), "What matters to them. Get this right for a bigger bonus.");
            Fact(root, "Favourite seat", sim.FavSeatText(d));
            c.Text(Fact(root, "Today", RegularToday(r, endOfDay)), () => RegularToday(r, endOfDay));

            StoryDef story = d.Story == null ? StoryCatalog.ForRegular(d.Id) : null;
            string[] lines = d.Story ?? (story != null ? story.Parts : null);
            if (lines != null)
            {
                root.Add(Ui.SectionTitle("Story so far"));
                if (have == 0) root.Add(Ui.Text("Nothing yet.", "t-faint"));
                for (int i = 0; i < have && i < lines.Length; i++) root.Add(Ui.Text("\u201C" + lines[i] + "\u201D", "sb-quote", "story-line"));
            }
            StoryArc arc = sim.StoryOf(d.Id);   // step 8.1
            if (!endOfDay && arc != null)
                root.Add(Ui.Btn("Their story", () => { _storyPick = arc.Id; _storyFilter = 0; c.Root.Windows.Open(Scrapbook, "stories"); }, "primary"));
            if (!endOfDay)
                root.Add(Ui.Btn("Open their Scrapbook page", () => { _sbRegular = d.Id; c.Root.Windows.Open(Scrapbook, "regulars"); }, "primary"));
        }

        // ------------------------------------------------------------------ the tab

        private static void BuildRegulars(UiCtx c, VisualElement root, bool endOfDay)
        {
            Simulation sim = c.Sim;
            if (endOfDay && sim.LastReport != null) BuildRegularNews(c, root);

            VisualElement streets = Ui.Segmented(c, RegStreetNames, i => _regStreet == RegStreetIds[i], i => _regStreet = RegStreetIds[i], true);
            streets.AddToClassList("street-pick");
            root.Add(streets);

            DataTable<Regular> t = new DataTable<Regular>("regulars") { Empty = "No regulars yet.", DetailFirst = true };
            t.Filter("All", r => true);
            t.Filter("Met", r => r.Met);
            t.Filter("Coming today", r => r.Plan && (endOfDay || !r.Came));
            t.Filter("Friends (4+ hearts)", r => r.Hearts >= Balance.Regulars.FriendHearts);
            t.Search = r => r.Met ? r.Name : "";
            t.Col(new Column<Regular>("Name")
            {
                SortKey = r => r.Met ? r.Name : "~",
                Cell = (cx, r) => NameCell(cx, PersonTile(r.Def, r.Met), () => r.Met ? r.Name : "???", () => r.Met ? "Usual: " + c.Sim.UsualText(r.Def) : "Not met yet"),
                Tip = "A regular's name shows once you have met them."
            });
            t.Col(new Column<Regular>("Street", 92)
            {
                SortKey = r => Array.IndexOf(RegStreetIds, StreetOf(r.Def)),
                Text = r => StreetName(r.Def),
                Sub = r => r.Def.WeekendsOnly ? "Weekends" : "",
                Tip = "Where you meet them. The corner five follow you everywhere."
            });
            t.Col(new Column<Regular>("Hearts", 92)
            {
                DescFirst = true,
                SortKey = r => r.Hearts,
                Tip = "How much they like you, 0 to " + Balance.Regulars.MaxHearts + ". Happy visits add hearts, a bad one costs a heart.",
                Cell = (cx, r) => LiveHearts(cx, () => r.Met ? r.Hearts : 0, Balance.Regulars.MaxHearts)
            });
            t.Col(new Column<Regular>("Comes", 78)
            {
                Right = true,
                SortKey = r => r.Def.ArriveMinute,
                Text = r => "~" + GameClock.Format(r.Def.ArriveMinute),
                Tip = "About when they usually walk up."
            });
            t.Col(new Column<Regular>("Today", 160)
            {
                Text = r => RegularToday(r, endOfDay),
                Tip = "What they are doing today."
            });
            t.Dim = r => !r.Met;
            t.Detail(r => r.Def.Id, (cx, r, card) => BuildRegularCard(cx, r, card, endOfDay));
            root.Add(t.Build(c, () =>
            {
                List<Regular> all = c.Sim.State.Regulars.All;
                List<Regular> list = all.FindAll(r => _regStreet.Length == 0 || StreetOf(r.Def) == _regStreet);
                list.Sort((a, b) => a.Met != b.Met ? (a.Met ? -1 : 1) : a.Def.ArriveMinute != b.Def.ArriveMinute ? a.Def.ArriveMinute - b.Def.ArriveMinute : all.IndexOf(a) - all.IndexOf(b));
                return list;
            }));

            Label note = Ui.Note("Greet a regular in line: +1 heart per visit.");
            Tooltip.Add(note, "The corner five come wherever you are; a street's five only while you work in that street. They come most days around the same time and order their usual. Leave them happy (4 stars or more) and friendship grows, a bad visit costs a heart. Have their usual ready in the warmer for a bigger bonus. Friends with 4+ hearts bring more passersby.");
            root.Add(note);
        }

        /// <summary>End of day: new story parts and up to two guest comments, over the table.</summary>
        private static void BuildRegularNews(UiCtx c, VisualElement root)
        {
            DayReport report = c.Sim.LastReport;
            VisualElement row = Ui.Row("news-row");
            if (report.NewStories.Count > 0)
            {
                VisualElement stories = Ui.Card("card-tip", "news-box");
                stories.Add(Ui.SectionTitle("New stories"));
                for (int i = 0; i < report.NewStories.Count; i++) stories.Add(Ui.BoldText(report.NewStories[i], "t-wrap"));
                stories.Add(Ui.Text("Read them in the Scrapbook.", "t-soft", "t-small", "t-wrap"));
                row.Add(stories);
            }

            int shown = 0;
            List<GuestComment> cs = report.Comments;
            for (int pass = 0; pass < 2 && shown < 2; pass++)
            {
                for (int i = 0; i < cs.Count && shown < 2; i++)
                {
                    if ((pass == 0) != cs[i].Note) continue;
                    VisualElement card = Ui.Card("news-box");
                    VisualElement top = Ui.Row();
                    if (cs[i].Note) top.Add(Ui.Chip("note", null, "cool"));
                    else top.Add(Ui.Stars(cs[i].Stars));
                    Label who = Ui.BoldText(cs[i].Name);
                    who.style.marginLeft = 6;
                    top.Add(who);
                    card.Add(top);
                    card.Add(Ui.Text(cs[i].Text, "t-small", "t-wrap"));
                    row.Add(card);
                    shown++;
                }
            }
            if (shown == 0) row.Add(Ui.Note("No guest feedback today."));
            root.Add(row);
        }
    }
}
