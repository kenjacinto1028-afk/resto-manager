using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// The rented restaurant (step 3.2): while you work in one, a finished shell is drawn around the dining room (floor, low walls so the
    /// iso camera sees in, a front wall with a door and windows, a sign with the neighbourhood name, and the counter / grill / fryer line)
    /// and the stand model is hidden. At the stand nothing is drawn here. It only READS the game.
    /// Plain boxes only: the look of each street comes in Phase 4.
    /// </summary>
    public sealed class RestaurantView : MonoBehaviour
    {
        // the stand model and the street plants that stand inside the dining room, as (x0, z0, x1, z1)
        private static readonly Vector4[] HideRects =
        {
            new Vector4(-3.6f, -0.7f, 3.45f, 4.6f),
            new Vector4((float)Balance.City.RoomX0, (float)Balance.City.RoomZ0, (float)(Balance.City.RoomX0 + Balance.City.RoomWidth), (float)(Balance.City.RoomZ0 + Balance.City.RoomDepth))
        };

        private const float WallX0 = -5f, WallX1 = 12.3f, WallZBack = -6.2f, WallZFront = 2.9f;

        private GameRunner _runner;
        private SceneDressing _dressing;
        private GameObject _shell;
        private GameObject _fryer;
        private Renderer _signBoard;
        private TextMesh _signText;
        private string _builtFor = "";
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
            }
            bool at = sim.AtRestaurant;
            if (at && (_shell == null || _builtFor != sim.City.Here)) BuildShell(sim.HerePlace);
            if (_shell != null && _shell.activeSelf != at) _shell.SetActive(at);
            if (_dressing != null) _dressing.SetHideRects(at ? HideRects : null);
            if (at && _fryer != null && _fryer.activeSelf != sim.HasFryer) _fryer.SetActive(sim.HasFryer);
        }

        private void BuildShell(PlaceDef place)
        {
            if (_shell != null) Destroy(_shell);
            _builtFor = place.Id;
            _shell = new GameObject("Restaurant shell");
            _shell.transform.SetParent(transform, false);
            Transform t = _shell.transform;
            Color tone = Tone(place.Id);
            Color floor = Color.Lerp(tone, new Color(0.9f, 0.86f, 0.78f), 0.7f);
            Color wall = Color.Lerp(tone, Color.white, 0.35f);
            Color dark = new Color(0.25f, 0.25f, 0.27f);

            float w = WallX1 - WallX0, d = WallZFront - WallZBack, cx = (WallX0 + WallX1) * 0.5f, cz = (WallZBack + WallZFront) * 0.5f;
            Box("Floor", t, new Vector3(cx, 0.04f, cz), new Vector3(w, 0.08f, d), floor);
            // low walls (1.1 m): back and the two sides
            Box("Back wall", t, new Vector3(cx, 0.55f, WallZBack), new Vector3(w, 1.1f, 0.2f), wall);
            Box("Left wall", t, new Vector3(WallX0, 0.55f, cz), new Vector3(0.2f, 1.1f, d), wall);
            Box("Right wall", t, new Vector3(WallX1, 0.55f, cz), new Vector3(0.2f, 1.1f, d), wall);
            // front wall along the street: a sill, window posts, and a gap for the door
            float doorX0 = 3.0f, doorX1 = 4.6f;
            Box("Front sill A", t, new Vector3((WallX0 + doorX0) * 0.5f, 0.4f, WallZFront), new Vector3(doorX0 - WallX0, 0.8f, 0.2f), wall);
            Box("Front sill B", t, new Vector3((doorX1 + WallX1) * 0.5f, 0.4f, WallZFront), new Vector3(WallX1 - doorX1, 0.8f, 0.2f), wall);
            for (float x = WallX0 + 1.4f; x < WallX1; x += 2.4f)
            {
                if (x > doorX0 - 0.3f && x < doorX1 + 0.3f) continue;
                Box("Window post", t, new Vector3(x, 1.05f, WallZFront), new Vector3(0.14f, 2.1f, 0.14f), dark);
            }
            Box("Door post L", t, new Vector3(doorX0, 1.15f, WallZFront), new Vector3(0.16f, 2.3f, 0.16f), dark);
            Box("Door post R", t, new Vector3(doorX1, 1.15f, WallZFront), new Vector3(0.16f, 2.3f, 0.16f), dark);
            Box("Door lintel", t, new Vector3((doorX0 + doorX1) * 0.5f, 2.3f, WallZFront), new Vector3(doorX1 - doorX0 + 0.16f, 0.14f, 0.16f), dark);
            // the sign over the door
            GameObject board = Box("Sign board", t, new Vector3((doorX0 + doorX1) * 0.5f, 2.85f, WallZFront + 0.05f), new Vector3(3.2f, 0.7f, 0.08f), tone * 0.8f);
            _signBoard = board.GetComponent<Renderer>();
            GameObject txt = new GameObject("Sign text");
            txt.transform.SetParent(t, false);
            txt.transform.position = new Vector3((doorX0 + doorX1) * 0.5f, 2.85f, WallZFront + 0.12f);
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
            // the counter line where the stand's window was: counter, stove and (with the fryer) a fryer
            Box("Counter", t, new Vector3(-0.6f, 0.45f, 2.3f), new Vector3(7.4f, 0.9f, 0.6f), new Color(0.78f, 0.7f, 0.6f));
            Box("Counter top", t, new Vector3(-0.6f, 0.92f, 2.3f), new Vector3(7.5f, 0.06f, 0.7f), dark);
            Box("Stove", t, new Vector3(-1.4f, 0.45f, 0.5f), new Vector3(1.4f, 0.9f, 0.7f), dark);
            Box("Hood", t, new Vector3(-1.4f, 2.0f, 0.3f), new Vector3(1.4f, 0.3f, 0.7f), new Color(0.6f, 0.6f, 0.62f));
            _fryer = Box("Fryer", t, new Vector3(1.6f, 0.45f, 0.5f), new Vector3(0.8f, 0.9f, 0.7f), new Color(0.55f, 0.55f, 0.58f));
            Box("Kitchen back wall", t, new Vector3(-0.8f, 0.6f, -0.6f), new Vector3(7.4f, 1.2f, 0.15f), wall);
        }

        private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Color c)
        {
            return PlaceholderFactory.Box(name, parent, pos, size, c);
        }
    }
}
