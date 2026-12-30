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
    /// Step 6.2: the approved new look. The outside walls that stand behind the room are tall (panels, tiles, windows), the ones in front of it are low
    /// brick, whichever way the camera is turned; the counter, door, sign and awning are our own models (Art/Own/Building).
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

        // step 6.15: the outer walls of the restaurant drawn now, as (x0, z0, x1, z1)
        private static Vector4 _outer;

        /// <summary>Step 6.15: is this spot between the outer walls (at any height)?</summary>
        public static bool BetweenWalls(Vector3 p) { return p.x > _outer.x && p.x < _outer.z && p.z > _outer.y && p.z < _outer.w; }

        private GameRunner _runner;
        private SceneDressing _dressing;
        private GameObject _shell;
        private GameObject _walls, _strips, _front;   // step 4.7c: the walls, their low strips, and the sign and awning
        private TextMesh _signText;
        private GameObject _brandSign;   // step 6.10: your name and logo in place of the street's name
        private int _brandVersion = -1;
        private string _builtFor = "";
        private FloorPlan _builtPlan;   // step 5.4: null = the rented shell; a changed floor is a new object
        // step 4.7b: the dining room and the awning the shell was painted with
        private StylePick _builtRoom, _builtAwning;
        private string _builtPaint;   // step 5.4b: the paint being tried on (a bought one is part of the plan)
        private readonly System.Collections.Generic.List<Renderer> _awningA = new System.Collections.Generic.List<Renderer>();
        private readonly System.Collections.Generic.List<Renderer> _awningB = new System.Collections.Generic.List<Renderer>();
        private GameObject _window2;   // step 3.4: the second window's frame and sign, shown while the second till is placed
        private int _generation = -1;
        // step 6.2: per wall side (WallSide order: Back, Front, West, East) what shows when it is behind and when it is in front of the room
        private readonly GameObject[] _tall = new GameObject[4], _low = new GameObject[4];
        private readonly System.Collections.Generic.List<Light> _lamps = new System.Collections.Generic.List<Light>();
        private bool _builtWalkIn;
        private float _walkInX, _walkInZ;   // the middle of the walk-in, which replaces a piece of the back wall
        private Color _panel;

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
                // step 9.1, and the cities of 9.3 and 9.4
                case "oldtown": return CharacterLook.Hex(0xD8B27A);
                case "campus": return CharacterLook.Hex(0xB5584A);
                case "quay": return CharacterLook.Hex(0x4C8FA8);
                case "stadium": return CharacterLook.Hex(0x6FA35B);
                case "suburbs": return CharacterLook.Hex(0xA48AC2);
                case "boardwalk": return CharacterLook.Hex(0xF2C879);
                case "oldport": return CharacterLook.Hex(0xE0A85A);
                case "neon": return CharacterLook.Hex(0x7A5BD0);
                case "towers": return CharacterLook.Hex(0x5C6FB8);
                case "lift": return CharacterLook.Hex(0xCFE3EE);
                case "village": return CharacterLook.Hex(0xA9C3B4);
                case "piazza": return CharacterLook.Hex(0xE2A07C);
                case "marina": return CharacterLook.Hex(0xD9B98A);
                case "central": return CharacterLook.Hex(0x7F93A3);
                case "riverside": return CharacterLook.Hex(0x8FA58C);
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
                _shell = null; _builtFor = ""; Floors.Clear();
                _walls = _strips = _front = null;
            }
            bool at = sim.AtRestaurant;
            FloorPlan plan = sim.OwnsHere ? sim.Floor : null;
            if (at && (_shell == null || _builtFor != sim.City.Here || _builtPlan != plan || !_builtRoom.Equals(StyleView.Room) || _builtPaint != StyleView.TryingPaint || _builtWalkIn != sim.HasWalkIn)) BuildShell(sim.HerePlace, plan, sim.HasWalkIn);
            if (at && (_brandVersion != StyleView.Version || !_builtAwning.Equals(StyleView.Awning))) { PaintAwning(); BrandTheSign(); }
            if (_shell != null && _shell.activeSelf != at) _shell.SetActive(at);
            if (_walls != null)   // step 4.7c
            {
                _walls.SetActive(ViewToggles.WallsOn);
                _strips.SetActive(!ViewToggles.WallsOn);
                _front.SetActive(ViewToggles.RoofOn && ViewToggles.WallsOn);
                if (at) TurnWalls();
            }
            if (_window2 != null) _window2.SetActive(at && sim.HasTill2);
            SeasonLook.Set(sim);
            if (_dressing != null) { _dressing.SetCity(sim.CityHere); _dressing.Wind = 1f + 1.4f * (float)sim.Weather.Intensity; }   // step 9.3, 12.6
            if (_dressing != null) _dressing.SetDecor(sim);   // holidays, leaf piles, snowmen
            if (_dressing != null) _dressing.SetLandmark(sim.Landmark.Stage, sim.Landmark.Building, !sim.Mode.IsChallenge && sim.State.UnlockChapters >= Balance.Landmark.UnlockChapters);   // step 14.0
            if (_dressing != null) _dressing.SetFireworks(sim.GalaFireworks);
            if (_dressing != null) _dressing.SetHideRects(!at ? null : plan != null ? HideRectsLot : sim.HasWalkIn ? HideRectsWalkIn : HideRects);
        }

        /// <summary>Step 6.10: only the sign on the board changes, the shell stays.</summary>
        private void BrandTheSign()
        {
            _brandVersion = StyleView.Version;
            if (_brandSign != null) { _brandSign.SetActive(false); Destroy(_brandSign); _brandSign = null; }
            if (_front == null) return;
            BrandState b = StyleView.BrandAt(BrandCatalog.Sign);
            _signText.gameObject.SetActive(b == null);
            if (b == null) return;
            float doorX = (float)(Balance.Lot.DoorGapX0 + Balance.Lot.DoorGapX1) * 0.5f;
            _brandSign = BrandProps.ShopSign(b, _front.transform, new Vector3(doorX, 2.87f, WallZFront + 0.09f));
        }

        private void BuildShell(PlaceDef place, FloorPlan plan, bool walkIn)
        {
            if (_shell != null) Destroy(_shell);
            Floors.Clear();
            _builtFor = place.Id;
            _builtPlan = plan;
            _brandVersion = -1;   // the sign and the awning of a new shell
            _brandSign = null;
            _shell = new GameObject("Restaurant shell");
            _shell.transform.SetParent(transform, false);
            Transform t = _shell.transform;
            _walls = PlaceholderFactory.Group("Walls", t, Vector3.zero).gameObject;   // step 4.7c
            _strips = PlaceholderFactory.Group("Wall strips", t, Vector3.zero).gameObject;
            _front = PlaceholderFactory.Group("Front", t, Vector3.zero).gameObject;
            Transform walls = _walls.transform;
            for (int i = 0; i < 4; i++)
            {
                _tall[i] = PlaceholderFactory.Group("Tall side " + i, walls, Vector3.zero).gameObject;
                _low[i] = PlaceholderFactory.Group("Low side " + i, walls, Vector3.zero).gameObject;
            }
            _lamps.Clear();
            _builtWalkIn = walkIn;
            Vec2 cold = plan != null ? plan.WalkInSpot : new Vec2(Balance.Storage.WalkInX, Balance.Storage.WalkInZ);
            _walkInX = (float)cold.X; _walkInZ = (float)cold.Z;
            Color tone = Tone(place.Id);
            Color floor = Color.Lerp(CharacterLook.Hex(0xE3AC76), tone, 0.10f);   // step 6.2: warm boards and cream walls with a hint of the street's colour
            Color wall = Color.Lerp(CharacterLook.Hex(0xFBF0DA), tone, 0.10f);
            _panel = Color.Lerp(CharacterLook.Hex(0x3F8F7F), tone, 0.35f);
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
            Color tiles = Color.Lerp(Color.white, tone, 0.08f);
            FrontLight(t);
            _outer = plan != null ? Bounds(plan) : new Vector4(WallX0, WallZBack, WallX1, WallZFront);
            if (plan != null)
            {
                BuildOwnShell(t, plan, streetFloor, streetWall, tiles, dark);
                BuildFrontage(t, place, tone, dark);
                return;
            }

            StyleLooks.Pattern pattern = ownRoom ? StyleLooks.RoomPattern(_builtRoom.Id) : StyleLooks.Pattern.Planks;
            FloorBox(t, pattern, floor, WallX0, WallZBack, WallX1, WallZFront);
            if (pattern == StyleLooks.Pattern.Checker) BuildFloorChecks(t, StyleLooks.Part(_builtRoom, 2), 3.31f, WallZBack + 0.1f, WallX1 - 0.1f, WallZFront - 0.1f);
            // the kitchen's part of the back wall has white tiles, the dining part panels and windows
            const float split = 3.25f, back = WallZBack + 0.1f, west = WallX0 + 0.1f, east = WallX1 - 0.1f, front = WallZFront - 0.1f;
            OuterWall(WallSide.Back, west, split, back, 0.2f, 0.1f, 0f, 0f, null, wall, true, false, dark);
            OuterWall(WallSide.Back, split, east, back, 0f, 0f, 0.2f, 0.1f, null, wall, false, false, dark);
            OuterWall(WallSide.West, back, front, west, 0f, 0f, 0f, 0f, null, wall, true, false, dark);
            OuterWall(WallSide.East, back, front, east, 0f, 0f, 0f, 0f, null, wall, false, false, dark);
            HangWindows(WallSide.Back, split, east, back);
            HangWindows(WallSide.East, back, front, east);
            float doorX0 = (float)Balance.Lot.DoorGapX0, doorX1 = (float)Balance.Lot.DoorGapX1;
            FrontWall(WallX0 - 0.1f, doorX0, null, wall);
            FrontWall(doorX1, WallX1 + 0.1f, null, wall);
            CornerPosts(WallX0, WallX1);
            bool tiny = World.CityOf(place.Id) == World.Kirabashi;   // step 9.4: half the room, the rest of the floor is the neighbours'
            RoomLamp(t, -0.8f, -2.2f); RoomLamp(t, 5.6f, tiny ? 0.6f : -1.6f); RoomLamp(t, 9.8f, tiny ? 0.6f : -1.6f);
            if (tiny)
            {
                float edge = (float)(Balance.City.RoomZ0 + Balance.City.RoomDepth - Balance.World.RoomDepth) - 0.1f, deep = edge - WallZBack;
                Box("Neighbours", walls, new Vector3((3.25f + WallX1) * 0.5f, 0.6f, WallZBack + deep * 0.5f), new Vector3(WallX1 - 3.25f, 1.2f, deep), Color.Lerp(wall, tone, 0.35f));
                Box("Neighbours' roof", walls, new Vector3((3.25f + WallX1) * 0.5f, 1.23f, WallZBack + deep * 0.5f), new Vector3(WallX1 - 3.2f, 0.06f, deep + 0.05f), Color.Lerp(tone, Color.white, 0.25f));
            }
            BuildFrontage(t, place, tone, dark);
            // step 3.3: the kitchen has its own tiled floor and no back wall of its own (it runs to the back wall of the building);
            // a low partition (1.0 m) at x about 3.25 separates it from the dining room, with the pass side open at the counter
            float kz0 = (float)Balance.Kitchen.Z0;
            KitchenFloor(t, tiles, WallX0 + 0.1f, WallZBack + 0.1f, 3.19f, 2.0f);   // wall to wall
            Wall("Kitchen partition", new Vector3(3.25f, 0.5f, (kz0 + 1.9f) * 0.5f), new Vector3(0.12f, 1.0f, 1.9f - kz0), wall);
            Trim(false, (kz0 + 1.9f) * 0.5f, 1.9f - kz0, 3.25f, 0.18f, 1.02f, 0.05f, CapColour);
        }

        /// <summary>Step 6.15: the box around your own building's floor.</summary>
        private static Vector4 Bounds(FloorPlan plan)
        {
            Vector4 b = new Vector4(float.MaxValue, float.MaxValue, float.MinValue, float.MinValue);
            foreach (FloorRect f in plan.FloorRects())
                b = new Vector4(Mathf.Min(b.x, (float)f.X0), Mathf.Min(b.y, (float)f.Z0), Mathf.Max(b.z, (float)f.X1), Mathf.Max(b.w, (float)f.Z1));
            return b;
        }

        /// <summary>The door, the sign, the awning, the counter and window 2: the front never moves (step 5.4), so every building shares it.</summary>
        private void BuildFrontage(Transform t, PlaceDef place, Color tone, Color dark)
        {
            Transform walls = _walls.transform, front = _front.transform;
            float doorX0 = (float)Balance.Lot.DoorGapX0, doorX1 = (float)Balance.Lot.DoorGapX1;
            float doorX = (doorX0 + doorX1) * 0.5f;
            if (ArtLibrary.Spawn("Own/Building/door_frame", walls, new Vector3(doorX, 0f, WallZFront), 0f, Vector3.one) == null)
            {
                Box("Door post L", walls, new Vector3(doorX0, 1.15f, WallZFront), new Vector3(0.16f, 2.3f, 0.16f), dark);
                Box("Door post R", walls, new Vector3(doorX1, 1.15f, WallZFront), new Vector3(0.16f, 2.3f, 0.16f), dark);
                Box("Door lintel", walls, new Vector3(doorX, 2.3f, WallZFront), new Vector3(doorX1 - doorX0 + 0.16f, 0.14f, 0.16f), dark);
            }
            // the sign over the door
            Color signColour = Color.Lerp(tone, CharacterLook.Hex(0x35544A), 0.45f);
            if (ArtLibrary.Spawn("Own/Building/sign_board", front, new Vector3(doorX, 2.5f, WallZFront), 0f, Vector3.one, "#" + ColorUtility.ToHtmlStringRGB(signColour)) == null)
                Box("Sign board", front, new Vector3(doorX, 2.87f, WallZFront), new Vector3(3.2f, 0.7f, 0.08f), signColour);
            GameObject txt = new GameObject("Sign text");
            txt.transform.SetParent(front, false);
            txt.transform.position = new Vector3(doorX, 2.87f, WallZFront + 0.12f);
            txt.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // read from the street side, where the camera is (it was mirrored)
            _signText = txt.AddComponent<TextMesh>();
            _signText.text = place.Name;
            _signText.anchor = TextAnchor.MiddleCenter;
            _signText.alignment = TextAlignment.Center;
            _signText.characterSize = 0.12f;
            _signText.fontSize = 48;
            _signText.color = Color.white;
            UseBuiltinFont(_signText);
            txt.AddComponent<TextFront>();
            // step 4.7b: a striped awning over the door
            _awningA.Clear();
            _awningB.Clear();
            for (int half = 0; half < 2; half++)
            {
                GameObject stripes = ArtLibrary.Spawn("Own/Building/door_awning_" + (half == 0 ? "a" : "b"), front, new Vector3(doorX, 0f, WallZFront + 0.1f), 0f, Vector3.one);
                if (stripes != null) (half == 0 ? _awningA : _awningB).AddRange(stripes.GetComponentsInChildren<Renderer>());
            }
            PaintAwning();
            // the counter where the stand's window was (the pass is the cell at x 0.0 to 0.5 in front of it)
            if (ArtLibrary.Spawn("Own/Building/counter", t, new Vector3(-0.6f, 0f, 2.3f), 0f, Vector3.one) == null)
            {
                Box("Counter", t, new Vector3(-0.6f, 0.45f, 2.3f), new Vector3(7.4f, 0.9f, 0.6f), new Color(0.78f, 0.7f, 0.6f));
                Box("Counter top", t, new Vector3(-0.6f, 0.92f, 2.3f), new Vector3(7.5f, 0.06f, 0.7f), dark);
            }
            ArtLibrary.Spawn("Own/Machines/till", t, new Vector3(0.85f, 0.95f, 2.3f), 0f, Vector3.one);   // window 1's till (window 2's is bought)
            ArtLibrary.Spawn("Own/Building/pastry_case", t, new Vector3(-3.4f, 0.95f, 2.35f), 0f, Vector3.one);
            // step 3.4: window 2, a frame and a sign over the counter where the second till stands (x -1.75); hidden until the till is bought
            _window2 = new GameObject("Window 2");
            _window2.transform.SetParent(t, false);
            ArtLibrary.Spawn("Own/Building/window2", _window2.transform, new Vector3(-1.75f, 0f, 2.3f), 0f, Vector3.one);
            _window2.SetActive(false);
        }

        // ------------------------------------------------------------------ your own building (steps 5.4 and 5.4b)

        private const float WallHigh = 1.1f, HalfHigh = 0.55f, DoorHigh = 1.9f, SillStreet = 0.5f;
        private static readonly Color PaneColour = new Color(0.66f, 0.84f, 0.95f);

        /// <summary>Step 5.4: your own building: the floor as merged rectangles, the walls and the partition.</summary>
        private void BuildOwnShell(Transform t, FloorPlan plan, Color streetFloor, Color streetWall, Color tiles, Color dark)
        {
            int lamps = 0;
            foreach (FloorRect f in plan.FloorRects())
            {
                float x0 = (float)f.X0, x1 = (float)f.X1, z0 = (float)f.Z0, z1 = (float)f.Z1;
                StylePick look = RoomPick(plan, f.Room);   // step 5.4b: floor and pattern per room
                bool own = look.Id != StyleCatalog.RoomStreet;
                StyleLooks.Pattern pattern = own ? StyleLooks.RoomPattern(look.Id) : StyleLooks.Pattern.Planks;
                FloorBox(t, pattern, own ? StyleLooks.Part(look, 1) : streetFloor, x0, z0, x1, z1);
                if ((f.Part == FloorPart.Kitchen || f.Part == FloorPart.Dining) && x1 - x0 > 2.9f && z1 - z0 > 2.9f && lamps++ < 6) RoomLamp(t, (x0 + x1) * 0.5f, (z0 + z1) * 0.5f);
                if (f.Part == FloorPart.Kitchen) KitchenFloor(t, tiles, x0, z0, x1, z1);
                else if (pattern == StyleLooks.Pattern.Checker && (f.Part == FloorPart.Dining || f.Part == FloorPart.Door))
                    BuildFloorChecks(t, StyleLooks.Part(look, 2), x0, z0, x1, z1);
            }
            Color wall = RoomWall(plan, -1, streetWall);   // kitchen side and partition
            string paint = _builtPaint ?? plan.PaintId;
            Color? outside = paint.Length > 0 ? StyleLooks.Part(new StylePick(paint, 0), 0) : (Color?)null;   // no paint: brick
            System.Collections.Generic.List<WallPiece> pieces = plan.WallPieces();
            float min = float.MaxValue, max = float.MinValue;
            foreach (WallPiece p in pieces)
            {
                if (p.Street) { min = Mathf.Min(min, (float)p.X0); max = Mathf.Max(max, (float)p.X1); }
                if (p.Inside) InsideWall(plan, p, pieces, streetWall, dark);
                else if (p.Street) StreetWall(p, pieces, outside, RoomWall(plan, p.RoomA, streetWall));
                else OutsideWall(p, pieces, outside, RoomWall(plan, p.RoomA, streetWall), dark);
            }
            if (min < max) CornerPosts(min, max);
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

        /// <summary>0.2 m just outside the floor: the outer half in the paint (or brick), the inner half in the room's colour.</summary>
        private void OutsideWall(WallPiece p, System.Collections.Generic.List<WallPiece> all, Color? outside, Color room, Color dark)
        {
            float outer0, inner0, outer1, inner1;
            CornerReach(p, all, false, out outer0, out inner0);
            CornerReach(p, all, true, out outer1, out inner1);
            OuterWall(p.Side, From(p), To(p), Line(p), outer0, inner0, outer1, inner1, outside, room, p.RoomA < 0, p.Kind == EdgeKind.Window, dark);
        }

        /// <summary>The front: a low sill and the gap for the door, like the rented front.</summary>
        private void StreetWall(WallPiece p, System.Collections.Generic.List<WallPiece> all, Color? outside, Color room)
        {
            float doorX0 = (float)Balance.Lot.DoorGapX0, doorX1 = (float)Balance.Lot.DoorGapX1;
            float a = (float)p.X0 - (GoesOn(p, all, false) ? 0f : 0.1f), b = (float)p.X1 + (GoesOn(p, all, true) ? 0f : 0.1f);
            FrontWall(a, Mathf.Min(b, doorX0), outside, room);
            FrontWall(Mathf.Max(a, doorX1), b, outside, room);
        }

        // ------------------------------------------------------------------ the new look (step 6.2)

        private const float TallHigh = 2.4f, LowHigh = 0.5f, BrickHigh = 0.36f, CapHigh = 0.08f;
        private static readonly Color CapColour = CharacterLook.Hex(0xFFF6E4), RoofCap = CharacterLook.Hex(0xB4553F), Brick = CharacterLook.Hex(0xC9705A);

        /// <summary>A box from a to b along a wall line, on one side's tall or low group.</summary>
        private static void Piece(Transform parent, bool alongX, float a, float b, float across, float thick, float y0, float y1, Color c, string texture = null, float metres = 1f)
        {
            if (b - a < 0.005f) return;
            if (!alongX) y1 += 0.002f;   // so that two walls do not flicker where they cross
            float m = (a + b) * 0.5f, y = (y0 + y1) * 0.5f;
            Vector3 pos = alongX ? new Vector3(m, y, across) : new Vector3(across, y, m), size = alongX ? new Vector3(b - a, y1 - y0, thick) : new Vector3(thick, y1 - y0, b - a);
            if (texture == null) Box("Wall", parent, pos, size, c); else PlaceholderFactory.TexBox("Wall", parent, pos, size, texture, c, metres);
        }

        /// <summary>
        /// One straight piece of outside wall just outside the floor line, built twice: tall (for when it is behind the room) and low (for when it is in front).
        /// The numbers after the line say how far the outer and inner half reach past each end. "outside" null means brick.
        /// </summary>
        private void OuterWall(WallSide side, float a, float b, float line, float outer0, float inner0, float outer1, float inner1, Color? outside, Color room, bool kitchen, bool window, Color dark)
        {
            bool x = side == WallSide.Back || side == WallSide.Front;
            float dir = side == WallSide.Back || side == WallSide.West ? -1f : 1f, outer = line + dir * 0.15f, inner = line + dir * 0.05f, face = line - dir * 0.015f;
            Transform low = _low[(int)side].transform, tall = _tall[(int)side].transform;
            float capA = a - Mathf.Max(0f, outer0) - (outer0 > 0f ? 0.03f : 0f), capB = b + Mathf.Max(0f, outer1) + (outer1 > 0f ? 0.03f : 0f);
            // the edge that shows with the walls off
            Piece(_strips.transform, x, a - outer0, b + outer1, outer, 0.1f, 0f, 0.12f, outside ?? Brick, outside == null ? "brick" : null);
            Piece(_strips.transform, x, a - inner0, b + inner1, inner, 0.1f, 0f, 0.12f, room);
            // low
            Piece(low, x, a - outer0, b + outer1, outer, 0.1f, 0f, LowHigh, outside ?? Brick, outside == null ? "brick" : null);
            Piece(low, x, a - inner0, b + inner1, inner, 0.1f, 0f, LowHigh, room);
            Piece(low, x, capA, capB, line + dir * 0.1f, 0.28f, LowHigh, LowHigh + CapHigh, CapColour);
            if (window)   // a window you bought still shows as an open frame
            {
                Piece(low, x, a, a + 0.08f, line + dir * 0.1f, 0.1f, LowHigh, 1.5f, dark);
                Piece(low, x, b - 0.08f, b, line + dir * 0.1f, 0.1f, LowHigh, 1.5f, dark);
                Piece(low, x, a, b, line + dir * 0.1f, 0.1f, 1.5f, 1.58f, dark);
            }
            // tall: the walk-in takes the place of the piece of back wall it stands in
            if (_builtWalkIn && side == WallSide.Back && _walkInZ < line && _walkInZ > line - 1.2f && _walkInX + 1.02f > a && _walkInX - 1.02f < b)
            {
                float g0 = _walkInX - 1.02f, g1 = _walkInX + 1.02f;
                if (g0 > a) TallWall(tall, x, a, g0, dir, outer, inner, face, outer0, inner0, 0f, 0f, outside, room, kitchen, false, dark);
                if (g1 < b) TallWall(tall, x, g1, b, dir, outer, inner, face, 0f, 0f, outer1, inner1, outside, room, kitchen, false, dark);
            }
            else TallWall(tall, x, a, b, dir, outer, inner, face, outer0, inner0, outer1, inner1, outside, room, kitchen, window, dark);
        }

        private void TallWall(Transform tall, bool x, float a, float b, float dir, float outer, float inner, float face, float outer0, float inner0, float outer1, float inner1,
            Color? outside, Color room, bool kitchen, bool window, Color dark)
        {
            const float sill = 1.0f, top = 2.05f;
            float mid = (outer + inner) * 0.5f;
            Piece(tall, x, a - outer0, b + outer1, outer + dir * 0.01f, 0.12f, 0f, BrickHigh, Brick, "brick");
            if (!window)
            {
                Piece(tall, x, a - outer0, b + outer1, outer, 0.1f, BrickHigh, TallHigh, outside ?? Color.Lerp(room, Color.white, 0.2f));
                Piece(tall, x, a - inner0, b + inner1, inner, 0.1f, 0f, TallHigh, room);
            }
            else
            {
                for (int half = 0; half < 2; half++)
                {
                    float at = half == 0 ? outer : inner, e0 = half == 0 ? outer0 : inner0, e1 = half == 0 ? outer1 : inner1;
                    Color c = half == 0 ? outside ?? Color.Lerp(room, Color.white, 0.2f) : room;
                    Piece(tall, x, a - e0, b + e1, at, 0.1f, 0f, sill, c);
                    Piece(tall, x, a - e0, b + e1, at, 0.1f, top, TallHigh, c);
                    Piece(tall, x, a - Mathf.Max(0f, e0), a, at, 0.1f, sill, top, c);
                    Piece(tall, x, b, b + Mathf.Max(0f, e1), at, 0.1f, sill, top, c);
                }
                Piece(tall, x, a, a + 0.08f, mid, 0.24f, sill, top, CapColour);
                Piece(tall, x, b - 0.08f, b, mid, 0.24f, sill, top, CapColour);
                Piece(tall, x, a, b, mid, 0.26f, sill, sill + 0.06f, CapColour);
                Piece(tall, x, a, b, mid, 0.24f, top - 0.06f, top, CapColour);
                Piece(tall, x, a + 0.08f, b - 0.08f, mid, 0.04f, sill + 0.06f, top - 0.06f, PaneColour);
            }
            if (kitchen) Piece(tall, x, a, b, face, 0.03f, 0.08f, 1.7f, Color.white, "wall_tiles");
            else
            {
                Piece(tall, x, a, b, face, 0.03f, 0.08f, 0.9f, Color.Lerp(_panel, room, 0.12f), "panels");
                Piece(tall, x, a, b, face - dir * 0.01f, 0.06f, 0.9f, 0.95f, CapColour);
            }
            float capA = a - Mathf.Max(0f, outer0) - (outer0 > 0f ? 0.03f : 0f), capB = b + Mathf.Max(0f, outer1) + (outer1 > 0f ? 0.03f : 0f);
            Piece(tall, x, capA, capB, mid, 0.3f, TallHigh, TallHigh + CapHigh, RoofCap);
        }

        /// <summary>The low front along the street: brick (or your paint) outside, the room's colour inside, a pale cap.</summary>
        private void FrontWall(float a, float b, Color? outside, Color room)
        {
            Transform low = _low[(int)WallSide.Front].transform;
            Piece(_strips.transform, true, a, b, WallZFront, 0.2f, 0f, 0.12f, outside ?? Brick, outside == null ? "brick" : null);
            Piece(low, true, a, b, WallZFront + 0.05f, 0.1f, 0f, SillStreet, outside ?? Brick, outside == null ? "brick" : null);
            Piece(low, true, a, b, WallZFront - 0.05f, 0.1f, 0f, SillStreet, room);
            Piece(low, true, a, b, WallZFront, 0.28f, SillStreet, SillStreet + CapHigh, CapColour);
        }

        /// <summary>Framed windows on the inside of a tall wall, spread evenly.</summary>
        private void HangWindows(WallSide side, float a, float b, float line)
        {
            bool x = side == WallSide.Back;
            int n = Mathf.Max(1, Mathf.FloorToInt((b - a) / 2.9f));
            for (int i = 0; i < n; i++)
            {
                float at = a + (b - a) * (i + 0.5f) / n;
                ArtLibrary.Spawn("Own/Building/window_big", _tall[(int)side].transform, x ? new Vector3(at, 1.66f, line) : new Vector3(line, 1.66f, at), x ? 0f : side == WallSide.West ? 90f : -90f, Vector3.one);
                if (i == 0) continue;   // a picture between every two windows
                float gap = a + (b - a) * i / n;
                ArtLibrary.Spawn("Own/Furniture/frame_" + "abcd"[(i + (int)side) % 4], _tall[(int)side].transform, x ? new Vector3(gap, 1.62f, line) : new Vector3(line, 1.62f, gap), x ? 0f : side == WallSide.West ? 90f : -90f, Vector3.one * 1.1f);
            }
        }

        private void CornerPosts(float x0, float x1)
        {
            ArtLibrary.Spawn("Own/Building/corner_post", _walls.transform, new Vector3(x0, 0f, WallZFront), 0f, Vector3.one);
            ArtLibrary.Spawn("Own/Building/corner_post", _walls.transform, new Vector3(x1, 0f, WallZFront), 0f, Vector3.one);
        }

        /// <summary>A wall is tall while the camera looks towards its outside, so it never stands between you and the room.</summary>
        private void TurnWalls()
        {
            Camera cam = Camera.main;
            Vector3 f = cam != null ? cam.transform.forward : new Vector3(-0.6f, -0.5f, -0.6f);
            // step 6.15: with the camera in the room the walls around you are whole; else the flat direction decides, and from
            // nearly straight above they are all low
            bool inside = cam != null && BetweenWalls(cam.transform.position) && cam.transform.position.y < TallHigh + CapHigh;
            bool above = f.y < -0.94f;   // tilted more than 70 degrees
            Vector3 flat = new Vector3(f.x, 0f, f.z).normalized;
            Show(WallSide.Back, inside || !above && flat.z < -0.15f);
            Show(WallSide.Front, false);
            Show(WallSide.West, inside || !above && flat.x < -0.15f);
            Show(WallSide.East, inside || !above && flat.x > 0.15f);
            float night = DayNightLight.NightAmount;
            for (int i = 0; i < _lamps.Count; i++)
            {
                _lamps[i].enabled = night > 0.01f;
                _lamps[i].intensity = 2.1f * night;   // step 12.1: a warm room in a blue night
            }
        }

        private void Show(WallSide side, bool tall)
        {
            GameObject t = _tall[(int)side], l = _low[(int)side];
            if (t.activeSelf != tall) t.SetActive(tall);
            if (l.activeSelf == tall) l.SetActive(!tall);
        }

        /// <summary>Your own place lights up the street too: the lines at the window and the door stand in a warm glow after dark.</summary>
        private void FrontLight(Transform t)
        {
            RoomLamp(t, 1.4f, WallZFront + 1.3f);
            LightPool.Add(t, new Vector3(1.6f, 0.17f, WallZFront + 1.3f), 13f, 5.5f, new Color(0.42f, 0.27f, 0.12f), LightPool.Kind.Lamp);
        }

        /// <summary>A warm light under the ceiling, on after dark.</summary>
        private void RoomLamp(Transform t, float x, float z)
        {
            GameObject go = new GameObject("Room light");
            go.transform.SetParent(t, false);
            go.transform.localPosition = new Vector3(x, 2.6f, z);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.76f, 0.48f);
            l.range = 7.5f;
            l.shadows = LightShadows.None;
            l.enabled = false;
            _lamps.Add(l);
        }

        /// <summary>Step 9.1: the floor boards lie this much above the street.</summary>
        public const float FloorTop = 0.08f;
        private static readonly System.Collections.Generic.List<Rect> Floors = new System.Collections.Generic.List<Rect>();   // the floor pieces of the shell that stands now

        /// <summary>Step 9.1: how high the ground is at this spot: on a restaurant's floor, or 0 on the street. Furniture, plates and people all use it.</summary>
        public static float FloorAt(Simulation sim, double x, double z)
        {
            if (!sim.AtRestaurant) return 0f;
            Vector2 p = new Vector2((float)x, (float)z);
            for (int i = 0; i < Floors.Count; i++) if (Floors[i].Contains(p)) return FloorTop;
            return 0f;
        }

        private static void FloorBox(Transform t, StyleLooks.Pattern pattern, Color c, float x0, float z0, float x1, float z1)
        {
            Floors.Add(Rect.MinMaxRect(x0, z0, x1, z1));
            Vector3 pos = new Vector3((x0 + x1) * 0.5f, 0.04f, (z0 + z1) * 0.5f), size = new Vector3(x1 - x0, 0.08f, z1 - z0);
            if (pattern == StyleLooks.Pattern.Planks) PlaceholderFactory.TexBox("Floor", t, pos, size, "planks", c, 2f);
            else Box("Floor", t, pos, size, c);
        }

        private static void KitchenFloor(Transform t, Color c, float x0, float z0, float x1, float z1)
        {
            PlaceholderFactory.TexBox("Kitchen floor", t, new Vector3((x0 + x1) * 0.5f, 0.085f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.02f, z1 - z0), "kitchen_floor", c, 1f);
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
            Trim(alongX, (from + to) * 0.5f, to - from, line, 0.18f, high + 0.025f, 0.05f, CapColour);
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
            Color stripeA, stripeB;
            StyleView.AwningColours(out stripeA, out stripeB);
            Material a = PlaceholderFactory.MakeMaterial(stripeA), b = PlaceholderFactory.MakeMaterial(stripeB);
            for (int i = 0; i < _awningA.Count; i++) if (_awningA[i] != null) _awningA[i].sharedMaterial = a;
            for (int i = 0; i < _awningB.Count; i++) if (_awningB[i] != null) _awningB[i].sharedMaterial = b;
        }

        /// <summary>
        /// Step 4.7b: 1 m checks over a piece of the dining part (the kitchen keeps its tiles; boards are a texture since step 6.2). Counted from the rented
        /// room's corner, so the pieces of an own building (step 5.4) join up.
        /// </summary>
        private static void BuildFloorChecks(Transform t, Color colour, float x0, float z0, float x1, float z1)
        {
            const float ax = 3.31f, az = WallZBack + 0.1f;   // right of the kitchen partition
            x0 = Mathf.Max(x0, ax);
            for (int i = Mathf.FloorToInt(x0 - ax); ax + i < x1 - 0.01f; i++)
                for (int j = Mathf.FloorToInt(z0 - az); az + j < z1 - 0.01f; j++)
                {
                    if (((i + j) & 1) == 0) continue;
                    float a = Mathf.Max(x0, ax + i), b = Mathf.Min(x1, ax + i + 1f), c = Mathf.Max(z0, az + j), d = Mathf.Min(z1, az + j + 1f);
                    if (b - a > 0.01f && d - c > 0.01f) Flat("Floor check", t, new Vector3((a + b) * 0.5f, 0.082f, (c + d) * 0.5f), new Vector3(b - a, 0.006f, d - c), colour);
                }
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
