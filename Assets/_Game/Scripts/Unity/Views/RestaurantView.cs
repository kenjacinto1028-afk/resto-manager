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
    /// Step 4.7c: with walls off (<see cref="ViewToggles"/>) a low strip stands where each wall was; the sign and the awning go with roofs or walls off.
    /// </summary>
    public sealed class RestaurantView : MonoBehaviour
    {
        // the stand model and the street plants that stand inside the dining room, as (x0, z0, x1, z1)
        private static readonly Vector4[] HideRects =
        {
            new Vector4(-3.6f, -0.7f, 3.45f, 4.6f),
            new Vector4((float)Balance.Kitchen.X0, (float)Balance.Kitchen.Z0, (float)Balance.Kitchen.X1 + 0.3f, (float)Balance.Kitchen.AisleZ1),   // step 3.3: the kitchen (the stand's trees and plants there are hidden too)
            new Vector4((float)Balance.City.RoomX0, (float)Balance.City.RoomZ0, (float)(Balance.City.RoomX0 + Balance.City.RoomWidth), (float)(Balance.City.RoomZ0 + Balance.City.RoomDepth))
        };

        // step 3.6: with the walk-in, the street things behind the back wall where it stands are hidden too
        private static readonly Vector4[] HideRectsWalkIn =
        {
            HideRects[0], HideRects[1], HideRects[2],
            new Vector4(-4.3f, -7.8f, -1.7f, -6.0f)
        };

        private const float WallX0 = -5f, WallX1 = 12.3f, WallZBack = -6.2f, WallZFront = 2.9f;

        private GameRunner _runner;
        private SceneDressing _dressing;
        private GameObject _shell;
        private GameObject _walls, _strips, _front;   // step 4.7c: the walls, their low strips, and the sign and awning
        private Renderer _signBoard;
        private TextMesh _signText;
        private string _builtFor = "";
        // step 4.7b: the dining room and the awning the shell was painted with
        private StylePick _builtRoom, _builtAwning;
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
            if (at && (_shell == null || _builtFor != sim.City.Here || !_builtRoom.Equals(StyleView.Room))) BuildShell(sim.HerePlace);
            if (at && !_builtAwning.Equals(StyleView.Awning)) PaintAwning();
            if (_shell != null && _shell.activeSelf != at) _shell.SetActive(at);
            if (_walls != null)   // step 4.7c
            {
                _walls.SetActive(ViewToggles.WallsOn);
                _strips.SetActive(!ViewToggles.WallsOn);
                _front.SetActive(ViewToggles.RoofOn && ViewToggles.WallsOn);
            }
            if (_window2 != null) _window2.SetActive(at && sim.HasTill2);
            if (_dressing != null) _dressing.SetHideRects(at ? (sim.HasWalkIn ? HideRectsWalkIn : HideRects) : null);
        }

        private void BuildShell(PlaceDef place)
        {
            if (_shell != null) Destroy(_shell);
            _builtFor = place.Id;
            _shell = new GameObject("Restaurant shell");
            _shell.transform.SetParent(transform, false);
            Transform t = _shell.transform;
            _walls = PlaceholderFactory.Group("Walls", t, Vector3.zero).gameObject;   // step 4.7c
            _strips = PlaceholderFactory.Group("Wall strips", t, Vector3.zero).gameObject;
            _front = PlaceholderFactory.Group("Front", t, Vector3.zero).gameObject;
            Transform walls = _walls.transform, front = _front.transform;
            Color tone = Tone(place.Id);
            Color floor = Color.Lerp(tone, new Color(0.9f, 0.86f, 0.78f), 0.7f);
            Color wall = Color.Lerp(tone, Color.white, 0.35f);
            Color dark = new Color(0.25f, 0.25f, 0.27f);
            _builtRoom = StyleView.Room;   // step 4.7b: your own walls and floor, unless it is the street's colours
            bool ownRoom = _builtRoom.Id != StyleCatalog.RoomStreet;
            if (ownRoom)
            {
                wall = StyleLooks.Part(_builtRoom, 0);
                floor = StyleLooks.Part(_builtRoom, 1);
            }

            float w = WallX1 - WallX0, d = WallZFront - WallZBack, cx = (WallX0 + WallX1) * 0.5f, cz = (WallZBack + WallZFront) * 0.5f;
            Box("Floor", t, new Vector3(cx, 0.04f, cz), new Vector3(w, 0.08f, d), floor);
            if (ownRoom) BuildFloorPattern(t, StyleLooks.RoomPattern(_builtRoom.Id), StyleLooks.Part(_builtRoom, 2));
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
            Font f = null;   // the built-in font is called Arial.ttf before Unity 2022.2 and LegacyRuntime.ttf after
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch (System.Exception) { f = null; }
            if (f == null) { try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch (System.Exception) { f = null; } }
            if (f != null)
            {
                _signText.font = f;
                MeshRenderer mr = txt.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = f.material;
            }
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
            // step 3.3: the kitchen has its own tiled floor and no back wall of its own (it runs to the back wall of the building);
            // a low partition (1.0 m) at x about 3.25 separates it from the dining room, with the pass side open at the counter
            Color tiles = Color.Lerp(tone, new Color(0.82f, 0.86f, 0.88f), 0.78f);
            float kx0 = (float)Balance.Kitchen.X0, kx1 = (float)Balance.Kitchen.X1, kz0 = (float)Balance.Kitchen.Z0, kz1 = (float)Balance.Kitchen.AisleZ1;
            Box("Kitchen floor", t, new Vector3((kx0 + kx1) * 0.5f, 0.085f, (kz0 + kz1) * 0.5f), new Vector3(kx1 - kx0, 0.02f, kz1 - kz0), tiles);
            Color grout = Color.Lerp(tiles, Color.black, 0.12f);
            for (float x = kx0 + 1f; x < kx1; x += 1f) Box("Kitchen tile line x", t, new Vector3(x, 0.097f, (kz0 + kz1) * 0.5f), new Vector3(0.02f, 0.01f, kz1 - kz0), grout);
            for (float z = kz0 + 1f; z < kz1; z += 1f) Box("Kitchen tile line z", t, new Vector3((kx0 + kx1) * 0.5f, 0.097f, z), new Vector3(kx1 - kx0, 0.01f, 0.02f), grout);
            Wall("Kitchen partition", new Vector3(3.25f, 0.5f, (kz0 + 1.9f) * 0.5f), new Vector3(0.12f, 1.0f, 1.9f - kz0), wall);
        }

        /// <summary>Step 4.7c: a wall, and the 0.12 m strip (same spot and colour) that shows the room's edge while walls are off.</summary>
        private void Wall(string name, Vector3 pos, Vector3 size, Color c)
        {
            Box(name, _walls.transform, pos, size, c);
            Box(name + " strip", _strips.transform, new Vector3(pos.x, 0.06f, pos.z), new Vector3(size.x, 0.12f, size.z), c);
        }

        private void PaintAwning()
        {
            _builtAwning = StyleView.Awning;
            Material a = PlaceholderFactory.MakeMaterial(StyleLooks.Part(_builtAwning, 0)), b = PlaceholderFactory.MakeMaterial(StyleLooks.Part(_builtAwning, 1));
            for (int i = 0; i < _awningA.Count; i++) if (_awningA[i] != null) _awningA[i].sharedMaterial = a;
            for (int i = 0; i < _awningB.Count; i++) if (_awningB[i] != null) _awningB[i].sharedMaterial = b;
        }

        /// <summary>Step 4.7b: 1 m checks or thin plank lines over the dining part (the kitchen keeps its tiles).</summary>
        private static void BuildFloorPattern(Transform t, StyleLooks.Pattern pattern, Color colour)
        {
            const float x0 = 3.31f;   // right of the kitchen partition
            float x1 = WallX1 - 0.1f, z0 = WallZBack + 0.1f, z1 = WallZFront - 0.1f;
            if (pattern == StyleLooks.Pattern.Checker)
            {
                int i = 0;
                for (float x = x0; x < x1 - 0.01f; x += 1f, i++)
                {
                    int j = 0;
                    for (float z = z0; z < z1 - 0.01f; z += 1f, j++)
                    {
                        if (((i + j) & 1) == 0) continue;
                        float w = Mathf.Min(1f, x1 - x), d = Mathf.Min(1f, z1 - z);
                        Flat("Floor check", t, new Vector3(x + w * 0.5f, 0.082f, z + d * 0.5f), new Vector3(w, 0.006f, d), colour);
                    }
                }
            }
            else if (pattern == StyleLooks.Pattern.Planks)
                for (float z = z0 + 0.4f; z < z1; z += 0.4f) Flat("Plank line", t, new Vector3((x0 + x1) * 0.5f, 0.082f, z), new Vector3(x1 - x0, 0.006f, 0.025f), colour);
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
