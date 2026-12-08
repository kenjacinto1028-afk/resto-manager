using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// The people who cook at a rented restaurant (step 3.3): the lead cook, the counter helper and the fry person on shift, drawn with the same
    /// character models as everywhere else. Each one walks along the Core's route (<see cref="Simulation.KitchenRoute"/>, a list of cell middles from the
    /// pass to the machine) and back: the cook to the grill for the Cook step, the fry person (or the cook, when alone) to the fryer, the helper
    /// (or the cook, when alone) to the drinks station for the Drink step. Walking_A on the way, Working_A at the machine, Idle_A at the pass.
    /// It only READS the game; the real delays are the Core's (0.3 s per tile past the first two). Hidden at the stand.
    /// </summary>
    public sealed class KitchenStaffView : MonoBehaviour
    {
        private sealed class Walker
        {
            public CharacterRig Rig;
            public string Role = "";          // the route being walked (grill / fryer / drinks), "" = at the pass
            public float S;                    // how far along the route, in tiles (0 = the pass)
            public float Yaw;
            public Vector3 Offset;             // where this person stands at the pass, so three people do not stack up
            public string Wanted = "";         // the machine this person should be at, "" = the pass
            public bool Active;
            public readonly List<Vec2> Route = new List<Vec2>();   // the current route, refilled in place each frame (no allocation in Update)
        }

        private GameRunner _runner;
        private int _generation = -1;
        private Walker _lead, _helper, _fry;
        private const float FloorY = 0.09f;   // the kitchen's tiled floor

        public void Bind(GameRunner runner) { _runner = runner; }

        private Walker Make(string name, CharacterLook look, Vector3 offset)
        {
            Walker w = new Walker { Offset = offset };
            w.Rig = CharacterRig.Create(name, transform, look);
            w.Rig.gameObject.SetActive(false);
            return w;
        }

        private void EnsureBuilt()
        {
            if (_lead != null) return;
            _lead = Make("Kitchen cook", CharacterLook.Cook(), new Vector3(0f, 0f, 0f));
            CharacterLook h = CharacterLook.Cook();
            h.Apron = CharacterLook.Hex(0xE9A07C); h.Skin = CharacterLook.Hex(0xF2C9A0); h.Hair = CharacterLook.Hex(0x7A4A2B);
            _helper = Make("Counter helper", h, new Vector3(0.55f, 0f, 0f));
            CharacterLook f = CharacterLook.Cook();
            f.Apron = CharacterLook.Hex(0xF0C24A); f.Skin = CharacterLook.Hex(0xA86F4C); f.Hair = CharacterLook.Hex(0x1E1A1A);
            _fry = Make("Fry person", f, new Vector3(-0.55f, 0f, 0f));
        }

        private void Update()
        {
            if (_runner == null || _runner.Sim == null) return;
            Simulation sim = _runner.Sim;
            if (_generation != _runner.Generation)
            {
                _generation = _runner.Generation;
                if (_lead != null) { Reset(_lead); Reset(_helper); Reset(_fry); }
            }
            if (!sim.AtRestaurant)
            {
                if (_lead != null) { Show(_lead, false); Show(_helper, false); Show(_fry, false); }
                return;
            }
            EnsureBuilt();

            Crew crew = sim.CurrentCrew();
            bool open = sim.Phase == DayPhase.Open;
            Show(_lead, open && crew.Lead != null);
            Show(_helper, open && crew.Helper != null);
            Show(_fry, open && crew.Fry != null);

            // who goes where: only while a guest is being served, otherwise everybody is at the pass
            ServiceLine line = sim.ServiceLine;
            _lead.Wanted = ""; _helper.Wanted = ""; _fry.Wanted = "";
            if (line.CurrentGuestId >= 0)
            {
                if (line.Phase == ServicePhase.Cook)
                {
                    if (line.CurrentNeedsGrill) _lead.Wanted = FurnitureDef.MachineGrill;
                    if (line.CurrentNeedsFryer)
                    {
                        if (crew.Fry != null) _fry.Wanted = FurnitureDef.MachineFryer;
                        else if (_lead.Wanted == "") _lead.Wanted = FurnitureDef.MachineFryer;
                    }
                }
                else if (line.Phase == ServicePhase.Drink)
                {
                    if (crew.Helper != null) _helper.Wanted = FurnitureDef.MachineDrinks;
                    else _lead.Wanted = FurnitureDef.MachineDrinks;
                }
            }
            Step(sim, _lead);
            Step(sim, _helper);
            Step(sim, _fry);
        }

        private static void Show(Walker w, bool on)
        {
            if (w.Active == on) return;
            w.Active = on;
            w.Rig.gameObject.SetActive(on);
            if (on) { w.Role = ""; w.S = 0f; w.Yaw = 0f; }
        }

        private static void Reset(Walker w) { w.Role = ""; w.S = 0f; w.Wanted = ""; }

        /// <summary>Move one person along their route towards where they should be, and pick the animation.</summary>
        private void Step(Simulation sim, Walker w)
        {
            if (!w.Active) return;
            float speed = 1f / (float)Balance.Kitchen.LooksSecondsPerTile;   // tiles per second
            List<Vec2> route = null;
            if (w.Role != "") { sim.KitchenRouteInto(w.Role, w.Route); route = w.Route; }
            float end = route != null && route.Count > 0 ? route.Count - 1 : 0f;
            // the machine may have been moved: keep the position on the new route
            if (w.S > end) w.S = end;

            float target;
            if (w.Wanted != "" && w.Role == w.Wanted) target = end;
            else target = 0f;   // not at the right machine: walk back to the pass first
            float before = w.S;
            w.S = Mathf.MoveTowards(w.S, target, speed * Time.deltaTime);
            bool moving = Mathf.Abs(w.S - before) > 1e-4f;
            if (w.S <= 0f && w.Wanted != "" && w.Role != w.Wanted)
            {
                w.Role = w.Wanted;   // at the pass: take the new route next frame
                sim.KitchenRouteInto(w.Role, w.Route);
                route = w.Route;
                end = route.Count > 0 ? route.Count - 1 : 0f;
            }
            if (w.S <= 0f && w.Wanted == "") w.Role = "";

            Vector3 pos = PositionOn(sim, route, w);
            Vector3 dir = Vector3.zero;
            if (route != null && route.Count > 1 && moving)
            {
                float ahead = Mathf.Clamp(w.S + (target > before ? 0.2f : -0.2f), 0f, route.Count - 1);
                Vector3 p2 = Point(route, ahead);
                dir = new Vector3(p2.x - pos.x, 0f, p2.z - pos.z);
            }
            w.Rig.transform.position = pos;

            float yaw = w.Yaw;
            string clip;
            if (moving && dir.sqrMagnitude > 1e-6f) { yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; clip = "Walking_A"; }
            else if (w.Role != "" && route != null && Mathf.Abs(w.S - end) < 0.01f && w.Wanted == w.Role)
            {
                yaw = FacingMachine(sim, w.Role, yaw);
                clip = "Working_A";
            }
            else { yaw = 0f; clip = "Idle_A"; }   // at the pass, looking at the counter and the guests (+z)
            w.Yaw = Mathf.LerpAngle(w.Yaw, yaw, Mathf.Clamp01(Time.deltaTime * 10f));
            w.Rig.transform.rotation = Quaternion.Euler(0f, w.Yaw, 0f);
            if (clip == "Walking_A") w.Rig.Play(clip, true, 0.2f, speed * 0.5f / 1.4f);   // 1 tile is 0.5 m
            else w.Rig.Play(clip);
        }

        private static Vector3 Point(List<Vec2> route, float s)
        {
            int i = Mathf.Clamp(Mathf.FloorToInt(s), 0, route.Count - 1);
            int j = Mathf.Min(i + 1, route.Count - 1);
            float f = s - i;
            return new Vector3((float)(route[i].X + (route[j].X - route[i].X) * f), FloorY, (float)(route[i].Z + (route[j].Z - route[i].Z) * f));
        }

        private Vector3 PositionOn(Simulation sim, List<Vec2> route, Walker w)
        {
            Vector3 p;
            if (route != null && route.Count > 0) p = Point(route, w.S);
            else p = new Vector3((float)(KitchenMap.Middle(KitchenMap.PassX, KitchenMap.PassZ).X), FloorY, (float)(KitchenMap.Middle(KitchenMap.PassX, KitchenMap.PassZ).Z));
            float fade = Mathf.Clamp01(1f - w.S);   // the pass offset fades over the first tile
            return p + w.Offset * fade;
        }

        /// <summary>The way to face while working a machine: towards it (opposite to its front).</summary>
        private static float FacingMachine(Simulation sim, string role, float fallback)
        {
            PlacedItem m = sim.State.Furniture.MachineOf(role);
            if (m == null) return fallback;
            int fx, fz;
            KitchenMap.Front(m.Rot, out fx, out fz);
            return Mathf.Atan2(-fx, -fz) * Mathf.Rad2Deg;
        }
    }
}
