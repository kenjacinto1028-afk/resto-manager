using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    public enum PetPose { Walk, Sit, Sleep, LookUp, Eat }

    /// <summary>What the pet can see of the room this frame.</summary>
    public sealed class PetRoom
    {
        public DiningLayout Floor;
        public bool HasBasket, Unwell, Dog;
        public Vec2 Basket;
        public IList<Vec2> Seats;
        public bool[] Taken;
        /// <summary>Everybody on their feet in the room, so it does not lie under them.</summary>
        public readonly List<Vec2> People = new List<Vec2>();
        /// <summary>The seat of the regular it likes to sit by (-1 = none).</summary>
        public int FavouriteSeat = -1;
        /// <summary>Somebody new just came through the door; the first one of the day.</summary>
        public bool Door, FirstGuest;
    }

    /// <summary>
    /// Where the pet is and what it is doing (step 8.8). Only for looks: it has its own dice, reads the room and writes nothing,
    /// so guests and staff walk through its tile as if it were empty.
    /// </summary>
    public sealed class PetBrain
    {
        public Vec2 Pos;
        public Vec2 Heading = new Vec2(0, 1);
        public PetPose Pose = PetPose.Sleep;
        /// <summary>The free chair a cat sits on (-1 = on the floor).</summary>
        public int Seat = -1;

        private readonly List<Vec2> _path = new List<Vec2>();
        private PetPose _then = PetPose.Sit, _before = PetPose.Sit;
        private int _goalSeat = -1;
        private double _timer, _waited;
        private const double Close = 0.55, WaitMost = 2.0;   // metres and seconds: it gives way, then squeezes past
        private Vec2 _floorSpot;   // where it stood before it jumped onto a chair
        private Rng _dice;

        /// <summary>A new morning: asleep in the basket, or in a sunny spot.</summary>
        public void Reset(uint seed, PetRoom room)
        {
            _dice = new Rng(seed);
            _path.Clear();
            Seat = _goalSeat = -1;
            Pose = PetPose.Sleep;
            Pos = RestSpot(room);
            _timer = 10;
        }

        /// <summary>A bite at the bowl, or a hello.</summary>
        public void Eat() { _path.Clear(); GetDown(); _goalSeat = -1; Pose = PetPose.Eat; _timer = 4; }

        public void Tick(double dt, PetRoom room)
        {
            if (_dice == null) return;
            if (Seat >= 0 && (Seat >= room.Seats.Count || room.Taken[Seat])) { GetDown(); Pose = PetPose.Sit; _timer = 1; }   // a guest wants the chair
            if (room.Unwell && Pose != PetPose.Eat && (Vec2.Distance(Pos, RestSpot(room)) > 0.01 || Pose != PetPose.Sleep) && _path.Count == 0)
            {
                GetDown();
                Go(RestSpot(room), PetPose.Sleep, room);
            }
            if (room.Door && !room.Unwell && _path.Count == 0)
            {
                if (room.Dog && room.FirstGuest) Go(DiningMap.Middle(DiningMap.DoorIx, DiningMap.DoorIz - 1), PetPose.Sit, room);
                else if (Pose == PetPose.Sit || (Pose == PetPose.Sleep && _dice.Chance(0.3))) { _before = Pose; Pose = PetPose.LookUp; _timer = 2; }
            }
            if (_path.Count > 0)
            {
                if (InTheWay(room, true) && _waited < WaitMost) { _waited += dt; Pose = PetPose.LookUp; return; }   // lets them pass
                Walk(dt);
                if (_path.Count == 0 && Seat >= 0 && Seat < room.Seats.Count) { _floorSpot = Pos; Pos = room.Seats[Seat]; }   // up onto the chair
                return;
            }
            if (Seat < 0 && !room.Unwell && Pose != PetPose.Eat && InTheWay(room, false) && StepAside(room)) return;
            _timer -= dt;
            if (_timer > 0 || room.Unwell) return;
            if (Pose == PetPose.LookUp) { Pose = _before; _timer = 6; return; }
            Next(room);
        }

        /// <summary>Is somebody about to step on it? While it walks, only those in front count.</summary>
        private bool InTheWay(PetRoom room, bool walking)
        {
            if (room.HasBasket && !walking && Vec2.Distance(Pos, room.Basket) < 0.01) return false;   // nobody walks through the basket
            for (int i = 0; i < room.People.Count; i++)
            {
                Vec2 p = room.People[i];
                if (Vec2.Distance(p, Pos) >= Close) continue;
                if (!walking || (p.X - Pos.X) * Heading.X + (p.Z - Pos.Z) * Heading.Z > 0) return true;
            }
            return false;
        }

        /// <summary>Off to the nearest free cell with room around it, to go on sitting or sleeping there.</summary>
        private bool StepAside(PetRoom room)
        {
            List<Vec2> free = Free(room);
            int best = -1;
            double near = double.MaxValue;
            for (int i = 0; i < free.Count; i++)
            {
                double d = Vec2.Distance(free[i], Pos);
                if (d > 0.4 && d < near) { near = d; best = i; }
            }
            if (best < 0) return false;
            Go(free[best], Pose == PetPose.LookUp ? PetPose.Sit : Pose, room);
            return true;
        }

        private void GetDown()
        {
            if (Seat >= 0) Pos = _floorSpot;
            Seat = -1;
        }

        private void Next(PetRoom room)
        {
            GetDown();
            if (room.FavouriteSeat >= 0 && room.FavouriteSeat < room.Seats.Count && room.Floor != null && room.Floor.Reaches(room.FavouriteSeat) && _dice.Chance(0.6))
            {
                Go(DiningMap.Middle(room.Floor.ApproachX[room.FavouriteSeat], room.Floor.ApproachZ[room.FavouriteSeat]), PetPose.Sit, room);
                return;
            }
            double roll = _dice.Range(0.0, 1.0);
            if (roll < 0.25) { Go(RestSpot(room), PetPose.Sleep, room); return; }
            if (!room.Dog && roll < 0.45 && room.Floor != null)
            {
                List<int> free = new List<int>();
                for (int i = 0; i < room.Seats.Count; i++) if (!room.Taken[i] && room.Floor.Reaches(i)) free.Add(i);
                if (free.Count > 0)
                {
                    int seat = free[_dice.Int(0, free.Count - 1)];
                    Go(DiningMap.Middle(room.Floor.ApproachX[seat], room.Floor.ApproachZ[seat]), PetPose.Sit, room);
                    _goalSeat = seat;
                    return;
                }
            }
            List<Vec2> cells = Free(room);
            if (cells.Count == 0) { Pose = PetPose.Sit; _timer = 5; return; }
            Go(cells[_dice.Int(0, cells.Count - 1)], PetPose.Sit, room);
        }

        /// <summary>The cells of the dining floor nothing and nobody stands on and the door reaches.</summary>
        private static List<Vec2> Free(PetRoom room, bool people = true)
        {
            List<Vec2> res = new List<Vec2>();
            if (room.Floor == null) return res;
            for (int z = 0; z < DiningMap.DoorIz; z++)
                for (int x = 0; x < DiningMap.CellsX; x++)
                    if (!room.Floor.Blocked[x, z] && room.Floor.Dist[x, z] >= 0 && !(people && room.People.Exists(p => Vec2.Distance(p, DiningMap.Middle(x, z)) < 1.0))) res.Add(DiningMap.Middle(x, z));
            return res;
        }

        /// <summary>The basket, or else the free spot by the front window, away from the door.</summary>
        private static Vec2 RestSpot(PetRoom room)
        {
            if (room.HasBasket) return room.Basket;
            List<Vec2> free = Free(room, false);
            Vec2 best = DiningMap.Middle(DiningMap.DoorIx, DiningMap.DoorIz - 1);
            double score = double.MinValue;
            for (int i = 0; i < free.Count; i++)
            {
                double s = free[i].Z * 100 + free[i].X;   // z grows towards the front wall
                if (s > score) { score = s; best = free[i]; }
            }
            return best;
        }

        private void Go(Vec2 to, PetPose then, PetRoom room)
        {
            _goalSeat = -1;
            _waited = 0;
            _path.Clear();
            _then = then;
            if (room.Floor != null)
            {
                KitchenCell a = DiningMap.CellAt(Pos.X, Pos.Z), b = DiningMap.CellAt(to.X, to.Z);
                if (DiningMap.Inside(a.X, a.Z) && DiningMap.Inside(b.X, b.Z))
                {
                    int[,] dist, from;
                    room.Floor.Search(a.X, a.Z, out dist, out from);
                    bool basket = room.HasBasket && Vec2.Distance(to, room.Basket) < 0.01;
                    KitchenCell end = b;
                    if (basket && dist[b.X, b.Z] < 0) end = Beside(b, dist);   // the basket fills its own cell
                    if (dist[end.X, end.Z] >= 0) _path.AddRange(DiningMap.Points(GridSearch.PathTo(dist, from, end.X, end.Z)));
                    if (basket && _path.Count > 0) _path.Add(to);
                }
            }
            if (_path.Count == 0) { Pos = to; Pose = then; _timer = 6; return; }   // boxed in: just be there
            Pose = PetPose.Walk;
        }

        private static KitchenCell Beside(KitchenCell c, int[,] dist)
        {
            for (int i = 0; i < 4; i++)
            {
                int x = c.X + GridSearch.Dx[i], z = c.Z + GridSearch.Dz[i];
                if (DiningMap.Inside(x, z) && dist[x, z] >= 0) return new KitchenCell(x, z);
            }
            return c;
        }

        private void Walk(double dt)
        {
            Pose = PetPose.Walk;
            double step = Balance.Pet.WalkSpeed * dt;
            while (step > 0 && _path.Count > 0)
            {
                Vec2 to = _path[0];
                double d = Vec2.Distance(Pos, to);
                if (d > 1e-6) Heading = new Vec2((to.X - Pos.X) / d, (to.Z - Pos.Z) / d);
                if (d <= step) { Pos = to; _path.RemoveAt(0); step -= d; }
                else { Pos = new Vec2(Pos.X + Heading.X * step, Pos.Z + Heading.Z * step); step = 0; }
            }
            if (_path.Count > 0) return;
            Pose = _then;
            _timer = _then == PetPose.Sleep ? _dice.Range(25, 60) : _dice.Range(6, 16);
            if (_goalSeat >= 0) { Seat = _goalSeat; _goalSeat = -1; _timer = _dice.Range(20, 45); }
        }
    }
}
