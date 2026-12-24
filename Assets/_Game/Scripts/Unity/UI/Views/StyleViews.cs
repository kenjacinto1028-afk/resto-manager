using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Style window (id "style", step 4.7b): uniforms, awning, food truck paint, dining room and extras. Looks only.
    public static partial class GameWindows
    {
        private static int _styleWho;   // "Who wears it": 0 everyone, then cooks, counter, waiters
        private static readonly string[] StyleWhoNames = { "Everyone", "Cooks", "Counter", "Waiters" };
        private static readonly Dictionary<string, int> StyleColours = new Dictionary<string, int>();   // the colour clicked per item

        private static void RegisterStyle(WindowDef build)
        {
            PageDef style = build.Page(StyleWin, "Style");
            style.Help = "Style: uniforms, paint and decorations. Looks only, so pick what you like.";
            style.Subtitle = () => "Cash " + Ui.Money(Sim.Cash);
            TabDef brand = style.Tab(BrandTab, BrandTabTitle, BuildBrand, SigBrand);   // step 6.10, BrandViews.cs
            brand.Look = "brand";
            brand.Words = "logo name sign colours";
            style.Tab("uniforms", "Uniforms", (c, r) => BuildStyle(c, r, StyleKinds.Uniform, "uniforms"));
            style.Tab("awning", "Awning", (c, r) => BuildStyle(c, r, StyleKinds.Awning, "awning"));
            style.Tab("truck", "Food truck", (c, r) => BuildStyle(c, r, StyleKinds.Truck, "truck"));
            style.Tab("room", "Dining room", (c, r) => BuildStyle(c, r, StyleKinds.Room, "room"));
            style.Tab("outside", "Outside", (c, r) => BuildStyle(c, r, StyleKinds.Paint, "outside"));   // step 5.4b
            style.Tab("extras", "Extras", (c, r) => BuildStyle(c, r, StyleKinds.Extra, "extras"));
        }

        private static string StyleCrew { get { return _styleWho == 0 ? StyleCrews.Everyone : StyleCrews.All[_styleWho - 1]; } }

        private static IEnumerable<StyleItem> StyleRows(string kind)
        {
            for (int i = 0; i < StyleCatalog.All.Length; i++) if (StyleCatalog.All[i].Kind == kind) yield return StyleCatalog.All[i];
        }

        /// <summary>Step 6.10: your brand is on show where this kind of item would be, so the picked one is not.</summary>
        private static bool StyleCovered(Simulation sim, string kind)
        {
            return kind == StyleKinds.Uniform && sim.Brand.Shows(BrandCatalog.Uniforms) || kind == StyleKinds.Awning && sim.Brand.Shows(BrandCatalog.Awning)
                || kind == StyleKinds.Truck && sim.Brand.Shows(BrandCatalog.Truck);
        }

        private static bool CrewPicked(int crew) { return _styleWho == 0 || _styleWho - 1 == crew; }

        /// <summary>True when everyone chosen in "Who wears it" (or the slot, for other kinds) has this item.</summary>
        private static bool StyleInUse(Simulation sim, StyleItem i)
        {
            switch (i.Kind)
            {
                case StyleKinds.Uniform:
                    for (int k = 0; k < StyleCrews.All.Length; k++) if (CrewPicked(k) && sim.Style.Uniform(StyleCrews.All[k]).Id != i.Id) return false;
                    return true;
                case StyleKinds.Awning: return sim.Style.Awning.Id == i.Id;
                case StyleKinds.Truck: return sim.Style.Truck.Id == i.Id;
                case StyleKinds.Room: return sim.Style.Room.Id == i.Id;
                case StyleKinds.Paint: return sim.OwnsHere && sim.Floor.PaintId == i.Id;   // step 5.4b
                default: return sim.Style.Extra(i.Id).On;
            }
        }

        /// <summary>The colour the row shows: the one you clicked, else the one in use, else the first.</summary>
        private static int StyleColour(Simulation sim, StyleItem i)
        {
            int c;
            if (StyleColours.TryGetValue(i.Id, out c) && c < i.ColorNames.Length) return c;
            if (i.Kind == StyleKinds.Uniform)
            {
                for (int k = 0; k < StyleCrews.All.Length; k++)
                    if (CrewPicked(k) && sim.Style.Uniform(StyleCrews.All[k]).Id == i.Id) return sim.Style.Uniform(StyleCrews.All[k]).Color;
                return 0;
            }
            if (i.Kind == StyleKinds.Extra) return sim.Style.Extra(i.Id).Color;
            StylePick p = i.Kind == StyleKinds.Awning ? sim.Style.Awning : i.Kind == StyleKinds.Truck ? sim.Style.Truck : sim.Style.Room;
            return p.Id == i.Id ? p.Color : 0;
        }

        /// <summary>A colour was clicked: what you wear changes at once, and so does what you are trying on.</summary>
        private static void PickStyleColour(Simulation sim, StyleItem i, int colour, string tab)
        {
            StyleColours[i.Id] = colour;
            if (StyleView.TryingId == i.Id) StyleView.Try(i.Id, colour, StyleCrew, tab);
            if (!sim.Style.Owns(i.Id) || StyleCovered(sim, i.Kind)) return;   // under the brand, only "Wear" puts it on
            if (i.Kind == StyleKinds.Uniform)
            {
                for (int k = 0; k < StyleCrews.All.Length; k++)
                    if (CrewPicked(k) && sim.Style.Uniform(StyleCrews.All[k]).Id == i.Id) sim.WearUniform(StyleCrews.All[k], i.Id, colour);
            }
            else if (i.Kind == StyleKinds.Extra) sim.SetExtra(i.Id, sim.Style.Extra(i.Id).On, colour);
            else if (StyleInUse(sim, i)) sim.SetStyle(i.Id, colour);
        }

        private static string CrewWears(Simulation sim)
        {
            string[] names = { "Cooks", "Counter", "Waiters" };
            System.Text.StringBuilder sb = new System.Text.StringBuilder(StyleCovered(sim, StyleKinds.Uniform) ? "Picked: " : "Now wearing: ");
            for (int k = 0; k < StyleCrews.All.Length; k++)
            {
                StylePick p = sim.Style.Uniform(StyleCrews.All[k]);
                StyleItem i = StyleCatalog.Get(p.Id);
                if (k > 0) sb.Append(" · ");
                sb.Append(names[k]).Append(": ").Append(i.Name);
                if (i.ColorNames.Length > 1) sb.Append(" (").Append(i.ColorNames[p.Color]).Append(')');
            }
            return sb.ToString();
        }

        private static void BuildStyle(UiCtx c, VisualElement root, string kind, string tab)
        {
            bool uniforms = kind == StyleKinds.Uniform, extras = kind == StyleKinds.Extra;

            // the bar while something is being tried on
            VisualElement bar = Ui.Card("card-tip");
            VisualElement barRow = Ui.Row();
            Label trying = Ui.BoldText(StyleView.TryingText);
            c.Text(trying, () => StyleView.TryingText);
            barRow.Add(trying);
            barRow.Add(Ui.Spacer());
            barRow.Add(Ui.Btn("Stop", StyleView.StopTry, "", "close"));
            bar.Add(barRow);
            c.Visible(bar, () => StyleView.TryingId != null);
            root.Add(bar);

            if (kind == StyleKinds.Uniform || kind == StyleKinds.Awning || kind == StyleKinds.Truck)
            {
                string where = uniforms ? "your team's uniforms" : kind == StyleKinds.Awning ? "the awning" : "the food truck";
                VisualElement covered = Ui.Card("card-tip", "brand-covers");
                covered.Add(Ui.Text("Your brand is showing on " + where + ". Put one of these on to use it instead.", "t-wrap"));
                c.Visible(covered, () => StyleCovered(c.Sim, kind));
                root.Add(covered);
            }

            if (uniforms)
            {
                root.Add(LabeledRow("Who wears it", Ui.Segmented(c, StyleWhoNames, k => _styleWho == k, k =>
                {
                    _styleWho = k;
                    StyleColours.Clear();
                    StyleItem t = StyleCatalog.Get(StyleView.TryingId);
                    if (t != null) StyleView.Try(t.Id, StyleColour(c.Sim, t), StyleCrew, tab);
                }), "Cooks also covers the fry person and the food truck crew."));
                Label now = Ui.Text(CrewWears(c.Sim), "t-small", "t-soft", "t-wrap");
                c.Text(now, () => CrewWears(c.Sim));
                root.Add(now);
            }
            if (kind == StyleKinds.Truck) root.Add(Ui.Note("You see the paint on the truck when it is out at an event."));
            if (kind == StyleKinds.Room) root.Add(Ui.Note("You see the dining room while you work in a rented restaurant."));

            if (kind == StyleKinds.Paint) BuildPaintTop(c, root);

            DataTable<StyleItem> table = new DataTable<StyleItem>("style." + tab) { Empty = "Nothing here yet.", DetailFirst = true };
            table.Filter("All", i => true);
            table.Filter("Owned", i => c.Sim.Style.Owns(i.Id));
            table.Filter("Can buy now", i => c.Sim.StyleBlockReason(i.Id) == null);
            if (uniforms)
            {
                table.Filter("Classic", i => i.Theme == StyleCatalog.ThemeClassic);
                table.Filter("Food", i => i.Theme == StyleCatalog.ThemeFood);
                table.Filter("Cute", i => i.Theme == StyleCatalog.ThemeCute);
                table.Filter("Seasonal", i => i.Theme == StyleCatalog.ThemeSeasonal);
                table.Search = i => i.Name + " " + i.Theme + " " + i.Description;
            }
            table.Detail(i => i.Id, (cx, i, card) => BuildStyleCard(cx, card, i, tab));
            table.Col(new Column<StyleItem>("Name")
            {
                SortKey = i => i.Name,
                Cell = (cx, i) =>
                {
                    VisualElement cell = Ui.Row("tbl-name");
                    cell.Add(uniforms ? StylePicture(i) : StyleSample(cx, i));
                    VisualElement col = Ui.Col();
                    col.Add(Ui.BoldText(i.Name));
                    col.Add(Ui.Text(i.Description, "tbl-sub"));
                    Label why = Ui.Text("", "tbl-sub", "t-bad");
                    cx.Text(why, () => cx.Sim.Style.Owns(i.Id) ? "" : (cx.Sim.StyleBlockReason(i.Id) ?? ""));
                    cx.Visible(why, () => !cx.Sim.Style.Owns(i.Id) && cx.Sim.StyleBlockReason(i.Id) != null);
                    col.Add(why);
                    cell.Add(col);
                    return cell;
                }
            });
            if (uniforms)
                table.Col(new Column<StyleItem>("Theme", 90) { SortKey = i => i.Theme, Text = i => StyleTheme(i) });
            table.Col(new Column<StyleItem>("Price", 90)
            {
                Right = true,
                DescFirst = true,
                SortKey = i => i.Price,
                Text = i => StylePriceText(c.Sim, i),
                Tip = "What it costs once. Every colour is included."
            });
            table.Col(new Column<StyleItem>("Yours", 130)
            {
                Right = true,
                Cell = (cx, i) =>
                {
                    VisualElement box = Ui.Col();
                    VisualElement used = Ui.Chip(StyleUsedWord(i.Kind), "check", "good");
                    cx.Visible(used, () => cx.Sim.Style.Owns(i.Id) && StyleInUse(cx.Sim, i) && !StyleCovered(cx.Sim, i.Kind));
                    VisualElement picked = Ui.Chip("Picked");
                    cx.Visible(picked, () => cx.Sim.Style.Owns(i.Id) && StyleInUse(cx.Sim, i) && StyleCovered(cx.Sim, i.Kind));
                    VisualElement owned = Ui.Chip("Owned");
                    cx.Visible(owned, () => cx.Sim.Style.Owns(i.Id) && !StyleInUse(cx.Sim, i));
                    box.Add(used);
                    box.Add(picked);
                    box.Add(owned);
                    return box;
                }
            });
            root.Add(table.Build(c, () => StyleRows(kind)));
            root.Add(Ui.Note(extras ? "Extras go on the stand and on the restaurant front. Put up as many as you like."
                : kind == StyleKinds.Paint ? "Bought once and kept. You can switch between your paints for free."
                : "Bought once and kept, with all its colours. Trying on is free."));
        }

        private const string NotHomeText = "Go to your own building to paint it.";

        private static string StyleTheme(StyleItem i) { return string.IsNullOrEmpty(i.Theme) ? "" : char.ToUpperInvariant(i.Theme[0]) + i.Theme.Substring(1); }

        private static string StylePriceText(Simulation sim, StyleItem i) { return i.IsMedal ? "Medals" : i.Free ? "Free" : Simulation.Dollars(sim.BuildCost(i.Price)); }

        private static string StyleUsedWord(string kind) { return kind == StyleKinds.Extra ? "Up" : kind == StyleKinds.Paint ? "Painted" : "Wearing"; }

        /// <summary>Step 5.4b: above the paint list: how it works, and the way back to the street's own colour.</summary>
        private static void BuildPaintTop(UiCtx c, VisualElement root)
        {
            root.Add(Ui.Note("Each building has its own paint. The front, back and sides are painted; rooms keep their colours."));
            Label away = Ui.Text(NotHomeText, "t-small", "t-bad", "t-wrap");
            c.Visible(away, () => !c.Sim.OwnsHere);
            root.Add(away);
            Button street = Ui.Btn("Use the street's colour", () => { StyleView.StopTry(); c.Sim.SetPaint(""); });
            street.AddToClassList("btn-small");
            Tooltip.Add(street, "Take the paint off this building. Free.");
            c.Visible(street, () => c.Sim.OwnsHere && c.Sim.Floor.PaintId.Length > 0);
            VisualElement row = Ui.Row();
            row.Add(street);
            root.Add(row);
        }

        private static VisualElement StylePicture(StyleItem i)
        {
            VisualElement e = Ui.El("style-pic");
            Texture2D t = Ui.PictureTexture("UI/Style/" + i.Id);
            if (t != null) e.style.backgroundImage = new StyleBackground(t);
            return e;
        }

        /// <summary>Colour blocks in place of a picture: stripes, body and trim, walls and floor or the extra's colours.</summary>
        private static VisualElement StyleSample(UiCtx c, StyleItem i)
        {
            VisualElement sample = Ui.El("style-sample");
            int last = -1;
            Action update = () =>
            {
                StylePick pick = new StylePick(i.Id, StyleColour(c.Sim, i));
                if (pick.Color == last) return;
                last = pick.Color;
                sample.Clear();
                int parts = StyleLooks.Parts(pick);
                int blocks = i.Kind == StyleKinds.Awning ? 6 : parts;
                for (int k = 0; k < blocks; k++)
                {
                    VisualElement block = new VisualElement();
                    block.style.backgroundColor = StyleLooks.Part(pick, k);
                    sample.Add(block);
                }
            };
            update();
            c.Add(update);
            return sample;
        }

        private static VisualElement StyleSwatches(UiCtx c, StyleItem item, string tab)
        {
            VisualElement row = Ui.Row("wrap");
            for (int k = 0; k < item.ColorNames.Length; k++)
            {
                int colour = k;
                Button b = new Button();
                b.AddToClassList("swatch");
                b.AddToClassList("city-dot");
                b.style.backgroundColor = StyleLooks.Swatch(item, colour);
                b.clicked += () => { Ui.Click(); PickStyleColour(c.Sim, item, colour, tab); UiRoot.MarkDirty(); };
                Tooltip.Add(b, item.ColorNames[colour]);
                c.Class(b, "on", () => StyleColour(c.Sim, item) == colour);
                row.Add(b);
            }
            return row;
        }

        private static void BuildStyleCard(UiCtx c, VisualElement root, StyleItem i, string tab)
        {
            VisualElement hero = Ui.Hero(i.Kind == StyleKinds.Uniform ? StylePicture(i) : StyleSample(c, i));
            hero.AddToClassList("city-style-hero");
            root.Add(hero);
            root.Add(Ui.TitleText(i.Name, "detail-title"));
            root.Add(Ui.Lead(i.Description));
            if (i.Kind == StyleKinds.Uniform) Ui.KeyValue(root, "Theme", StyleTheme(i));
            Label price = Ui.KeyValue(root, "Price", StylePriceText(c.Sim, i), "What it costs once. Every colour is included.");
            c.Text(price, () => StylePriceText(c.Sim, i));
            Label colour = Ui.Text("", "t-small", "t-soft");
            c.Text(colour, () => "Colour: " + i.ColorNames[StyleColour(c.Sim, i)]);
            colour.style.marginTop = 6;
            root.Add(colour);
            root.Add(StyleSwatches(c, i, tab));
            StyleAction(c, root, i, tab);
        }

        private static void StyleAction(UiCtx c, VisualElement box, StyleItem i, string tab)
        {
            Button buy = ConfirmBtn(c, "Buy", "Pay " + Simulation.Dollars(c.Sim.BuildCost(i.Price)) + "?", "primary", () => c.Sim.BuyStyle(i.Id), null, null,
                () => "Buy " + Simulation.Dollars(c.Sim.BuildCost(i.Price)));
            Tooltip.Add(buy, "Pay once and keep it.");
            VisualElement buyWrap = Ui.Why(c, buy, () => c.Sim.Style.Owns(i.Id) ? null : c.Sim.StyleBlockReason(i.Id));
            c.Visible(buyWrap, () => !i.IsMedal && !c.Sim.Style.Owns(i.Id));
            box.Add(buyWrap);
            if (i.IsMedal)
            {
                Label medals = Ui.Text("", "why", "t-wrap");
                c.Text(medals, () => c.Sim.StyleBlockReason(i.Id) ?? "");
                c.Visible(medals, () => !c.Sim.Style.Owns(i.Id));
                box.Add(medals);
            }
            Button tryOn = Ui.Btn("Try on", () => StyleView.Try(i.Id, StyleColour(c.Sim, i), StyleCrew, tab));
            Tooltip.Add(tryOn, "See it for free until you leave this tab.");
            c.Visible(tryOn, () => !c.Sim.Style.Owns(i.Id) && (i.Kind != StyleKinds.Paint || c.Sim.OwnsHere));   // step 5.4b: nothing to see elsewhere
            tryOn.style.marginTop = 6;
            box.Add(tryOn);

            if (i.Kind == StyleKinds.Extra)
            {
                Button put = Ui.Btn("Put up", () =>
                {
                    StyleView.StopTry();
                    c.Sim.SetExtra(i.Id, !c.Sim.Style.Extra(i.Id).On, StyleColour(c.Sim, i));
                }, "primary");
                c.BtnText(put, () => c.Sim.Style.Extra(i.Id).On ? "Take down" : "Put up");
                c.Visible(put, () => c.Sim.Style.Owns(i.Id));
                box.Add(put);
                return;
            }

            if (i.Kind == StyleKinds.Paint)   // step 5.4b
            {
                Button use = Ui.Btn("Paint it", () => { StyleView.StopTry(); c.Sim.SetPaint(i.Id); }, "primary");
                Tooltip.Add(use, "Paint the building you are in. Free.");
                VisualElement useWrap = Ui.Why(c, use, () => c.Sim.OwnsHere ? null : NotHomeText);
                c.Visible(useWrap, () => c.Sim.Style.Owns(i.Id) && !StyleInUse(c.Sim, i));
                VisualElement painted = Ui.Chip("Painted", "check", "good");
                c.Visible(painted, () => c.Sim.Style.Owns(i.Id) && StyleInUse(c.Sim, i));
                box.Add(useWrap);
                box.Add(painted);
                return;
            }

            Button wear = Ui.Btn("Wear", () =>
            {
                StyleView.StopTry();
                if (i.Kind == StyleKinds.Uniform) c.Sim.WearUniform(StyleCrew, i.Id, StyleColour(c.Sim, i));
                else c.Sim.SetStyle(i.Id, StyleColour(c.Sim, i));
            }, "primary");
            c.Visible(wear, () => c.Sim.Style.Owns(i.Id) && (!StyleInUse(c.Sim, i) || StyleCovered(c.Sim, i.Kind)));
            VisualElement wearing = Ui.Chip("Wearing", "check", "good");
            c.Visible(wearing, () => c.Sim.Style.Owns(i.Id) && StyleInUse(c.Sim, i) && !StyleCovered(c.Sim, i.Kind));
            box.Add(wear);
            box.Add(wearing);
        }
    }
}
