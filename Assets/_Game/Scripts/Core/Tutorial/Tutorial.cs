using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One step of the tutorial: a title, what to do, which panel helps, and when it counts as done.</summary>
    public sealed class TutorialStepDef
    {
        public string Title;
        public string Text;
        /// <summary>The place the step is about ("Menu", "Staff", "Hours"...), or null. The UI's "Show me" button opens it.</summary>
        public string Panel;
        public Func<Simulation, bool> Done;
    }

    /// <summary>
    /// The first-days tutorial (RULES §16): 11 steps that tick themselves off when you do the thing.
    /// You can skip a step, end the whole tutorial, or hide the card. Finishing every step pays $50
    /// (a reward, not profit) and the Unity side opens Goals. While it is on, the rival waits until day 5.
    /// </summary>
    public sealed class Tutorial
    {
        public const string FlagInspect = "inspect";
        public const string FlagPrice = "price";
        public const string FlagSpeed = "speed";
        public const string FlagRestock = "restock";
        public const string FlagAd = "ad";

        public static readonly TutorialStepDef[] Steps =
        {
            new TutorialStepDef { Title = "Meet your guests", Text = "Click someone walking by or waiting in line. A card shows what they are doing and how patient they are.", Done = s => s.Tutorial.Has(FlagInspect) },
            new TutorialStepDef { Title = "Serve your first 5 guests", Text = "Your relative cooks on their own. Watch the line at the window. The top bar counts who you served.", Done = s => s.State.LifetimeServed >= Balance.Tutorial.ServeSteps },
            new TutorialStepDef { Title = "Set your own price", Text = "Open Food, Prices and change the hot dog price. Cheaper brings more guests; pricier earns more per sale.", Panel = "Menu", Done = s => s.Tutorial.Has(FlagPrice) },
            new TutorialStepDef { Title = "Speed up time", Text = "Use 2x to 16x at the top right (or keys 1-5). Space pauses.", Done = s => s.Tutorial.Has(FlagSpeed) },
            new TutorialStepDef { Title = "Close the day and restock", Text = "At closing the day fast-forwards to midnight. Read the report, then in Restock order at least one pack, press Confirm restock, then Open tomorrow.", Panel = "Restock", Done = s => s.Tutorial.Has(FlagRestock) },
            new TutorialStepDef { Title = "Look for help", Text = "Open Team, Hire, and put a free note in the window. New applicants arrive the next morning.", Panel = "Staff", Done = s => s.Tutorial.Has(FlagAd) || !string.IsNullOrEmpty(s.State.Staff.PendingAdId) },
            new TutorialStepDef { Title = "Hire someone and schedule them", Text = "Hire a person in Team, then open Hours and click an empty hour on the Grill or Counter row to give them a shift. Then press Confirm new hours.", Panel = "Hours", Done = s => HiredAndScheduled(s) },
            new TutorialStepDef { Title = "Stay open past 17:00", Text = "Your relative stops at 17:00. Schedule your hire into the evening, set a later closing time in Team, Hours, press Confirm new hours, and serve after 17:00.", Panel = "Hours", Done = s => OpenInTheEvening(s) },
            new TutorialStepDef { Title = "Prep ahead", Text = "In Food, Prep ahead, switch the hot dog to Prep ahead. Your cook fills the warmer in quiet moments so guests get served instantly. Old ones get thrown out.", Panel = "Kitchen", Done = s => s.State.Warmer.Get(Catalog.HotDog).PrepAhead },
            new TutorialStepDef { Title = "Add a new drink", Text = "In Food, Recipes, buy the lemonade pitcher ($75). New items bring more guests.", Panel = "Upgrades", Done = s => s.HasLemonade },
            new TutorialStepDef { Title = "Greet a regular", Text = "Five locals come by most days. When a Greet button appears over someone in line, click it to say hello. See who they are in Guests.", Panel = "Regulars", Done = s => s.State.Regulars.Greetings > 0 }
        };

        private readonly HashSet<string> _flags = new HashSet<string>();

        /// <summary>The tutorial card is showing (not finished or ended).</summary>
        public bool On { get; internal set; }
        /// <summary>Index of the current step (0-10).</summary>
        public int Step { get; internal set; }
        /// <summary>The player folded the card away (it keeps ticking).</summary>
        public bool Hidden { get; set; }
        /// <summary>The day the last step was done (0 = not finished; ending it early does not count).</summary>
        public int DoneDay { get; internal set; }

        public Tutorial() { On = true; }

        public TutorialStepDef Current { get { return On && Step >= 0 && Step < Steps.Length ? Steps[Step] : null; } }

        public bool Has(string flag) { return _flags.Contains(flag); }

        /// <summary>Remember that the player did something a step waits for (clicked a guest, changed a price...).</summary>
        internal void Note(string flag) { _flags.Add(flag); }

        private static bool HiredAndScheduled(Simulation s)
        {
            List<Employee> people = s.State.Staff.People;
            for (int i = 0; i < people.Count; i++) if (!people[i].IsRelative && s.State.Staff.Schedule.HoursOf(people[i].Id) > 0) return true;
            return false;
        }

        private static bool OpenInTheEvening(Simulation s)
        {
            GameClock c = s.Clock;
            return s.Phase == DayPhase.Open && !c.Closed && c.Minute >= Balance.Tutorial.EveningMinute && c.CloseMinute > 17 * 60
                && s.State.Staff.OnDuty(Math.Min(23, (int)Math.Floor(c.Hour)), s.HasFryer).Count > 0;
        }

        /// <summary>Tick off the current step (and the ones after it that are already done). Pays $50 after the last one.</summary>
        internal void Check(Simulation sim)
        {
            for (int guard = 0; guard < Steps.Length && On; guard++)
            {
                TutorialStepDef s = Current;
                if (s == null || !s.Done(sim)) return;
                Advance(sim, false);
            }
        }

        /// <summary>Go to the next step. After the last step the tutorial is finished and pays its reward.</summary>
        internal void Advance(Simulation sim, bool skipped)
        {
            if (!On) return;
            Step++;
            if (Step < Steps.Length)
            {
                if (!skipped) sim.Events.RaiseNotice("Tutorial: done! Next: " + Steps[Step].Title + ".");
                return;
            }
            Step = Steps.Length;
            On = false;
            DoneDay = sim.Day;
            sim.State.Wallet.Add(Balance.Tutorial.Reward);
            sim.State.Ledger.Rewards += Balance.Tutorial.Reward;
            sim.Events.RaiseNotice("Tutorial complete! Here is $" + Balance.Tutorial.Reward.ToString("0") + " to spend. Your goals are in the Goals window.");
            sim.Events.RaiseTutorialFinished();
        }

        /// <summary>Stop the tutorial for good (no reward).</summary>
        internal void End(Simulation sim)
        {
            if (!On) return;
            On = false;
            sim.Events.RaiseNotice("Tutorial ended. Your goals are in the Goals window.");
        }

        internal void Save(SaveState s)
        {
            TutorialSave t = new TutorialSave { On = On, Step = Step, Hidden = Hidden, DoneDay = DoneDay };
            List<string> f = new List<string>(_flags);
            f.Sort(StringComparer.Ordinal);
            t.Flags.AddRange(f);
            s.Tutorial = t;
        }

        internal void Load(SaveState s)
        {
            _flags.Clear();
            if (s.Tutorial == null)
            {
                // a save from before the tutorial existed: only a brand-new first day gets it
                On = s.Day <= 1;
                Step = 0;
                Hidden = false;
                DoneDay = 0;
                return;
            }
            Step = Math.Max(0, Math.Min(Steps.Length, s.Tutorial.Step));
            On = s.Tutorial.On && Step < Steps.Length;
            Hidden = s.Tutorial.Hidden;
            DoneDay = Math.Max(0, s.Tutorial.DoneDay);
            for (int i = 0; i < s.Tutorial.Flags.Count; i++) if (!string.IsNullOrEmpty(s.Tutorial.Flags[i])) _flags.Add(s.Tutorial.Flags[i]);
        }
    }
}
