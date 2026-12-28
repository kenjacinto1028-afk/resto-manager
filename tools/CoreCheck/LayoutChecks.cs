using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 6.12 (layout helpers). See docs/specs/6.12-layout-helpers.md section 4.</summary>
    internal static partial class Program
    {
        private static void CheckLayouts()
        {
            CheckLayoutSwap();
            CheckLayoutRefusals();
            CheckLayoutCopyAndSell();
            CheckLayoutUndo();
            CheckLayoutFree();
            CheckLayoutNames();
            CheckLayoutPlan();
            CheckLayoutPlaces();
            CheckLayoutRandom();
            CheckLayoutSaves();
        }

        // ------------------------------------------------------------------ helpers

        private static List<int> LyIds(params int[] uids) { return new List<int>(uids); }

        private static string LyItem(PlacedItem p) { return p.Id + "@" + F(p.X) + "," + F(p.Z) + "," + p.Rot + "," + p.Color + "," + F(p.Paid) + (p.Original ? "*" : ""); }

        /// <summary>Everything a shop action may touch: the items in order, cash and equipment spending.</summary>
        private static string LyState(Simulation s)
        {
            return string.Join(" ", s.Furniture.Select(p => p.Uid + ":" + LyItem(p))) + " | " + F(s.Cash) + " | " + F(s.State.Ledger.Equipment);
        }

        /// <summary>The room without item numbers (for what a plan promises).</summary>
        private static string LyRoom(IEnumerable<PlacedItem> items) { return string.Join(" ", items.Select(LyItem).OrderBy(x => x, StringComparer.Ordinal)); }

        private static string LyAll(Simulation s) { return LyState(s) + " | " + s.UndoText + " | " + s.State.Furniture.NextUid; }

        // ------------------------------------------------------------------ moving a group

        private static void CheckLayoutSwap()
        {
            Simulation s = BSim(61201);
            int a = s.State.Furniture.Original.Uid;
            int b = s.Place("table_bistro", 5.0, 1.0, 0);
            uint dice = s.State.Rng.State;
            string before = LyState(s);
            Check("6.12: one table alone cannot move onto its neighbour's spot", b != 0 && s.MoveBlockReason(a, 5.0, 1.0) == "Something is already there.", s.MoveBlockReason(a, 5.0, 1.0));
            bool ok = s.GroupMoveReason(LyIds(a, b), 0.1, -0.95) == null && s.GroupMove(LyIds(a, b), 0.1, -0.95);
            PlacedItem pa = s.State.Furniture.ByUid(a), pb = s.State.Furniture.ByUid(b);
            Check("6.12: both together move one table deeper, over each other's old spots, in whole cells",
                ok && Near(pa.X, 5.0, 1e-9) && Near(pa.Z, 1.0, 1e-9) && Near(pb.X, 5.0, 1e-9) && Near(pb.Z, 0.0, 1e-9) && pa.Original, LyState(s));
            Check("6.12: the seats follow, a move costs nothing", s.Seats.Count == 4 && s.Seats.Any(v => Near(v.Z, 0.0, 1e-9)) && !s.Seats.Any(v => Near(v.Z, 2.0, 1e-9)) && s.UndoText == "moving 2 items", s.UndoText);
            s.Undo();
            Check("6.12: one undo takes the whole move back", LyState(s) == before, LyState(s));
            Check("6.12: a move of less than half a cell changes nothing and records nothing", s.GroupMove(LyIds(a, b), 0.2, 0.0) && s.UndoText == "placing Bistro table", s.UndoText);
            Check("6.12: the dice of the day are untouched", s.State.Rng.State == dice, "");
        }

        // ------------------------------------------------------------------ refusals, all or nothing

        private static void LyRefused(Simulation s, string name, string got, string want, Func<bool> act)
        {
            string before = LyAll(s);
            bool did = act();
            Check("6.12: " + name + " refused \"" + want + "\", nothing changes", got == want && !did && LyAll(s) == before, got + " / " + LyState(s));
        }

        private static void CheckLayoutRefusals()
        {
            Simulation s = BSim(61202);
            int a = s.State.Furniture.Original.Uid;
            int b = s.Place("bench", 7.75, 2.25, 0);
            List<int> ab = LyIds(a, b);
            LyRefused(s, "moving nothing", s.GroupMoveReason(LyIds(), 1, 0), "Nothing is selected.", () => s.GroupMove(LyIds(), 1, 0));
            LyRefused(s, "moving an item that is gone", s.GroupMoveReason(LyIds(a, 999), 0, -1), "That item is gone.", () => s.GroupMove(LyIds(a, 999), 0, -1));
            LyRefused(s, "moving out of the patio (one of two)", s.GroupMoveReason(ab, 1.0, 0), "That is outside the patio.", () => s.GroupMove(ab, 1.0, 0));
            int c = s.Place("table_bistro", 5.0, -2.0, 0);
            LyRefused(s, "moving onto a table outside the group", c != 0 ? s.GroupMoveReason(ab, 0, -4.0) : "no table", "Something is already there.", () => s.GroupMove(ab, 0, -4.0));

            Guest g = SeatedGuest(s, 2);
            LyRefused(s, "moving a bench with a guest on it", s.GroupMoveReason(ab, 0, -0.5), "Someone is sitting there.", () => s.GroupMove(ab, 0, -0.5));
            LyRefused(s, "selling it", s.GroupSellReason(ab), "Someone is sitting there.", () => s.GroupSell(ab));
            s.FreeSeat(2); s.GuestList.Remove(g); g.SeatIndex = -1;
            s.State.Clean.MessSeats.Add(2);
            LyRefused(s, "moving a bench with a mess", s.GroupMoveReason(ab, 0, -0.5), "Wipe the table first.", () => s.GroupMove(ab, 0, -0.5));
            LyRefused(s, "selling it", s.GroupSellReason(ab), "Wipe the table first.", () => s.GroupSell(ab));
            s.State.Clean.MessSeats.Clear();

            s.State.Wallet.Cash = 100;
            LyRefused(s, "copying without the money", s.GroupCopyReason(ab, 0, -1.0), "Not enough cash.", () => s.GroupCopy(ab, 0, -1.0).Count > 0);
            s.State.Wallet.Cash = -1;
            LyRefused(s, "copying below $0", s.GroupCopyReason(ab, 0, -1.0), "You cannot buy anything while your cash is below $0.", () => s.GroupCopy(ab, 0, -1.0).Count > 0);
            s.State.Wallet.Cash = 5000;
            LyRefused(s, "copying onto the originals", s.GroupCopyReason(ab, 0, 0), "Something is already there.", () => s.GroupCopy(ab, 0, 0).Count > 0);

            // the seat cap: 19 more benches in the list (stacked in a corner) make 40 seats
            for (int i = 0; i < 17; i++) s.State.Furniture.Items.Add(new PlacedItem { Uid = 500 + i, Id = "bench", X = 8.25, Z = -2.25 });
            string cap = "No room for more seats here (" + Balance.Build.StandSeatCap + " at most).";
            LyRefused(s, "copying past " + s.State.Furniture.SeatCount + " seats", s.GroupCopyReason(LyIds(a, b), 0, -1.0), cap, () => s.GroupCopy(LyIds(a, b), 0, -1.0).Count > 0);
            s.State.Furniture.Items.RemoveAll(p => p.Uid >= 500);

            s.State.ChaptersCompleted = 10;
            int awning = s.Place("awning", 7.5, -1.25, 0);
            s.State.ChaptersCompleted = 0;
            string locked = s.FurnitureLockedReason(Catalog.FurnitureItem("awning"));
            LyRefused(s, "copying an item the Shop does not sell yet", awning != 0 && locked != null ? s.GroupCopyReason(LyIds(awning), -2.0, 0) : "no awning", locked, () => s.GroupCopy(LyIds(awning), -2.0, 0).Count > 0);

            // at a restaurant: fixed things, machines, the staff's way and the guests' way
            Simulation r = KResto(61203);
            r.State.Wallet.Cash = 20000;
            int till = r.BuyTill2();
            int t = r.Furniture.First(p => p.Def.HasSeats).Uid;
            int grill = KMachine(r, "grill").Uid, drinks = KMachine(r, "drinks").Uid;
            LyRefused(r, "moving the till in a group", till != 0 ? r.GroupMoveReason(LyIds(t, till), 0.5, 0) : "no till", "The till stays on the counter.", () => r.GroupMove(LyIds(t, till), 0.5, 0));
            LyRefused(r, "selling the till in a group", r.GroupSellReason(LyIds(till)), "The till stays on the counter.", () => r.GroupSell(LyIds(till)));
            LyRefused(r, "copying a machine", r.GroupCopyReason(LyIds(t, grill), 1, 0), "Machines cannot be copied.", () => r.GroupCopy(LyIds(t, grill), 1, 0).Count > 0);
            LyRefused(r, "selling machines together", r.GroupSellReason(LyIds(t, grill)), "Sell machines one at a time.", () => r.GroupSell(LyIds(t, grill)));
            PlacedItem tp = r.State.Furniture.ByUid(t);
            LyRefused(r, "moving a table into the doorway", r.GroupMoveReason(LyIds(t), 4.5 - tp.X, 2.0 - tp.Z), "Guests could not reach that table.", () => r.GroupMove(LyIds(t), 4.5 - tp.X, 2.0 - tp.Z));
            LyRefused(r, "moving a table into the kitchen", r.GroupMoveReason(LyIds(t), -6.0, 0), "Tables go in the dining room.", () => r.GroupMove(LyIds(t), -6.0, 0));
            bool pair = r.GroupMove(LyIds(grill, drinks), 0, -0.5);
            Check("6.12: two machines can be moved together", pair, r.GroupMoveReason(LyIds(grill, drinks), 0, -0.5));
            // the fryer and the drinks station would wall the grill in at the back wall
            Simulation w = KResto(61226);
            w.BuyUpgrade(Catalog.UpFryer);
            int g2 = KMachine(w, "grill").Uid, d2 = KMachine(w, "drinks").Uid, f2 = KMachine(w, "fryer").Uid;
            bool setUp = w.Move(g2, -2.25, -5.5) && w.Move(f2, -1.5, -3.0) && w.Move(d2, -2.5, -3.25);
            LyRefused(w, "walling the grill in with two machines", setUp ? w.GroupMoveReason(LyIds(f2, d2), 0, -1.5) : "not set up", "Staff could not get to the grill.", () => w.GroupMove(LyIds(f2, d2), 0, -1.5));

            Simulation m = CMidnight(61204);
            string night = m.GroupCopyReason(LyIds(m.State.Furniture.Original.Uid), 0, -1.0);
            Check("6.12: copies are only bought during the day", night == "You can only buy during the day.", night);
        }

        // ------------------------------------------------------------------ copy and sell

        private static void CheckLayoutCopyAndSell()
        {
            Simulation s = BSim(61205);
            int a = s.State.Furniture.Original.Uid;
            int b = s.Place("table_bistro", 7.5, 2.0, 0, 1);
            List<int> ab = LyIds(a, b);
            double cash = s.Cash, eq = s.State.Ledger.Equipment;
            double price = Catalog.FurnitureItem("table_classic").Price + Catalog.FurnitureItem("table_bistro").Price;
            List<int> made = s.GroupCopy(ab, 0.0, -2.0);
            PlacedItem c = made.Count == 2 ? s.State.Furniture.ByUid(made[0]) : null, d = made.Count == 2 ? s.State.Furniture.ByUid(made[1]) : null;
            Check("6.12: copying two tables costs both prices and counts as equipment",
                c != null && Near(s.GroupPrice(ab), price, 1e-9) && Near(s.Cash, cash - price, 1e-9) && Near(s.State.Ledger.Equipment, eq + price, 1e-9), F(cash - s.Cash));
            Check("6.12: the copies keep item, colour and turn, are new pieces and never the original table",
                c != null && c.Id == "table_classic" && d.Id == "table_bistro" && d.Color == 1 && c.Color == 0 && !c.Original && c.Uid != a && d.Uid != b && Near(c.Z, 0.0, 1e-9) && Near(d.X, 7.5, 1e-9) && s.Seats.Count == 8, LyState(s));
            Check("6.12: a copy sells for half, like a bought one", Near(s.SellPrice(c.Uid), 75, 1e-9) && Near(s.GroupSellPrice(made), price * 0.5, 1e-9), F(s.GroupSellPrice(made)));
            cash = s.Cash; eq = s.State.Ledger.Equipment;
            string before = LyState(s);
            bool sold = s.GroupSell(made);
            Check("6.12: selling both gives half back, spending on equipment stays", sold && s.Furniture.Count == 2 && Near(s.Cash, cash + price * 0.5, 1e-9) && Near(s.State.Ledger.Equipment, eq, 1e-9), F(s.Cash - cash));
            s.Undo();
            Check("6.12: undoing the sale brings both back at their places in the list", LyState(s) == before, LyState(s));
        }

        // ------------------------------------------------------------------ undo and redo

        private static void CheckLayoutUndo()
        {
            Simulation s = BSim(61206);
            int a = s.State.Furniture.Original.Uid;
            s.SaveLayout("Start");
            uint dice = s.State.Rng.State;
            List<string> states = new List<string> { LyState(s) };
            int b = s.Place("bench", 7.75, 2.25, 0); states.Add(LyState(s));
            List<int> made = s.GroupCopy(LyIds(a, b), 0, -1.0); states.Add(LyState(s));
            s.Move(made[0], 5.0, -1.0); states.Add(LyState(s));
            s.GroupMove(LyIds(made[0], made[1]), 0, -0.5); states.Add(LyState(s));
            s.GroupSell(LyIds(a, made[1])); states.Add(LyState(s));
            s.Turn(made[0]); states.Add(LyState(s));
            bool used = s.UseLayout(0); states.Add(LyState(s));
            Check("6.12: a chain of single steps, group steps and a layout all went through", used && b != 0 && made.Count == 2 && states.Distinct().Count() == states.Count, string.Join(" // ", states));
            bool back = true;
            for (int i = states.Count - 2; i >= 0; i--) back &= s.Undo() && LyState(s) == states[i];
            Check("6.12: undo brings back items, numbers, cash and ledger step by step", back && !s.CanUndo, LyState(s));
            bool again = true;
            for (int i = 1; i < states.Count; i++) again &= s.Redo() && LyState(s) == states[i];
            Check("6.12: redo does the same forwards", again && !s.CanRedo, LyState(s));
            Check("6.12: the dice of the day are untouched by all of it", s.State.Rng.State == dice, "");

            Simulation r = BSim(61207);
            int o = r.State.Furniture.Original.Uid;
            int bench = r.Place("bench", 7.75, 2.25, 0);
            r.GroupSell(LyIds(o, bench));
            r.State.Wallet.Cash = 10;
            string why = r.UndoBlockReason();
            Check("6.12: taking back a sale needs the money again", why == "Not enough cash." && !r.Undo() && r.Furniture.Count == 0, why);
            r.State.Wallet.Cash = 5000;
            r.Undo();
            List<int> two = r.GroupCopy(LyIds(o, bench), 0, -2.0);
            int seat = 0;
            while (r.SeatGroup(seat) != two[0]) seat++;
            r.State.Clean.MessSeats.Add(seat);
            why = r.UndoBlockReason();
            Check("6.12: a copy with a mess on it cannot be taken back", why == "Wipe the table first." && !r.Undo() && r.Furniture.Count == 4, why);
            r.State.Clean.MessSeats.Clear();
            Guest g = SeatedGuest(r, seat);
            why = r.UndoBlockReason();
            Check("6.12: nor one someone sits on", g != null && why == "Someone is sitting there." && !r.Undo(), why);
        }

        private static void CheckLayoutFree()
        {
            Simulation s = ModeGame(new ModeRules { FreeBuilding = true, StartPlace = "office" });
            s.State.Tutorial.On = false;
            int t = s.Furniture.First(p => p.Def.HasSeats).Uid;
            s.SaveLayout("Two tables");
            double cash = s.Cash, eq = s.State.Ledger.Equipment;
            string why = s.GroupCopyReason(LyIds(t), 3.0, 0);
            List<int> made = s.GroupCopy(LyIds(t), 3.0, 0);
            Check("6.12: free building: copies cost 0", made.Count == 1 && s.GroupPrice(LyIds(t)) == 0 && Near(s.Cash, cash, 1e-9) && Near(s.State.Ledger.Equipment, eq, 1e-9), why);
            foreach (int uid in s.Furniture.Where(p => p.Def.HasSeats).Select(p => p.Uid).ToList()) s.Sell(uid);
            LayoutPlan plan = s.PreviewLayout(0);
            Check("6.12: free building: a layout is bought for 0", plan.Reason == null && plan.Buys == 2 && plan.BuyCost == 0 && s.UseLayout(0) && Near(s.Cash, cash, 1e-9), plan.Reason + " " + plan.Buys);
        }

        // ------------------------------------------------------------------ saving a room

        private static void CheckLayoutNames()
        {
            Simulation s = BSim(61208);
            s.State.Day = 34;
            Check("6.12: a name is needed, 24 characters at most",
                s.SaveLayoutReason("   ") == "Give the layout a name." && !s.SaveLayout("") && s.SaveLayoutReason(new string('x', 25)) == "A name has 24 characters at most." && s.SaveLayoutReason(new string('x', 24)) == null, s.SaveLayoutReason(""));
            bool ok = s.SaveLayout("  Summer  ");
            SavedLayout l = s.Layouts.Count == 1 ? s.Layouts[0] : null;
            Check("6.12: saved trimmed with place, day and the pieces", ok && l.Name == "Summer" && l.Place == s.State.City.Here && l.Day == 34 && l.Items.Count == 1 && l.Items[0].Id == "table_classic", l == null ? "" : l.Name);
            Check("6.12: a name in use is refused; only Replace writes over it", s.SaveLayoutReason("summer") == "You already have a layout with that name." && !s.SaveLayout("Summer") && s.Layouts.Count == 1, s.SaveLayoutReason("summer"));
            s.Place("bench", 7.75, 2.25, 0);
            s.State.Day = 35;
            Check("6.12: Replace saves this room over it and keeps the name", s.OverwriteLayout(0) && s.Layouts[0].Name == "Summer" && s.Layouts[0].Items.Count == 2 && s.Layouts[0].Day == 35 && !s.OverwriteLayout(5), "");
            for (int i = 1; i < 12; i++) s.SaveLayout("L" + i);
            Check("6.12: 12 layouts at most", s.Layouts.Count == 12 && s.SaveLayoutReason("one more") == "You can keep 12 layouts at most." && !s.SaveLayout("one more"), s.Layouts.Count.ToString());
            Check("6.12: rename: own name in other letters is fine, another layout's is not",
                s.RenameLayout(0, "SUMMER") && s.RenameLayoutReason(0, "l1") == "You already have a layout with that name." && !s.RenameLayout(0, "l1") && s.RenameLayout(0, " Winter ") && s.Layouts[0].Name == "Winter", s.Layouts[0].Name);
            Check("6.12: delete", s.DeleteLayout(0) && s.Layouts.Count == 11 && s.Layouts[0].Name == "L1" && !s.DeleteLayout(11) && !s.DeleteLayout(-1), "");

            Simulation r = KResto(61209);
            r.SaveLayout("Room");
            Check("6.12: machines are not part of a layout", r.Layouts.Count == 1 && r.Layouts[0].Items.All(i => !Catalog.FurnitureItem(i.Id).IsMachine) && r.Layouts[0].Items.Count == r.Furniture.Count(p => !p.Def.IsMachine), "");
            foreach (int uid in r.Furniture.Where(p => !p.Def.IsMachine).Select(p => p.Uid).ToList()) r.Sell(uid);
            Check("6.12: an empty room (machines only) is not saved", r.SaveLayoutReason("Empty") == "There is nothing here to save." && !r.SaveLayout("Empty") && r.OverwriteLayoutReason(0) == "There is nothing here to save.", r.SaveLayoutReason("Empty"));
        }

        // ------------------------------------------------------------------ using a layout

        private static void CheckLayoutPlan()
        {
            Simulation s = BSim(61210);
            int o = s.State.Furniture.Original.Uid;
            s.Move(o, 7.0, -1.0);
            s.SaveLayout("Back");
            LayoutPlan same = s.PreviewLayout(0);
            Check("6.12: the room you just saved: nothing would change", same.Reason == "Nothing would change." && same.Buys + same.Moves + same.Sells == 0 && !s.UseLayout(0), same.Reason);

            s.Move(o, 5.0, 2.0);
            int other = s.Place("table_classic", 5.0, 0.0, 0);
            double cash = s.Cash;
            string before = LyAll(s);
            LayoutPlan plan = s.PreviewLayout(0);
            Check("6.12: the preview changes nothing", LyAll(s) == before, LyState(s));
            Check("6.12: one saved table: the original moves to it for free, the other is sold for half",
                plan.Reason == null && plan.Buys == 0 && plan.Moves == 1 && plan.Sells == 1 && Near(plan.SellBack, 75, 1e-9) && Near(plan.Net, -75, 1e-9) && plan.Seats == 2, plan.Reason + " " + plan.Moves + " " + plan.Sells);
            bool used = s.UseLayout(0);
            PlacedItem p = s.State.Furniture.ByUid(o);
            Check("6.12: ...and using it keeps the original table (the regulars' seats)", used && p != null && p.Original && Near(p.X, 7.0, 1e-9) && Near(p.Z, -1.0, 1e-9) && s.State.Furniture.ByUid(other) == null && Near(s.Cash, cash + 75, 1e-9), LyState(s));

            // the original first even when the other table is listed earlier and has the saved colour
            Simulation t = BSim(61211);
            int a = t.State.Furniture.Original.Uid;
            int b = t.Place("table_classic", 5.0, 0.0, 0);
            t.State.Furniture.Items.Reverse();
            t.Sell(a); t.Undo();
            t.SaveLayout("Both");
            t.Sell(b);
            t.Move(a, 8.0, -1.0);
            LayoutPlan two = t.PreviewLayout(0);
            t.UseLayout(0);
            Check("6.12: the original takes the first saved table of its kind, the other one is bought",
                two.Reason == null && two.Buys == 1 && two.Moves == 1 && Near(two.BuyCost, 150, 1e-9) && Near(t.State.Furniture.ByUid(a).Z, t.Layouts[0].Items[0].Z, 1e-9) && t.Furniture.Count == 2, two.Buys + " " + two.Moves);

            // colour: an own piece in the saved colour is picked, a bought one comes in it
            Simulation c = BSim(61212);
            c.Sell(c.State.Furniture.Original.Uid);
            c.Place("table_bistro", 5.0, 2.0, 0, 1);
            c.SaveLayout("Teal");
            c.Sell(c.Furniture[0].Uid);
            int plainT = c.Place("table_bistro", 5.0, -1.0, 0, 0), teal = c.Place("table_bistro", 8.0, -1.0, 0, 1);
            c.UseLayout(0);
            Check("6.12: an own piece of the same colour is preferred", c.State.Furniture.ByUid(teal) != null && c.State.Furniture.ByUid(plainT) == null && Near(c.State.Furniture.ByUid(teal).Z, 2.0, 1e-9), LyState(c));
            c.Sell(teal);
            c.UseLayout(0);
            Check("6.12: a bought piece comes in the saved colour", c.Furniture.Count == 1 && c.Furniture[0].Color == 1, LyState(c));
            plainT = 0;
            c.Sell(c.Furniture[0].Uid);
            plainT = c.Place("table_bistro", 8.0, -1.0, 0, 0);
            c.UseLayout(0);
            Check("6.12: any own piece moves for free and keeps its colour", c.State.Furniture.ByUid(plainT) != null && c.State.Furniture.ByUid(plainT).Color == 0 && c.Furniture.Count == 1, LyState(c));

            // refused as a whole
            Simulation w = BSim(61213);
            int wo = w.State.Furniture.Original.Uid;
            int bench = w.Place("bench", 7.75, 2.25, 0);
            w.SaveLayout("A");
            w.Move(bench, 7.75, -1.0);
            w.State.Clean.MessSeats.Add(2);
            LyRefused(w, "using a layout that would move a piece with a mess", w.PreviewLayout(0).Reason, "Wipe the table first.", () => w.UseLayout(0));
            w.State.Clean.MessSeats.Clear();
            Guest g = SeatedGuest(w, 2);
            LyRefused(w, "...or with a guest on it", w.PreviewLayout(0).Reason, "Someone is sitting there.", () => w.UseLayout(0));
            w.FreeSeat(2); w.GuestList.Remove(g); g.SeatIndex = -1;
            w.State.Clean.MessSeats.Add(0);
            Check("6.12: a mess on a piece that stays does not matter", w.PreviewLayout(0).Reason == null, w.PreviewLayout(0).Reason);
            w.State.Clean.MessSeats.Clear();
            w.Sell(bench);
            w.State.Wallet.Cash = 50;
            LyRefused(w, "using a layout without the money", w.PreviewLayout(0).Reason, "Not enough cash.", () => w.UseLayout(0));
            int spare = w.State.Furniture.NextUid++;
            w.State.Furniture.Items.Add(new PlacedItem { Uid = spare, Id = "table_picnic", X = 7.0, Z = -1.0, Paid = 260 });
            Check("6.12: sales pay towards the purchases", w.PreviewLayout(0).Reason == null && w.PreviewLayout(0).Net < 0, w.PreviewLayout(0).Reason);

            Simulation n = CMidnight(61214);
            n.State.Wallet.Cash = 5000;
            n.State.Layouts.Layouts.Add(new SavedLayout { Name = "N", Items = new List<LayoutItem> { new LayoutItem { Id = "plant_pot", X = 8.25, Z = -1.25 } } });
            LyRefused(n, "buying through a layout after closing", n.PreviewLayout(0).Reason, "You can only buy during the day.", () => n.UseLayout(0));

            Simulation e = BSim(61215);
            e.State.Layouts.Layouts.Add(new SavedLayout { Name = "Far", Items = new List<LayoutItem> { new LayoutItem { Id = "plant_pot", X = 30, Z = 30 } } });
            LayoutPlan far = e.PreviewLayout(0);
            LyRefused(e, "a layout of which every piece is skipped", far.Reason, "Nothing in this layout fits here.", () => e.UseLayout(0));
            Check("6.12: ...with the reason of the skipped piece", far.Skips.Count == 1 && far.Skips[0].Name == "Potted plant" && far.Skips[0].Reason == "That is outside the patio.", far.Skips.Count == 1 ? far.Skips[0].Name + ": " + far.Skips[0].Reason : "");
            Check("6.12: a layout that is not there", e.PreviewLayout(7).Reason == "That layout is gone." && !e.UseLayout(7), "");
        }

        // ------------------------------------------------------------------ other places

        private static void LyTake(Simulation to, Simulation from) { to.State.Layouts.Layouts.Clear(); to.State.Layouts.Layouts.Add(from.Layouts[0]); }

        private static void CheckLayoutPlaces()
        {
            Simulation a = SiMove(61216, "office");
            a.State.ChaptersCompleted = 10;
            a.State.Wallet.Cash = 20000;
            foreach (int uid in a.Furniture.Where(p => !p.Def.IsMachine).Select(p => p.Uid).ToList()) a.Sell(uid);
            int t = a.Place("table_classic", 8.0, 0.0, 0);
            int booth = a.Place("booth", 8.0, -1.5, 0);
            int far = a.Place("plant_pot", 11.25, -5.25, 0);
            int awning = a.Place("awning", 6.0, -1.75, 0);
            Check("6.12: an office restaurant with four pieces", t != 0 && booth != 0 && far != 0 && awning != 0 && a.SaveLayout("Office"), t + " " + booth + " " + far + " " + awning);
            string want = string.Join(" ", a.Layouts[0].Items.Select(i => i.Id + "@" + F(i.X) + "," + F(i.Z)).OrderBy(x => x, StringComparer.Ordinal));
            Func<Simulation, string> have = s => string.Join(" ", s.Furniture.Where(p => !p.Def.IsMachine).Select(p => p.Id + "@" + F(p.X) + "," + F(p.Z)).OrderBy(x => x, StringComparer.Ordinal));

            Simulation[] places = { SiMove(61217, "park"), LoOwn(61218, "park") };
            string[] names = { "at another street", "in your own building" };
            for (int i = 0; i < places.Length; i++)
            {
                Simulation b = places[i];
                b.State.ChaptersCompleted = 10;
                b.State.Wallet.Cash = 20000;
                LyTake(b, a);
                int machines = b.Furniture.Count(p => p.Def.IsMachine);
                LayoutPlan plan = b.PreviewLayout(0);
                double cash = b.Cash;
                bool used = b.UseLayout(0);
                Check("6.12: used " + names[i] + ": the same spots, machines stay",
                    used && plan.Skips.Count == 0 && have(b) == want && b.Furniture.Count(p => p.Def.IsMachine) == machines && Near(b.Cash, cash - plan.Net, 1e-9), plan.Reason + " " + have(b));
            }

            Simulation c = BSim(61219, 20000);
            c.State.ChaptersCompleted = 0;
            LyTake(c, a);
            LayoutPlan stand = c.PreviewLayout(0);
            string skips = string.Join("; ", stand.Skips.Select(k => k.Name + ": " + k.Reason).OrderBy(x => x, StringComparer.Ordinal));
            string lockedText = c.FurnitureLockedReason(Catalog.FurnitureItem("awning"));
            Check("6.12: at the stand what does not fit, is not sold or is locked is skipped with its reason",
                stand.Reason == null && stand.Skips.Count == 3 && skips == "Awning: " + lockedText + "; Booth: Not sold here.; Potted plant: That is outside the patio.", skips);
            Check("6.12: ...and the rest is set up", c.UseLayout(0) && c.Furniture.Count == 1 && c.Furniture[0].Id == "table_classic" && c.Furniture[0].Original, LyState(c));

            // cut off guests and the seat cap: skipped, not refused
            Simulation d = SiMove(61220, "park");
            d.State.Wallet.Cash = 20000;
            d.State.Layouts.Layouts.Add(new SavedLayout { Name = "Door", Items = new List<LayoutItem> { new LayoutItem { Id = "plant_pot", X = 4.25, Z = 2.25 }, new LayoutItem { Id = "plant_pot", X = 11.75, Z = -5.75 } } });
            LayoutPlan door = d.PreviewLayout(0);
            Check("6.12: a piece that would cut guests off is skipped", door.Reason == null && door.Skips.Count == 1 && door.Skips[0].Reason == "Guests could not reach that table." && door.Buys == 1, door.Skips.Count == 1 ? door.Skips[0].Reason : door.Reason);
            Simulation f = BSim(61221, 20000);
            SavedLayout many = new SavedLayout { Name = "Many" };
            for (int i = 0; i < 21; i++) many.Items.Add(new LayoutItem { Id = "bench", X = 4.25 + 1.5 * (i % 3), Z = 2.25 - 0.5 * (i / 3) });
            f.State.Layouts.Layouts.Add(many);
            LayoutPlan full = f.PreviewLayout(0);
            Check("6.12: pieces over the seat cap are skipped", full.Reason == null && full.Seats == 40 && full.Skips.Count == 1 && full.Skips[0].Reason == "No room for more seats here (40 at most).", full.Seats + " " + full.Skips.Count);
        }

        // ------------------------------------------------------------------ preview equals use

        private static void LyScatter(Simulation s, Rng rng, int tries)
        {
            string[] ids = { "table_classic", "table_bistro", "table_picnic", "bench", "booth", "plant_pot", "planter_box", "parasol", "street_lamp" };
            BuildArea a = s.Area;
            for (int i = 0; i < tries; i++)
            {
                string id = ids[rng.Int(0, ids.Length - 1)];
                double x = s.AtRestaurant ? 3.5 + rng.Int(0, 16) * 0.5 : a.X0 + rng.Int(0, a.CellsX) * 0.5;
                double z = a.Z0 + rng.Int(0, a.CellsZ) * 0.5;
                s.Place(id, x, z, rng.Int(0, 3), rng.Int(0, 2));
            }
        }

        private static void CheckLayoutRandom()
        {
            Rng rng = new Rng(61222);
            Simulation resto = SiMove(61223, "park"), stand = BSim(61224);
            int used = 0, skipped = 0, bought = 0, moved = 0, sold = 0;
            string bad = "";
            for (int n = 0; n < 50; n++)
            {
                Simulation s = n % 2 == 0 ? stand : resto;
                s.ExitShop();
                s.State.Wallet.Cash = 100000;
                s.State.Layouts.Layouts.Clear();
                LyScatter(s, rng, 12);
                s.SaveLayout("R");
                // and one piece that was never there: it may not fit
                s.State.Layouts.Layouts[0].Items.Add(new LayoutItem { Id = "table_picnic", X = s.Area.X0 + rng.Int(0, s.Area.CellsX) * 0.5, Z = s.Area.Z0 + rng.Int(0, s.Area.CellsZ) * 0.5 });
                foreach (int uid in s.Furniture.Where(p => !p.Def.IsMachine).Select(p => p.Uid).ToList())
                {
                    int what = rng.Int(0, 3);
                    PlacedItem p = s.State.Furniture.ByUid(uid);
                    if (what == 0) s.Sell(uid);
                    else if (what == 1) s.Move(uid, p.X + rng.Int(-4, 4) * 0.5, p.Z + rng.Int(-4, 4) * 0.5);
                    else if (what == 2) s.Turn(uid);
                }
                LyScatter(s, rng, 6);
                string before = LyState(s);
                uint dice = s.State.Rng.State;
                Dictionary<int, string> was = s.Furniture.ToDictionary(p => p.Uid, p => F(p.X) + F(p.Z) + p.Rot);
                double cash = s.Cash, eq = s.State.Ledger.Equipment;
                LayoutPlan plan = s.PreviewLayout(0);
                if (LyState(s) != before) bad += n + ":preview changed ";
                if (plan.Reason != null) { if (s.UseLayout(0) || LyState(s) != before) bad += n + ":refused but did "; continue; }
                if (!s.UseLayout(0)) { bad += n + ":not used "; continue; }
                used++; skipped += plan.Skips.Count; bought += plan.Buys; moved += plan.Moves; sold += plan.Sells;
                if (!Near(s.Cash, cash - plan.BuyCost + plan.SellBack, 1e-6) || !Near(s.State.Ledger.Equipment, eq + plan.BuyCost, 1e-6)) bad += n + ":money ";
                if (LyRoom(s.Furniture) != LyRoom(plan.Items)) bad += n + ":items ";
                if (s.Seats.Count != plan.Seats) bad += n + ":seats ";
                if (s.Furniture.Count(p => !was.ContainsKey(p.Uid)) != plan.Buys || was.Keys.Count(u => s.State.Furniture.ByUid(u) == null) != plan.Sells
                    || s.Furniture.Count(p => was.ContainsKey(p.Uid) && was[p.Uid] != F(p.X) + F(p.Z) + p.Rot) != plan.Moves) bad += n + ":counts ";
                // nothing overlaps and every item is allowed where it stands
                foreach (PlacedItem p in s.Furniture)
                    if (s.State.Furniture.FitReason(s.Area, p.Def, p.Rot, p.X, p.Z, p.Uid) != null) bad += n + ":fit " + p.Id + " ";
                if (s.State.Rng.State != dice) bad += n + ":dice ";
                string after = LyState(s);
                if (!s.Undo() || LyState(s) != before || !s.Redo() || LyState(s) != after) bad += n + ":undo ";
            }
            Check("6.12: on 50 random rooms using a layout does exactly what the preview said", bad == "" && used >= 30, used + " used " + bad);
            Check("6.12: ...with purchases, moves, sales and skips among them", bought > 0 && moved > 0 && sold > 0 && skipped > 0, bought + " bought, " + moved + " moved, " + sold + " sold, " + skipped + " skipped");
        }

        // ------------------------------------------------------------------ saves

        private static void CheckLayoutSaves()
        {
            Simulation s = BSim(61225);
            string none = SiNow(s);
            Check("6.12: no layouts, no \"layouts\" block; a save without one loads with none", !none.Contains("\"layouts\"") && SiLoad(none).Layouts.Count == 0, "");
            s.State.Day = 12;
            s.Place("table_bistro", 7.5, 2.0, 1, 1);
            s.SaveLayout("Mine");
            string json = SiNow(s);
            Simulation back = SiLoad(json);
            SavedLayout l = back.Layouts.Count == 1 ? back.Layouts[0] : null;
            Check("6.12: a save and load keeps the layouts", json.Contains("\"layouts\"") && l != null && l.Name == "Mine" && l.Day == 12 && l.Place == s.Layouts[0].Place
                && string.Join(" ", l.Items.Select(i => i.Id + F(i.X) + F(i.Z) + i.Rot + i.Color)) == string.Join(" ", s.Layouts[0].Items.Select(i => i.Id + F(i.X) + F(i.Z) + i.Rot + i.Color)) && SiNow(back) == json, l == null ? "" : l.Name);

            SaveState state = new SaveState();
            s.State.Save(state);
            LayoutSave broken = new LayoutSave { Name = "  A very long name that goes on and on  ", Day = -4, Place = null };
            broken.Items.Add(null);
            broken.Items.Add(new LayoutItemSave { Id = "nope", X = 5, Z = 1 });
            broken.Items.Add(new LayoutItemSave { Id = null });
            broken.Items.Add(new LayoutItemSave { Id = "m_grill" });
            broken.Items.Add(new LayoutItemSave { Id = "bench", X = double.NaN });
            broken.Items.Add(new LayoutItemSave { Id = "bench", X = 1e30 });
            broken.Items.Add(new LayoutItemSave { Id = "bench", Z = double.PositiveInfinity });
            broken.Items.Add(new LayoutItemSave { Id = "table_bistro", X = 5, Z = 1, Rot = 99, Color = -3 });
            LayoutSave big = new LayoutSave { Name = "Big", Items = Enumerable.Range(0, 300).Select(i => new LayoutItemSave { Id = "plant_pot" }).ToList() };
            state.Layouts = new List<LayoutSave> { null, new LayoutSave { Name = "NoItems", Items = null }, broken, big };
            for (int i = 0; i < 20; i++) state.Layouts.Add(new LayoutSave { Name = "", Items = new List<LayoutItemSave> { new LayoutItemSave { Id = "bench" } } });
            Simulation fixedUp = Simulation.FromSave(state);
            SavedLayout first = fixedUp.Layouts[0];
            Check("6.12: a broken block: bad entries dropped, turn and colour clamped, name trimmed and cut",
                first.Name == "A very long name that go" && first.Day == 1 && first.Place == "" && first.Items.Count == 1 && first.Items[0].Id == "table_bistro" && first.Items[0].Rot == 3 && first.Items[0].Color == 0, first.Name + " " + first.Items.Count);
            Check("6.12: ...at most 12 layouts of 200 items, a missing name gets one", fixedUp.Layouts.Count == 12 && fixedUp.Layouts[1].Items.Count == 200 && fixedUp.Layouts[2].Name.Length > 0, fixedUp.Layouts.Count + " " + fixedUp.Layouts[1].Items.Count);
        }
    }
}
