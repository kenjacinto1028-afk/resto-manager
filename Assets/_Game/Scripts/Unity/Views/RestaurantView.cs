using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// The rented restaurant (step 3.2): while you work in one, a finished shell is drawn around the dining room (floor, low walls so the
    /// iso camera sees in, a front wall with a door and windows, a sign with the neighbourhood name, the counter, a low partition between the kitchen
    /// and the dining room, and a tiled kitchen floor) and the stand model is hidden. The grill, fryer and drinks station are machines in the Shop (step 3.3):
    /// <see cref="FurnitureView"/> draws them and <see cref="KitchenStaffView"/> the people who walk to them. At the stand nothing is drawn here. It only READS the game.
    /// Plain boxes only: the look of each street comes in Phase 4.
    /// Step 5.4: your own building is drawn from its floor plan (floor rectangles and wall runs); the rented shell is as before.
    /// Step 5.4b: an own building also has inside walls, doors, windows, a look per room and outside paint (<see cref="FloorPlan.WallPieces"/>).
    /// Step 4.7c: with walls off (<see cref="ViewToggles"/>) a low strip stands where each wall was; the sign and the awning go with roofs or walls off.
    /// </summary>
    public sealed class RestaurantView : MonoBehaviour
    {
        // the stand model and the street plants that stand inside the dining room, as (x0, z0, x1, z1)
        private static readonly Vector4[] HideRects =
        {
            new Vector4(-3.6f, -0.7f, 3.45f, 4.6f),
            new Vector4(WallX0 - 0.6f, (float)Balance.Kitchen.Z0, (float)Balance.Kitchen.X1 + 0.3f, (float)Balance.Kitchen.AisleZ1),   // step 3.3: the kitchen (the stand's trees and plants there are hidden too); play test 1: from just outside the wall, for the dumpster
            new Vector4((float)Balance.City.RoomX0, (float)Balance.City.RoomZ0, (float)(Balance.City.RoomX0 + Balance.City.RoomWidth), (float)(Balance.City.RoomZ0 + Balance.City.RoomDepth))
        };

        // step 3.6: with the walk-in, the street things behind the back wall where it stands are hidden too
        private static readonly Vector4[] HideRectsWalkIn =
        {
            HideRects[0], HideRects[1], HideRects[2],
            new Vector4(-4.3f, -7.8f, -1.7f, -6.0f)
        };

        // step 5.4: the whole lot, the walk-in wherever it stands included (the houses behind a starter building go too)
        private static readonly Vector4[] HideRectsLot =
        {
            HideRects[0],
            new Vector4((float)Balance.Lot.KitchenX0, (float)Balance.Lot.HideZ0, (float)(Balance.Lot.DiningX0 + Balance.Lot.DiningCellsX * Balance.Build.CellSize), (float)(Balance.City.RoomZ0 + Balance.City.RoomDepth))
        };

        private const float WallX0 = -5f, WallX1 = 12.3f, WallZBack = -6.2f, WallZFront = 2.9f;

        private GameRunner _runner;
        private SceneDressing _dressing;
        private GameObject _shell;
        private GameObject _walls, _strips, _front;   // step 4.7c: the walls, their low strips, and the sign and awning
        private Renderer _signBoard;
        private TextMesh _signText;
        private string _builtFor = "";
        private FloorPlan _builtPlan;   // step 5.4: null = the rented shell; a changed floor is a new object
        // step 4.7b: the dining room and the awning the shell was painted with
        private StylePick _builtRoom, _builtAwning;
        private string _builtPaint;   // step 5.4b: the paint being tried on (a bought one is part of the plan)
        private readonly System.Collections.Generic.List<Renderer> _awningA = new System.Collections.Generic.List<Renderer>();
        private readonly System.Collections.Generic.List<Renderer> _awningB = new System.Collections.Generic.List<Renderer>();
        private GameObject _window2;   // step 3.4: the second window's frame and sign, shown while the second till is placed
        private int _generation = -1;

        public void Bind(GameRunner runner, SceneDressing dressing) { _runner = runner; _dressing = dressing; }

        private static Color Tone(string id)
        {
            switch (id)
            {
                case "office": return new Color(0.45f, 0.55f, 0.68f);
                case "lowrent": return new Color(0.66f, 0.5f, 0.36f);
                case "nightlife": return new Color(0.52f, 0.38f, 0.62f);
                case "park": return new Color(0.42f, 0.64f, 0.4f);
                case "station": return new Color(0.36f, 0.58f, 0.62f);
                case "theatre": return new Color(0.64f, 0.3f, 0.36f);
                default: return new Color(0.7f, 0.7f, 0.7f);
            }
        }

        private void Update()
        {
            if (_runner == null || _runner.Sim == null) return;
            Simulation sim = _runner.Sim;
            if (_generation != _runner.Generation)
            {
                _generation = _runner.Generation;
                if (_shell != null) Destroy(_shell);
                _shell = null; _builtFor = "";
                _walls = _strips = _front = null;
            }
            bool at = sim.AtRestaurant;
            FloorPlan plan = sim.OwnsHere ? sim.Floor : null;
            if (at && (_shell == null || _builtFor != sim.City.Here || _builtPlan != plan || !_builtRoom.Equals(StyleView.Room) || _builtPaint != StyleView.TryingPaint)) BuildShell(sim.HerePlace, plan);
            if (at && !_builtAwning.Equals(StyleView.Awning)) PaintAwning();
            if (_shell != null && _shell.activeSelf != at) _shell.SetActive(at);
            if (_walls != null)   // step 4.7c
            {
                _walls.SetActive(ViewToggles.WallsOn);
                _strips.SetActive(!ViewToggles.WallsOn);
                _front.SetActive(ViewToggles.RoofOn && ViewToggles.WallsOn);
            }
            if (_window2 != null) _window2.SetActive(at && sim.HasTill2);
            if (_dressing != null) _dressing.SetHideRects(!at ? null : plan != null ? HideRectsLot : sim.HasWalkIn ? HideRectsWalkIn : HideRects);
        }

        private void BuildShell(PlaceDef place, FloorPlan plan)
        {
            if (_shell != null) Destroy(_shell);
            _builtFor = place.Id;
            _builtPlan = plan;
            _shell = new GameObject("Restaurant shell");
            _shell.transform.SetParent(transform, false);
            Transform t = _shell.transform;
            _walls = PlaceholderFactory.Group("Walls", t, Vector3.zero).gameObject;   // step 4.7c
            _strips = PlaceholderFactory.Group("Wall strips", t, Vector3.zero).gameObject;
            _front = PlaceholderFactory.Group("Front", t, Vector3.zero).gameObject;
            Transform walls = _walls.transform;
            Color tone = Tone(place.Id);
            Color floor = Color.Lerp(tone, new Color(0.9f, 0.86f, 0.78f), 0.7f);
            Color wall = Color.Lerp(tone, Color.white, 0.35f);
            Color dark = new Color(0.25f, 0.25f, 0.27f);
            _builtRoom = StyleView.Room;   // step 4.7b: your own walls and floor, unless it is the street's colours
            _builtPaint = StyleView.TryingPaint;
            Color streetWall = wall, streetFloor = floor;   // step 5.4b: a room can ask for these again
            bool ownRoom = _builtRoom.Id != StyleCatalog.RoomStreet;
            if (ownRoom)
            {
                wall = StyleLooks.Part(_builtRoom, 0);
                floor = StyleLooks.Part(_builtRoom, 1);
            }
            Color tiles = Color.Lerp(tone, new Color(0.82f, 0.86f, 0.88f), 0.78f);
            if (plan != null)
            {
                BuildOwnShell(t, plan, streetFloor, streetWall, tiles, dark);
                BuildFrontage(t, place, tone, dark);
                return;
            }

            float w = WallX1 - WallX0, d = WallZFront - WallZBack, cx = (WallX0 + WallX1) * 0.5f, cz = (WallZBack + WallZFront) * 0.5f;
            Box("Floor", t, new Vector3(cx, 0.04f, cz), new Vector3(w, 0.08f, d), floor);
            if (ownRoom) BuildFloorPattern(t, StyleLooks.RoomPattern(_builtRoom.Id), StyleLooks.Part(_builtRoom, 2), 3.31f, WallZBack + 0.1f, WallX1 - 0.1f, WallZFront - 0.1f);
            // low walls (1.1 m): back and the two sides
            Wall("Back wall", new Vector3(cx, 0.55f, WallZBack), new Vector3(w, 1.1f, 0.2f), wall);
            Wall("Left wall", new Vector3(WallX0, 0.55f, cz), new Vector3(0.2f, 1.1f, d), wall);
            Wall("Right wall", new Vector3(WallX1, 0.55f, cz), new Vector3(0.2f, 1.1f, d), wall);
            // front wall along the street: a sill, window posts, and a gap for the door
            float doorX0 = 3.0f, doorX1 = 4.6f;
            Wall("Front sill A", new Vector3((WallX0 + doorX0) * 0.5f, 0.4f, WallZFront), new Vector3(doorX0 - WallX0, 0.8f, 0.2f), wall);
            Wall("Front sill B", new Vector3((doorX1 + WallX1) * 0.5f, 0.4f, WallZFront), new Vector3(WallX1 - doorX1, 0.8f, 0.2f), wall);
            for (float x = WallX0 + 1.4f; x < WallX1; x += 2.4f)
            {
                if (x > doorX0 - 0.3f && x < doorX1 + 0.3f) continue;
                Box("Window post", walls, new Vector3(x, 1.05f, WallZFront), new Vector3(0.14f, 2.1f, 0.14f), dark);
            }
            BuildFrontage(t, place, tone, dark);
            // step 3.3: the kitchen has its own tiled floor and no back wall of its own (it runs to the back wall of the building);
            // a low partition (1.0 m) at x about 3.25 separates it from the dining room, with the pass side open at the counter
            float kx0 = (float)Balance.Kitchen.X0, kx1 = (float)Balance.Kitchen.X1, kz0 = (float)Balance.Kitchen.Z0, kz1 = (float)Balance.Kitchen.AisleZ1;
            Box("Kitchen floor", t, new Vector3((kx0 + kx1) * 0.5f, 0.085f, (kz0 + kz1) * 0.5f), new Vector3(kx1 - kx0, 0.02f, kz1 - kz0), tiles);
            Color grout = Color.Lerp(tiles, Color.black, 0.12f);
            for (float x = kx0 + 1f; x < kx1; x += 1f) Box("Kitchen tile line x", t, new Vector3(x, 0.097f, (kz0 + kz1) * 0.5f), new Vector3(0.02f, 0.01f, kz1 - kz0), grout);
            for (float z = kz0 + 1f; z < kz1; z += 1f) Box("Kitchen tile line z", t, new Vector3((kx0 + kx1) * 0.5f, 0.097f, z), new Vector3(kx1 - kx0, 0.01f, 0.02f), grout);
            Wall("Kitchen partition", new Vector3(3.25f, 0.5f, (kz0 + 1.9f) * 0.5f), new Vector3(0.12f, 1.0f, 1.9f - kz0), wall);
        }

        /// <summary>The door, the sign, the awning, the counter and window 2: the front never moves (step 5.4), so every building shares it.</summary>
        private void BuildFrontage(Transform t, PlaceDef place, Color tone, Color dark)
        {
            Transform walls = _walls.transform, front = _front.transform;
            float doorX0 = (float)Balance.Lot.DoorGapX0, doorX1 = (float)Balance.Lot.DoorGapX1;
            Box("Door post L", walls, new Vector3(doorX0, 1.15f, WallZFront), new Vector3(0.16f, 2.3f, 0.16f), dark);
            Box("Door post R", walls, new Vector3(doorX1, 1.15f, WallZFront), new Vector3(0.16f, 2.3f, 0.16f), dark);
            Box("Door lintel", walls, new Vector3((doorX0 + doorX1) * 0.5f, 2.3f, WallZFront), new Vector3(doorX1 - doorX0 + 0.16f, 0.14f, 0.16f), dark);
            // the sign over the door
            GameObject board = Box("Sign board", front, new Vector3((doorX0 + doorX1) * 0.5f, 2.85f, WallZFront + 0.05f), new Vector3(3.2f, 0.7f, 0.08f), tone * 0.8f);
            _signBoard = board.GetComponent<Renderer>();
            GameObject txt = new GameObject("Sign text");
            txt.transform.SetParent(front, false);
            txt.transform.position = new Vector3((doorX0 + doorX1) * 0.5f, 2.85f, WallZFront + 0.12f);
            txt.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // read from the street side, where the camera is (it was mirrored)
            _signText = txt.AddComponent<TextMesh>();
            _signText.text = place.Name;
            _signText.anchor = TextAnchor.MiddleCenter;
            _signText.alignment = TextAlignment.Center;
            _signText.characterSize = 0.12f;
            _signText.fontSize = 48;
            _signText.color = Color.white;
            UseBuiltinFont(_signText);
            // step 4.7b: a striped awning over the door
            _awningA.Clear();
            _awningB.Clear();
            for (int i = 0; i < 8; i++)
            {
                GameObject stripe = Box("Awning stripe", front, new Vector3(doorX0 - 0.2f + 0.125f + i * 0.25f, 2.3f, WallZFront + 0.34f), new Vector3(0.25f, 0.06f, 0.62f), Color.white);
                stripe.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);   // sloping down to the street
                (i % 2 == 0 ? _awningA : _awningB).Add(stripe.GetComponent<Renderer>());
            }
            PaintAwning();
            // the counter where the stand's window was (the pass is the cell at x 0.0 to 0.5 in front of it)
            Box("Counter", t, new Vector3(-0.6f, 0.45f, 2.3f), new Vector3(7.4f, 0.9f, 0.6f), new Color(0.78f, 0.7f, 0.6f));
            Box("Counter top", t, new Vector3(-0.6f, 0.92f, 2.3f), new Vector3(7.5f, 0.06f, 0.7f), dark);
            // step 3.4: window 2, a frame and a sign over the counter where the second till stands (x -1.75); hidden until the till is bought
            _window2 = new GameObject("Window 2");
            _window2.transform.SetParent(t, false);
            Box("Window 2 post L", _window2.transform, new Vector3(-2.15f, 1.4f, 2.3f), new Vector3(0.08f, 1.0f, 0.08f), dark);
            Box("Window 2 post R", _window2.transform, new Vector3(-1.35f, 1.4f, 2.3f), new Vector3(0.08f, 1.0f, 0.08f), dark);
            Box("Window 2 lintel", _window2.transform, new Vector3(-1.75f, 1.95f, 2.3f), new Vector3(0.9f, 0.1f, 0.1f), dark);
            Box("Window 2 sign", _window2.transform, new Vector3(-1.75f, 2.15f, 2.3f), new Vector3(0.5f, 0.2f, 0.06f), tone * 0.8f);
            _window2.SetActive(false);
        }

        // ------------------------------------------------------------------ your own building (steps 5.4 and 5.4b)

        private const float WallHigh = 1.1f, HalfHigh = 0.55f, SillHigh = 0.45f, DoorHigh = 1.9f, SillStreet = 0.8f;
        private static readonly Color PaneColour = new Color(0.66f, 0.84f, 0.95f);

        /// <summary>Step 5.4: your own building: the floor as merged rectangles, the walls and the partition.</summary>
        private void BuildOwnShell(Transform t, FloorPlan plan, Color streetFloor, Color streetWall, Color tiles, Color dark)
        {
            Color grout = Color.Lerp(tiles, Color.black, 0.12f);
            foreach (FloorRect f in plan.FloorRects())
            {
                float x0 = (float)f.X0, x1 = (float)f.X1, z0 = (float)f.Z0, z1 = (float)f.Z1;
                StylePick look = RoomPick(plan, f.Room);   // step 5.4b: floor and pattern per room
                bool own = look.Id != StyleCatalog.RoomStreet;
                Box("Floor", t, new Vector3((x0 + x1) * 0.5f, 0.04f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.08f, z1 - z0), own ? StyleLooks.Part(look, 1) : streetFloor);
                if (f.Part == FloorPart.Kitchen)
                {
                    Box("Kitchen floor", t, new Vector3((x0 + x1) * 0.5f, 0.085f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.02f, z1 - z0), tiles);
                    // tile lines every metre, counted from the starter's corner so the pieces join up
                    float ax = (float)Balance.Kitchen.X0, az = (float)Balance.Kitchen.Z0;
                    for (float x = ax + Mathf.Ceil(x0 - ax); x < x1 - 0.01f; x += 1f) Box("Kitchen tile line x", t, new Vector3(x, 0.097f, (z0 + z1) * 0.5f), new Vector3(0.02f, 0.01f, z1 - z0), grout);
                    for (float z = az + Mathf.Ceil(z0 - az); z < z1 - 0.01f; z += 1f) Box("Kitchen tile line z", t, new Vector3((x0 + x1) * 0.5f, 0.097f, z), new Vector3(x1 - x0, 0.01f, 0.02f), grout);
                }
                else if (own && (f.Part == FloorPart.Dining || f.Part == FloorPart.Door))
                    BuildFloorPattern(t, StyleLooks.RoomPattern(look.Id), StyleLooks.Part(look, 2), x0, z0, x1, z1);
            }
            Color wall = RoomWall(plan, -1, streetWall);   // kitchen side and partition
            string paint = _builtPaint ?? plan.PaintId;
            Color outside = paint.Length > 0 ? StyleLooks.Part(new StylePick(paint, 0), 0) : wall;
            System.Collections.Generic.List<WallPiece> pieces = plan.WallPieces();
            foreach (WallPiece p in pieces)
            {
                if (p.Inside) InsideWall(plan, p, pieces, streetWall, dark);
                else if (p.Street) StreetWall(p, pieces, outside, RoomWall(plan, p.RoomA, streetWall), dark);
                else OutsideWall(p, pieces, outside, RoomWall(plan, p.RoomA, streetWall), dark);
            }
            foreach (FloorRect p in plan.PartitionRuns())
                Wall("Kitchen partition", new Vector3((float)(p.X0 + p.X1) * 0.5f, 0.5f, (float)(p.Z0 + p.Z1) * 0.5f), new Vector3(0.12f, 1.0f, (float)(p.Z1 - p.Z0)), wall);
        }

        /// <summary>Step 5.4b: the style of one room: its own, or the one of the Style window (also for no room).</summary>
        private StylePick RoomPick(FloorPlan plan, int room)
        {
            if (room >= 0 && room < plan.Rooms().Count && plan.Rooms()[room].StyleId.Length > 0)
                return new StylePick(plan.Rooms()[room].StyleId, plan.Rooms()[room].StyleColor);
            return _builtRoom;
        }

        private Color RoomWall(FloorPlan plan, int room, Color streetWall)
        {
            StylePick look = RoomPick(plan, room);
            return look.Id == StyleCatalog.RoomStreet ? streetWall : StyleLooks.Part(look, 0);
        }

        private static bool AlongX(WallPiece p) { return p.Side == WallSide.Back || p.Side == WallSide.Front; }
        private static float From(WallPiece p) { return (float)(AlongX(p) ? p.X0 : p.Z0); }
        private static float To(WallPiece p) { return (float)(AlongX(p) ? p.X1 : p.Z1); }
        private static float Line(WallPiece p) { return (float)(AlongX(p) ? p.Z0 : p.X0); }
        private static bool Same(float a, float b) { return Mathf.Abs(a - b) < 0.01f; }

        /// <summary>Does the wall go on in a straight line at this end (cut only because the room or the kind changes)?</summary>
        private static bool GoesOn(WallPiece p, System.Collections.Generic.List<WallPiece> all, bool atEnd)
        {
            float at = atEnd ? To(p) : From(p);
            foreach (WallPiece q in all)
                if (q.Inside == p.Inside && q.Side == p.Side && Same(Line(q), Line(p)) && Same(atEnd ? From(q) : To(q), at)) return true;
            return false;
        }

        /// <summary>How far the outer and inner half of an outside wall reach past this end so that the corner is closed.</summary>
        private static void CornerReach(WallPiece p, System.Collections.Generic.List<WallPiece> all, bool atEnd, out float outer, out float inner)
        {
            outer = inner = 0f;
            if (GoesOn(p, all, atEnd)) return;
            float at = atEnd ? To(p) : From(p), line = Line(p);
            float inward = p.Side == WallSide.Back || p.Side == WallSide.West ? 1f : -1f;
            foreach (WallPiece q in all)
            {
                if (q.Inside || AlongX(q) == AlongX(p) || !Same(Line(q), at)) continue;
                float other;
                if (Same(From(q), line)) other = To(q);
                else if (Same(To(q), line)) other = From(q);
                else continue;
                if (q.Street) { outer = 0.1f; return; }                                   // the front sill is centred on its line
                if ((other - line) * inward > 0f) { outer = 0.2f; inner = 0.1f; }         // an outer corner: fill it
                else outer = -0.1f;                                                       // an inner corner: stop short
                return;
            }
        }

        /// <summary>One box of a wall (with its strip), from a to b along the line, centred at "across".</summary>
        private void WallBox(bool alongX, float a, float b, float across, float thick, float high, Color c)
        {
            if (b - a < 0.005f) return;
            if (!alongX) high += 0.002f;   // so that two walls do not flicker where they cross
            float m = (a + b) * 0.5f;
            Wall("Wall", alongX ? new Vector3(m, high * 0.5f, across) : new Vector3(across, high * 0.5f, m),
                alongX ? new Vector3(b - a, high, thick) : new Vector3(thick, high, b - a), c);
        }

        /// <summary>A post, lintel or pane: shown with the walls only, no strip.</summary>
        private void Trim(bool alongX, float along, float length, float across, float thick, float y, float high, Color c)
        {
            Box("Wall trim", _walls.transform, alongX ? new Vector3(along, y, across) : new Vector3(across, y, along),
                alongX ? new Vector3(length, high, thick) : new Vector3(thick, high, length), c);
        }

        /// <summary>0.2 m just outside the floor: the outer half in the paint, the inner half in the room's colour.</summary>
        private void OutsideWall(WallPiece p, System.Collections.Generic.List<WallPiece> all, Color outside, Color room, Color dark)
        {
            bool alongX = AlongX(p), window = p.Kind == EdgeKind.Window;
            float a = From(p), b = To(p), line = Line(p), dir = p.Side == WallSide.Back || p.Side == WallSide.West ? -1f : 1f;
            float outer0, inner0, outer1, inner1;
            CornerReach(p, all, false, out outer0, out inner0);
            CornerReach(p, all, true, out outer1, out inner1);
            for (int half = 0; half < 2; half++)
            {
                float e0 = half == 0 ? outer0 : inner0, e1 = half == 0 ? outer1 : inner1;
                float across = line + dir * (half == 0 ? 0.15f : 0.05f);
                Color c = half == 0 ? outside : room;
                if (!window) { WallBox(alongX, a - e0, b + e1, across, 0.1f, WallHigh, c); continue; }
                // a window: a low sill, but the corner beside it stays full height
                WallBox(alongX, Mathf.Max(a, a - e0), Mathf.Min(b, b + e1), across, 0.1f, SillHigh, c);
                WallBox(alongX, a - e0, a, across, 0.1f, WallHigh, c);
                WallBox(alongX, b, b + e1, across, 0.1f, WallHigh, c);
            }
            if (!window) return;
            float mid = line + dir * 0.1f, y = (SillHigh + WallHigh) * 0.5f;
            Trim(alongX, a + 0.04f, 0.08f, mid, 0.2f, y, WallHigh - SillHigh, dark);
            Trim(alongX, b - 0.04f, 0.08f, mid, 0.2f, y, WallHigh - SillHigh, dark);
            Trim(alongX, (a + b) * 0.5f, b - a - 0.16f, mid, 0.04f, y, WallHigh - SillHigh, PaneColour);
        }

        /// <summary>The front: a sill with window posts and the gap for the door, like the rented front.</summary>
        private void StreetWall(WallPiece p, System.Collections.Generic.List<WallPiece> all, Color outside, Color room, Color dark)
        {
            float doorX0 = (float)Balance.Lot.DoorGapX0, doorX1 = (float)Balance.Lot.DoorGapX1;
            float x0 = (float)p.X0, x1 = (float)p.X1;
            bool end0 = !GoesOn(p, all, false), end1 = !GoesOn(p, all, true);
            for (int half = 0; half < 2; half++)
            {
                float a = x0 - (half == 0 && end0 ? 0.1f : 0f), b = x1 + (half == 0 && end1 ? 0.1f : 0f);
                float z = WallZFront + (half == 0 ? 0.05f : -0.05f);
                Color c = half == 0 ? outside : room;
                WallBox(true, a, Mathf.Min(b, doorX0), z, 0.1f, SillStreet, c);
                WallBox(true, Mathf.Max(a, doorX1), b, z, 0.1f, SillStreet, c);
            }
            for (float x = WallX0 + 1.4f - 4.8f; x < x1 - 0.001f; x += 2.4f)
            {
                if (x < x0 - 0.001f || (x > doorX0 - 0.3f && x < doorX1 + 0.3f)) continue;
                Box("Window post", _walls.transform, new Vector3(x, 1.05f, WallZFront), new Vector3(0.14f, 2.1f, 0.14f), dark);
            }
        }

        /// <summary>Step 5.4b: how far an inside wall reaches past this end: a little where it turns a corner with one other wall.</summary>
        private static float TurnReach(WallPiece p, System.Collections.Generic.List<WallPiece> all, bool atEnd)
        {
            if (GoesOn(p, all, atEnd)) return 0f;
            float at = atEnd ? To(p) : From(p), line = Line(p);
            int n = 0;
            foreach (WallPiece q in all)
                if (q.Inside && AlongX(q) != AlongX(p) && Same(Line(q), at) && (Same(From(q), line) || Same(To(q), line))) n++;
            return n == 1 ? 0.06f : 0f;
        }

        /// <summary>Step 5.4b: an inside wall, half wall (each side in its room's colour) or door.</summary>
        private void InsideWall(FloorPlan plan, WallPiece p, System.Collections.Generic.List<WallPiece> all, Color streetWall, Color dark)
        {
            bool alongX = AlongX(p);
            float a = From(p), b = To(p), line = Line(p);
            if (p.Kind == EdgeKind.Door)
            {
                // two posts and a lintel; with walls off only the posts' strips show, so the gap stays open
                WallBox(alongX, a, a + 0.1f, line, 0.14f, DoorHigh, dark);
                WallBox(alongX, b - 0.1f, b, line, 0.14f, DoorHigh, dark);
                Trim(alongX, (a + b) * 0.5f, b - a, line, 0.14f, DoorHigh + 0.05f, 0.1f, dark);
                return;
            }
            float from = a - TurnReach(p, all, false), to = b + TurnReach(p, all, true);
            float high = p.Kind == EdgeKind.Half ? HalfHigh : WallHigh;
            WallBox(alongX, from, to, line - 0.03f, 0.06f, high, RoomWall(plan, p.RoomA, streetWall));
            WallBox(alongX, from, to, line + 0.03f, 0.06f, high, RoomWall(plan, p.RoomB, streetWall));
        }

        /// <summary>Step 4.7c: a wall, and the 0.12 m strip (same spot and colour) that shows the room's edge while walls are off.</summary>
        private void Wall(string name, Vector3 pos, Vector3 size, Color c)
        {
            Box(name, _walls.transform, pos, size, c);
            Box(name + " strip", _strips.transform, new Vector3(pos.x, 0.06f, pos.z), new Vector3(size.x, 0.12f, size.z), c);
        }

        /// <summary>The built-in font is called Arial.ttf before Unity 2022.2 and LegacyRuntime.ttf after.</summary>
        internal static void UseBuiltinFont(TextMesh text)
        {
            Font f = null;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch (System.Exception) { f = null; }
            if (f == null) { try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch (System.Exception) { f = null; } }
            if (f == null) return;
            text.font = f;
            MeshRenderer mr = text.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = f.material;
        }

        private void PaintAwning()
        {
            _builtAwning = StyleView.Awning;
            Material a = PlaceholderFactory.MakeMaterial(StyleLooks.Part(_builtAwning, 0)), b = PlaceholderFactory.MakeMaterial(StyleLooks.Part(_builtAwning, 1));
            for (int i = 0; i < _awningA.Count; i++) if (_awningA[i] != null) _awningA[i].sharedMaterial = a;
            for (int i = 0; i < _awningB.Count; i++) if (_awningB[i] != null) _awningB[i].sharedMaterial = b;
        }

        /// <summary>
        /// Step 4.7b: 1 m checks or thin plank lines over a piece of the dining part (the kitchen keeps its tiles). Counted from the rented
        /// room's corner, so the pieces of an own building (step 5.4) join up.
        /// </summary>
        private static void BuildFloorPattern(Transform t, StyleLooks.Pattern pattern, Color colour, float x0, float z0, float x1, float z1)
        {
            const float ax = 3.31f, az = WallZBack + 0.1f;   // right of the kitchen partition
            x0 = Mathf.Max(x0, ax);
            if (pattern == StyleLooks.Pattern.Checker)
            {
                for (int i = Mathf.FloorToInt(x0 - ax); ax + i < x1 - 0.01f; i++)
                    for (int j = Mathf.FloorToInt(z0 - az); az + j < z1 - 0.01f; j++)
                    {
                        if (((i + j) & 1) == 0) continue;
                        float a = Mathf.Max(x0, ax + i), b = Mathf.Min(x1, ax + i + 1f), c = Mathf.Max(z0, az + j), d = Mathf.Min(z1, az + j + 1f);
                        if (b - a > 0.01f && d - c > 0.01f) Flat("Floor check", t, new Vector3((a + b) * 0.5f, 0.082f, (c + d) * 0.5f), new Vector3(b - a, 0.006f, d - c), colour);
                    }
            }
            else if (pattern == StyleLooks.Pattern.Planks)
                for (int k = Mathf.FloorToInt((z0 - az) / 0.4f) + 1; az + k * 0.4f < z1; k++)
                    Flat("Plank line", t, new Vector3((x0 + x1) * 0.5f, 0.082f, az + k * 0.4f), new Vector3(x1 - x0, 0.006f, 0.025f), colour);
        }

        private static void Flat(string name, Transform parent, Vector3 pos, Vector3 size, Color c)
        {
            Box(name, parent, pos, size, c).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Color c)
        {
            return PlaceholderFactory.Box(name, parent, pos, size, c);
        }
    }
}
