using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 6.12 layout helpers (spec docs/specs/6.12-layout-helpers.md): move, copy and sell several items at once, and saved
    /// layouts. A group is checked as it would stand afterwards and changes all or nothing; one undo takes back the whole thing.
    /// </summary>
    public sealed partial class Simulation
    {
        private const string GroupEmptyText = "Nothing is selected.";

        // ---------- the group checks ----------

        /// <summary>The selected items (each once). Fixed items are never part of a group.</summary>
        private string Selection(IList<int> uids, out List<PlacedItem> sel)
        {
            sel = new List<PlacedItem>();
            if (uids == null || uids.Count == 0) return GroupEmptyText;
            HashSet<int> seen = new HashSet<int>();
            for (int i = 0; i < uids.Count; i++)
            {
                if (!seen.Add(uids[i])) continue;
                PlacedItem p = State.Furniture.ByUid(uids[i]);
                if (p == null) return "That item is gone.";
                if (p.Def.Fixed) return FixedStaysText(p.Def);
                sel.Add(p);
            }
            return null;
        }

        private List<PlacedItem> CopyOfItems()
        {
            List<PlacedItem> l = new List<PlacedItem>();
            for (int i = 0; i < State.Furniture.Items.Count; i++) l.Add(State.Furniture.Items[i].Copy());
            return l;
        }

        private static PlacedItem Find(List<PlacedItem> items, int uid)
        {
            for (int i = 0; i < items.Count; i++) if (items[i].Uid == uid) return items[i];
            return null;
        }

        /// <summary>Does this footprint fit among <paramref name="items"/>? The furniture list holds them only while asking.</summary>
        private string FitAmong(List<PlacedItem> items, PlacedItem p)
        {
            List<PlacedItem> list = State.Furniture.Items;
            List<PlacedItem> present = new List<PlacedItem>(list);
            try
            {
                list.Clear();
                list.AddRange(items);
                return State.Furniture.FitReason(Area, p.Def, p.Rot, p.X, p.Z, p.Uid);
            }
            finally
            {
                list.Clear();
                list.AddRange(present);
            }
        }

        private static int SeatsOf(List<PlacedItem> items) { int n = 0; for (int i = 0; i < items.Count; i++) n += items[i].Def.Seats; return n; }

        private string SeatCapText() { return "No room for more seats here (" + Area.SeatCap + " at most)."; }

        private bool CutsOffGuests(List<PlacedItem> items)
        {
            return AtRestaurant && _dining != null && DiningMap.Compute(items, State.Furniture.Plan).Bad > _dining.Bad;
        }

        /// <summary>The rules of single items for the room as it would stand: <paramref name="placed"/> are the new or moved items in <paramref name="wanted"/>.</summary>
        private string GroupCheck(List<PlacedItem> wanted, List<PlacedItem> placed)
        {
            bool machine = false, other = false;
            for (int i = 0; i < placed.Count; i++)
            {
                string r = FitAmong(wanted, placed[i]);
                if (r != null) return r;
                if (placed[i].Def.IsMachine) machine |= !placed[i].Def.Fixed; else other = true;
            }
            int seats = SeatsOf(wanted);
            if (seats > State.Furniture.SeatCount && seats > Area.SeatCap) return SeatCapText();
            if (machine)
            {
                string role = KitchenMap.Compute(wanted, State.Furniture.Plan).Unreachable;
                if (role != null) return "Staff could not get to the " + KitchenMap.RoleWord(role) + ".";
            }
            return other && CutsOffGuests(wanted) ? "Guests could not reach that table." : null;
        }

        // ---------- move ----------

        private string GroupMovePlan(IList<int> uids, double dx, double dz, out List<PlacedItem> wanted, out List<PlacedItem> placed)
        {
            wanted = null; placed = null;
            List<PlacedItem> sel;
            string r = Selection(uids, out sel) ?? PhaseReason();
            if (r != null) return r;
            for (int i = 0; i < sel.Count; i++) { r = OccupiedReason(sel[i]); if (r != null) return r; }
            double c = Area.Cell;
            dx = Math.Round(dx / c) * c;
            dz = Math.Round(dz / c) * c;
            wanted = CopyOfItems();
            placed = new List<PlacedItem>();
            for (int i = 0; i < sel.Count; i++)
            {
                PlacedItem p = Find(wanted, sel[i].Uid);
                p.X += dx; p.Z += dz;
                placed.Add(p);
            }
            return GroupCheck(wanted, placed);
        }

        /// <summary>Why these items cannot all be moved by this much (null = they can). The distance is snapped to whole cells.</summary>
        public string GroupMoveReason(IList<int> uids, double dx, double dz)
        {
            List<PlacedItem> wanted, placed;
            return GroupMovePlan(uids, dx, dz, out wanted, out placed);
        }

        public bool GroupMove(IList<int> uids, double dx, double dz)
        {
            List<PlacedItem> wanted, placed;
            if (GroupMovePlan(uids, dx, dz, out wanted, out placed) != null) return false;
            PlacedItem was = State.Furniture.ByUid(placed[0].Uid);
            if (Math.Abs(placed[0].X - was.X) < 1e-9 && Math.Abs(placed[0].Z - was.Z) < 1e-9) return true;   // already there: nothing to undo
            CommitBatch(wanted, 0.0, 0.0, "moving " + ItemsText(placed.Count));
            return true;
        }

        private static string ItemsText(int n) { return n + (n == 1 ? " item" : " items"); }

        // ---------- copy ----------

        /// <summary>What buying a copy of each of these items costs.</summary>
        public double GroupPrice(IList<int> uids)
        {
            List<PlacedItem> sel;
            Selection(uids, out sel);
            double sum = 0;
            for (int i = 0; i < sel.Count; i++) if (!sel[i].Def.IsMachine) sum += BuildCost(sel[i].Def.Price);
            return sum;
        }

        private string GroupCopyPlan(IList<int> uids, double dx, double dz, out List<PlacedItem> wanted, out List<PlacedItem> placed)
        {
            wanted = null; placed = null;
            List<PlacedItem> sel;
            string r = Selection(uids, out sel);
            if (r != null) return r;
            for (int i = 0; i < sel.Count; i++) if (sel[i].Def.IsMachine) return "Machines cannot be copied.";
            r = PhaseReason() ?? BuyPhaseReason();
            if (r != null) return r;
            double c = Area.Cell;
            dx = Math.Round(dx / c) * c;
            dz = Math.Round(dz / c) * c;
            wanted = CopyOfItems();
            placed = new List<PlacedItem>();
            double cost = 0;
            for (int i = 0; i < sel.Count; i++)
            {
                FurnitureDef d = sel[i].Def;
                if (!Area.Allows(d)) return "That does not fit here.";
                r = FurnitureLockedReason(d);
                if (r != null) return r;
                PlacedItem p = sel[i].Copy();
                p.Uid = -1 - i; p.X += dx; p.Z += dz; p.Original = false; p.Paid = BuildCost(d.Price);
                cost += p.Paid;
                wanted.Add(p);
                placed.Add(p);
            }
            r = GroupCheck(wanted, placed);
            if (r != null) return r;
            return State.Wallet.CanAfford(cost) ? null : "Not enough cash.";
        }

        /// <summary>Why copies of these items cannot be bought and put this far from them (null = they can).</summary>
        public string GroupCopyReason(IList<int> uids, double dx, double dz)
        {
            List<PlacedItem> wanted, placed;
            return GroupCopyPlan(uids, dx, dz, out wanted, out placed);
        }

        /// <summary>Buy the copies. Returns their numbers, or an empty list when refused.</summary>
        public List<int> GroupCopy(IList<int> uids, double dx, double dz)
        {
            List<int> made = new List<int>();
            List<PlacedItem> wanted, placed;
            if (GroupCopyPlan(uids, dx, dz, out wanted, out placed) != null) return made;
            double cost = 0;
            for (int i = 0; i < placed.Count; i++) { cost += placed[i].Paid; placed[i].Uid = State.Furniture.NextUid++; made.Add(placed[i].Uid); }
            CommitBatch(wanted, -cost, cost, "copying " + ItemsText(placed.Count));
            Events.RaiseNotice(ItemsText(placed.Count) + " placed.");
            return made;
        }

        // ---------- sell ----------

        /// <summary>What selling all of these gives back.</summary>
        public double GroupSellPrice(IList<int> uids)
        {
            List<PlacedItem> sel;
            Selection(uids, out sel);
            double sum = 0;
            for (int i = 0; i < sel.Count; i++) sum += SellPrice(sel[i].Uid);
            return sum;
        }

        public string GroupSellReason(IList<int> uids)
        {
            List<PlacedItem> sel;
            string r = Selection(uids, out sel);
            if (r != null) return r;
            for (int i = 0; i < sel.Count; i++) if (sel[i].Def.IsMachine) return "Sell machines one at a time.";
            r = PhaseReason();
            for (int i = 0; i < sel.Count && r == null; i++) r = OccupiedReason(sel[i]);
            return r;
        }

        public bool GroupSell(IList<int> uids)
        {
            if (GroupSellReason(uids) != null) return false;
            List<PlacedItem> sel;
            Selection(uids, out sel);
            double back = GroupSellPrice(uids);
            List<PlacedItem> wanted = CopyOfItems();
            for (int i = 0; i < sel.Count; i++) wanted.Remove(Find(wanted, sel[i].Uid));
            CommitBatch(wanted, back, 0.0, "selling " + ItemsText(sel.Count));
            Events.RaiseNotice(ItemsText(sel.Count) + " sold for " + Wallet.Money(back) + ".");
            return true;
        }

        // ---------- one change of many items ----------

        /// <summary>Make the room look like <paramref name="wanted"/> and remember it as one undo step. <paramref name="bought"/> is equipment spending.</summary>
        private void CommitBatch(List<PlacedItem> wanted, double cash, double bought, string text)
        {
            BuildOp op = new BuildOp { Kind = OpBatch, ListBefore = CopyOfItems(), ListAfter = new List<PlacedItem>(), Cash = cash, Bought = bought, Text = text };
            for (int i = 0; i < wanted.Count; i++) op.ListAfter.Add(wanted[i].Copy());
            SetItems(wanted, cash, bought);
            Record(op);
        }

        private void SetItems(List<PlacedItem> items, double cash, double bought)
        {
            FurnitureState f = State.Furniture;
            f.Items.Clear();
            f.Items.AddRange(items);
            for (int i = 0; i < items.Count; i++) f.NextUid = Math.Max(f.NextUid, items[i].Uid + 1);
            State.Wallet.Add(cash);
            State.Ledger.Equipment += bought;
            FurnitureChanged();
        }

        /// <summary>Undo or redo of a change of many items: only what the step changed is touched, with the same checks as a new one.</summary>
        private string ApplyBatchOp(BuildOp op, bool forward, bool checkOnly)
        {
            List<PlacedItem> from = forward ? op.ListBefore : op.ListAfter, to = forward ? op.ListAfter : op.ListBefore;
            FurnitureState f = State.Furniture;
            List<PlacedItem> wanted = new List<PlacedItem>(), placed = new List<PlacedItem>();
            bool adding = false;
            string r;
            for (int i = 0; i < to.Count; i++)
            {
                PlacedItem t = to[i], was = Find(from, t.Uid), cur = f.ByUid(t.Uid);
                if (was == null)
                {
                    if (cur != null) return "Something is already there.";
                    adding = true;
                }
                else if (was.X == t.X && was.Z == t.Z && was.Rot == t.Rot && was.Color == t.Color)
                {
                    if (cur != null) wanted.Add(cur);
                    continue;
                }
                else
                {
                    if (cur == null) return "That item is gone.";
                    r = OccupiedReason(cur);
                    if (r != null) return r;
                }
                PlacedItem p = t.Copy();
                wanted.Add(p);
                placed.Add(p);
            }
            for (int i = 0; i < from.Count; i++)
            {
                if (Find(to, from[i].Uid) != null) continue;
                PlacedItem cur = f.ByUid(from[i].Uid);
                if (cur == null) return "That item is gone.";
                r = OccupiedReason(cur);
                if (r != null) return r;
            }
            // something that appeared without the history (a new machine from an upgrade) stays
            for (int i = 0; i < f.Items.Count; i++)
                if (Find(from, f.Items[i].Uid) == null && Find(to, f.Items[i].Uid) == null) wanted.Add(f.Items[i]);
            double cash = forward ? op.Cash : -op.Cash;
            if (((forward && op.Bought > 0) || (adding && cash < 0)) && Phase != DayPhase.Open) return "You can only buy during the day.";
            r = GroupCheck(wanted, placed);
            if (r != null) return r;
            if (cash < 0 && !State.Wallet.CanAfford(-cash)) return "Not enough cash.";
            if (!checkOnly) SetItems(wanted, cash, forward ? op.Bought : -op.Bought);
            return null;
        }

        // ---------- saved layouts ----------

        public IReadOnlyList<SavedLayout> Layouts { get { return State.Layouts.Layouts; } }

        private List<LayoutItem> RoomAsLayout()
        {
            List<LayoutItem> l = new List<LayoutItem>();
            for (int i = 0; i < State.Furniture.Items.Count && l.Count < Balance.Build.LayoutItemsMax; i++)
            {
                PlacedItem p = State.Furniture.Items[i];
                if (!p.Def.IsMachine) l.Add(new LayoutItem { Id = p.Id, X = p.X, Z = p.Z, Rot = p.Rot, Color = p.Color });
            }
            return l;
        }

        private SavedLayout LayoutAt(int index) { return index >= 0 && index < Layouts.Count ? Layouts[index] : null; }

        private string LayoutNameReason(string name, int self)
        {
            string n = LayoutBook.CleanName(name);
            if (n.Length == 0) return "Give the layout a name.";
            if (n.Length > Balance.Build.LayoutNameMax) return "A name has " + Balance.Build.LayoutNameMax + " characters at most.";
            for (int i = 0; i < Layouts.Count; i++)
                if (i != self && string.Equals(Layouts[i].Name, n, StringComparison.OrdinalIgnoreCase)) return "You already have a layout with that name.";
            return null;
        }

        private string EmptyRoomReason() { return RoomAsLayout().Count == 0 ? "There is nothing here to save." : null; }

        public string SaveLayoutReason(string name)
        {
            string r = EmptyRoomReason() ?? LayoutNameReason(name, -1);
            if (r != null) return r;
            return Layouts.Count >= Balance.Build.LayoutsMax ? "You can keep " + Balance.Build.LayoutsMax + " layouts at most." : null;
        }

        /// <summary>Save the tables, seats and decor of this room under a new name.</summary>
        public bool SaveLayout(string name)
        {
            if (SaveLayoutReason(name) != null) return false;
            State.Layouts.Layouts.Add(new SavedLayout { Name = LayoutBook.CleanName(name), Place = State.City.Here, Day = State.Day, Items = RoomAsLayout() });
            return true;
        }

        public string OverwriteLayoutReason(int index) { return LayoutAt(index) == null ? "That layout is gone." : EmptyRoomReason(); }

        /// <summary>Save this room over a layout; the name stays.</summary>
        public bool OverwriteLayout(int index)
        {
            if (OverwriteLayoutReason(index) != null) return false;
            SavedLayout l = LayoutAt(index);
            l.Place = State.City.Here; l.Day = State.Day; l.Items = RoomAsLayout();
            return true;
        }

        public string RenameLayoutReason(int index, string name) { return LayoutAt(index) == null ? "That layout is gone." : LayoutNameReason(name, index); }

        public bool RenameLayout(int index, string name)
        {
            if (RenameLayoutReason(index, name) != null) return false;
            LayoutAt(index).Name = LayoutBook.CleanName(name);
            return true;
        }

        public bool DeleteLayout(int index)
        {
            if (LayoutAt(index) == null) return false;
            State.Layouts.Layouts.RemoveAt(index);
            return true;
        }

        /// <summary>
        /// What using a saved layout here would do. Machines stay. Each saved piece uses one you already have here (same item: the
        /// original table first, then the same colour, then any), else it is bought; seats come before decor. What the layout does
        /// not use is sold. Changes nothing.
        /// </summary>
        public LayoutPlan PreviewLayout(int index)
        {
            LayoutPlan plan = new LayoutPlan();
            SavedLayout layout = LayoutAt(index);
            if (layout == null) { plan.Reason = "That layout is gone."; return plan; }

            List<LayoutItem> wish = new List<LayoutItem>();
            for (int pass = 0; pass < 2; pass++)
                foreach (LayoutItem i in layout.Items)
                {
                    FurnitureDef d = Catalog.FurnitureItem(i.Id);
                    if (d != null && !d.IsMachine && d.HasSeats == (pass == 0)) wish.Add(i);
                }

            List<PlacedItem> pool = new List<PlacedItem>(), result = new List<PlacedItem>();
            foreach (PlacedItem p in State.Furniture.Items) if (p.Def.IsMachine) result.Add(p.Copy()); else pool.Add(p);

            // pieces already on a saved spot, and the saved spot the original table takes: its own, else the first of its kind
            PlacedItem[] exact = new PlacedItem[wish.Count];
            HashSet<int> onSpot = new HashSet<int>();
            for (int i = 0; i < wish.Count; i++)
            {
                Vec2 c = SpotOf(wish[i]);
                exact[i] = pool.Find(p => p.Id == wish[i].Id && p.Rot == wish[i].Rot && Math.Abs(p.X - c.X) < 1e-6 && Math.Abs(p.Z - c.Z) < 1e-6 && !onSpot.Contains(p.Uid));
                if (exact[i] != null) onSpot.Add(exact[i].Uid);
            }
            PlacedItem original = pool.Find(p => p.Original);
            int originalAt = -1;
            if (original != null)
            {
                originalAt = Array.IndexOf(exact, original);
                if (originalAt < 0) originalAt = wish.FindIndex(w => w.Id == original.Id);
                if (originalAt >= 0) exact[originalAt] = original;
            }

            Dictionary<int, PlacedItem> used = new Dictionary<int, PlacedItem>();   // uid: where that piece ends up
            List<PlacedItem> bought = new List<PlacedItem>();
            int seats = 0, kept = 0;
            for (int i = 0; i < wish.Count; i++)
            {
                LayoutItem w = wish[i];
                FurnitureDef d = Catalog.FurnitureItem(w.Id);
                // the piece that would be used: reserved ones are left for their own spot
                PlacedItem have = null;
                if (i == originalAt) have = original;
                if (have == null && exact[i] != null && exact[i] != original && pool.Contains(exact[i])) have = exact[i];
                if (have == null && original != null && i > originalAt && original.Id == w.Id && pool.Contains(original)) have = original;
                if (have == null) have = pool.Find(p => p.Id == w.Id && p.Color == w.Color && !Reserved(p, exact, i));
                if (have == null) have = pool.Find(p => p.Id == w.Id && !Reserved(p, exact, i));
                if (have == null) have = pool.Find(p => p.Id == w.Id);

                Vec2 c = SpotOf(w);
                PlacedItem cand = have != null ? have.Copy()
                    : new PlacedItem { Uid = -1 - bought.Count, Id = d.Id, Color = Math.Max(0, Math.Min(Math.Max(0, d.Colors - 1), w.Color)), Paid = BuildCost(d.Price) };
                cand.X = c.X; cand.Z = c.Z; cand.Rot = w.Rot & 3;

                string why = null;
                if (have == null) why = !Area.Allows(d) ? "Not sold here." : FurnitureLockedReason(d);
                if (why == null) why = FitAmong(result, cand);
                if (why == null && seats + d.Seats > Area.SeatCap) why = SeatCapText();
                if (why == null)
                {
                    result.Add(cand);
                    if (CutsOffGuests(result)) { result.Remove(cand); why = "Guests could not reach that table."; }
                }
                if (why != null) { plan.Skips.Add(new LayoutSkip { Name = d.Name, Reason = why }); continue; }
                seats += d.Seats;
                kept++;
                if (have == null) { bought.Add(cand); plan.BuyCost += cand.Paid; }
                else { pool.Remove(have); used[have.Uid] = cand; }
            }

            // the room afterwards in today's order (seats are built in that order), bought pieces at the end
            string occupied = null;
            foreach (PlacedItem p in State.Furniture.Items)
            {
                if (p.Def.IsMachine) { plan.Items.Add(p.Copy()); continue; }
                PlacedItem now;
                if (!used.TryGetValue(p.Uid, out now))
                {
                    plan.Sells++;
                    plan.SellBack += SellPrice(p.Uid);
                    occupied = occupied ?? OccupiedReason(p);
                    continue;
                }
                plan.Items.Add(now);
                if (Math.Abs(now.X - p.X) < 1e-9 && Math.Abs(now.Z - p.Z) < 1e-9 && now.Rot == p.Rot) continue;
                plan.Moves++;
                occupied = occupied ?? OccupiedReason(p);
            }
            plan.Items.AddRange(bought);
            plan.Buys = bought.Count;
            plan.Seats = SeatsOf(plan.Items);

            string r = PhaseReason();
            if (r == null && kept == 0) r = "Nothing in this layout fits here.";
            if (r == null && plan.Buys == 0 && plan.Moves == 0 && plan.Sells == 0) r = "Nothing would change.";
            if (r == null) r = occupied;
            if (r == null && plan.Buys > 0) r = BuyPhaseReason();
            if (r == null && plan.Net > 0 && !State.Wallet.CanAfford(plan.Net)) r = "Not enough cash.";
            plan.Reason = r;
            return plan;
        }

        private Vec2 SpotOf(LayoutItem w) { return Area.Snap(Catalog.FurnitureItem(w.Id), w.Rot, w.X, w.Z); }

        private static bool Reserved(PlacedItem p, PlacedItem[] exact, int from)
        {
            for (int k = from + 1; k < exact.Length; k++) if (exact[k] == p) return true;
            return false;
        }

        /// <summary>Do exactly what <see cref="PreviewLayout"/> says, as one undo step. False when refused.</summary>
        public bool UseLayout(int index)
        {
            LayoutPlan plan = PreviewLayout(index);
            if (plan.Reason != null) return false;
            for (int i = 0; i < plan.Items.Count; i++) if (plan.Items[i].Uid < 0) plan.Items[i].Uid = State.Furniture.NextUid++;
            string name = Layouts[index].Name;
            CommitBatch(plan.Items, -plan.Net, plan.BuyCost, "using the layout " + name);
            Events.RaiseNotice("Layout " + name + " set up.");
            return true;
        }
    }
}
