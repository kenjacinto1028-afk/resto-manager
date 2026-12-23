using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 7.3 and 7.4: the Challenges window and the challenge tab of Goals (docs/specs/7.3-challenges.md).
    public static partial class GameWindows
    {
        /// <summary>The challenge whose card is shown (null = none yet) and the street picked for "Fresh start".</summary>
        private static string _chPick;
        private static string _chPlace = "office";
        /// <summary>The "By place" filter ("" = every place).</summary>
        private static string _chWhere = "";

        private static void RegisterChallenges(WindowManager wm)
        {
            WindowDef w = new WindowDef { Id = ChallengesWin, Title = "Challenges", Icon = "goals", Centered = true, InDock = false, Wide = true };
            w.Tab("list", "Challenges", BuildChallengeList, SigChallengeList);
            w.Footer = (c, foot) =>
            {
                foot.Add(Ui.Btn("Back", () => c.Root.Windows.Open(NewGame)));
                foot.Add(Ui.Spacer());
            };
            wm.Register(w);
        }

        private static string SigChallengeList() { return _chPick + "|" + _chPlace + "|" + _chWhere + "|" + GameRunner.ThisWeek + "|" + _ui.Runner.Generation + "|" + _ui.Runner.Records.Version; }

        private static int Medal(UiCtx c, ChallengeDef d)
        {
            ChallengeRecord r = c.Runner.Records.Best(d);
            return r == null ? 0 : r.Medal;
        }

        private static string BestText(UiCtx c, ChallengeDef d)
        {
            ChallengeRecord r = c.Runner.Records.Best(d);
            return r == null ? "not tried" : d.ScoreText(r.Score) + ", " + ChallengeDef.MedalName(r.Medal).ToLowerInvariant();
        }

        private static void BuildChallengeList(UiCtx c, VisualElement root)
        {
            // the weekly challenge, on top
            ChallengeDef week = WeeklyChallenge.For(GameRunner.ThisWeek);
            int left = GameRunner.DaysLeftThisWeek;
            VisualElement wide = Ui.Card("card-tip");
            VisualElement head = Ui.Row();
            Label name = Ui.BoldText("Weekly challenge", "t-big");
            name.style.flexGrow = 1;
            head.Add(name);
            head.Add(Ui.Chip(left + (left == 1 ? " day left" : " days left"), "news", "warm"));
            wide.Add(head);
            wide.Add(Ui.Text(week.Text, "t-wrap"));
            wide.Add(Ui.Text(week.Days + " days, " + week.ScoreName + ". Best this week: " + BestText(c, week) + ".", "t-small", "t-soft", "t-wrap"));
            Button show = Ui.Btn("Details", () => { _chPick = ChallengeCatalog.Weekly; UiRoot.MarkDirty(); }, "primary");
            show.AddToClassList("btn-small");
            VisualElement showRow = Ui.Row();
            showRow.Add(show);
            wide.Add(showRow);
            root.Add(wide);

            ChallengeDef picked = _chPick == ChallengeCatalog.Weekly ? week : ChallengeCatalog.Get(_chPick);
            if (picked != null) ChallengeCard(c, root, picked);

            // "By place": works together with the medal filters of the table
            List<string> where = new List<string> { "" };
            foreach (ChallengeDef d in ChallengeCatalog.All) if (!where.Contains(d.PlaceName)) where.Add(d.PlaceName);
            string[] whereNames = where.ToArray();
            whereNames[0] = "Every place";
            root.Add(Ui.SectionTitle("By place"));
            root.Add(Ui.Segmented(c, whereNames, i => _chWhere == where[i], i => { _chWhere = where[i]; UiRoot.MarkDirty(); }, true));

            DataTable<ChallengeDef> t = new DataTable<ChallengeDef>("modes.challenges") { Empty = "Nothing here yet." };
            t.Filter("All", d => true);
            t.Filter("Not tried", d => c.Runner.Records.Best(d) == null);
            t.Filter("Bronze", d => Medal(c, d) == 1);
            t.Filter("Silver", d => Medal(c, d) == 2);
            t.Filter("Gold", d => Medal(c, d) == 3);
            t.Search = d => d.Name + " " + d.Text + " " + d.PlaceName;
            t.Col(new Column<ChallengeDef>("Challenge") { Grow = 1.8f, BoldText = true, SortKey = d => d.Name, Text = d => d.Name, Sub = d => d.Text });
            t.Col(new Column<ChallengeDef>("Place", 130) { SortKey = d => d.PlaceName, Text = d => d.PlaceName });
            t.Col(new Column<ChallengeDef>("Days", 60) { Right = true, SortKey = d => d.Days, Text = d => d.Days.ToString() });
            t.Col(new Column<ChallengeDef>("Best medal", 100) { DescFirst = true, SortKey = d => Medal(c, d), Text = d => c.Runner.Records.Best(d) == null ? "not tried" : ChallengeDef.MedalName(Medal(c, d)) });
            t.RowClick = d => { _chPick = d.Id; UiRoot.MarkDirty(); };
            t.RowTip = d => "Click to see the rules and start.";
            root.Add(t.Build(c, () => Array.FindAll(ChallengeCatalog.All, d => _chWhere.Length == 0 || d.PlaceName == _chWhere)));

            if (c.Runner.Records.Weeks.Count > 0)
            {
                root.Add(Ui.SectionTitle("Your last weeks"));
                VisualElement past = Ui.Card("card-sunken");
                List<int> weeks = new List<int>(c.Runner.Records.Weeks.Keys);
                for (int i = weeks.Count - 1; i >= 0; i--)
                {
                    ChallengeDef d = WeeklyChallenge.For(weeks[i]);
                    int ago = GameRunner.ThisWeek - weeks[i];
                    Ui.KeyValue(past, ago <= 0 ? "This week" : ago == 1 ? "Last week" : ago + " weeks ago", BestText(c, d), d.Text);
                }
                root.Add(past);
            }
        }

        private static void ChallengeCard(UiCtx c, VisualElement root, ChallengeDef d)
        {
            VisualElement card = Ui.Card();
            card.style.marginTop = 6;
            card.style.marginBottom = 6;
            card.Add(Ui.BoldText(d.Name, "t-big"));
            card.Add(Ui.Text(d.Text, "t-soft", "t-wrap"));
            if (d.PickPlace)
            {
                PlaceDef[] streets = Array.FindAll(Catalog.Neighbourhoods, p => !p.IsCorner);
                string[] names = new string[streets.Length];
                for (int i = 0; i < names.Length; i++) names[i] = streets[i].Name;
                card.Add(Ui.Segmented(c, names, i => _chPlace == streets[i].Id, i => { _chPlace = streets[i].Id; UiRoot.MarkDirty(); }, true));
            }
            string place = d.PickPlace ? _chPlace : null;
            card.Add(Ui.Text("Rules: " + string.Join(", ", d.Rules(place).Differences()) + ".", "t-small", "t-wrap"));
            card.Add(Ui.Text(d.Days + " days. Score: " + d.ScoreName + ".", "t-small", "t-wrap"));
            card.Add(Ui.Text("Bronze " + d.ScoreText(d.Bronze) + ", silver " + d.ScoreText(d.Silver) + ", gold " + d.ScoreText(d.Gold) + ". Best so far: " + BestText(c, d) + ".", "t-small", "t-wrap"));
            VisualElement row = Ui.Row();
            row.Add(Ui.Spacer());
            row.Add(ConfirmBtn(c, "Start", "Replace your challenge autosave?", "primary",
                () => c.Runner.StartChallenge(d, place),
                () => c.Runner.Saves.HasAutosave(Modes.Challenge), "Start this challenge. Your Story and Sandbox saves are not touched."));
            card.Add(row);
            root.Add(card);
        }

        // ---------- Goals > Challenge (in place of the chapters) ----------

        private static void BuildChallengeGoals(UiCtx c, VisualElement root)
        {
            ChallengeDef d = c.Sim.Challenge;
            VisualElement card = Ui.Card();
            card.Add(Ui.BoldText(d.Name, "t-big"));
            card.Add(Ui.Text(d.Text, "t-soft", "t-wrap"));
            c.Text(Ui.KeyValue(card, d.ScoreName, "", "Your score as it stands now."), () => d.ScoreText(c.Sim.ChallengeScoreNow()));
            c.Text(Ui.KeyValue(card, "Days left", "", "The challenge ends at midnight of the last day."), () => c.Sim.ChallengeDaysLeft.ToString());
            c.Text(Ui.KeyValue(card, "Next medal", "", "How far the next medal is."), () => NextMedalText(c.Sim));
            if (d.Score == ChallengeScore.AStreak) c.Text(Ui.KeyValue(card, "Cash", "", "Only breaks a tie."), () => Ui.Money(c.Sim.Cash));
            if (d.Score == ChallengeScore.Rating) c.Text(Ui.KeyValue(card, "Guests served", "", "The rating counts from " + Balance.Weekly.RatingGuests + " guests."), () => c.Sim.State.LifetimeServed.ToString());
            root.Add(card);

            for (int m = 1; m <= 3; m++)
            {
                int medal = m;
                VisualElement line = Ui.Col();
                line.style.marginTop = 6;
                line.Add(Ui.Text(ChallengeDef.MedalName(medal) + ": " + d.ScoreText(d.MedalScore(medal)), "t-wrap"));
                VisualElement bar = Ui.Bar(0f, "warm");
                c.BarValue(bar, () => (float)Math.Max(0.0, Math.Min(1.0, c.Sim.ChallengeScoreNow() / d.MedalScore(medal))));
                c.Class(bar, "bar-good", () => d.MedalFor(c.Sim.ChallengeScoreNow()) >= medal);
                line.Add(bar);
                root.Add(line);
            }
            root.Add(Ui.Note("Rules: " + string.Join(", ", c.Sim.Mode.Rules.Differences()) + "."));
            Button result = Ui.Btn("Show the result", () => FloatingView.ShowResultAgain(), "primary");
            c.Visible(result, () => c.Sim.ChallengeFinished);
            root.Add(result);
        }

        private static string NextMedalText(Simulation sim)
        {
            ChallengeDef d = sim.Challenge;
            double score = sim.ChallengeScoreNow();
            int have = d.MedalFor(score);
            if (have >= 3) return "You are at gold.";
            double gap = d.MedalScore(have + 1) - score;
            string far = d.Score == ChallengeScore.CriticStars || d.Score == ChallengeScore.Rating ? gap.ToString("0.0#") + " stars"
                : d.ScoreText(gap);
            return far + " to " + ChallengeDef.MedalName(have + 1).ToLowerInvariant();
        }
    }
}
