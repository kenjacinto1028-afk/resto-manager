using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Cafe.Core
{
    /// <summary>Whose story it is. The order is the order of priority when several cards are ready (step 8.1).</summary>
    public enum StoryGroup { Family, Rivals, Town, Regulars, Staff }

    public sealed class StoryOption
    {
        public string Label, Detail, Reply, Flag, NeedsCard, Keep;
        public string[] Effects;
    }

    public sealed class StoryCard
    {
        /// <summary>Saved. Never rename or reuse.</summary>
        public string Id;
        /// <summary>A regular id, "relative", "paper", "staff", "pair", or a rival.</summary>
        public string Who;
        public int Gap, Chapter;                         // Chapter 0 = the usual one
        public string AfterCard, AfterFlag, Needs;       // null = none
        public bool Post;
        public string Text;
        public StoryOption[] Options;
        public StoryArc Arc { get; internal set; }
        public int Order { get; internal set; }          // place in the data (the last tie-breaker)
    }

    public sealed class StoryArc
    {
        public string Id, Title;
        public StoryCard[] Cards;
        public StoryGroup Group;
        /// <summary>Everyone who speaks in it, in order.</summary>
        public string[] People;
    }

    /// <summary>The story cards. The texts are in StoryCards.cs, generated from docs/specs/stories/story-cards.json.</summary>
    public static partial class StoryCards
    {
        private static Dictionary<string, StoryCard> _byId;

        public static StoryCard Card(string id)
        {
            if (_byId == null)
            {
                Dictionary<string, StoryCard> map = new Dictionary<string, StoryCard>(StringComparer.Ordinal);
                int order = 0;
                for (int i = 0; i < All.Length; i++)
                    for (int k = 0; k < All[i].Cards.Length; k++) { All[i].Cards[k].Order = order++; map[All[i].Cards[k].Id] = All[i].Cards[k]; }
                _byId = map;
            }
            StoryCard c;
            return id != null && _byId.TryGetValue(id, out c) ? c : null;
        }

        public static StoryArc Arc(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }

        private static StoryArc A(string id, string title, params StoryCard[] cards)
        {
            StoryArc a = new StoryArc { Id = id, Title = title, Cards = cards, Group = GroupOf(cards[0].Who) };
            List<string> people = new List<string>();
            foreach (StoryCard c in cards) { c.Arc = a; if (!people.Contains(c.Who)) people.Add(c.Who); }
            a.People = people.ToArray();
            return a;
        }

        private static StoryCard C(string id, string who, int gap, string after, string flag, string needs, int chapter, bool post, string text, params StoryOption[] options)
        {
            return new StoryCard { Id = id, Who = who, Gap = gap, AfterCard = after, AfterFlag = flag, Needs = needs, Chapter = chapter, Post = post, Text = text, Options = options };
        }

        private static StoryOption O(string label, string detail, string reply, string flag, string needsCard, string keep, params string[] effects)
        {
            return new StoryOption { Label = label, Detail = detail, Reply = reply, Flag = flag, NeedsCard = needsCard, Keep = keep, Effects = effects };
        }

        public static StoryGroup GroupOf(string who)
        {
            if (RegularCatalog.ById(who) != null) return StoryGroup.Regulars;
            if (who == "relative") return StoryGroup.Family;
            if (who == "paper") return StoryGroup.Town;
            return who == "staff" || who == "pair" ? StoryGroup.Staff : StoryGroup.Rivals;
        }

        public static string PersonName(string who)
        {
            RegularDef d = RegularCatalog.ById(who);
            if (d != null) return d.Name;
            switch (who)
            {
                case "relative": return "Your relative";
                case "paper": return Newspaper;
                case "staff": case "pair": return "Your team";
                case "marco": return "Marco";
                case "bigbun": return "Big Bun";
                case "tina": return "Tina";
                case "aurelie": return "Aurelie";
                case "quicktrack": return "Marge";
                case "velvet": return "Laurent";
                default: return who;
            }
        }

        private const string Newspaper = "The Daily Bite";

        // ---------- effects and money ----------

        private static readonly Regex Known = new Regex(
            @"^(\$[+-]\d+|h\+1(:\w+)?|(pull|rate\+)\d+\.\d+x\d+|morale\+\d+|clean[+-]\d+|(away|back)\d+:\w+|hire:\w+" +
            @"|bond[+-]\d+|xp:B:\d+|mor:A[+-]\d+|off:A|loan:A:\d+|dream:\w+|mood[+-]\d+|marco:\w+|dish:\w+|festival:\w+|change:\w+:\w+)$");

        /// <summary>Is this a code the game knows? The ones for steps 8.4-8.6 do nothing yet.</summary>
        public static bool Knows(string effect) { return Known.IsMatch(effect); }

        /// <summary>x1 up to 4 chapters done, x3 with 5 or 6, x8 from 7.</summary>
        public static int SizeFactor(int chapters)
        {
            return chapters >= Balance.Stories.HugeFromChapters ? Balance.Stories.HugeFactor : chapters >= Balance.Stories.BigFromChapters ? Balance.Stories.BigFactor : 1;
        }

        private static bool IsFixed(StoryCard c, int option)
        {
            if (c.Id == Balance.Stories.FixedFirstOptionCard) return option == 0;
            return Array.IndexOf(Balance.Stories.FixedCards, c.Id) >= 0;
        }

        private static int Scale(int amount, int factor)
        {
            if (factor == 1 || amount == 0) return amount;
            int step = Balance.Stories.MoneyStep;
            return Math.Sign(amount) * Math.Max(step, (int)Math.Floor(Math.Abs(amount) * factor / (double)step + 0.5) * step);
        }

        /// <summary>The money of a choice at this size: below 0 = you pay, above 0 = you get.</summary>
        public static int Money(StoryCard c, int option, int factor)
        {
            int sum = 0;
            foreach (string e in c.Options[option].Effects)
                if (e[0] == '$') sum += int.Parse(e.Substring(1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
                else if (e.StartsWith("loan:", StringComparison.Ordinal)) sum -= int.Parse(e.Substring(e.LastIndexOf(':') + 1), CultureInfo.InvariantCulture);   // lent now, back later
            return Scale(sum, IsFixed(c, option) ? 1 : factor);
        }

        /// <summary>A staff card's words with the first names filled in (step 8.3).</summary>
        public static string Named(string text, string a, string b)
        {
            if (a != null) text = text.Replace("{A}", a);
            return b == null ? text : text.Replace("{B}", b);
        }

        public static string Dollars(int amount) { return "$" + Math.Abs(amount).ToString("#,0", CultureInfo.InvariantCulture); }

        private static readonly Regex Figure = new Regex(@"\$(\d+(?:,\d{3})*)");

        /// <summary>A choice's words with the amounts as they are at this size.</summary>
        public static string Words(StoryCard c, int option, string text, int factor)
        {
            if (factor == 1 || IsFixed(c, option) || Money(c, option, 1) == 0) return text;
            return Figure.Replace(text, m => Dollars(Scale(int.Parse(m.Groups[1].Value.Replace(",", ""), CultureInfo.InvariantCulture), factor)));
        }

        /// <summary>The detail line: always shows what you pay or get.</summary>
        public static string Detail(StoryCard c, int option, int factor)
        {
            string d = c.Options[option].Detail;
            int money = Money(c, option, factor);
            if (money == 0 || Figure.IsMatch(d)) return Words(c, option, d, factor);
            return d + " (" + (money < 0 ? "-" : "+") + Dollars(money) + ")";
        }
    }
}
