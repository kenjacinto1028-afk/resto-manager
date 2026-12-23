using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// The waiters of a restaurant (step 3.4): one character per waiter on shift, in a teal apron, placed and turned by the Core
    /// (<see cref="Waiter.Pos"/>, <see cref="Waiter.Heading"/>). A walk while <see cref="Waiter.Moving"/>, the notepad while taking an order,
    /// serving and resting moves otherwise. A tray is held in the hands while <see cref="Waiter.Carrying"/>. It only READS the game.
    /// </summary>
    public sealed class WaiterView : MonoBehaviour
    {
        private sealed class Entry
        {
            public CharacterRig Rig;
            public CharacterLook Person;   // step 4.7b: their own look, under the uniform
            public GameObject Tray;
            public PlateSet Plates;
            public float Yaw;
            public Pace Pace;
            public Vector2 Aside;   // step 9.1: a step away from the people at the tables
        }

        private GameRunner _runner;
        private int _generation = -1;
        private int _styleVersion = -1;
        private readonly Dictionary<int, Entry> _entries = new Dictionary<int, Entry>();   // by waiter place (1 to 3, up to 5 in your own building)
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly List<int> _gone = new List<int>();
        private readonly List<string> _ids = new List<string>();
        private const float FloorY = 0.08f;

        public void Bind(GameRunner runner) { _runner = runner; }

        private Entry Make(int place)
        {
            CharacterLook look = CharacterLook.Cook();
            look.Hat = CharacterLook.Hex(0x3C8D8A); look.Apron = CharacterLook.Hex(0x3C8D8A); look.Top = CharacterLook.Hex(0xF4F1EA);
            look.Skin = place == 2 ? CharacterLook.Hex(0xA86F4C) : CharacterLook.Hex(0xF2C9A0);
            look.Hair = place == 3 ? CharacterLook.Hex(0x7A4A2B) : CharacterLook.Hex(0x2E2522);
            Entry e = new Entry { Person = look, Rig = CharacterRig.Create("Waiter " + place, transform, StyleLooks.Dress(look, StyleCrews.Waiter)) };
            e.Tray = new GameObject("Tray");
            e.Tray.transform.SetParent(e.Rig.transform, false);
            if (ArtLibrary.Spawn("Own/Props/tray", e.Tray.transform, Vector3.zero, 0f, Vector3.one) == null)
                PlaceholderFactory.Box("Tray plate", e.Tray.transform, Vector3.zero, new Vector3(0.4f, 0.03f, 0.3f), new Color(0.75f, 0.75f, 0.78f));
            e.Plates = new PlateSet(e.Tray.transform);   // step 6.2: the real dishes of the table
            e.Plates.Root.localPosition = new Vector3(0f, 0.03f, 0f);
            e.Tray.SetActive(false);
            return e;
        }

        private void Update()
        {
            if (_runner == null || _runner.Sim == null) return;
            Simulation sim = _runner.Sim;
            if (_generation != _runner.Generation)
            {
                _generation = _runner.Generation;
                foreach (KeyValuePair<int, Entry> kv in _entries) if (kv.Value.Rig != null) Destroy(kv.Value.Rig.gameObject);
                _entries.Clear();
            }
            if (_styleVersion != StyleView.Version)   // step 4.7b: uniforms
            {
                _styleVersion = StyleView.Version;
                foreach (KeyValuePair<int, Entry> kv in _entries)
                    kv.Value.Rig = StyleLooks.Redress(kv.Value.Rig, StyleLooks.Dress(kv.Value.Person, StyleCrews.Waiter), kv.Value.Tray.transform);
            }
            _seen.Clear();
            if (sim.AtRestaurant)
            {
                IReadOnlyList<Waiter> ws = sim.Waiters;
                for (int i = 0; i < ws.Count; i++)
                {
                    Waiter w = ws[i];
                    Entry e;
                    if (!_entries.TryGetValue(w.Place, out e)) { e = Make(w.Place); _entries[w.Place] = e; }
                    _seen.Add(w.Place);
                    if (!e.Rig.gameObject.activeSelf) e.Rig.gameObject.SetActive(true);
                    Transform t = e.Rig.transform;
                    float dt = _runner.Paused ? 0f : Time.deltaTime;
                    Vector3 at = new Vector3((float)w.Pos.X, FloorY, (float)w.Pos.Z);
                    bool aisle = at.z > 1.25f && at.x < KitchenStaffView.WaiterStop;   // the end of the pass: the crew hands the tray over from there
                    if (aisle) at.x = KitchenStaffView.WaiterStop;
                    e.Aside = Vector2.MoveTowards(e.Aside, GuestView.AwayFromSeated(at, 0.3f), dt * 1.2f);
                    t.position = at + new Vector3(e.Aside.x, 0f, e.Aside.y);
                    float pace = e.Pace.Measure(t.position, dt);
                    e.Rig.Freeze(_runner.Paused);
                    float target = e.Yaw;
                    if (w.Heading.X != 0.0 || w.Heading.Z != 0.0) target = Mathf.Atan2((float)w.Heading.X, (float)w.Heading.Z) * Mathf.Rad2Deg;
                    e.Yaw = Mathf.LerpAngle(e.Yaw, target, Mathf.Clamp01(dt * 12f));
                    t.rotation = Quaternion.Euler(0f, e.Yaw, 0f);
                    if (w.Serves != null)
                    {
                        _ids.Clear();
                        for (int m = 0; m < w.Serves.Members.Count; m++) w.Serves.Members[m].DishIds(_ids);
                        e.Plates.Show(_ids, 3, 0.16f, 0.55f);
                    }
                    float rate = CharacterRig.Rate(_runner.SpeedMultiplier);
                    if (w.Carrying) e.Rig.Hold("Tray", e.Tray);
                    else if (!w.Moving && w.Stage == WaiterStage.Taking) e.Rig.Tool("Notepad");
                    else e.Rig.Drop();
                    if (w.Moving && !(aisle && pace < 0.15f)) e.Rig.Walk(pace, w.Carrying ? "Walk_Tray" : at.z > 1.25f && at.x < 3.3f ? "Walk_Narrow" : null);
                    else if (w.Stage == WaiterStage.Taking) e.Rig.Play("Waiter_Note", true, 0.2f, rate);
                    else if (w.Stage == WaiterStage.Serving) e.Rig.Play("Waiter_Serve", true, 0.2f, rate);
                    else if (w.Carrying) e.Rig.Play("Stand_Tray", true, 0.2f, rate);
                    else e.Rig.Play("Waiter_Rest", true, 0.2f, rate);
                }
            }
            _gone.Clear();
            foreach (KeyValuePair<int, Entry> kv in _entries)
                if (!_seen.Contains(kv.Key)) { if (kv.Value.Rig.gameObject.activeSelf) kv.Value.Rig.gameObject.SetActive(false); }
        }
    }
}
