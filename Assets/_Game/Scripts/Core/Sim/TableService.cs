using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>Where a group of guests is in a table-service visit (step 3.4).</summary>
    public enum GroupState
    {
        ToDoor,       // walking to the restaurant door
        AtDoor,       // waiting at the door for a table big enough
        ToTable,      // walking to the seats
        WaitOrder,    // sitting, waiting for a waiter to take the order
        Cooking,      // the order is in the kitchen (tickets), waiting for the food
        Eating,       // served: the guests are on their own from here
        Gone          // left (no table, gave up, sold out)
    }

    /// <summary>1 to 4 people who came together and are seated together (step 3.4, restaurant with a waiter on duty).</summary>
    public sealed class TableGroup
    {
        public int Id { get; internal set; }
        public GroupState State { get; internal set; }
        public readonly List<Guest> Members = new List<Guest>();
        public int Size { get { return Members.Count; } }
        /// <summary>The table or bench (item number) they sit at, or 0.</summary>
        public int TableUid { get; internal set; }
        internal double WaitShare = -1.0;   // step 12.3, looks only: share of the patience left at the door or the table (0..1), -1 = not waiting
        internal double DoorAt;       // when the whole group was at the door
        internal double SeatedAt;     // when the whole group was seated
        internal double OrderedAt;    // when the waiter finished taking the order
        internal double ReadyAt;      // when the last ticket was ready
        internal int ReadyLane = 1;   // the window whose pass the food waits at
        internal bool Taken;          // the order was taken
        internal Waiter Waiter;       // the waiter doing the order or the delivery for this group
    }

    /// <summary>What a waiter is doing.</summary>
    public enum WaiterStage { Idle, ToTable, Taking, ToPassWithOrders, ToPassPickup, ToTableServe, Serving }

    /// <summary>A waiter on shift (step 3.4). The view reads Pos, Heading, Carrying and Moving; everything else is the Simulation's.</summary>
    public sealed class Waiter
    {
        public int Place { get; internal set; }
        public Employee Person { get; internal set; }
        public Vec2 Pos { get; internal set; }
        public Vec2 Heading { get; internal set; }
        /// <summary>Carrying a tray of food to a table.</summary>
        public bool Carrying { get; internal set; }
        public WaiterStage Stage { get; internal set; }
        public bool Moving { get { return Path.Count > 0; } }
        /// <summary>Short words for a bubble or card: "Taking an order", "Bringing food", "Waiting by the pass".</summary>
        public string Doing
        {
            get
            {
                switch (Stage)
                {
                    case WaiterStage.ToTable: return "Going to a table";
                    case WaiterStage.Taking: return "Taking an order";
                    case WaiterStage.ToPassWithOrders: return "Taking the order to the kitchen";
                    case WaiterStage.ToPassPickup: return "Fetching food";
                    case WaiterStage.ToTableServe: return "Bringing food";
                    case WaiterStage.Serving: return "Serving";
                    default: return "Waiting by the pass";
                }
            }
        }
        internal readonly List<Vec2> Path = new List<Vec2>();
        internal TableGroup Group;
        /// <summary>Step 6.2, looks only: the group whose food is on the tray, or null.</summary>
        public TableGroup Serves { get { return Carrying ? Group : null; } }
        internal double Timer;
        internal int Lane = 1;
    }

    public sealed partial class Simulation
    {
        private double _now;                                   // sim seconds since this morning (the clock for waits and tickets)
        internal readonly List<TableGroup> _groups = new List<TableGroup>();
        internal readonly List<Waiter> _waiters = new List<Waiter>();
        internal readonly List<Guest> _tickets = new List<Guest>();   // orders at the pass, waiting for a window to cook them
        private int _nextGroupId = 1;
        internal ServiceLine Service2 { get; private set; }

        /// <summary>The groups at the door, walking or sitting, that have not been served yet.</summary>
        public IReadOnlyList<TableGroup> Groups { get { return _groups; } }
        /// <summary>The waiters on shift now.</summary>
        public IReadOnlyList<Waiter> Waiters { get { return _waiters; } }

        /// <summary>Window 2 as the view sees it (null without the second till).</summary>
        public ServiceLine ServiceLine2 { get { return HasTill2 ? Service2 : null; } }

        /// <summary>Window 2's crew right now (no fallback: nobody there means it is closed).</summary>
        public Crew Crew2() { return State.Staff.Crew2At(Math.Min(23, (int)Math.Floor(State.Clock.Hour))); }

        /// <summary>Is a waiter on duty right now? Then guests who want to sit come as groups and are served at the table. Only at a restaurant.</summary>
        public bool TableServiceOn
        {
            get
            {
                if (!AtRestaurant) return false;
                int hour = Math.Min(23, (int)Math.Floor(State.Clock.Hour));
                if (!State.Staff.AnyWaiterAt(hour)) return false;
                // last call: no new groups in the last minutes of the last waiter's shift (the waiter then finishes the groups already inside)
                bool lastHour = hour >= 23 || !State.Staff.AnyWaiterAt(hour + 1);
                return !lastHour || State.Clock.Hour - hour < 1.0 - Balance.Waiters.LastCallMinutes / 60.0;
            }
        }

        /// <summary>Real paths are walked in the dining room: while table service is on or window 2 exists (a restaurant without either plays as in 3.3, straight lines).</summary>
        internal bool PathsOn { get { return AtRestaurant && _dining != null && (State.Furniture.HasTill2 || TableServiceOn || (State.Furniture.Plan != null && State.Furniture.Plan.HasBarriers)); } }   // step 5.4b: nobody walks through walls

        /// <summary>This guest walks real paths to and from the seat.</summary>
        internal bool WalksPaths(Guest g) { return AtRestaurant && _dining != null && (g.Group != null || PathsOn); }

        /// <summary>Sim seconds since this morning (the clock for waits and tickets).</summary>
        internal double Now { get { return _now; } }

        /// <summary>The guest's walk to a seat: at a restaurant with real paths, in through the door and round the furniture; otherwise a straight line.</summary>
        internal void SeatPath(Guest g, int seat)
        {
            g.Path.Clear();
            if (WalksPaths(g) && _dining != null && _dining.Reaches(seat))
            {
                g.Path.Add(new Vec2(Balance.Restaurant.DoorX, Balance.Restaurant.OutsideZ));
                List<Vec2> pts = DiningMap.Points(_dining.DoorToSeat(seat));
                for (int i = 0; i < pts.Count; i++) g.Path.Add(pts[i]);
            }
            g.Path.Add(_seatPositions[seat]);
        }

        /// <summary>The way out from a seat: round the furniture, through the door, then along the sidewalk to the exit on the guest's own side.</summary>
        internal void LeavePath(Guest g, int seat)
        {
            g.Path.Clear();
            if (_dining != null && _dining.Reaches(seat))
            {
                List<Vec2> pts = DiningMap.Points(_dining.SeatToDoor(seat));
                for (int i = 0; i < pts.Count; i++) g.Path.Add(pts[i]);
                g.Path.Add(new Vec2(Balance.Restaurant.DoorX, Balance.Restaurant.OutsideZ));
                g.Path.Add(new Vec2(Balance.Restaurant.DoorX, Balance.Layout.LeaveZ));
            }
            else g.Path.Add(new Vec2(g.Pos.X, g.Pos.Z < Balance.Layout.SidewalkZ0 ? Balance.Layout.LeaveZ : g.Pos.Z));
            g.Path.Add(new Vec2(g.Dir > 0 ? Balance.Layout.ExitX : -Balance.Layout.ExitX, State.Rng.Pick(Balance.Layout.LaneZ)));
        }

        // ---------- idle checks ----------

        /// <summary>Nobody is being served at either window and no table is waiting for anything (the day can fast-forward).</summary>
        internal bool ServiceIdle()
        {
            if (Service.Current != null || Service2.Busy) return false;
            return _groups.Count == 0 && _tickets.Count == 0 && (_deliveries.Count == 0 || CurrentCrew().Lead == null);   // step 4.3: not past an open delivery order (unless nobody is left to pack it; midnight cancels it)
        }

        // ---------- tickets ----------

        /// <summary>The ticket that has waited longest at the pass (null when none).</summary>
        internal Guest OldestTicket()
        {
            Guest best = null;
            for (int i = 0; i < _tickets.Count; i++) if (best == null || _tickets[i].TicketAt < best.TicketAt) best = _tickets[i];
            return best;
        }

        internal void RemoveTicket(Guest g) { _tickets.Remove(g); }

        /// <summary>A ticket's food is ready at the window's pass.</summary>
        internal void TicketReady(Guest g, int lane)
        {
            g.TicketReady = true;
            g.TicketLane = lane;
            TableGroup grp = g.Group;
            if (grp == null) return;
            if (AllReady(grp)) { grp.ReadyAt = _now; grp.ReadyLane = lane; }
        }

        private static bool AllReady(TableGroup grp)
        {
            bool any = false;
            for (int i = 0; i < grp.Members.Count; i++)
            {
                Guest m = grp.Members[i];
                if (!m.OnTicket) continue;
                any = true;
                if (!m.TicketReady) return false;
            }
            return any;
        }

        // ---------- groups ----------

        /// <summary>How many people are on their way to the door or waiting there.</summary>
        internal int DoorPeople()
        {
            int n = 0;
            for (int i = 0; i < _groups.Count; i++) if (_groups[i].State == GroupState.ToDoor || _groups[i].State == GroupState.AtDoor) n += _groups[i].Size;
            return n;
        }

        private int RollGroupSize() { return GroupSizeFor(GroupDie(State.Rng.NextDouble())); }

        /// <summary>The group size (1 to 4) for a random number from 0 to 1 (50% alone, 30% two, 12% three, 8% four).</summary>
        public static int GroupSizeFor(double r)
        {
            double acc = 0;
            double[] ch = Balance.Waiters.GroupSizeChances;
            for (int i = 0; i < ch.Length; i++) { acc += ch[i]; if (r < acc) return i + 1; }
            return ch.Length;
        }

        /// <summary>A walker decided to sit while table service is on: they bring friends and walk to the door.</summary>
        internal void StartGroup(Guest first)
        {
            int size = RollGroupSize();
            bool family = first.Need == Needs.Family;
            if (family) size = Math.Max(2, size);   // step 5B.3: the last one is the kid
            TableGroup grp = new TableGroup { Id = _nextGroupId++, State = GroupState.ToDoor };
            grp.Members.Add(first);
            first.Group = grp;
            for (int i = 1; i < size; i++)
            {
                Guest m = Ai.SpawnCompanion(first);
                m.Group = grp;
                m.IsKid = family && i == size - 1;
                grp.Members.Add(m);
            }
            int before = DoorPeople();
            _groups.Add(grp);
            for (int i = 0; i < grp.Members.Count; i++)
            {
                Guest m = grp.Members[i];
                m.State = GuestState.WaitingForTable;
                m.AtSlot = false;
                m.Path.Clear();
                m.Path.Add(DoorSpot(before + i));
            }
            Say(first, size > 1 ? "Table for " + size + ", please" : "A table, please", 2.4);
        }

        /// <summary>Where the n-th person waiting at the door stands (a little cluster in front of the door).</summary>
        public static Vec2 DoorSpot(int n)
        {
            return new Vec2(Balance.Restaurant.DoorX + ((n % 4) - 1.5) * 0.4, Balance.Restaurant.OutsideZ + (n / 4) * 0.4);
        }

        internal void GroupMemberAtDoor(Guest g)
        {
            g.State = GuestState.WaitingForTable;
            g.Heading = new Vec2(0, -1);
            TableGroup grp = g.Group;
            if (grp == null) return;
            for (int i = 0; i < grp.Members.Count; i++) if (grp.Members[i].Path.Count > 0) return;   // somebody is still walking
            if (grp.State == GroupState.ToDoor) { grp.State = GroupState.AtDoor; grp.DoorAt = _now; }
        }

        internal void GroupMemberSeated(Guest g)
        {
            g.State = GuestState.SeatedWaiting;
            g.Heading = SeatFacing(g.SeatIndex);
            TableGroup grp = g.Group;
            if (grp == null) return;
            for (int i = 0; i < grp.Members.Count; i++) if (grp.Members[i].State != GuestState.SeatedWaiting) return;
            if (grp.State == GroupState.ToTable) { grp.State = GroupState.WaitOrder; grp.SeatedAt = _now; }
        }

        /// <summary>Free seats (not taken, reachable) of each table or bench, best fit first: the fewest free seats that are enough, a table nobody sits at before a half-full one.</summary>
        private bool FindTable(int need, out int uid, List<int> seats)
        {
            uid = 0;
            seats.Clear();
            int bestFree = int.MaxValue, bestOcc = 0;
            for (int s = 0; s < _seatGroup.Length; s++)
            {
                int u = _seatGroup[s];
                // only look at a table at its first seat
                bool first = true;
                for (int k = 0; k < s; k++) if (_seatGroup[k] == u) { first = false; break; }
                if (!first) continue;
                int free = 0, occ = 0;
                for (int k = s; k < _seatGroup.Length; k++)
                {
                    if (_seatGroup[k] != u) continue;
                    if (_seatTaken[k]) occ++;
                    else if (_dining != null && _dining.Reaches(k)) free++;
                }
                if (free < need) continue;
                bool better = free < bestFree || (free == bestFree && occ == 0 && bestOcc > 0);
                if (!better) continue;
                bestFree = free; bestOcc = occ; uid = u;
            }
            if (uid == 0) return false;
            for (int k = 0; k < _seatGroup.Length && seats.Count < need; k++)
                if (_seatGroup[k] == uid && !_seatTaken[k] && _dining.Reaches(k)) seats.Add(k);
            return seats.Count == need;
        }

        private static string NoTableText(int n) { return "No table for " + n + "."; }

        // ---------- the tick ----------

        internal void TickTables(double dt)
        {
            SyncWaiters();
            List<int> seats = new List<int>();
            for (int i = 0; i < _groups.Count; i++)
            {
                TableGroup grp = _groups[i];
                switch (grp.State)
                {
                    case GroupState.AtDoor:
                    {
                        int uid;
                        // nobody is seated while no waiter is there to serve (the shift ended or the waiter is late): the group waits at the door
                        if (_waiters.Count > 0 && _dining != null && FindTable(grp.Size, out uid, seats)) { SeatGroup(grp, uid, seats); break; }
                        grp.WaitShare = 1.0 - (_now - grp.DoorAt) / (CityPatience * Balance.Waiters.DoorPatienceSeconds);
                        if (_now - grp.DoorAt >= CityPatience * Balance.Waiters.DoorPatienceSeconds) NoTable(grp);
                        break;
                    }
                    case GroupState.WaitOrder:
                        grp.WaitShare = grp.Taken ? 1.0 : 1.0 - (_now - grp.SeatedAt) / (CityPatience * Balance.Waiters.TablePatienceSeconds);
                        if (!grp.Taken && _now - grp.SeatedAt >= CityPatience * Balance.Waiters.TablePatienceSeconds && (grp.Waiter == null || grp.Waiter.Stage != WaiterStage.Taking)) GaveUp(grp);
                        break;
                    case GroupState.Cooking:
                        grp.WaitShare = 1.0 - (_now - grp.OrderedAt) / (CityPatience * Balance.Waiters.FoodPatienceSeconds);
                        if (_now - grp.OrderedAt >= CityPatience * Balance.Waiters.FoodPatienceSeconds && (grp.Waiter == null || grp.Waiter.Stage != WaiterStage.Serving)) GaveUp(grp);
                        break;
                }
            }
            for (int i = _groups.Count - 1; i >= 0; i--) if (_groups[i].State == GroupState.Eating || _groups[i].State == GroupState.Gone) _groups.RemoveAt(i);
            AssignJobs();
            for (int i = 0; i < _waiters.Count; i++) StepWaiter(_waiters[i], dt);
        }

        private void SeatGroup(TableGroup grp, int uid, List<int> seats)
        {
            grp.TableUid = uid;
            grp.State = GroupState.ToTable;
            for (int i = 0; i < grp.Members.Count; i++)
            {
                Guest m = grp.Members[i];
                int seat = seats[i];
                TakeSeat(seat);
                m.SeatIndex = seat;
                m.State = GuestState.ToSeat;
                m.Path.Clear();
                List<Vec2> pts = DiningMap.Points(_dining.DoorToSeat(seat));
                for (int k = 0; k < pts.Count; k++) m.Path.Add(pts[k]);
                m.Path.Add(_seatPositions[seat]);
            }
            Stats.TableGroups++;
            Stats.TableGuests += grp.Size;
        }

        private void NoTable(TableGroup grp)
        {
            grp.State = GroupState.Gone;
            Stats.GroupsNoTable++;
            Stats.GuestsNoTable += grp.Size;
            CountLostHour(grp.Size);   // step 6.13
            for (int i = 0; i < grp.Members.Count; i++)
            {
                Guest m = grp.Members[i];
                Say(m, NoTableText(grp.Size), 2.8);
                Ai.Leave(m);
            }
        }

        /// <summary>A seated group gave up: 1 star each ("We gave up."), nothing charged.</summary>
        private void GaveUp(TableGroup grp)
        {
            grp.State = GroupState.Gone;
            ReleaseWaiter(grp);
            Stats.GroupsGaveUp++;
            for (int i = 0; i < grp.Members.Count; i++)
            {
                Guest m = grp.Members[i];
                if (m.OnTicket) { _tickets.Remove(m); Service.Drop(m); Service2.Drop(m); m.OnTicket = false; }
                m.Rated = true;
                if (m.IsKid) { Say(m, "We gave up.", 2.8); Ai.Leave(m); continue; }   // step 5B.3: the kid does not rate
                m.RatingGiven = 1;
                m.Why = new List<RatingReason>();   // step 6.11
                RatingReason.Add(m.Why, RatingReason.Wait, Balance.Rating.Min - Balance.Rating.Start, RatingReason.GaveUpText);
                Stats.CountStarsLost(m.Why);
                Stats.Ratings.Add(1);
                Stats.Comments.Add(new GuestComment { Name = m.Name ?? "A guest", Stars = 1, Text = "We gave up." });
                Say(m, "We gave up.", 2.8);
                Ai.Leave(m);
            }
        }

        /// <summary>The day ends: every group still waiting gives up (nothing is charged).</summary>
        private void AbandonTableGroups()
        {
            for (int i = 0; i < _groups.Count; i++)
            {
                TableGroup grp = _groups[i];
                if (grp.State == GroupState.AtDoor || grp.State == GroupState.ToDoor) NoTable(grp);
                else if (grp.State != GroupState.Eating && grp.State != GroupState.Gone) GaveUp(grp);
            }
            _groups.Clear();
            _tickets.Clear();
        }

        private void ReleaseWaiter(TableGroup grp)
        {
            Waiter w = grp.Waiter;
            if (w == null) return;
            grp.Waiter = null;
            w.Group = null;
            w.Stage = WaiterStage.Idle;
            w.Carrying = false;
            w.Path.Clear();
        }

        /// <summary>"Group of 4 waiting for a table" while a group has waited more than 15 s at the door, else "".</summary>
        public string WaitingGroupText()
        {
            TableGroup worst = null;
            for (int i = 0; i < _groups.Count; i++)
            {
                TableGroup g = _groups[i];
                if (g.State != GroupState.AtDoor || _now - g.DoorAt <= Balance.Waiters.ChipAfterSeconds) continue;
                if (worst == null || g.DoorAt < worst.DoorAt) worst = g;
            }
            return worst == null ? "" : (worst.Size == 1 ? "A guest" : "Group of " + worst.Size) + " waiting for a table";
        }

        /// <summary>"Table service: 38 guests in 17 groups; 2 groups left waiting for a table." for the day report ("" when no table service happened).</summary>
        internal static string TableServiceLine(DayStats st)
        {
            if (st.TableGroups == 0 && st.GroupsNoTable == 0 && st.GroupsGaveUp == 0) return "";
            string t = "Table service: " + st.TableGuests + (st.TableGuests == 1 ? " guest" : " guests") + " in " + st.TableGroups + (st.TableGroups == 1 ? " group" : " groups") + ";";
            if (st.GroupsNoTable > 0) t += " " + st.GroupsNoTable + (st.GroupsNoTable == 1 ? " group" : " groups") + " left waiting for a table.";
            else t += " nobody left without a table.";
            if (st.GroupsGaveUp > 0) t += " " + st.GroupsGaveUp + (st.GroupsGaveUp == 1 ? " group" : " groups") + " gave up waiting for food.";
            return t;
        }

        // ---------- waiters ----------

        private void SyncWaiters()
        {
            int hour = Math.Min(23, (int)Math.Floor(State.Clock.Hour));
            int places = State.Staff.WaiterPlaces;
            for (int p = 1; p <= Stations.Waiters.Length; p++)
            {
                Employee e = p <= places && AtRestaurant ? State.Staff.WaiterAt(hour, p) : null;
                Waiter w = null;
                for (int i = 0; i < _waiters.Count; i++) if (_waiters[i].Place == p) w = _waiters[i];
                if (e == null)
                {
                    if (w != null && GroupsInside())
                    {
                        // the shift is over but guests are seated: the waiter finishes them first (no new groups come in, see TableServiceOn)
                        continue;
                    }
                    if (w != null)
                    {
                        HandBackJob(w);   // the job goes back to the pool
                        _waiters.Remove(w);
                    }
                    continue;
                }
                if (w == null)
                {
                    w = new Waiter { Place = p, Person = e, Pos = KitchenMap.Middle(KitchenMap.PassX, KitchenMap.PassZ), Heading = new Vec2(0, 1), Stage = WaiterStage.Idle };
                    _waiters.Add(w);
                    _waiters.Sort((a, b) => a.Place.CompareTo(b.Place));
                }
                else if (w.Person != e)
                {
                    // somebody else took over this place: the job goes back to the pool
                    HandBackJob(w);
                    w.Person = e; w.Stage = WaiterStage.Idle; w.Carrying = false; w.Path.Clear();
                }
            }
        }

        /// <summary>A waiter leaves or is replaced mid-job. Orders already in the waiter's hands go to the pass as tickets (else they would never be cooked); the group goes back to the pool.</summary>
        private void HandBackJob(Waiter w)
        {
            TableGroup g = w.Group;
            if (g == null) return;
            if (w.Stage == WaiterStage.ToPassWithOrders) HandInTickets(g);
            g.Waiter = null;
            w.Group = null;
        }

        /// <summary>Groups that have a table but are not served yet (they still need a waiter).</summary>
        private bool GroupsInside()
        {
            for (int i = 0; i < _groups.Count; i++)
            {
                GroupState st = _groups[i].State;
                if (st == GroupState.ToTable || st == GroupState.WaitOrder || st == GroupState.Cooking) return true;
            }
            return false;
        }

        private void AssignJobs()
        {
            if (_waiters.Count == 0) return;
            List<TableGroup> jobs = new List<TableGroup>();
            // deliveries first (oldest ready first), then orders (oldest seated first)
            List<TableGroup> deliver = new List<TableGroup>(), orders = new List<TableGroup>();
            for (int i = 0; i < _groups.Count; i++)
            {
                TableGroup g = _groups[i];
                if (g.Waiter != null) continue;
                if (g.State == GroupState.Cooking && AllReady(g)) deliver.Add(g);
                else if (g.State == GroupState.WaitOrder && !g.Taken) orders.Add(g);
            }
            deliver.Sort((a, b) => a.ReadyAt.CompareTo(b.ReadyAt));
            orders.Sort((a, b) => a.SeatedAt.CompareTo(b.SeatedAt));
            jobs.AddRange(deliver);
            jobs.AddRange(orders);
            for (int j = 0; j < jobs.Count; j++)
            {
                TableGroup g = jobs[j];
                bool isDelivery = g.State == GroupState.Cooking;
                Waiter best = null;
                List<Vec2> bestRoute = null;
                List<KitchenCell> bestCells = null, bestAisle = null;
                for (int i = 0; i < _waiters.Count; i++)
                {
                    Waiter w = _waiters[i];
                    if (w.Stage != WaiterStage.Idle) continue;
                    List<Vec2> route;
                    List<KitchenCell> din, ais;
                    bool ok = isDelivery ? RouteToPass(w, g.ReadyLane, out route, out din, out ais) : RouteToTable(w, g, out route, out din, out ais);
                    if (!ok) continue;
                    if (best == null || route.Count < bestRoute.Count) { best = w; bestRoute = route; bestCells = din; bestAisle = ais; }
                }
                if (best == null) continue;
                best.Group = g; g.Waiter = best;
                best.Path.Clear(); best.Path.AddRange(bestRoute);
                best.Lane = g.ReadyLane;
                best.Stage = isDelivery ? WaiterStage.ToPassPickup : WaiterStage.ToTable;
                CountWalk(bestCells, bestAisle);
            }
        }

        private void CountWalk(List<KitchenCell> dining, List<KitchenCell> aisle)
        {
            _kitchenToday.RecordWalk(dining);
            for (int i = 0; aisle != null && i < aisle.Count; i++)
                if (aisle[i].X >= 0 && aisle[i].X < KitchenMap.CellsX && aisle[i].Z >= 0 && aisle[i].Z < KitchenMap.CellsZ) _kitchenToday.Heat[aisle[i].X, aisle[i].Z]++;
        }

        private void StepWaiter(Waiter w, double dt)
        {
            if (w.Path.Count > 0)
            {
                double step = Balance.Build.CellSize / Balance.Waiters.SecondsPerTile * dt;
                while (step > 1e-9 && w.Path.Count > 0)
                {
                    Vec2 t = w.Path[0];
                    double dx = t.X - w.Pos.X, dz = t.Z - w.Pos.Z, d = Math.Sqrt(dx * dx + dz * dz);
                    if (d <= step + 1e-9) { w.Pos = t; w.Path.RemoveAt(0); step -= d; }
                    else { w.Pos = new Vec2(w.Pos.X + dx / d * step, w.Pos.Z + dz / d * step); w.Heading = new Vec2(dx / d, dz / d); step = 0; }
                }
                if (w.Path.Count > 0) return;
            }
            TableGroup grp = w.Group;
            List<Vec2> route;
            List<KitchenCell> din, ais;
            switch (w.Stage)
            {
                case WaiterStage.Idle:
                    // nothing to do: stand by the pass
                    if (Math.Abs(w.Pos.X - KitchenMap.Middle(KitchenMap.PassX, KitchenMap.PassZ).X) > 0.01 || Math.Abs(w.Pos.Z - KitchenMap.Middle(KitchenMap.PassX, KitchenMap.PassZ).Z) > 0.01)
                        if (RouteToPass(w, 1, out route, out din, out ais)) { w.Path.AddRange(route); CountWalk(din, ais); }
                    break;
                case WaiterStage.ToTable:
                    if (grp == null) { w.Stage = WaiterStage.Idle; break; }
                    w.Stage = WaiterStage.Taking;
                    w.Timer = Balance.Service.OrderSeconds * ServiceLine.ServeFactor(w.Person) * (1.0 + Balance.Waiters.PerExtraGuest * (grp.Size - 1));
                    break;
                case WaiterStage.Taking:
                    w.Timer -= dt;
                    if (w.Timer > 0) break;
                    if (grp == null) { w.Stage = WaiterStage.Idle; break; }
                    TakeOrders(w, grp);
                    if (grp.State == GroupState.Gone) { w.Group = null; w.Stage = WaiterStage.Idle; break; }
                    w.Stage = WaiterStage.ToPassWithOrders;
                    if (RouteToPass(w, 1, out route, out din, out ais)) { w.Path.AddRange(route); CountWalk(din, ais); }
                    break;
                case WaiterStage.ToPassWithOrders:
                    if (grp != null) HandInTickets(grp);
                    if (grp != null) grp.Waiter = null;
                    w.Group = null; w.Stage = WaiterStage.Idle;
                    break;
                case WaiterStage.ToPassPickup:
                    if (grp == null) { w.Stage = WaiterStage.Idle; break; }
                    w.Carrying = true;
                    w.Stage = WaiterStage.ToTableServe;
                    if (RouteToTable(w, grp, out route, out din, out ais)) { w.Path.AddRange(route); CountWalk(din, ais); }
                    break;
                case WaiterStage.ToTableServe:
                    if (grp == null) { w.Carrying = false; w.Stage = WaiterStage.Idle; break; }
                    w.Stage = WaiterStage.Serving;
                    w.Timer = Balance.Service.HandOffSeconds * ServiceLine.ServeFactor(w.Person);
                    break;
                case WaiterStage.Serving:
                    w.Timer -= dt;
                    if (w.Timer > 0) break;
                    if (grp != null) ServeGroup(grp);
                    w.Carrying = false; w.Group = null; w.Stage = WaiterStage.Idle;
                    break;
            }
        }

        /// <summary>The waiter takes everyone's order, in seat order, with the same rules as the window.</summary>
        private void TakeOrders(Waiter w, TableGroup grp)
        {
            grp.Taken = true;
            grp.OrderedAt = _now;
            Employee lead = CurrentCrew().Lead;
            if (!FoodLeft() && !ChefMainLeft())   // step 5.3
            {
                grp.State = GroupState.Gone;
                for (int i = 0; i < grp.Members.Count; i++)
                {
                    Stats.SoldOut++;
                    Say(grp.Members[i], "Sold out!", 2.6);
                    Ai.Leave(grp.Members[i]);
                }
                return;
            }
            bool any = false;
            List<Guest> order = new List<Guest>(grp.Members);
            order.Sort((a, b) => a.SeatIndex.CompareTo(b.SeatIndex));
            for (int i = 0; i < order.Count; i++)
            {
                Guest m = order[i];
                if ((!FoodLeft() && !ChefMainLeft()) || !Service.RollOrder(m, w.Person, lead))
                {
                    CouldNotOrder(m);   // step 5B.3
                    Ai.Leave(m);
                    grp.Members.Remove(m);
                    continue;
                }
                m.OnTicket = true;
                m.TicketReady = false;
                any = true;
                Say(m, m.Free ? "Free with my card!" : (m.Combo != null ? "Combo, please!" : m.Order.Text + ", please"), 2.2);
            }
            if (!any) { grp.State = GroupState.Gone; return; }
            grp.State = GroupState.Cooking;
        }

        /// <summary>The waiter reached the pass: the orders become tickets.</summary>
        private void HandInTickets(TableGroup grp)
        {
            for (int i = 0; i < grp.Members.Count; i++)
            {
                Guest m = grp.Members[i];
                if (!m.OnTicket || m.TicketReady) continue;
                m.TicketAt = _now;
                if (!_tickets.Contains(m)) _tickets.Add(m);
            }
        }

        /// <summary>The food is at the table: everybody pays like at the window and starts eating.</summary>
        private void ServeGroup(TableGroup grp)
        {
            bool quick = _now - grp.OrderedAt <= Balance.Waiters.QuickServiceSeconds;
            double waitedFood = _now - grp.OrderedAt;
            double seated = grp.OrderedAt - grp.SeatedAt;
            grp.State = GroupState.Eating;
            for (int i = 0; i < grp.Members.Count; i++)
            {
                Guest m = grp.Members[i];
                if (!m.OnTicket) continue;
                m.OnTicket = false;
                m.Quick = quick;
                m.Waited = Math.Max(0.0, seated + waitedFood - Balance.Waiters.WaitGraceSeconds);   // a table is a slower pace: the first stretch of waiting costs nothing
                double bill = Service.Charge(m);
                Ai.StartEating(m);
                Say(m, m.TooHot ? TooHotText : m.Free ? "Free with my card!" : "Thanks!", 1.8);   // menu pack 6
                Events.RaiseServed(m, bill);
            }
        }

        // ---------- routes (waiters walk the aisle and the dining room) ----------

        private bool RouteToTable(Waiter w, TableGroup grp, out List<Vec2> route, out List<KitchenCell> din, out List<KitchenCell> aisle)
        {
            route = null; din = null; aisle = null;
            if (_dining == null || grp.Members.Count == 0) return false;
            int seat = -1;
            for (int i = 0; i < grp.Members.Count; i++) if (grp.Members[i].SeatIndex >= 0 && (seat < 0 || grp.Members[i].SeatIndex < seat)) seat = grp.Members[i].SeatIndex;
            if (seat < 0 || !_dining.Reaches(seat)) return false;
            return DiningRoute(w, _dining.ApproachX[seat], _dining.ApproachZ[seat], out route, out din, out aisle);
        }

        /// <summary>From where the waiter is to a dining cell: along the aisle if they are behind the counter, then the shortest way round the furniture.</summary>
        private bool DiningRoute(Waiter w, int tx, int tz, out List<Vec2> route, out List<KitchenCell> din, out List<KitchenCell> aisle)
        {
            route = new List<Vec2>(); din = new List<KitchenCell>(); aisle = new List<KitchenCell>();
            int sx, sz;
            if (w.Pos.X >= Balance.City.RoomX0)
            {
                KitchenCell c = DiningMap.CellAt(w.Pos.X, w.Pos.Z);
                sx = Math.Max(0, Math.Min(DiningMap.CellsX - 1, c.X)); sz = Math.Max(0, Math.Min(DiningMap.CellsZ - 1, c.Z));
            }
            else
            {
                AisleEastTo(w.Pos.X, route, aisle);
                sx = DiningMap.GateIx; sz = DiningMap.GateIz;
            }
            if (_dining.Blocked[sx, sz]) { sx = DiningMap.GateIx; sz = DiningMap.GateIz; }
            int[,] dist, from;
            _dining.Search(sx, sz, out dist, out from);
            List<KitchenCell> path = GridSearch.PathTo(dist, from, tx, tz);
            if (path.Count == 0) { route = null; return false; }
            for (int i = 0; i < path.Count; i++) { route.Add(DiningMap.Middle(path[i])); din.Add(path[i]); }
            return true;
        }

        private bool RouteToPass(Waiter w, int lane, out List<Vec2> route, out List<KitchenCell> din, out List<KitchenCell> aisle)
        {
            route = new List<Vec2>(); din = new List<KitchenCell>(); aisle = new List<KitchenCell>();
            int passIx = lane == 2 && HasTill2 ? KitchenMap.Pass2X : KitchenMap.PassX;
            double fromX = w.Pos.X;
            if (w.Pos.X >= Balance.City.RoomX0)
            {
                KitchenCell c = DiningMap.CellAt(w.Pos.X, w.Pos.Z);
                int sx = Math.Max(0, Math.Min(DiningMap.CellsX - 1, c.X)), sz = Math.Max(0, Math.Min(DiningMap.CellsZ - 1, c.Z));
                if (_dining == null) return false;
                if (_dining.Blocked[sx, sz]) { sx = DiningMap.GateIx; sz = DiningMap.GateIz; }
                int[,] dist, from;
                _dining.Search(sx, sz, out dist, out from);
                List<KitchenCell> path = GridSearch.PathTo(dist, from, DiningMap.GateIx, DiningMap.GateIz);
                if (path.Count == 0) { route = null; return false; }
                for (int i = 0; i < path.Count; i++) { route.Add(DiningMap.Middle(path[i])); din.Add(path[i]); }
                fromX = Balance.Kitchen.X1 + Balance.Build.CellSize / 2.0;   // the gap, then the aisle
                route.Add(new Vec2(fromX, Balance.Kitchen.PassZ0 + Balance.Build.CellSize / 2.0));
                AisleWestTo(KitchenMap.CellsX - 1, passIx, route, aisle, true);
            }
            else
            {
                int ix = Math.Max(0, Math.Min(KitchenMap.CellsX - 1, (int)Math.Floor((fromX - KitchenMap.X0) / Balance.Build.CellSize)));
                AisleWestTo(ix, passIx, route, aisle, false);
            }
            return true;
        }

        private static double AisleZ { get { return Balance.Kitchen.PassZ0 + Balance.Build.CellSize / 2.0; } }

        /// <summary>Aisle cells from the one the person stands in, eastwards to the gap.</summary>
        private static void AisleEastTo(double fromX, List<Vec2> route, List<KitchenCell> aisle)
        {
            int ix = Math.Max(0, Math.Min(KitchenMap.CellsX - 1, (int)Math.Floor((fromX - KitchenMap.X0) / Balance.Build.CellSize)));
            for (int x = ix; x < KitchenMap.CellsX; x++) { route.Add(KitchenMap.Middle(x, KitchenMap.PassZ)); aisle.Add(new KitchenCell(x, KitchenMap.PassZ)); }
            route.Add(new Vec2(Balance.Kitchen.X1 + Balance.Build.CellSize / 2.0, AisleZ));
        }

        /// <summary>Aisle cells from index <paramref name="fromIx"/> to the pass cell (either direction).</summary>
        private static void AisleWestTo(int fromIx, int passIx, List<Vec2> route, List<KitchenCell> aisle, bool includeFrom)
        {
            int step = passIx >= fromIx ? 1 : -1;
            for (int x = includeFrom ? fromIx : fromIx + step; step > 0 ? x <= passIx : x >= passIx; x += step)
            {
                route.Add(KitchenMap.Middle(x, KitchenMap.PassZ));
                aisle.Add(new KitchenCell(x, KitchenMap.PassZ));
            }
            if (fromIx == passIx && !includeFrom) route.Add(KitchenMap.Middle(passIx, KitchenMap.PassZ));
        }
    }
}
