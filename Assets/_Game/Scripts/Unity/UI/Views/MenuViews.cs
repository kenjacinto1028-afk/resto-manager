using System.Collections.Generic;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Menu window: the prices table with a detail card per dish, and the Known as tab.
    public static partial class GameWindows
    {
        private static IEnumerable<MenuItemDef> OwnedItems()
        {
            Simulation sim = Sim;
            for (int i = 0; i < Catalog.Items.Length; i++) if (sim.OwnsItem(Catalog.Items[i].Id)) yield return Catalog.Items[i];
        }

        /// <summary>Step 1.2: " · in season (spring)" or " · back in Winter" for seasonal items.</summary>
        private static string SeasonNote(Simulation sim, MenuItemDef d)
        {
            if (sim.PowerCutText(d.Id) != null) return " · " + sim.PowerCutText(d.Id).ToLowerInvariant() + " (not sold now)";   // step 4.5
            if (d.OnlyIn == null) return "";
            string out_ = sim.OutOfSeasonText(d.Id);
            return out_ != null ? " · " + out_.ToLowerInvariant() + " (not sold now)" : " · in season, " + Calendar.Name(d.OnlyIn.Value).ToLowerInvariant() + " only";
        }

        /// <summary>Menu pack 6: " · mild" or " · hot" for a spicy dish that is not Medium.</summary>
        private static string SpiceNote(Simulation sim, MenuItemDef d)
        {
            if (!d.Spicy || sim.SpiceOf(d.Id) == SpiceLevel.Medium) return "";
            return sim.SpiceOf(d.Id) == SpiceLevel.Mild ? " · mild" : " · hot";
        }

        private static VisualElement SpiceChoice(UiCtx c, string id)
        {
            SpiceLevel[] levels = { SpiceLevel.Mild, SpiceLevel.Medium, SpiceLevel.Hot };
            string[] tips =
            {
                "Nobody finds it too hot, but guests pick it a little less often.",
                "The usual heat. Nothing special happens.",
                "Guests want a drink more often. 1 in " + (int)System.Math.Round(1.0 / Balance.Spice.TooHotChance) + " find it too hot (rating "
                    + Balance.Spice.TooHotRating.ToString("0.0") + "), the others love it (rating +" + Balance.Spice.LoveHotRating.ToString("0.0") + "). A Thai iced tea with the order stops anyone finding it too hot."
            };
            VisualElement seg = Ui.Segmented(c, new[] { "Mild", "Medium", "Hot" }, k => c.Sim.SpiceOf(id) == levels[k], k => c.Sim.SetSpice(id, levels[k]), true);
            int at = 0;
            foreach (VisualElement button in seg.Children()) Tooltip.Add(button, tips[at++]);
            return seg;
        }

        /// <summary>Menu pack 6: one row per spicy dish you own with Mild, Medium and Hot. Hidden while you own none.</summary>
        private static void BuildSpiceLevels(UiCtx c, VisualElement root)
        {
            VisualElement card = Ui.Card();
            card.Add(Ui.TitleText("Spice levels", "food-head"));
            card.Add(Ui.Text("Choose how hot each dish is made. Changing it is free.", "t-small", "t-soft", "t-wrap"));
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (!d.Spicy) continue;
                string id = d.Id;
                VisualElement row = Ui.Row("food-spice");
                row.Add(Ui.Text(d.Name, "t-small", "t-wrap", "food-fill"));
                row.Add(SpiceChoice(c, id));
                c.Visible(row, () => c.Sim.OwnsItem(id));
                card.Add(row);
            }
            Label range = Ui.Text("", "t-small", "t-wrap");
            c.Text(range, () => c.Sim.SpiceRangeOn
                ? "One mild and one hot main: Thai is wanted " + Ui.Pct(Balance.Spice.RangeWeight - 1.0) + " more"
                : "Tip: offer one mild and one hot main, so there is something for everyone.");
            card.Add(range);
            c.Visible(card, () =>
            {
                for (int i = 0; i < Catalog.Items.Length; i++) if (Catalog.Items[i].Spicy && c.Sim.OwnsItem(Catalog.Items[i].Id)) return true;
                return false;
            });
            root.Add(card);
        }

        private static double PortionCost(Simulation sim, MenuItemDef d) { return sim.PortionCost(d); }   // step 6.13: the rule moved to Core

        private static int Portions(Simulation sim, MenuItemDef d) { return d.Uses == null ? sim.State.Stock.Qty(d.Id) : sim.Avail(d.Id); }

        /// <summary>Step 3.7: what you are known for, with the last 7 days' share of each cuisine.</summary>
        private static void BuildKnownAs(UiCtx c, VisualElement root)
        {
            VisualElement card = Ui.Card();
            Label head = Ui.TitleText("", "food-head");
            c.Text(head, () => c.Sim.KnownAsName.Length > 0 ? "Known as: " + c.Sim.KnownAsName : "Not known for anything yet");
            card.Add(head);
            Label hint = Ui.Text("", "t-wrap");
            c.Text(hint, () => c.Sim.KnownAsHint());
            card.Add(hint);
            Label effect = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(effect, () => c.Sim.KnownAsEffectText());
            c.Visible(effect, () => c.Sim.KnownAsEffectText().Length > 0);
            card.Add(effect);

            Label share = Ui.Text("Sales by cuisine, last " + Balance.Cuisine.MixDays + " days", "tbl-sub", "food-share");
            card.Add(share);
            VisualElement cols = Ui.Row("food-cols");
            VisualElement left = Ui.Col("food-col"), right = Ui.Col("food-col");
            cols.Add(left);
            cols.Add(right);
            for (int i = 0; i < Catalog.Cuisines.Length; i++)
            {
                string cuisine = Catalog.Cuisines[i];
                VisualElement row = Ui.Row("food-mix");
                row.Add(Ui.Text(Catalog.CuisineNames[i], "t-small", "food-mix-name"));
                VisualElement bar = Ui.Bar(0f, "warm");
                c.BarValue(bar, () => (float)c.Sim.CuisineShare(cuisine));
                row.Add(bar);
                Label pct = Ui.Text("", "t-small", "t-right", "food-mix-pct");
                c.Text(pct, () => Ui.Pct(c.Sim.CuisineShare(cuisine)));
                row.Add(pct);
                (i < (Catalog.Cuisines.Length + 1) / 2 ? left : right).Add(row);
            }
            card.Add(cols);
            c.Visible(card, () => c.Sim.AtRestaurant);
            root.Add(card);
        }

        /// <summary>Step 5.3: this week's three choices for the chef's special. Shown once you own the recipe.</summary>
        private static void BuildSpecial(UiCtx c, VisualElement root)
        {
            if (!c.Sim.SpecialUnlocked || c.Sim.SpecialOffers.Count == 0) return;
            VisualElement card = Ui.Card("food-special");
            card.Add(Ui.TitleText("Chef's special", "food-head"));
            Label when = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(when, () => !c.Sim.CanChooseSpecial ? "Set for this week. New choices on Sunday night."
                : "Pick one. You can change it until the end of " + WeekDayWord(c.Sim.State.MenuMix.Chef.Until) + ".");
            card.Add(when);
            foreach (string offer in c.Sim.SpecialOffers)
            {
                string id = offer;
                MenuItemDef d = Catalog.Item(id);
                VisualElement row = Ui.Row("food-rule");
                Button b = Ui.Btn("", () => c.Sim.SetSpecial(id), "");
                b.AddToClassList("btn-small");
                b.AddToClassList("food-pick");
                b.Add(Ui.Text("Pick", "btn-label"));
                c.BtnText(b, () => c.Sim.SpecialPick == id ? "Picked" : "Pick");
                c.Enabled(b, () => c.Sim.SpecialBlockReason(id) == null);
                c.Class(b, "btn-warm", () => c.Sim.SpecialPick == id);
                Tooltip.Add(b, () => c.Sim.SpecialBlockReason(id) ?? "It keeps the price and the on/off switch of the special before.");
                row.Add(b);
                row.Add(Ui.Text(SpecialText(d), "t-small", "t-wrap", "food-fill"));
                card.Add(row);
            }
            root.Add(card);
        }

        private static string SpecialText(MenuItemDef d)
        {
            string[] uses = new string[d.Uses.Length];
            for (int i = 0; i < uses.Length; i++) uses[i] = Catalog.PluralName(d.Uses[i]);
            return d.Name.Substring(d.Name.IndexOf(':') + 2) + " (" + string.Join(", ", uses) + ")" + (d.Vegetarian ? ", vegetarian" : "");
        }

        private static string WeekDayWord(int day)
        {
            string[] names = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
            return names[(day - 1) % names.Length];
        }

        /// <summary>Step 5.3: what you are known for, and what Bistro and Fine dining ask for.</summary>
        private static void BuildKnownAsTab(UiCtx c, VisualElement root)
        {
            BuildKnownAs(c, root);
            if (!c.Sim.AtRestaurant)
            {
                VisualElement none = Ui.Card("tbl-empty-box");
                none.Add(Ui.Text("A restaurant can become known for a cuisine. The stand cannot.", "t-wrap", "t-center"));
                none.Add(Ui.Btn("Find a restaurant", () => c.Root.Windows.Open(City, "map"), "primary"));
                root.Add(none);
            }
            if (c.Sim.State.UnlockChapters < Balance.Chef.UnlockChapters) { root.Add(Ui.Note("Two special names, Bistro and Fine dining, open when Chapter " + Balance.Chef.UnlockChapters + " is done.")); return; }
            if (!c.Sim.AtRestaurant) return;
            VisualElement pair = Ui.Row("food-cols", "food-pair");
            BuildChecklist(c, pair, "Bistro", MenuMixState.Bistro);
            BuildChecklist(c, pair, "Fine dining", MenuMixState.FineDining);
            root.Add(pair);
            root.Add(Ui.Note("Checked at midnight. An earned label is lost after " + Balance.Chef.LoseAfterNights + " nights in a row of missing a rule. Fine dining comes first."));
        }

        private static void BuildChecklist(UiCtx c, VisualElement root, string title, string label)
        {
            VisualElement card = Ui.Card("food-col");
            Label head = Ui.TitleText("", "food-head");
            c.Text(head, () => title + (c.Sim.KnownAsLabel == label ? " (yours)" : ""));
            card.Add(head);
            card.Add(Ui.Text(c.Sim.EarnedEffectText(label), "t-small", "t-soft", "t-wrap"));
            int count = c.Sim.LabelRules(label).Count;
            for (int i = 0; i < count; i++)
            {
                int at = i;
                VisualElement row = Ui.Row("food-rule");
                VisualElement mark = LivePill(c, () => c.Sim.LabelRules(label)[at].Met ? "Done" : "Not yet",
                    () => c.Sim.LabelRules(label)[at].Met ? "good" : "warm");
                mark.AddToClassList("food-mark");
                row.Add(mark);
                Label text = Ui.Text("", "t-small", "t-wrap", "food-fill");
                c.Text(text, () => { LabelRule r = c.Sim.LabelRules(label)[at]; return r.Met ? r.Text : r.Text + ". Now: " + r.Now; });
                row.Add(text);
                card.Add(row);
            }
            root.Add(card);
        }

        /// <summary>A chip whose words and colour follow the game. An empty text hides it.</summary>
        private static VisualElement LivePill(UiCtx c, System.Func<string> text, System.Func<string> kind)
        {
            VisualElement pill = Ui.Chip(text(), null, kind());
            c.Add(() =>
            {
                string s = text(), k = kind();
                Ui.SetChipText(pill, s);
                Ui.Show(pill, s.Length > 0);
                pill.EnableInClassList("chip-good", k == "good");
                pill.EnableInClassList("chip-warm", k == "warm");
                pill.EnableInClassList("chip-bad", k == "bad");
                pill.EnableInClassList("chip-cool", k == "cool");
            });
            return pill;
        }

        private static int SoldYesterday(Simulation sim, string itemId)
        {
            if (sim.LastReport == null) return -1;
            int n;
            sim.LastReport.SoldByItem.TryGetValue(itemId, out n);
            return n;
        }

        private static bool LeftLow(Simulation sim, MenuItemDef d)
        {
            int left = Portions(sim, d);
            return left > 0 && left < System.Math.Max(8, SoldYesterday(sim, d.Id));
        }

        private static double Keep(Simulation sim, MenuItemDef d) { return sim.State.Prices.Get(d.Id) - PortionCost(sim, d); }

        /// <summary>Nothing left, so what a portion costs is not known until you order again.</summary>
        private static bool CostUnknown(Simulation sim, MenuItemDef d) { return PortionCost(sim, d) <= 0 && Portions(sim, d) == 0; }

        private static string DishLine(Simulation sim, MenuItemDef d)
        {
            return (sim.SwitchedOff(d.Id) ? "Off the menu · " : "") + Catalog.CuisineName(d.Cuisine) + " · fair " + Ui.Money(d.DefaultPrice)
                + (OwnDishState.IsOwnId(d.Id) ? " · own" : "") + (sim.SpecialPick == d.Id ? " · chef's special" : "") + (sim.HasMedal(d.Id) ? " · cook-off medal" : "")
                + SpiceNote(sim, d) + SeasonNote(sim, d) + (sim.DearIngredientCost(d.Id) != null ? " · dear now" : "")
                + (sim.PriceUpBlockReason(sim.State.Prices.Get(d.Id)) != null ? " · at the price limit" : "");
        }

        private static VisualElement PriceStepper(UiCtx c, MenuItemDef d)
        {
            return Ui.Stepper(c,
                () => Ui.Money(c.Sim.State.Prices.Get(d.Id)),
                () => c.Sim.StepPrice(d.Id, -1),
                () => c.Sim.StepPrice(d.Id, 1),
                () => c.Sim.State.Prices.Get(d.Id) > d.MinPrice + 1e-9,
                () => c.Sim.State.Prices.Get(d.Id) < d.MaxPrice - 1e-9 && c.Sim.PriceUpBlockReason(c.Sim.State.Prices.Get(d.Id)) == null,
                "Cheaper", "Pricier. Steps of $0.25.");
        }

        private static void BuildPrices(UiCtx c, VisualElement root)
        {
            VisualElement head = Ui.Row("wrap", "food-top");
            VisualElement slots = LivePill(c, () => "Menu " + c.Sim.MenuCount + (c.Sim.OwnsHere ? "" : " / " + c.Sim.MenuSlots), () => "");   // step 3.7
            c.Visible(slots, () => c.Sim.AtRestaurant);
            Tooltip.Add(slots, () => c.Sim.OwnsHere ? "Your own building: no limit on the menu." : "A restaurant kitchen can offer " + c.Sim.MenuSlots + " items. Switch items off to make room for new ones.");
            head.Add(slots);
            VisualElement label = LivePill(c, () => "Price label: " + c.Sim.PriceLabel + " (" + c.Sim.State.Prices.LabelRatio(c.Sim.HasFryer).ToString("0.00") + "x fair)", () => "");
            Tooltip.Add(label, "Passersby judge your prices at a glance. Cheap and Fair bring more people; Pricey and Steep bring fewer but earn more per sale.");
            head.Add(label);
            root.Add(head);
            BuildSpecial(c, root);   // step 5.3

            DataTable<MenuItemDef> t = new DataTable<MenuItemDef>("menu.prices") { Empty = "Nothing on the menu yet.", DetailFirst = true, MaxRows = 150 };
            t.Search = d => d.Name;
            t.Filter("All", d => true);   // step 3.7
            t.Filter("Running low", d => !c.Sim.SwitchedOff(d.Id) && (Portions(c.Sim, d) == 0 || LeftLow(c.Sim, d)));
            for (int i = 0; i < Catalog.Cuisines.Length; i++)
            {
                string cuisine = Catalog.Cuisines[i];
                t.Filter(Catalog.CuisineNames[i], d => d.Cuisine == cuisine);
            }
            if (c.Sim.OwnDishes.Count > 0) t.Filter("Mine", d => OwnDishState.IsOwnId(d.Id));   // step 6.14
            for (int i = 0; i < DietNeeds.Length; i++)   // step 5B.3
            {
                string need = DietNeeds[i];
                t.Filter(DietLetters[i], d => !d.IsDrink && Simulation.Fits(d.Id, need));
            }
            if (c.Sim.MasteryOn) t.Filter("Not mastered yet", d => !d.IsDrink && !c.Sim.IsMastered(d.Id));   // step 11.2
            t.Dim = d => c.Sim.SwitchedOff(d.Id);
            t.Col(new Column<MenuItemDef>("Dish") { SortKey = d => d.Name, Cell = (cx, d) => StockNameCell(cx, Ui.DishPic(d.Id), d.Name, () => DishLine(cx.Sim, d), () => cx.Sim.IsSignature(d.Id)) });
            t.Col(new Column<MenuItemDef>("Price", 150)
            {
                SortKey = d => c.Sim.State.Prices.Get(d.Id),
                DescFirst = true,
                Tip = "What guests pay. Steps of $0.25.",
                Cell = (cx, d) => PriceStepper(cx, d)
            });
            t.Col(new Column<MenuItemDef>("You keep", 90)
            {
                Right = true,
                DescFirst = true,
                SortKey = d => Keep(c.Sim, d),
                Tip = "Price minus cost: what you keep from each sale (before wages).",
                Cell = (cx, d) =>
                {
                    Label l = Ui.Bold(Ui.Text("", "t-right"));
                    cx.Text(l, () => CostUnknown(cx.Sim, d) ? "-" : Ui.Money(Keep(cx.Sim, d)));
                    cx.Class(l, "t-good", () => Keep(cx.Sim, d) >= 0);
                    cx.Class(l, "t-bad", () => Keep(cx.Sim, d) < 0);
                    return l;
                }
            });
            t.Col(new Column<MenuItemDef>("Sold yesterday", 108)
            {
                Right = true,
                DescFirst = true,
                SortKey = d => SoldYesterday(c.Sim, d.Id),
                Text = d => SoldYesterday(c.Sim, d.Id) < 0 ? "-" : SoldYesterday(c.Sim, d.Id).ToString()
            });
            t.Col(new Column<MenuItemDef>("Left", 90)
            {
                Right = true,
                DescFirst = true,
                SortKey = d => Portions(c.Sim, d),
                Tip = "Portions on hand (for a dish: how many the ingredients make).",
                Cell = (cx, d) => LivePill(cx,
                    () => Portions(cx.Sim, d) == 0 ? "Sold out" : LeftLow(cx.Sim, d) ? Portions(cx.Sim, d) + " low" : Portions(cx.Sim, d).ToString(),
                    () => Portions(cx.Sim, d) == 0 ? "bad" : LeftLow(cx.Sim, d) ? "warm" : "good")
            });
            if (c.Sim.MasteryOn) t.Col(new Column<MenuItemDef>("Mastery", 90)
            {
                DescFirst = true,
                SortKey = d => d.IsDrink ? -1 : c.Sim.MasterySold(d.Id),
                Tip = "The more you sell a food, the better your kitchen gets at it. Levels go up at midnight.",
                Cell = (cx, d) => d.IsDrink ? (VisualElement)Ui.Text("-", "t-soft") : MasteryStars(cx, d.Id)
            });
            t.Detail(d => d.Id, BuildDishDetail);
            VisualElement table = t.Build(c, OwnedItems);
            table.AddToClassList("food-prices");
            root.Add(table);
            BuildSpiceLevels(c, root);   // menu pack 6
            root.Add(Ui.Note("Chili dog and loaded fries are priced in Kitchen, Specials board. Opening hours are in Team, Hours."));
        }

        /// <summary>"cheap", "fair" or "pricey": this dish's price against its fair price (the price label's limits).</summary>
        private static string PriceWord(Simulation sim, MenuItemDef d)
        {
            double ratio = sim.State.Prices.Get(d.Id) / d.DefaultPrice;
            return ratio < Balance.Menu.LabelBudgetBelow ? "cheap" : ratio > Balance.Menu.LabelPremiumAbove ? "pricey" : "fair";
        }

        /// <summary>Cheap, fair and pricey as three coloured pieces, with a knob at your price (0.5x to 1.5x the fair price).</summary>
        private static VisualElement PriceBar(UiCtx c, MenuItemDef d)
        {
            const double low = 0.5, high = 1.5;
            VisualElement box = Ui.Col("food-scale");
            VisualElement track = Ui.Row("food-scale-track");
            double[] ends = { low, Balance.Menu.LabelBudgetBelow, Balance.Menu.LabelPremiumAbove, high };
            string[] kinds = { "cheap", "fair", "pricey" };
            for (int i = 0; i < kinds.Length; i++)
            {
                VisualElement seg = Ui.El("food-seg", "food-seg-" + kinds[i]);
                seg.style.flexGrow = (float)(ends[i + 1] - ends[i]);
                track.Add(seg);
            }
            box.Add(track);
            VisualElement knob = Ui.El("food-knob");
            c.Add(() =>
            {
                double at = (c.Sim.State.Prices.Get(d.Id) / d.DefaultPrice - low) / (high - low);
                knob.style.left = new Length((float)System.Math.Max(0, System.Math.Min(1, at)) * 100f, LengthUnit.Percent);
            });
            box.Add(knob);
            VisualElement words = Ui.Row("food-scale-words");
            words.Add(Ui.Text("Cheap", "tbl-sub"));
            words.Add(Ui.Spacer());
            words.Add(Ui.Text("Fair", "tbl-sub"));
            words.Add(Ui.Spacer());
            words.Add(Ui.Text("Pricey", "tbl-sub"));
            box.Add(words);
            return box;
        }

        private const string TipSoldOut = "Nothing left to sell. Order more tonight, or rush some in.", TipLoss = "You lose money on every sale. Raise the price.";

        private static string DishTip(Simulation sim, MenuItemDef d)
        {
            double? dear = sim.DearIngredientCost(d.Id);
            if (dear != null) return "The market is up: buying the ingredients tonight costs at least " + Ui.Money(dear.Value) + " a portion, more than "
                + Ui.Pct(Balance.Market.DearShare) + " of your price. You could raise the price or look at Stock, Market.";
            if (Portions(sim, d) == 0) return TipSoldOut;
            if (Keep(sim, d) < 0) return TipLoss;
            return null;
        }

        /// <summary>Step 11.2: four small stars, one per mastery level.</summary>
        private static VisualElement MasteryStars(UiCtx c, string id)
        {
            VisualElement stars = Ui.Row("stars");
            for (int i = 0; i < MasteryState.MaxLevel; i++) stars.Add(Ui.Icon("star", "off"));
            c.Add(() =>
            {
                int at = 0, level = c.Sim.MasteryLevel(id);
                foreach (VisualElement star in stars.Children()) star.EnableInClassList("off", at++ >= level);
            });
            Tooltip.Add(stars, () => Balance.Mastery.Names[c.Sim.MasteryLevel(id)] + ". " + c.Sim.MasteryProgressText(id) + ".");
            return stars;
        }

        /// <summary>Step 11.2: the mastery bar and the signature dish on the card of a food.</summary>
        private static void BuildMastery(UiCtx c, MenuItemDef d, VisualElement root)
        {
            string id = d.Id;
            if (c.Sim.MasteryOn)
            {
                root.Add(Ui.SectionTitle("Mastery"));
                VisualElement head = Ui.Row("mastery-head");
                head.Add(MasteryStars(c, id));
                Label level = Ui.BoldText("", "mastery-name");
                c.Text(level, () => Balance.Mastery.Names[c.Sim.MasteryLevel(id)]);
                head.Add(level);
                root.Add(head);
                VisualElement bar = Ui.Bar(0f, "warm");
                bar.AddToClassList("mastery-bar");
                c.BarValue(bar, () =>
                {
                    int next = c.Sim.MasteryLevel(id) + 1;
                    return next > MasteryState.MaxLevel ? 1f : (float)c.Sim.MasterySold(id) / Balance.Mastery.Sold[next];
                });
                root.Add(bar);
                Label progress = Ui.Text("", "t-small", "t-wrap");
                c.Text(progress, () => c.Sim.MasteryProgressText(id));
                root.Add(progress);
                Label gives = Ui.Text("", "t-small", "t-soft", "t-wrap");
                c.Text(gives, () =>
                {
                    int now = c.Sim.MasteryLevel(id);
                    return now >= MasteryState.MaxLevel ? "Gives: " + Simulation.MasteryGives(now) + "."
                        : Balance.Mastery.Names[now + 1] + " gives: " + Simulation.MasteryGives(now + 1) + ".";
                });
                root.Add(gives);
            }

            VisualElement chip = Ui.Chip("Signature dish", "star", "warm");
            chip.AddToClassList("mastery-chip");
            c.Visible(chip, () => c.Sim.IsSignature(id));
            root.Add(chip);
            Label does = Ui.Text("", "t-small", "t-wrap");
            c.Text(does, () => c.Sim.OwnerHas(OwnerCatalog.Chef5)
                ? "Quality +" + Balance.Owner.SignatureQuality.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + ", picked " + Balance.Owner.SignatureWeight.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "x as often."
                : "Guests pick it " + Balance.Mastery.SignatureWeight.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "x as often.");
            c.Visible(does, () => c.Sim.IsSignature(id));
            root.Add(does);
            Button pick = Ui.Btn("Make signature dish", () => { c.Sim.SetSignature(id); UiRoot.MarkDirty(); }, "", "star");
            VisualElement why = Ui.Why(c, pick, () => c.Sim.SignatureBlockReason(id));
            c.Visible(why, () => !c.Sim.IsSignature(id) && (c.Sim.OwnerHas(OwnerCatalog.Chef5) || c.Sim.IsMastered(id)));
            root.Add(why);
            Label hint = Ui.Text("Master it to make it your signature dish.", "t-small", "t-soft", "t-wrap");
            c.Visible(hint, () => c.Sim.MasteryOn && !c.Sim.IsMastered(id) && !c.Sim.OwnerHas(OwnerCatalog.Chef5));
            root.Add(hint);
        }

        private static void BuildDishDetail(UiCtx c, MenuItemDef d, VisualElement root)
        {
            string id = d.Id;
            root.Add(Ui.Hero(Ui.DishPic(id)));
            root.Add(Ui.TitleText(d.Name, "detail-title"));
            Label lead = Ui.Lead("");
            c.Text(lead, () => "Guests call this price " + PriceWord(c.Sim, d) + ".");
            root.Add(lead);
            root.Add(PriceBar(c, d));
            VisualElement big = Ui.Big3(c,
                ("Price", () => Ui.Money(c.Sim.State.Prices.Get(id))),
                ("Costs you", () => CostUnknown(c.Sim, d) ? "-" : Ui.Money(PortionCost(c.Sim, d))),
                ("You keep", () => CostUnknown(c.Sim, d) ? "-" : Ui.Money(Keep(c.Sim, d))));
            VisualElement keepBox = null;
            foreach (VisualElement child in big.Children()) keepBox = child;
            c.Class(keepBox, "good", () => Keep(c.Sim, d) >= 0);
            root.Add(big);
            foreach (string text in new[] { TipSoldOut, TipLoss })
            {
                VisualElement tip = Ui.Tip(text);
                c.Visible(tip, () => DishTip(c.Sim, d) == text);
                root.Add(tip);
            }
            Label limit = Ui.Text("", "why", "t-wrap");
            c.Text(limit, () => c.Sim.PriceUpBlockReason(c.Sim.State.Prices.Get(id)) ?? "");
            c.Visible(limit, () => c.Sim.PriceUpBlockReason(c.Sim.State.Prices.Get(id)) != null);
            root.Add(limit);

            // the most useful next step; it changes while the card is open
            RushDef rush = Catalog.RushFor(id);
            System.Func<bool> low = () => Portions(c.Sim, d) == 0 || LeftLow(c.Sim, d);
            if (rush != null)
            {
                Button buy = ConfirmBtn(c, "Rush", "Pay " + Ui.Money(rush.Price) + "?", "primary", () => c.Sim.RushBuy(id), null, null, () =>
                {
                    double left = c.Sim.RushSecondsLeft(id);
                    return left >= 0 ? "Arriving in " + System.Math.Ceiling(left) + "s" : "Rush " + rush.Portions + " for " + Ui.Money(rush.Price);
                });
                buy.Insert(0, Ui.Icon("truck"));
                VisualElement why = Ui.Why(c, buy, () => c.Sim.RushBlockReason(id));
                c.Visible(why, low);
                root.Add(why);
            }
            else
            {
                Button see = Ui.Btn("See the ingredients", () => c.Root.Windows.Open(Stock, "onhand"), "primary", "crate");
                c.Visible(see, low);
                root.Add(see);
            }
            bool leftovers = id == Catalog.HotDog || id == Catalog.Fries;
            Button next = leftovers ? Ui.Btn("Specials board", () => c.Root.Windows.Open(Kitchen, "specials"), "primary") : Ui.Btn("See stock", () => c.Root.Windows.Open(Stock, "onhand"), "", "crate");
            c.Visible(next, () => !low());
            root.Add(next);

            if (Simulation.CanSwitchOff(id))
            {
                Button on = (Button)Ui.Switch(c, "On the menu", () => !c.Sim.SwitchedOff(id), () => c.Sim.SetOnMenu(id, c.Sim.SwitchedOff(id)));
                Tooltip.Add(on, "Switch a dish off to stop selling it.");
                root.Add(Ui.Why(c, on, () => c.Sim.OnMenuBlockReason(id, c.Sim.SwitchedOff(id))
                    ?? (d.City != null && c.Sim.WaitsForNoodles(id) ? "On sale once its groceries have arrived here." : c.Sim.SushiReason(id))));   // step 9.3
            }
            else root.Add(Ui.Text("Always on the menu.", "t-small", "t-soft"));

            if (d.Spicy)
            {
                root.Add(Ui.SectionTitle("Spice"));
                root.Add(SpiceChoice(c, id));
            }

            if (!d.IsDrink) BuildMastery(c, d, root);   // step 11.2

            root.Add(Ui.SectionTitle("About"));
            Ui.KeyValue(root, "Cuisine", Catalog.CuisineName(d.Cuisine), "What kind of food it is. What you sell most decides what people know you for.");
            Ui.KeyValue(root, "Fair price", Ui.Money(d.DefaultPrice));
            Label leftText = Ui.KeyValue(root, "Left", "");
            c.Text(leftText, () => Portions(c.Sim, d).ToString());
            if (d.Uses == null)
            {
                Label stars = Ui.KeyValue(root, "Stock quality", "", "Average quality of what is on the shelf.");
                c.Text(stars, () => c.Sim.State.Stock.Qty(id) == 0 ? "-" : Ui.StarsText(c.Sim.State.Stock.AvgQuality(id)));
            }
            VisualElement diet = DietChips(d);
            if (diet.childCount > 0)
            {
                root.Add(Ui.Text("Who can eat it", "tbl-sub"));
                diet.AddToClassList("food-diet");
                root.Add(diet);
                List<string> words = new List<string>();
                for (int i = 0; i < DietNeeds.Length; i++) if (Simulation.Fits(id, DietNeeds[i])) words.Add(DietLetters[i] + " = " + DietTips[i].TrimEnd('.').ToLowerInvariant());
                root.Add(Ui.Text(string.Join("; ", words.ToArray()), "t-small", "t-soft", "t-wrap"));
            }
        }
    }
}
