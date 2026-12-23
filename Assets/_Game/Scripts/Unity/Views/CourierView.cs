using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 4.3: the delivery couriers (green top and cap, a square green backpack), placed and turned by the Core (<see cref="Courier"/>), and the small
    /// dark tablet on the counter while the app is on at a restaurant. It only READS the game.
    /// </summary>
    public sealed class CourierView : MonoBehaviour
    {
        private sealed class Entry
        {
            public CharacterRig Rig;
            public GameObject Bag;
            public int Version = -1;   // step 6.10: the bag as last made
            public float Yaw;
            public Pace Pace;
        }

        private GameRunner _runner;
        private int _generation = -1;
        private GameObject _tablet;
        private readonly Dictionary<int, Entry> _entries = new Dictionary<int, Entry>();   // by courier id
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly List<int> _gone = new List<int>();
        private const float FloorY = 0.08f;

        public void Bind(GameRunner runner) { _runner = runner; }

        private Entry Make(int id)
        {
            Color green = CharacterLook.Hex(0x2FBF4A);
            CharacterLook look = CharacterLook.Cook();
            look.Hat = green; look.Top = green; look.Apron = green;
            look.Skin = id % 2 == 0 ? CharacterLook.Hex(0xA86F4C) : CharacterLook.Hex(0xF2C9A0);
            look.Hair = CharacterLook.Hex(0x2E2522);
            Entry e = new Entry { Rig = CharacterRig.Create("Courier " + id, transform, look) };
            if (ArtLibrary.Spawn("Own/Props/courier_bag", e.Rig.transform, new Vector3(0f, 1.05f, -0.3f), 0f, Vector3.one) == null)
                PlaceholderFactory.Box("Backpack", e.Rig.transform, new Vector3(0f, 1.05f, -0.3f), new Vector3(0.45f, 0.45f, 0.25f), CharacterLook.Hex(0x1E8A34));
            return e;
        }

        /// <summary>What they carry is your food: your bag (step 6.10), else a plain paper one. The green backpack is the app's.</summary>
        private static void MakeBag(Entry e)
        {
            e.Version = StyleView.Version;
            if (e.Bag != null) { e.Rig.Drop(); e.Bag.SetActive(false); Destroy(e.Bag); }
            BrandState b = StyleView.BrandAt(BrandCatalog.Cups);
            e.Bag = b != null ? BrandProps.HandBag(b, e.Rig.transform) : null;
            if (e.Bag == null) e.Bag = HandProps.Make("Bag", e.Rig.transform);
            e.Bag.SetActive(false);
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
            if (_tablet == null) _tablet = ArtLibrary.Spawn("Own/Props/tablet", transform, new Vector3(1.6f, 0.95f, 2.3f), 180f, Vector3.one);
            if (_tablet == null) _tablet = PlaceholderFactory.Box("Delivery tablet", transform, new Vector3(1.6f, 0.99f, 2.3f), new Vector3(0.3f, 0.05f, 0.22f), new Color(0.12f, 0.13f, 0.16f));
            bool tablet = sim.AtRestaurant && sim.DeliveryOn;
            if (_tablet.activeSelf != tablet) _tablet.SetActive(tablet);

            _seen.Clear();
            IReadOnlyList<Courier> cs = sim.Couriers;
            for (int i = 0; i < cs.Count; i++)
            {
                Courier k = cs[i];
                if (!k.Visible) continue;
                Entry e;
                if (!_entries.TryGetValue(k.Id, out e))
                {
                    e = Make(k.Id); _entries[k.Id] = e;
                    e.Yaw = Mathf.Atan2((float)k.Heading.X, (float)k.Heading.Z) * Mathf.Rad2Deg;
                }
                _seen.Add(k.Id);
                if (e.Version != StyleView.Version) MakeBag(e);
                Transform t = e.Rig.transform;
                t.position = new Vector3((float)k.Pos.X, FloorY, (float)k.Pos.Z);
                float dt = _runner.Paused ? 0f : Time.deltaTime;
                float pace = e.Pace.Measure(t.position, dt);
                e.Rig.Freeze(_runner.Paused);
                if (k.Heading.X != 0.0 || k.Heading.Z != 0.0) e.Yaw = Mathf.LerpAngle(e.Yaw, Mathf.Atan2((float)k.Heading.X, (float)k.Heading.Z) * Mathf.Rad2Deg, Mathf.Clamp01(dt * 12f));
                t.rotation = Quaternion.Euler(0f, e.Yaw, 0f);
                if (e.Version != StyleView.Version) MakeBag(e);
                if (k.Carrying) e.Rig.Hold("Bag", e.Bag); else e.Rig.Drop();
                if (k.Moving) e.Rig.Walk(pace, k.Carrying ? "Walk_Bag" : null);
                else if (k.Carrying) e.Rig.Play("Stand_Bag");
                else e.Rig.Play("Stand_A", true, 0.2f, CharacterRig.Rate(_runner.SpeedMultiplier));
            }
            _gone.Clear();
            foreach (KeyValuePair<int, Entry> kv in _entries) if (!_seen.Contains(kv.Key)) _gone.Add(kv.Key);
            for (int i = 0; i < _gone.Count; i++) { Destroy(_entries[_gone[i]].Rig.gameObject); _entries.Remove(_gone[i]); }
        }
    }
}
