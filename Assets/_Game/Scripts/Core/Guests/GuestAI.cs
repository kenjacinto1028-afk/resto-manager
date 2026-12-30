using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// The brain of the guests. Each guest follows a little state machine:
    /// Walk the sidewalk -> maybe stop (or see "Sold out" / "Line too long") -> Queue -> Order at the
    /// window -> Eat (seat, standing or to go) -> rate the visit -> Leave. This class moves guests and
    /// decides when they change state; the cooking itself is in <see cref="ServiceLine"/>.
    /// </summary>
    public sealed class GuestAI
    {
        private readonly Simulation _sim;

        internal GuestAI(Simulation sim) { _sim = sim; }

        private Rng Rng { get { return _sim.State.Rng; } }

        // ---------- spawning ----------

        /// <summary>A new passerby appears at one end of the sidewalk (50/50 left or right).</summary>
        internal Guest Spawn(Regular regular = null)
        {
            bool fromLeft = Rng.Chance(Balance.Guests.LeftSideChance);
            int dir = fromLeft ? 1 : -1;
            double x = dir > 0 ? -Balance.Layout.ExitX + Rng.Range(0, Balance.Layout.EntryJitterX) : Balance.Layout.ExitX - Rng.Range(0, Balance.Layout.EntryJitterX);
            double z = Rng.Pick(Balance.Layout.LaneZ) + Rng.Range(-Balance.Layout.LaneJitter, Balance.Layout.LaneJitter);
            Guest g = new Guest();
            g.Id = _sim.NextGuestId();
            g.Taste = _sim.RollTaste(g.Id);   // step 3.1: own dice, not the main Rng
            g.Dir = dir;
            g.Pos = new Vec2(x, z);
            g.Heading = new Vec2(dir, 0);
            g.Speed = Rng.Range(Balance.Guests.WalkSpeedMin, Balance.Guests.WalkSpeedMax);
            g.PatienceLeft = Rng.Range(Balance.Guests.PatienceMin, Balance.Guests.PatienceMax);
            g.Look = Rng.NextDouble();
            if (regular != null)
            {
                g.Regular = regular;
                g.Look = regular.Def.Look;
                g.PatienceLeft *= Balance.Regulars.PatienceMultiplier;
            }
            if (regular == null) _sim.TryMakeCritic(g);
            if (regular == null && !g.IsCritic) g.Need = _sim.RollNeed(g.Id);   // step 5B.3: own dice
            if (_sim.OwnerHas(OwnerCatalog.Host1)) g.PatienceLeft *= Balance.Owner.PatienceFactor;   // step 5B.1
            g.PatienceLeft *= _sim.CityPatience;   // step 9.4
            g.MaxPatience = g.PatienceLeft;
            _sim.MaybeUmbrella(g);
            g.State = GuestState.Walking;
            g.Path.Add(new Vec2(dir > 0 ? Balance.Layout.ExitX : -Balance.Layout.ExitX, z));
            _sim.GuestList.Add(g);
            _sim.Stats.Passersby++;
            _sim.Events.RaiseGuestSpawned(g);
            return g;
        }

        // ---------- per-frame update ----------

        internal void Update(Guest g, double dt)
        {
            if (g.BubbleTimer > 0)
            {
                g.BubbleTimer -= dt;
                if (g.BubbleTimer <= 0) g.Bubble = null;
            }
            StepLogic(g, dt);
            StepMove(g, dt);
        }

        private void StepLogic(Guest g, double dt)
        {
            switch (g.State)
            {
                case GuestState.Walking:
                    WalkLogic(g);
                    break;
                case GuestState.ToQueue:
                case GuestState.Queued:
                    g.Waited += dt;
                    g.PatienceLeft -= dt;
                    if (g.PatienceLeft <= 0 && _sim.Service.Current != g)
                    {
                        _sim.RemoveFromQueue(g);
                        _sim.Stats.LeftInLine++;
                        _sim.CountLostHour(1);   // step 6.13
                        if (g.IsCritic) _sim.Critic.Missed("left the line after waiting too long");
                        _sim.Say(g, "Too slow...", 2.8);
                        Leave(g);
                    }
                    break;
                case GuestState.Ordering:
                case GuestState.ToWindow2:
                    g.Waited += dt;
                    break;
                case GuestState.EatingAtSeat:
                case GuestState.EatingStanding:
                    g.EatTimer -= dt;
                    if (g.EatTimer <= 0)
                    {
                        Rate(g);
                        // after eating at a table some stay a while (RULES §15)
                        bool seated = g.State == GuestState.EatingAtSeat;
                        if (seated && _sim.TryLinger(g, g.RatingGiven)) break;
                        if (seated) _sim.DirtSeated(); else _sim.DirtToGo();   // step 1.3
                        Leave(g);
                    }
                    break;
                case GuestState.Lingering:
                    _sim.TickLinger(g, dt);
                    break;
                case GuestState.Inspecting:
                    g.EatTimer -= dt;
                    if (g.EatTimer <= 0) _sim.InspectorLeaves(g);   // step 2.5
                    break;
                case GuestState.AtRival:
                    g.EatTimer -= dt;
                    if (g.EatTimer <= 0)
                    {
                        g.EatTimer = 0;
                        g.State = GuestState.Leaving;
                        g.Path.Clear();
                        g.Path.Add(new Vec2(g.Pos.X + g.Dir * 1.2, Balance.Layout.RivalSpotZ - 0.3));
                        g.Path.Add(new Vec2(g.Dir > 0 ? Balance.Layout.ExitX : -Balance.Layout.ExitX, Balance.Layout.RivalSpotZ));
                    }
                    break;
                case GuestState.Leaving:
                    if (g.EatTimer > 0)
                    {
                        g.EatTimer -= dt;
                        if (g.EatTimer <= 0) { Rate(g); if (g.ToGo && g.Order != null) _sim.DirtToGo(); }
                    }
                    break;
            }
        }

        private void WalkLogic(Guest g)
        {
            double ax = Math.Abs(g.Pos.X);
            GameClock clock = _sim.State.Clock;

            // Did they notice the street sign?
            if (_sim.HasSign && !g.SawSign && !clock.Closed && ax < Balance.Upgrades.SignNoticeRangeX)
            {
                g.SawSign = true;
                if (Rng.Chance(Balance.Upgrades.SignNoticeChance)) { g.Noticed = true; _sim.Stats.SignNoticed++; }
            }

            // Decide whether to stop, once, when close to the stand.
            if (!g.Decided && ax < Balance.Guests.StopDecisionFarX && ax > Balance.Guests.StopDecisionNearX)
            {
                g.Decided = true;
                Regular reg = g.Regular;
                if (clock.Closed)
                {
                    if (reg != null) { reg.Note = "Found you closed"; _sim.Say(g, "Closed already?", 2.6); }
                    else if (Rng.Chance(Balance.Guests.ClosedBubbleChance)) _sim.Say(g, "Closed for today", 2.4);
                    return;
                }
                // regulars always stop (RULES §6); strangers roll the dice
                bool tableRolled = false;   // step 3.4
                if (_sim.TourWaiting) g.Need = null;   // step 5B.3: tour groups have no needs
                double chance = _sim.StopChance() * (g.Noticed ? Balance.Upgrades.SignStopMultiplier : 1.0) * _sim.NeedStopFactor(g.Need);
                if (reg == null && !g.IsCritic && !Rng.Chance(chance) && !_sim.TourWaiting) return;   // step 4.5: a tour group always stops

                if (g.Noticed && reg == null && !g.IsCritic) _sim.Say(g, "Ooh, hot dogs!", 2.2);
                if (_sim.NothingFits(g, _sim.TableServiceOn))
                {
                    _sim.NothingForMe(g);   // step 5B.3: before the rival's die
                }
                else if (WantsRival(g))
                {
                    GoToRival(g);
                }
                else if (_sim.SmallRivalTakes(g))
                {
                    // step 8.3: a former employee's little shop, after the rival's pick: they walk on
                }
                else if (!_sim.FoodLeft() && !(_sim.TableServiceOn && reg == null && !g.IsCritic && _sim.ChefMainLeft()))   // step 5.3: a table can still eat
                {
                    _sim.Stats.SoldOut++;
                    _sim.Say(g, "Sold out", 2.4);
                    if (reg != null) reg.Note = "Found you sold out";
                    if (g.IsCritic) _sim.Critic.Missed("found the stand sold out");
                }
                else if (_sim.TableServiceOn && reg == null && !g.IsCritic && (RollSitter(g, ref tableRolled) || g.Need == Needs.Family))   // step 5B.3: with table service a family always sits
                {
                    // step 3.4: table service: the walker sits and comes with friends; they wait by the door for a table
                    if (_sim.DoorPeople() >= Balance.Waiters.MaxAtDoor) { _sim.Stats.LineTooLong++; _sim.CountLostHour(1); _sim.Say(g, "Too busy", 2.4); }
                    else { _sim.TourStopped(); _sim.MaybeDuckIn(g); _sim.StartGroup(g); }   // step 4.5: a tour guest counts once seated
                }
                else if (!_sim.FoodLeft())   // step 5.3: only table food is left and this one does not sit
                {
                    _sim.Stats.SoldOut++;
                    _sim.Say(g, "Sold out", 2.4);
                }
                else if (_sim.NothingFits(g, false))
                {
                    _sim.NothingForMe(g);   // step 5B.3: what fits is only served at a table
                }
                else if (_sim.QueueList.Count >= _sim.MaxQueue)
                {
                    _sim.Stats.LineTooLong++;
                    _sim.CountLostHour(1);   // step 6.13
                    _sim.Say(g, "Line's too long", 2.4);
                    if (reg != null) reg.Note = "Line was too long";
                    if (g.IsCritic) _sim.Critic.Missed("gave up on the long line");
                }
                else
                {
                    if (reg == null && !g.IsCritic) _sim.TourStopped();   // step 4.5: a tour guest counts once in line
                    if (reg != null) RegularArrives(g, reg);
                    if (g.IsCritic) _sim.Events.RaiseNotice((_sim.Critic.Def == null ? "A food critic from The Daily Bite" : _sim.Critic.Def.Name + " from " + _sim.Critic.Def.Outlet)
                        + " is in line. Their review runs in tonight's paper. Serve them fast and well!");
                    _sim.MaybeDuckIn(g);
                    g.TakeAway = tableRolled;   // step 3.4: with table service on, a walker who did not want to sit takes away
                    g.State = GuestState.ToQueue;
                    _sim.QueueList.Add(g);
                    g.Slot = _sim.QueueList.Count - 1;
                    g.Path.Clear();
                    g.Path.Add(Layout.QueueSpot(g.Slot));
                    g.AtSlot = false;
                }
            }
        }

        /// <summary>Step 3.4: with table service on, does this walker sit down (the usual seat chance, 95% in the rain)? Marks that the dice were rolled.</summary>
        private bool RollSitter(Guest g, ref bool rolled)
        {
            rolled = true;
            return Rng.Chance(_sim.Raining ? Balance.Guests.SeatChanceRaining : Balance.Guests.SeatChance);
        }

        /// <summary>Step 3.4: a friend who came with <paramref name="first"/>: same spot, same walk, own look.</summary>
        internal Guest SpawnCompanion(Guest first)
        {
            Guest g = new Guest();
            g.Id = _sim.NextGuestId();
            g.Taste = _sim.RollTaste(g.Id);
            g.Dir = first.Dir;
            g.Pos = first.Pos;
            g.Heading = first.Heading;
            g.Speed = first.Speed;
            g.PatienceLeft = first.PatienceLeft;
            g.MaxPatience = first.MaxPatience;
            g.Look = Rng.NextDouble();
            g.Decided = true;
            _sim.MaybeUmbrella(g);
            g.State = GuestState.Walking;
            _sim.GuestList.Add(g);
            _sim.Events.RaiseGuestSpawned(g);
            return g;
        }

        // ---------- the rival across the road (RULES §13) ----------

        /// <summary>
        /// After deciding to stop, an interested guest may cross the road to the rival instead (Marco at the corner, step 4.4: the street's rival). Regulars only go
        /// at 1 heart or less and at half the chance; stay loyal otherwise. Only rolls dice once he is open.
        /// </summary>
        private bool WantsRival(Guest g)
        {
            double p;
            if (g.IsCritic || !_sim.RivalOpenHere(out p)) return false;   // the critic never switches (RULES §13)
            Regular reg = g.Regular;
            if (reg != null)
            {
                if (reg.Hearts > Balance.Rival.LoyalHearts) return false;
                p *= Balance.Rival.LoyalRegularFactor;
            }
            return Rng.Chance(p);
        }

        private void GoToRival(Guest g)
        {
            StreetRival sr = _sim.StreetRivalNow;
            string shop = sr != null ? sr.Def.Shop : Rival.ShopName;
            string dish = sr != null ? (sr.SignatureToday ? sr.Signature : null) : (_sim.State.Rival.SignatureToday ? _sim.State.Rival.Signature : null);
            _sim.Stats.WentToRival++;
            g.WentAcross = true;   // step 6.11: no thoughts about us
            string[] lines = { "Trying " + shop + " today", "Heard " + shop + " is cheaper", "Let's see what the new place is like" };
            _sim.Say(g, dish != null ? "Ooh, " + dish + " across the street!" : Rng.Pick(lines), 2.6);
            if (g.Regular != null) g.Regular.Note = "Went to " + shop;
            double tx = Balance.Layout.RivalX + Rng.Range(-1.4, 1.4);
            g.State = GuestState.ToRival;
            g.Path.Clear();
            g.Path.Add(new Vec2(g.Pos.X + g.Dir * 0.8, Balance.Layout.RivalCurbZ));
            g.Path.Add(new Vec2((g.Pos.X + tx) * 0.5, Balance.Layout.RivalSpotZ - 1.4));
            g.Path.Add(new Vec2(tx, Balance.Layout.RivalSpotZ + Rng.Range(-0.2, 0.2)));
        }

        /// <summary>A regular joins the line: say hello, or comment on what changed since last time (RULES §12).</summary>
        private void RegularArrives(Guest g, Regular reg)
        {
            RegularSeenSave now = RegularRules.Snapshot(_sim, reg.Def);
            string notice = RegularRules.NoticeChange(reg.Seen, now, reg.Def.Cares, reg.Def.Street != null);
            if (reg.Seen != null && reg.Seen.Buns) now.Buns = true;   // the bun comment is only for the first arrival
            reg.Seen = now;
            if (notice != null)
            {
                _sim.Say(g, notice, 3.0);
                _sim.Stats.Comments.Add(new GuestComment { Name = reg.Name, Stars = 0, Text = notice });
            }
            else _sim.Say(g, Rng.Pick(reg.Def.Hello), 2.6);
        }

        // ---------- movement ----------

        private void StepMove(Guest g, double dt)
        {
            if (g.Path.Count == 0) return;
            Vec2 target = g.Path[0];
            double dx = target.X - g.Pos.X, dz = target.Z - g.Pos.Z;
            double d = Math.Sqrt(dx * dx + dz * dz);
            double step = g.Speed * dt;
            if (d <= step || d < 1e-9)
            {
                g.Pos = target;
                g.Path.RemoveAt(0);
                if (g.Path.Count == 0) Arrive(g);
            }
            else
            {
                g.Pos = new Vec2(g.Pos.X + dx / d * step, g.Pos.Z + dz / d * step);
                g.Heading = new Vec2(dx / d, dz / d);
            }
        }

        private void Arrive(Guest g)
        {
            switch (g.State)
            {
                case GuestState.Walking:
                case GuestState.Leaving:
                    _sim.MarkForRemoval(g);
                    break;
                case GuestState.ToQueue:
                case GuestState.Queued:
                    g.State = GuestState.Queued;
                    g.AtSlot = true;
                    g.SlotSince = _sim.Now;   // step 3.4
                    g.Heading = g.Slot == 0 ? new Vec2(0, -1) : new Vec2(1, 0);   // step 12.3: the first looks at the window, the others at the back in front of them
                    break;
                case GuestState.ToWindow2:
                    g.Heading = new Vec2(0, -1);
                    _sim.Service2.Arrived(g);   // step 3.4: the order is taken at window 2
                    break;
                case GuestState.WaitingForTable:
                    _sim.GroupMemberAtDoor(g);   // step 3.4
                    break;
                case GuestState.ToSeat:
                    g.PrivateSeat = _sim.SeatIsPrivate(g.SeatIndex);   // step 5.4b
                    if (g.Group != null) { _sim.GroupMemberSeated(g); break; }   // step 3.4: wait for the waiter
                    StartEating(g);
                    break;
                case GuestState.ToInspect:
                    g.State = GuestState.Inspecting;
                    g.EatTimer = Balance.Inspector.StaySeconds;
                    g.Heading = new Vec2(0, -1);
                    _sim.InspectorArrived(g);   // step 2.5: the score is taken when they arrive
                    break;
                case GuestState.ToRival:
                    g.State = GuestState.AtRival;
                    g.EatTimer = Rng.Range(Balance.Rival.AtRivalMinSeconds, Balance.Rival.AtRivalMaxSeconds);
                    g.Heading = new Vec2(0, 1);
                    break;
                case GuestState.ToStandSpot:
                    g.State = GuestState.EatingStanding;
                    g.EatTimer = Rng.Range(Balance.Guests.EatStandMin, Balance.Guests.EatStandMax);
                    break;
            }
        }

        /// <summary>The guest sits at their seat and eats (after walking there, or when a waiter brings the food).</summary>
        internal void StartEating(Guest g)
        {
            g.State = GuestState.EatingAtSeat;
            g.EatTimer = Rng.Range(Balance.Guests.EatSeatMin, Balance.Guests.EatSeatMax) * _sim.StayFactor   // step 4.5: music
                * (g.Order != null && g.Order.Dish == Catalog.KoreanBbq ? Balance.Cuisine.KoreanBbqStay : 1.0);   // menu pack 4: they grill at the table
            if (g.SeatIndex >= 0) g.Heading = _sim.SeatFacing(g.SeatIndex);
            _sim.MaybeSpill(g.SeatIndex);   // step 1.3: 3% of seated meals spill
            _sim.PetSeated(g);   // step 8.8
        }

        // ---------- after the hand-off ----------

        /// <summary>Where to eat: free seat 70% (95% in the rain), else 40% stand nearby, else to go.</summary>
        internal void AfterOrder(Guest g)
        {
            Regular reg = g.Regular;
            if (reg != null && reg.Def.FavSeat == RegularDef.ToGo)
            {
                // Dev takes it to go (RULES §12)
                g.ToGo = true;
                Leave(g);
                g.EatTimer = Balance.Guests.ToGoDelaySeconds;
                _sim.Say(g, "No time to sit, see you!", 2.2);
                return;
            }
            int favSeat = reg == null ? -1 : _sim.FavouriteSeatIndex(reg.Def.FavSeat);   // step 3.1: a seat of the original table
            if (favSeat >= 0 && !_sim.IsSeatTaken(favSeat))
            {
                int fav = favSeat;
                _sim.TakeSeat(fav);
                g.SeatIndex = fav;
                g.OwnSeat = true;
                g.State = GuestState.ToSeat;
                _sim.SeatPath(g, fav);
                return;
            }
            int free = _sim.PickFreeSeat();
            double seatChance = _sim.Raining ? Balance.Guests.SeatChanceRaining : Balance.Guests.SeatChance;
            bool sits = reg != null && reg.Def.FavSeat == RegularDef.AnySeat;   // step 4.5b: a street regular who sits takes any free table
            if (free >= 0 && !g.TakeAway && (sits || Rng.Chance(seatChance)))
            {
                _sim.TakeSeat(free);
                g.SeatIndex = free;
                g.State = GuestState.ToSeat;
                _sim.SeatPath(g, free);
            }
            else if (Rng.Chance(Balance.Guests.StandChance))
            {
                g.State = GuestState.ToStandSpot;
                g.Path.Clear();
                g.Path.Add(new Vec2(Balance.Layout.StandSpotX + Rng.Range(0, Balance.Layout.StandSpotXRange), Balance.Layout.StandSpotZ + Rng.Range(0, Balance.Layout.StandSpotZRange)));
            }
            else
            {
                g.ToGo = true;
                Leave(g);
                g.EatTimer = Balance.Guests.ToGoDelaySeconds;
            }
        }

        /// <summary>Walk off the street toward the exit on their own side.</summary>
        internal void Leave(Guest g)
        {
            int seat = g.SeatIndex;
            if (g.SeatIndex >= 0) { _sim.FreeSeat(g.SeatIndex); g.SeatIndex = -1; }
            g.State = GuestState.Leaving;
            g.AtSlot = false;
            g.Path.Clear();
            if (seat >= 0 && _sim.WalksPaths(g)) { _sim.LeavePath(g, seat); return; }   // step 3.4: out through the dining room and the door
            double z = g.Pos.Z < Balance.Layout.SidewalkZ0 ? Balance.Layout.LeaveZ : g.Pos.Z;
            g.Path.Add(new Vec2(g.Pos.X, z));
            g.Path.Add(new Vec2(g.Dir > 0 ? Balance.Layout.ExitX : -Balance.Layout.ExitX, Rng.Pick(Balance.Layout.LaneZ)));
        }

        // ---------- rating ----------

        /// <summary>A regular's visit changes their friendship: 4+ stars = +1 heart, 2 or less = -1 (RULES §12).</summary>
        private void AfterRegularRating(Guest g, Regular reg, int stars)
        {
            bool first = !reg.Met;
            reg.Met = true;
            reg.Visits++;
            reg.RatingToday = stars;
            reg.Note = "Came, " + stars + (stars == 1 ? " star" : " stars");
            if (g.UsualReady) { reg.Note += " (usual ready)"; }
            if (first) _sim.Events.RaiseNotice("You met " + reg.Name + ". " + reg.Def.Blurb + ". See Guests, Regulars.");
            if (stars >= Balance.Regulars.HappyRating && reg.Hearts < Balance.Regulars.MaxHearts)
            {
                _sim.GainHeart(reg);   // step 1.4: also opens a new part of their story
                _sim.Say(g, "Love this place! See you!", 2.6);
            }
            else if (stars <= Balance.Regulars.UnhappyRating && reg.Hearts > 0) reg.Hearts--;
        }

        /// <summary>The guest gives 1-5 stars for the visit (RULES §9). Done once.</summary>
        internal void Rate(Guest g)
        {
            if (g.Rated || g.Order == null) return;
            g.Rated = true;
            if (g.IsKid) return;   // step 5B.3: the kid does not rate
            double ratio = g.FoodFair > 0 ? g.FoodPaid / g.FoodFair : 1.0;
            Regular reg = g.Regular;
            List<RatingReason> why = new List<RatingReason>();   // step 6.11: one reason for every change below
            double extra = reg == null ? 0.0 : RegularRules.Bonus(reg, g.Waited, g.Server, _sim.FeltRatio(ratio), g.Quality, g.Greeted, g.UsualReady, g.OwnSeat);
            RatingReason.Add(why, RatingReason.Other, extra, "You know what they like", "Not how they like it");
            double d = _sim.PatioRatingBonus(g);   // step 3.1: decor on the patio (guests see it whether they sat or not)
            extra += d;
            RatingReason.Add(why, RatingReason.Place, d, "Lovely decor", "The decor put them off");
            if (g.PrivateSeat) { extra += Balance.Lot.PrivateRating; RatingReason.Add(why, RatingReason.Place, Balance.Lot.PrivateRating, "A private room"); }   // step 5.4b
            extra += _sim.CozyRatingBonus(why);   // tidy tables, tipped musician, sing-along (RULES §9)
            if (g.Server != null && g.Server.HappyToday) { extra += Balance.Cozy.HappyDayRating; RatingReason.Add(why, RatingReason.Staff, Balance.Cozy.HappyDayRating, "The server is having a good day"); }   // let them come in late (RULES §15)
            string cleanNote;
            d = _sim.CleanRatingPenalty(g, out cleanNote);   // step 1.3: a dirty stand costs stars
            extra += d;
            RatingReason.Add(why, RatingReason.Clean, d, "Nice and clean", cleanNote == null ? "Could be cleaner" : cleanNote.TrimEnd('.'));
            if (g.WrongOrder) { extra -= 1.0; RatingReason.Add(why, RatingReason.Staff, -1.0, "They got the order wrong"); }   // step 2.1: a burned-out person got the order wrong
            if (g.Quick) { extra += Balance.Waiters.QuickServiceRating; RatingReason.Add(why, RatingReason.Staff, Balance.Waiters.QuickServiceRating, "Lovely table service"); }   // step 3.4
            d = _sim.LabelRatingBonus;   // step 3.7: what you are known as
            extra += d;
            RatingReason.Add(why, RatingReason.Other, d, "What you are known for", "Menu felt all over the place");
            d = _sim.NewSpecialBonus(g.Order);   // step 5.3
            extra += d;
            RatingReason.Add(why, RatingReason.Food, d, "New chef's special");
            if (g.Order != null && g.Order.Dish == Catalog.WagyuBurger) { extra += Balance.Import.WagyuRating; RatingReason.Add(why, RatingReason.Food, Balance.Import.WagyuRating, "Wagyu beef"); }   // step 5.2
            d = _sim.SpiceRatingBonus(g);   // menu pack 6
            extra += d;
            RatingReason.Add(why, RatingReason.Food, d, "Loved the heat", "Too spicy");
            extra += _sim.Moments2RatingBonus(g, why);   // step 4.5
            extra += _sim.StoryRatingBonus(why);   // step 8.1
            extra += _sim.PetRatingBonus(g, why);   // step 8.8
            extra += _sim.JumpInRatingBonus(g, why);   // step 11.1
            extra += _sim.NanaStewBonus(g, why);   // step 8.5
            if (_sim.OwnerHas(OwnerCatalog.Host5)) { extra += Balance.Owner.RatingBonus; RatingReason.Add(why, RatingReason.Other, Balance.Owner.RatingBonus, "You are a great host"); }   // step 5B.1
            // step 5B.3: a dish that fits pleases; food lovers judge the food and never mind the price
            double highRatio = _sim.PriceHighRatio;
            if (Needs.IsFood(g.Need)) { extra += Balance.Needs.FitRating; RatingReason.Add(why, RatingReason.Food, Balance.Needs.FitRating, "A dish that suits them"); }
            else if (g.Need == Needs.Foodie)
            {
                highRatio = double.MaxValue;
                if (g.Quality >= Balance.Needs.FoodieRecommendQuality - 1e-9) { extra += Balance.Needs.FoodieRecommendRating; _sim.Stats.HappyFoodies++; RatingReason.Add(why, RatingReason.Food, Balance.Needs.FoodieRecommendRating, "A food lover was impressed"); }
                else if (g.Quality < Balance.Needs.FoodieGoodQuality - 1e-9) { extra += Balance.Needs.FoodieLetDownRating; RatingReason.Add(why, RatingReason.Food, Balance.Needs.FoodieLetDownRating, "Expected more from the kitchen"); }
            }
            double fast = _sim.CityFastRating(g);   // step 9.4
            if (fast > 0) { extra += fast; RatingReason.Add(why, RatingReason.Wait, fast, "On the table in no time"); }
            if (g.IsCritic)   // step 6.14: a critic has a view on your own dish
            {
                double own = _sim.OwnCriticBonus();
                extra += own;
                RatingReason.Add(why, RatingReason.Food, own, "Loved the house invention", "Did not like the house invention");
            }
            double raw = Rating.Raw(g.Waited, g.Quality, ratio, g.Server, g.SubFrom != null, g.DrinkSub, Rng, extra, highRatio, !_sim.State.Staff.MoodOff, why);
            g.RawScore = raw;   // step 6.11
            int stars = Rating.Stars(raw);
            if (g.Mistake)   // step 5B.3: nothing softens this one
            {
                stars = (int)Balance.Rating.Min;
                _sim.InspectorSooner();
                why.Clear();   // step 6.11: the only reason that counts
                RatingReason.Add(why, RatingReason.Food, Balance.Rating.Min - Balance.Rating.Start, Simulation.MistakeText(g.Need));
            }
            // step 5B.1: "Smooth it over" (before anything uses the number)
            else if (stars <= Balance.Owner.SmoothMaxStars && !g.IsCritic && _sim.Stats.Smoothed < Balance.Owner.SmoothedPerDay && _sim.OwnerHas(OwnerCatalog.Host3))
            {
                stars++;
                _sim.Stats.Smoothed++;
                RatingReason.Add(why, RatingReason.Other, 1.0, RatingReason.SmoothedText);
            }
            g.RatingGiven = stars;
            _sim.HappyTip(g);
            g.Why = why;   // step 6.11
            _sim.Stats.CountStarsLost(why);
            _sim.Stats.Ratings.Add(stars);
            if (stars <= 2 && cleanNote != null) _sim.InspectorSooner();   // step 2.5: a cleanliness complaint brings the inspector sooner
            _sim.Say(g, stars.ToString() + "/5", 2.4);
            _sim.Stats.Comments.Add(new GuestComment { Name = g.Name ?? "A guest", Stars = stars, Text = Feedback.Build(g, stars, ratio, cleanNote, _sim.FoodCourtPenalty > 1.0 && g.Id % Balance.Cuisine.FoodCourtCommentEvery == 0, highRatio) });
            if (reg != null) AfterRegularRating(g, reg, stars);
            _sim.OwnRated(g, stars);   // step 6.14: after the regular's own words
            if (g.IsCritic && _sim.Critic.State != CriticState.Done) { _sim.Critic.Rating = stars; _sim.Critic.State = CriticState.Done; }
        }
    }
}
