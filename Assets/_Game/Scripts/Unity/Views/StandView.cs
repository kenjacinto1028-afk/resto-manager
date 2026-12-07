using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Builds and updates the hot dog stand: counter, grill, roof (can be hidden with R), the table(s)
    /// with seats, the cook, and the extras you buy (street sign, fryer, lemonade pitcher, second table).
    /// It only READS the game state; nothing here changes the rules.
    /// </summary>
    public sealed class StandView : MonoBehaviour
    {
        private GameRunner _runner;
        private Transform _roof;
        private GameObject _sign;
        private GameObject _fryer;
        private GameObject _pitcher;
        private GameObject _table2;
        private readonly List<Renderer> _seatRenderers = new List<Renderer>();
        private GameObject _cook;
        private GameObject _board;
        private GameObject _rival;
        private Material _matFresh;
        private Material _matOld;
        private readonly List<Renderer>[] _trayDots = { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
        private Material _matFree;
        private Material _matTaken;
        private Vector3 _cookTarget;
        private bool _built;

        private static readonly Color SeatFree = new Color(0.77f, 0.33f, 0.25f);
        private static readonly Color SeatTaken = new Color(0.45f, 0.18f, 0.14f);

        /// <summary>Is the roof currently shown?</summary>
        public bool RoofVisible { get { return _roof == null || _roof.gameObject.activeSelf; } }

        public void Bind(GameRunner runner) { _runner = runner; }

        public void ToggleRoof()
        {
            if (_roof != null) _roof.gameObject.SetActive(!_roof.gameObject.activeSelf);
        }

        public void Build()
        {
            if (_built) return;
            _built = true;
            Transform root = transform;
            Color wood = new Color(0.62f, 0.45f, 0.28f);
            Color red = new Color(0.85f, 0.25f, 0.18f);
            Color steel = new Color(0.60f, 0.63f, 0.67f);

            // stand body
            PlaceholderFactory.Box("Stand floor", root, new Vector3(0f, 0.06f, 1.0f), new Vector3(4.2f, 0.12f, 3.2f), wood);
            PlaceholderFactory.Box("Back wall", root, new Vector3(0f, 1.2f, -0.55f), new Vector3(4.2f, 2.4f, 0.12f), new Color(0.93f, 0.90f, 0.82f));
            PlaceholderFactory.Box("Left wall", root, new Vector3(-2.05f, 0.6f, 0.9f), new Vector3(0.1f, 1.2f, 2.6f), new Color(0.93f, 0.90f, 0.82f));
            PlaceholderFactory.Box("Right wall", root, new Vector3(2.05f, 0.6f, 0.9f), new Vector3(0.1f, 1.2f, 2.6f), new Color(0.93f, 0.90f, 0.82f));
            PlaceholderFactory.Box("Counter", root, new Vector3(0f, 0.55f, 2.3f), new Vector3(3.8f, 1.1f, 0.6f), red);
            PlaceholderFactory.Box("Counter top", root, new Vector3(0f, 1.12f, 2.3f), new Vector3(3.9f, 0.06f, 0.7f), new Color(0.95f, 0.92f, 0.85f));
            PlaceholderFactory.Box("Grill", root, new Vector3(-1.1f, 0.55f, 1.0f), new Vector3(1.2f, 0.9f, 0.8f), new Color(0.25f, 0.26f, 0.28f));
            PlaceholderFactory.Box("Grill top", root, new Vector3(-1.1f, 1.02f, 1.0f), new Vector3(1.0f, 0.05f, 0.6f), new Color(0.5f, 0.2f, 0.12f));

            // roof (hide with R)
            _roof = PlaceholderFactory.Group("Roof", root, Vector3.zero);
            PlaceholderFactory.Box("Roof top", _roof, new Vector3(0f, 2.55f, 1.0f), new Vector3(4.8f, 0.14f, 3.8f), red);
            PlaceholderFactory.Box("Roof stripe", _roof, new Vector3(0f, 2.63f, 2.7f), new Vector3(4.8f, 0.06f, 0.4f), new Color(0.97f, 0.95f, 0.9f));
            PlaceholderFactory.Cylinder("Post FL", _roof, new Vector3(-2.2f, 1.25f, 2.8f), 0.06f, 2.5f, steel);
            PlaceholderFactory.Cylinder("Post FR", _roof, new Vector3(2.2f, 1.25f, 2.8f), 0.06f, 2.5f, steel);

            // extras you buy
            _fryer = PlaceholderFactory.Box("Fryer", root, new Vector3(1.2f, 0.5f, 1.0f), new Vector3(0.8f, 0.9f, 0.8f), new Color(0.82f, 0.65f, 0.2f));
            _pitcher = PlaceholderFactory.Cylinder("Lemonade pitcher", root, new Vector3(1.4f, 1.28f, 2.3f), 0.12f, 0.3f, new Color(0.96f, 0.88f, 0.3f));
            Transform sign = PlaceholderFactory.Group("Street sign", root, new Vector3(-3.2f, 0f, 4.2f));
            PlaceholderFactory.Box("Sign post L", sign, new Vector3(-0.55f, 0.75f, 0f), new Vector3(0.1f, 1.5f, 0.1f), new Color(0.3f, 0.3f, 0.32f));
            PlaceholderFactory.Box("Sign post R", sign, new Vector3(0.55f, 0.75f, 0f), new Vector3(0.1f, 1.5f, 0.1f), new Color(0.3f, 0.3f, 0.32f));
            PlaceholderFactory.Box("Sign board", sign, new Vector3(0f, 1.45f, 0f), new Vector3(1.5f, 1.0f, 0.1f), new Color(0.98f, 0.82f, 0.25f));
            _sign = sign.gameObject;

            // table 1 and table 2 (round tables with chairs)
            BuildTable(root, Layout.TableCentre(0), "Table 1");
            Transform t2 = BuildTable(root, Layout.TableCentre(1), "Table 2");
            _table2 = t2.gameObject;

            _matFree = PlaceholderFactory.MakeMaterial(SeatFree);
            _matTaken = PlaceholderFactory.MakeMaterial(SeatTaken);
            List<Vec2> seats = Layout.Seats(true);
            for (int i = 0; i < seats.Count; i++)
            {
                GameObject seat = PlaceholderFactory.Box("Seat " + i, root, new Vector3((float)seats[i].X, 0.4f, (float)seats[i].Z), new Vector3(0.5f, 0.8f, 0.5f), SeatFree);
                _seatRenderers.Add(seat.GetComponent<Renderer>());
            }

            // warmer trays on the counter (one little dot per portion: green = fresh, orange = getting old)
            _matFresh = PlaceholderFactory.MakeMaterial(new Color(0.45f, 0.85f, 0.45f));
            _matOld = PlaceholderFactory.MakeMaterial(new Color(0.95f, 0.6f, 0.2f));
            for (int t = 0; t < 3; t++)
            {
                float tz = 2.05f;
                float tx = -1.7f + t * 1.15f;
                PlaceholderFactory.Box("Warmer " + t, root, new Vector3(tx + 0.45f, 1.2f, tz), new Vector3(1.0f, 0.1f, 0.3f), new Color(0.7f, 0.72f, 0.75f));
                for (int k = 0; k < Balance.Warmer.TargetMax; k++)
                {
                    GameObject dot = PlaceholderFactory.Box("Warmer item " + t + "." + k, root, new Vector3(tx + 0.07f + k * 0.12f, 1.31f, tz), new Vector3(0.1f, 0.12f, 0.1f), new Color(0.45f, 0.85f, 0.45f));
                    _trayDots[t].Add(dot.GetComponent<Renderer>());
                }
            }

            // the chalkboard for the day-old specials (shown only when something is on the board)
            Transform board = PlaceholderFactory.Group("Specials board", root, new Vector3(3.3f, 0f, 3.4f));
            PlaceholderFactory.Box("Board front", board, new Vector3(0f, 0.55f, 0f), new Vector3(0.9f, 1.1f, 0.06f), new Color(0.16f, 0.2f, 0.18f));
            PlaceholderFactory.Box("Board frame", board, new Vector3(0f, 0.55f, -0.03f), new Vector3(1.0f, 1.2f, 0.04f), new Color(0.43f, 0.32f, 0.21f));
            _board = board.gameObject;

            // Marco's Dogs across the road (shown only once he has opened, RULES §13)
            Transform rival = PlaceholderFactory.Group("Rival stand", root, new Vector3((float)Balance.Layout.RivalX, 0f, (float)Balance.Layout.RivalStandZ));
            Color rivalBlue = new Color(0.20f, 0.36f, 0.62f);
            PlaceholderFactory.Box("Rival floor", rival, new Vector3(0f, 0.06f, 0f), new Vector3(4.0f, 0.12f, 2.6f), new Color(0.5f, 0.4f, 0.3f));
            PlaceholderFactory.Box("Rival back wall", rival, new Vector3(0f, 1.2f, 1.2f), new Vector3(4.0f, 2.4f, 0.12f), new Color(0.9f, 0.88f, 0.80f));
            PlaceholderFactory.Box("Rival counter", rival, new Vector3(0f, 0.55f, -1.0f), new Vector3(3.6f, 1.1f, 0.6f), rivalBlue);
            PlaceholderFactory.Box("Rival roof", rival, new Vector3(0f, 2.5f, 0.1f), new Vector3(4.2f, 0.12f, 3.0f), rivalBlue);
            PlaceholderFactory.Box("Rival sign", rival, new Vector3(0f, 2.9f, -1.3f), new Vector3(2.4f, 0.5f, 0.1f), new Color(1.0f, 0.82f, 0.45f));
            PlaceholderFactory.Capsule("Marco", rival, new Vector3(0.6f, 0f, 0.2f), 1.7f, 0.6f, new Color(0.9f, 0.9f, 0.9f));
            _rival = rival.gameObject;
            _rival.SetActive(false);

            // the cook (your relative)
            Vector3 home = new Vector3((float)Layout.StandWindow.X, 0f, (float)Layout.StandWindow.Z);
            _cook = PlaceholderFactory.Capsule("Cook", root, home, 1.6f, 0.6f, new Color(0.25f, 0.5f, 0.85f));
            _cookTarget = home;
        }

        private Transform BuildTable(Transform parent, Vec2 centre, string name)
        {
            Transform t = PlaceholderFactory.Group(name, parent, new Vector3((float)centre.X, 0f, (float)centre.Z));
            Color wood = new Color(0.85f, 0.70f, 0.48f);
            PlaceholderFactory.Cylinder("Top", t, new Vector3(0f, 0.78f, 0f), 0.7f, 0.07f, wood);
            PlaceholderFactory.Cylinder("Pole", t, new Vector3(0f, 0.38f, 0f), 0.08f, 0.75f, new Color(0.43f, 0.32f, 0.21f));
            PlaceholderFactory.Cylinder("Base", t, new Vector3(0f, 0.03f, 0f), 0.38f, 0.05f, new Color(0.43f, 0.32f, 0.21f));
            return t;
        }

        private void Update()
        {
            if (!_built || _runner == null || _runner.Sim == null) return;
            Simulation sim = _runner.Sim;

            _sign.SetActive(sim.HasSign);
            _fryer.SetActive(sim.HasFryer);
            _pitcher.SetActive(sim.HasLemonade);
            _table2.SetActive(sim.HasSecondTable);
            _board.SetActive(sim.Specials.AnyOnBoard);
            _rival.SetActive(sim.State.Rival.Active);

            string[] trayItems = { Catalog.HotDog, Catalog.Burger, Catalog.Fries };
            for (int t = 0; t < 3; t++)
            {
                Tray tray = sim.Warmer.Get(trayItems[t]);
                double fresh = sim.FreshLimit(trayItems[t]);
                for (int k = 0; k < _trayDots[t].Count; k++)
                {
                    bool has = sim.OwnsItem(trayItems[t]) && k < tray.Count;
                    _trayDots[t][k].gameObject.SetActive(has);
                    if (has) _trayDots[t][k].sharedMaterial = tray.Items[k].Age < fresh ? _matFresh : _matOld;
                }
            }

            for (int i = 0; i < _seatRenderers.Count; i++)
            {
                bool exists = i < sim.Seats.Count;
                _seatRenderers[i].gameObject.SetActive(exists);
                if (exists) _seatRenderers[i].sharedMaterial = sim.IsSeatTaken(i) ? _matTaken : _matFree;
            }

            // The cook walks between the window and the grill depending on what is happening.
            Vector3 window = new Vector3((float)Layout.StandWindow.X, 0f, (float)Layout.StandWindow.Z);
            Vector3 grill = new Vector3(-1.1f, 0f, 1.7f);
            ServicePhase phase = sim.ServiceLine.Phase;
            _cookTarget = phase == ServicePhase.Cook ? grill : window;
            Vector3 cur = _cook.transform.position;
            Vector3 flat = new Vector3(_cookTarget.x, cur.y, _cookTarget.z);
            _cook.transform.position = Vector3.MoveTowards(cur, flat, 4f * Time.deltaTime);
        }
    }
}
