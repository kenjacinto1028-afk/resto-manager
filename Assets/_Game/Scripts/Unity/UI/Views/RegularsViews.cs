using System.Collections.Generic;
using System.Text;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Regulars window (and the end-of-day Regulars tab): the corner five and the street regulars (step 4.5b).
    public static partial class GameWindows
    {
        // step 4.5b: the street filter and the person whose card is open
        private static readonly string[] RegStreetIds = { "", Balance.City.CornerId, "office", "lowrent", "nightlife", "park", "station", "theatre" };
        private static readonly string[] RegStreetNames = { "All", "Corner", "Office", "Lower-rent", "Nightlife", "Park", "Station", "Theatre" };
        private static string _regStreet = "";
        private static string _regPick;

        /// <summary>Find anything: select this regular, whatever the street filter said.</summary>
        public static void PickRegular(string id) { _regStreet = ""; _regPick = id; }

        private static string StreetOf(RegularDef d) { return d.Street ?? Balance.City.CornerId; }

        private static string StreetName(RegularDef d)
        {
            int i = System.Array.IndexOf(RegStreetIds, StreetOf(d));
            return i < 0 ? d.Street : RegStreetNames[i];
        }

        private static string SigRegulars()
        {
            Simulation sim = Sim;
            StringBuilder sb = new StringBuilder();
            List<Regular> all = sim.State.Regulars.All;
            for (int i = 0; i < all.Count; i++) sb.Append(all[i].Met ? 'm' : 'u').Append(all[i].Hearts).Append(',');
            sb.Append(sim.Phase).Append('|').Append(_regStreet).Append('|').Append(_regPick);
            Regular pick = _regPick == null ? null : sim.State.Regulars.Get(_regPick);
            if (pick != null) sb.Append('|').Append(sim.UsualText(pick.Def)).Append(sim.StreetStoryLines(_regPick));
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

        /// <summary>Step 4.5b: the card under the table: usual order, when they come and the story lines unlocked so far.</summary>
        private static void BuildRegularCard(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            Regular r = _regPick == null ? null : sim.State.Regulars.Get(_regPick);
            if (r == null) return;
            VisualElement card = Ui.Card();
            card.Add(Ui.BoldText(r.Met ? r.Name : "???", "t-big"));
            if (r.Met) card.Add(Ui.Text(r.Def.Blurb, "t-soft", "t-wrap"));
            Ui.KeyValue(card, "Street", StreetName(r.Def), "Where you meet them.");
            if (r.Def.WeekendsOnly) Ui.KeyValue(card, "Comes", "weekends", "Only on days 6 and 7 of each week.");
            if (!r.Met)
            {
                card.Add(Ui.Text("You have not met this person yet.", "t-faint", "t-wrap"));
                root.Add(card);
                return;
            }
            Ui.KeyValue(card, "Usual", sim.UsualText(r.Def), "What they would ask for right now.");
            if (r.Def.Story == null) card.Add(Ui.Text("Their story is in the Scrapbook.", "t-soft", "t-wrap"));
            else
            {
                int lines = sim.StreetStoryLines(r.Def.Id);
                for (int i = 0; i < r.Def.Story.Length; i++)
                {
                    if (i < lines) card.Add(Ui.Text("\u201C" + r.Def.Story[i] + "\u201D", "sb-quote"));
                    else card.Add(Ui.Text("Story: unlocks at " + Balance.Regulars.StreetStoryHearts[i] + " hearts", "t-faint"));
                }
            }
            root.Add(card);
        }

        private static void BuildRegulars(UiCtx c, VisualElement root, bool endOfDay)
        {
            Simulation sim = c.Sim;
            Label head = Ui.Text("", "t-soft");
            head.style.marginTop = 6;
            c.Text(head, () => c.Sim.State.Regulars.MetCount + " of " + c.Sim.State.Regulars.All.Count + " met, " + c.Sim.State.Regulars.Friends + " at " + Balance.Regulars.FriendHearts + "+ hearts");
            Tooltip.Add(head, "Regulars you have met so far, and how many are real friends (4 or more hearts). Friends bring more passersby.");
            root.Add(head);

            VisualElement chips = Ui.Row("wrap");
            chips.style.marginTop = 4;
            for (int i = 0; i < RegStreetIds.Length; i++)
            {
                string id = RegStreetIds[i];
                Button chip = Ui.Btn(RegStreetNames[i], () => { _regStreet = id; UiRoot.MarkDirty(); }, _regStreet == id ? "primary" : "");
                chip.style.marginRight = 6;
                chips.Add(chip);
            }
            root.Add(chips);

            DataTable<Regular> t = new DataTable<Regular>("regulars") { Empty = "No regulars yet." };
            t.Search = r => r.Met ? r.Name : "";
            t.Filter("All", r => true);
            t.Filter("Met", r => r.Met);
            t.Filter("Coming today", r => r.Plan && (endOfDay || !r.Came));
            t.Filter("Friends (4+ hearts)", r => r.Hearts >= Balance.Regulars.FriendHearts);
            t.DefaultSort = 4;
            t.Col(new Column<Regular>("Name")
            {
                Grow = 1.2f,
                BoldText = true,
                SortKey = r => r.Met ? r.Name : "~",
                Text = r => r.Met ? r.Name : "???",
                Sub = r => r.Met ? "Usual: " + c.Sim.UsualText(r.Def) : "Not met yet",
                Tip = "A regular's name shows once you have met them."
            });
            t.Col(new Column<Regular>("Street", 90)
            {
                SortKey = r => System.Array.IndexOf(RegStreetIds, StreetOf(r.Def)),
                Text = r => StreetName(r.Def),
                Sub = r => r.Def.WeekendsOnly ? "Weekends" : "",
                Tip = "Where you meet them. The corner five follow you everywhere."
            });
            t.Col(new Column<Regular>("Hearts", 86)
            {
                DescFirst = true,
                SortKey = r => r.Hearts,
                Tip = "How much they like you, 0 to " + Balance.Regulars.MaxHearts + ". Happy visits add hearts, a bad one costs a heart.",
                Cell = (cx, r) => LiveHearts(cx, () => r.Met ? r.Hearts : 0, Balance.Regulars.MaxHearts)
            });
            t.Col(new Column<Regular>("Visits", 50)
            {
                Right = true,
                DescFirst = true,
                SortKey = r => r.Visits,
                Text = r => r.Met ? r.Visits.ToString() : "-",
                Tip = "How many times they have visited your stand."
            });
            t.Col(new Column<Regular>("Arrives", 60)
            {
                SortKey = r => r.Def.ArriveMinute,
                Text = r => "~" + GameClock.Format(r.Def.ArriveMinute),
                Tip = "About when they usually walk up."
            });
            t.Col(new Column<Regular>("Cares about")
            {
                Grow = 1.1f,
                Text = r => r.Met ? RegularCatalog.CaresText(r.Def.Cares) : "?",
                Sub = r => r.Met ? c.Sim.FavSeatText(r.Def) : "",
                Tip = "What matters to them. Get this right for a bigger bonus."
            });
            t.Col(new Column<Regular>("Today")
            {
                Grow = 1f,
                Text = r => RegularToday(r, endOfDay),
                Tip = "What they are doing today."
            });
            t.RowTip = r => r.Met
                ? r.Name + ". Usual: " + c.Sim.UsualText(r.Def) + ". Cares about: " + RegularCatalog.CaresText(r.Def.Cares) + ". " + c.Sim.FavSeatText(r.Def)
                : "Comes about " + GameClock.Format(r.Def.ArriveMinute) + ". Serve them or greet them to get to know them.";
            t.Highlight = r => r.Def.Id == _regPick;
            t.RowClick = r => { _regPick = r.Def.Id; UiRoot.MarkDirty(); };
            root.Add(t.Build(c, () => c.Sim.State.Regulars.All.FindAll(r => _regStreet.Length == 0 || StreetOf(r.Def) == _regStreet)));
            BuildRegularCard(c, root);

            root.Add(Ui.Note("Click someone to see their card. The corner five come wherever you are; a street's five only while you work in that street. They come most days around the same time and order their usual. Leave them happy (4 stars or more) and friendship grows, a bad visit costs a heart. Click Greet over a regular in line: +1 heart per visit. Have their usual ready in the warmer for a bigger bonus. Friends with 4+ hearts bring more passersby."));

            if (endOfDay && sim.LastReport != null && sim.LastReport.NewStories.Count > 0)
            {
                root.Add(Ui.SectionTitle("New stories"));
                VisualElement stories = Ui.Card("card-tip");
                for (int i = 0; i < sim.LastReport.NewStories.Count; i++) stories.Add(Ui.BoldText(sim.LastReport.NewStories[i], "t-wrap"));
                stories.Add(Ui.Text("Open the Scrapbook to read them.", "t-soft", "t-small"));
                root.Add(stories);
            }

            if (endOfDay && sim.LastReport != null)
            {
                root.Add(Ui.SectionTitle("Guest comments"));
                int shown = 0;
                List<GuestComment> cs = sim.LastReport.Comments;
                for (int pass = 0; pass < 2 && shown < 2; pass++)
                {
                    for (int i = 0; i < cs.Count && shown < 2; i++)
                    {
                        if ((pass == 0) != cs[i].Note) continue;
                        VisualElement card = Ui.Card("card-sunken");
                        VisualElement top = Ui.Row();
                        if (cs[i].Note) top.Add(Ui.Chip("note", null, "cool"));
                        else top.Add(Ui.Stars(cs[i].Stars));
                        Label who = Ui.BoldText(cs[i].Name);
                        who.style.marginLeft = 6;
                        top.Add(who);
                        card.Add(top);
                        card.Add(Ui.Text(cs[i].Text, "t-wrap"));
                        root.Add(card);
                        shown++;
                    }
                }
                if (shown == 0) root.Add(Ui.Note("No guest feedback today."));
            }
        }
    }
}
