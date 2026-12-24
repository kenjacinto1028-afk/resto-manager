using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 8.1: the story card pop-up, and Scrapbook > Stories.
    public sealed partial class FloatingView
    {
        private void BuildStory(VisualElement card, StoryCardView v)
        {
            card.style.width = 700;
            VisualElement row = Ui.Row();
            row.style.alignItems = Align.FlexStart;
            VisualElement face;
            if (v.A != null)   // step 8.3: the employee's own tile, both of them for a pair
            {
                face = Ui.Col();
                face.style.flexShrink = 0;
                face.Add(GameWindows.StaffFace(v.A, v.B == null ? 116 : 88));
                if (v.B != null)
                {
                    VisualElement second = GameWindows.StaffFace(v.B, 88);
                    second.style.marginTop = 8;
                    face.Add(second);
                }
            }
            else if (v.Arc == "pet") face = GameWindows.PetFace(Sim.HasPet ? Sim.Pet.Kind : v.Card == PetBook.CardDog ? PetBook.Dog : PetBook.Cat, 116, Sim.HasPet ? Sim.Pet.Colour : 0);   // step 8.8
            else if (v.Who == "relative" && Sim.State.Staff.Find(Roster.RelativeId) != null) face = GameWindows.StaffFace(Roster.RelativeId, 116);   // step 8.5
            else
            {
                face = GameWindows.StoryFace(v.Who);
                face.AddToClassList("who-big");
                GameWindows.Round(face, 116, new Color(0.99f, 0.93f, 0.84f));
            }
            face.style.marginRight = 18;
            row.Add(face);

            VisualElement body = Ui.Col("grow");
            body.style.flexBasis = 0;
            bool paper = v.Who == "paper";
            if (paper) card.Add(Masthead());   // step 8.6: a newspaper look
            body.Add(Ui.Bold(Ui.Text(v.Title, "modal-title", "t-wrap")));
            if (v.Reply == null)
            {
                body.Add(Ui.Text(v.Text, "modal-text"));
                for (int i = 0; i < v.Options.Count; i++)
                {
                    int idx = i;
                    MomentOption o = v.Options[i];
                    body.Add(Choice(o, i == 0 && o.DisabledReason == null, () => Sim.ChooseStory(idx)));
                }
                VisualElement foot = Ui.Row();
                foot.style.marginTop = 6;
                foot.Add(Ui.Spacer());
                Button later = Ui.Btn("Not now", () => { Sim.SkipStory(); UiRoot.MarkDirty(); });
                Tooltip.Add(later, "It comes back in a few days.");
                foot.Add(later);
                body.Add(foot);
            }
            else
            {
                body.Add(Ui.Text(v.Reply, "modal-text"));
                VisualElement foot = Ui.Row();
                foot.Add(Ui.Spacer());
                foot.Add(Ui.Btn("Nice", () => { Sim.CloseStory(); UiRoot.MarkDirty(); }, "primary"));
                body.Add(foot);
            }
            row.Add(body);
            card.Add(row);
        }

        private static VisualElement Rule()
        {
            VisualElement line = new VisualElement();
            line.style.height = 2;
            line.style.alignSelf = Align.Stretch;
            line.style.backgroundColor = new Color(0.36f, 0.27f, 0.2f);
            return line;
        }

        /// <summary>The town paper's head over a story: its name between two rules.</summary>
        private static VisualElement Masthead()
        {
            VisualElement head = Ui.Col();
            head.style.alignItems = Align.Center;
            head.style.marginBottom = 14;
            head.Add(Rule());
            head.Add(Ui.BoldText(StoryCards.PersonName("paper").ToUpperInvariant(), "t-big"));
            head.Add(Rule());
            return head;
        }
    }

    public static partial class GameWindows
    {
        private static int _storyFilter;          // 0 = all, then as StoryFilters
        private static bool _storyByName;
        private static string _storyPick;         // the story that is open

        private static readonly string[] StoryFilters = { "All", "Regulars", "Family", "Rivals", "Town", "Staff" };
        private static readonly StoryGroup[] StoryFilterGroups = { StoryGroup.Regulars, StoryGroup.Family, StoryGroup.Rivals, StoryGroup.Town, StoryGroup.Staff };

        /// <summary>A round backing, so a portrait does not float on the panel.</summary>
        internal static void Round(VisualElement face, int size, Color back)
        {
            face.style.width = size;
            face.style.height = size;
            face.style.flexShrink = 0;
            face.style.backgroundColor = back;
            face.style.borderTopLeftRadius = face.style.borderTopRightRadius = face.style.borderBottomLeftRadius = face.style.borderBottomRightRadius = size / 2;
            if (face.childCount > 0 && face[0].ClassListContains("icon")) face[0].style.width = face[0].style.height = size / 2;   // no picture: the icon fills the round
        }

        /// <summary>The picture of whoever a story is about.</summary>
        internal static VisualElement StoryFace(string who)
        {
            RegularDef d = RegularCatalog.ById(who);
            if (d != null) return PersonTile(d, true);
            return Ui.Pic(who == "marco" ? "person_marco" : "person_" + who, "orange", who == "paper" ? "news" : "people");
        }

        private static string StoryName(StoryArc a)
        {
            string s = StoryCards.PersonName(a.People[0]);
            for (int i = 1; i < a.People.Length; i++) s += " and " + StoryCards.PersonName(a.People[i]);
            return s;
        }

        private static string SigStories()
        {
            return _storyFilter + "|" + _storyByName + "|" + _storyPick + "|" + Sim.State.Stories.Done.Count + "|" + _ui.Runner.Generation;
        }

        private static void BuildStories(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            List<StoryArc> all = sim.StartedStories();
            if (all.Count == 0)
            {
                EmptyBox(root, "heart", "No stories yet. Once a regular has " + Balance.Stories.FirstHearts + " hearts, and you have finished Chapter "
                    + Balance.Stories.UnlockChapters + ", they start telling you their news.", Ui.Btn("Back to the day", () => c.Root.Windows.Close(), "primary"));
                return;
            }

            VisualElement tools = Ui.Row();
            tools.style.flexWrap = Wrap.Wrap;
            tools.style.justifyContent = Justify.SpaceBetween;
            tools.Add(Ui.Segmented(null, StoryFilters, i => _storyFilter == i, i => _storyFilter = i, true));
            tools.Add(Ui.Segmented(null, new[] { "Newest", "Name" }, i => (i == 1) == _storyByName, i => _storyByName = i == 1, true));
            root.Add(tools);

            List<StoryArc> shown = all.FindAll(a => _storyFilter == 0 || a.Group == StoryFilterGroups[_storyFilter - 1]);
            if (shown.Count == 0)
            {
                root.Add(Ui.Note("No stories of this kind yet."));
                return;
            }
            Dictionary<string, int> last = new Dictionary<string, int>();   // newest answer of each story
            for (int i = 0; i < sim.State.Stories.Done.Count; i++) last[StoryCards.Card(sim.State.Stories.Done[i].Card).Arc.Id] = i;
            if (_storyByName) shown.Sort((a, b) => string.CompareOrdinal(StoryName(a), StoryName(b)));
            else shown.Sort((a, b) => last[b.Id] - last[a.Id]);
            StoryArc pick = shown.Find(a => a.Id == _storyPick) ?? shown[0];

            VisualElement split = Ui.Row("sb-split");
            VisualElement list = Ui.Col("sb-list");
            foreach (StoryArc a in shown)
            {
                string id = a.Id;
                Button b = Ui.Btn(StoryName(a), () => _storyPick = id);
                b.AddToClassList("who-pick");
                b.EnableInClassList("sel", a == pick);
                VisualElement face = StoryFace(a.People[0]);
                face.AddToClassList("pic-small");
                face.pickingMode = PickingMode.Ignore;
                b.Insert(0, face);
                list.Add(b);
            }
            split.Add(list);

            VisualElement page = Ui.Col("sb-page");
            VisualElement head = Ui.Card("sb-head");
            VisualElement big = StoryFace(pick.People[0]);
            big.AddToClassList("who-big");
            Round(big, 84, new Color(1f, 0.99f, 0.96f));
            head.Add(big);
            VisualElement who = Ui.Col("grow");
            who.Add(Ui.TitleText(StoryName(pick), "detail-title"));
            who.Add(Ui.Text(pick.Title, "t-soft", "t-wrap"));
            head.Add(who);
            head.Add(sim.StoryGoesOn(pick.Id) ? Ui.Chip("Continues soon", null, "warm") : Ui.Chip("The end, for now", null, "good"));
            page.Add(head);
            foreach (StoryEntry e in sim.StoryTimeline(pick.Id))
            {
                VisualElement entry = Ui.El("clip");
                VisualElement top = Ui.Row();
                top.Add(Ui.BoldText(e.From.ToUpperInvariant(), "clip-section"));
                top.Add(Ui.Spacer());
                top.Add(Ui.BoldText("Day " + e.Day, "t-small", "t-soft"));
                entry.Add(top);
                entry.Add(Ui.Text(e.Text, "sb-quote"));
                entry.Add(Ui.BoldText("You: " + e.Choice, "t-wrap", "t-orange"));
                entry.Add(Ui.Text(e.Reply, "t-soft", "t-wrap"));
                page.Add(entry);
            }
            split.Add(page);
            root.Add(split);

            VisualElement grid = Ui.Row("sb-parts");
            foreach (StoryArc a in shown)
                foreach (StoryEntry e in sim.StoryTimeline(a.Id))
                {
                    if (e.Keep == null) continue;
                    VisualElement keep = Ui.Card("card-tip");
                    keep.style.flexDirection = FlexDirection.Row;
                    keep.style.alignItems = Align.Center;
                    keep.style.width = Length.Percent(31);
                    keep.style.marginRight = Length.Percent(2);
                    keep.Add(Ui.Pic("keepsake", "gold", "heart"));
                    VisualElement words = Ui.Col("grow");
                    words.style.flexBasis = 0;
                    words.style.marginLeft = 10;
                    words.Add(Ui.BoldText(e.Keep, "t-wrap"));
                    words.Add(Ui.Text("From " + e.From + ", day " + e.Day, "t-small", "t-soft", "t-wrap"));
                    keep.Add(words);
                    grid.Add(keep);
                }
            if (grid.childCount == 0) return;
            root.Add(Ui.SectionTitle("Keepsakes"));
            root.Add(grid);
        }
    }
}
