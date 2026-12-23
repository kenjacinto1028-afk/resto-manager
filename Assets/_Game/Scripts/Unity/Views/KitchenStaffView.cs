using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// The people who cook at a rented restaurant (step 3.3): the lead cook, the counter helper and the fry person on shift, drawn with the same
    /// character models as everywhere else. Each one walks along the Core's route (<see cref="Simulation.KitchenRoute"/>, a list of cell middles from the
    /// pass to the machine) and back: the cook to the grill for the Cook step, the fry person (or the cook, when alone) to the fryer, the helper
    /// (or the cook, when alone) to the drinks station for the Drink step. A walk on the way, the move of that machine there, resting (or the till) at the pass.
    /// It only READS the game; the real delays are the Core's (0.3 s per tile past the first two). Hidden at the stand.
    /// </summary>
    public sealed class KitchenStaffView : MonoBehaviour
    {
        private sealed class Walker
        {
            public CharacterRig Rig;
            public CharacterLook Person;       // step 4.7b: their own look, and which crew's uniform they wear
            public string Crew = StyleCrews.Cook;
            public string Role = "";          // the route being walked (grill / fryer / drinks), "" = at the pass
            public float S;                    // how far along the route, in tiles (0 = the pass)
            public float Yaw;
            public Vector3 Offset;             // where this person stands at the pass, so three people do not stack up
            public string Wanted = "";         // the machine this person should be at, "" = the pass
            public bool Active;
            public string AtPass = "Cook_Rest";   // step 9.1: what they do while at the pass
            public int Lane = 1;               // step 3.4: the window this person works at (2 = the second till)
            public readonly List<Vec2> Route = new List<Vec2>();   // the current route, refilled in place each frame (no allocation in Update)
        }

        private GameRunner _runner;
        private int _generation = -1;
        private Walker _lead, _helper, _fry;
        private Walker _lead2, _helper2, _fry2;   // step 3.4: the crew at window 2
        private const float Apart = 0.68f;    // as wide as a head with a hat: the crew at the pass stands side by side, not inside each other
        /// <summary>Step 9.1: waiters are drawn no further along the aisle than here: behind it the crew stands.</summary>
        public const float WaiterStop = 2.3f;
        private const float FloorY = 0.09f;   // the kitchen's tiled floor

        public void Bind(GameRunner runner) { _runner = runner; }

        private int _styleVersion = -1;

        private Walker Make(string name, CharacterLook look, Vector3 offset, int lane = 1, string crew = StyleCrews.Cook)
        {
            Walker w = new Walker { Offset = offset, Lane = lane, Person = look, Crew = crew };
            w.Rig = CharacterRig.Create(name, transform, StyleLooks.Dress(look, crew));
            w.Rig.gameObject.SetActive(false);
            return w;
        }

        private void EnsureBuilt()
        {
            if (_lead != null) return;
            _lead = Make("Kitchen cook", CharacterLook.Cook(), new Vector3(0f, 0f, 0f));
            CharacterLook h = CharacterLook.Cook();
            h.Apron = CharacterLook.Hex(0xE9A07C); h.Skin = CharacterLook.Hex(0xF2C9A0); h.Hair = CharacterLook.Hex(0x7A4A2B);
            _helper = Make("Counter helper", h, new Vector3(0f, 0f, 0f), 1, StyleCrews.Counter);
            CharacterLook f = CharacterLook.Cook();
            f.Apron = CharacterLook.Hex(0xF0C24A); f.Skin = CharacterLook.Hex(0xA86F4C); f.Hair = CharacterLook.Hex(0x1E1A1A);
            _fry = Make("Fry person", f, new Vector3(Apart, 0f, 0f));
            _lead2 = Make("Kitchen cook 2", CharacterLook.Cook(), new Vector3(0f, 0f, 0f), 2);
            _helper2 = Make("Counter helper 2", h, new Vector3(0f, 0f, 0f), 2, StyleCrews.Counter);
            _styleVersion = -1;
            _fry2 = Make("Fry person 2", f, new Vector3(Apart, 0f, 0f), 2);
        }

        private void Update()
        {
            if (_runner == null || _runner.Sim == null) return;
            Simulation sim = _runner.Sim;
            if (_generation != _runner.Generation)
            {
                _generation = _runner.Generation;
                if (_lead != null) { Reset(_lead); Reset(_helper); Reset(_fry); Reset(_lead2); Reset(_helper2); Reset(_fry2); }
            }
            if (!sim.AtRestaurant)
            {
                if (_lead != null) { Show(_lead, false); Show(_helper, false); Show(_fry, false); Show(_lead2, false); Show(_helper2, false); Show(_fry2, false); }
                return;
            }
            EnsureBuilt();
            if (_styleVersion != StyleView.Version)   // step 4.7b: uniforms
            {
                _styleVersion = StyleView.Version;
                Wear(_lead); Wear(_helper); Wear(_fry); Wear(_lead2); Wear(_helper2); Wear(_fry2);
            }

            bool open = sim.Phase == DayPhase.Open;
            Lane(sim, open, sim.CurrentCrew(), sim.ServiceLine, _lead, _helper, _fry);
            ServiceLine l2 = sim.ServiceLine2;   // null without the second till
            Lane(sim, open && l2 != null, sim.Crew2(), l2, _lead2, _helper2, _fry2);
        }

        private static void Wear(Walker w) { w.Rig = StyleLooks.Redress(w.Rig, StyleLooks.Dress(w.Person, w.Crew)); }

        /// <summary>One window's crew: who is on shift, who goes to which machine while a guest (or a table's order) is being served.</summary>
        private void Lane(Simulation sim, bool on, Crew crew, ServiceLine line, Walker lead, Walker helper, Walker fry)
        {
            Show(lead, on && crew.Lead != null);
            Show(helper, on && crew.Helper != null);
            lead.Offset = new Vector3(crew.Helper != null ? -Apart : 0f, 0f, 0f);   // the helper has the window; the cook has it when alone
            Show(fry, on && crew.Fry != null);
            lead.Wanted = ""; helper.Wanted = ""; fry.Wanted = "";
            lead.AtPass = helper.AtPass = fry.AtPass = "Cook_Rest";
            // step 9.1: the till is the helper's job, else the cook's
            if (line != null && line.CurrentGuestId >= 0 && (line.Phase == ServicePhase.Order || line.Phase == ServicePhase.HandOff))
                (crew.Helper != null ? helper : lead).AtPass = line.Phase == ServicePhase.Order ? "Till_Take" : "Till_Hand";
            if (line != null && line.CurrentGuestId >= 0)
            {
                if (line.Phase == ServicePhase.Cook)
                {
                    if (line.CurrentNeedsGrill) lead.Wanted = FurnitureDef.MachineGrill;
                    string big = line.CurrentBigMachine;   // step 3.7
                    if (big != null && lead.Wanted == "") lead.Wanted = big;
                    if (line.CurrentNeedsFryer)
                    {
                        if (crew.Fry != null) fry.Wanted = FurnitureDef.MachineFryer;
                        else if (lead.Wanted == "") lead.Wanted = FurnitureDef.MachineFryer;
                    }
                }
                else if (line.Phase == ServicePhase.Drink)
                {
                    if (crew.Helper != null) helper.Wanted = FurnitureDef.MachineDrinks;
                    else lead.Wanted = FurnitureDef.MachineDrinks;
                }
            }
            Step(sim, lead);
            Step(sim, helper);
            Step(sim, fry);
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
            w.Rig.Freeze(_runner.Paused);
            float dt = _runner.Paused ? 0f : Time.deltaTime;
            float speed = 1f / (float)Balance.Kitchen.LooksSecondsPerTile;   // tiles per second
            List<Vec2> route = null;
            if (w.Role != "") { sim.KitchenRouteInto(w.Role, w.Route, w.Lane); route = w.Route; }
            float end = route != null && route.Count > 0 ? route.Count - 1 : 0f;
            // the machine may have been moved: keep the position on the new route
            if (w.S > end) w.S = end;

            float target;
            // step 9.1: a cook waits at the last machine, not in the narrow aisle at the window (that is the helper's place, and the waiters come there)
            bool stays = w.Wanted == "" && w.Role != "" && w.Role != FurnitureDef.MachineDrinks && w.AtPass == "Cook_Rest";
            if (stays || w.Wanted != "" && w.Role == w.Wanted) target = end;
            else target = 0f;   // not at the right machine: walk back to the pass first
            float before = w.S;
            w.S = Mathf.MoveTowards(w.S, target, speed * dt);
            bool moving = Mathf.Abs(w.S - before) > 1e-4f;
            if (w.S <= 0f && w.Wanted != "" && w.Role != w.Wanted)
            {
                w.Role = w.Wanted;   // at the pass: take the new route next frame
                sim.KitchenRouteInto(w.Role, w.Route, w.Lane);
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
            string clip = null, tool = null;
            if (moving && dir.sqrMagnitude > 1e-6f) yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            else if (w.Role != "" && route != null && Mathf.Abs(w.S - end) < 0.01f && w.Wanted == w.Role)
            {
                yaw = FacingMachine(sim, w.Role, yaw, w.Lane);
                clip = WorkAt(w.Role, out tool);
            }
            else if (stays) { yaw = FacingMachine(sim, w.Role, yaw, w.Lane); clip = "Waiter_Rest"; }   // hands behind the back: the machines stand close together
            else { yaw = 0f; clip = w.AtPass; }   // at the pass, looking at the counter and the guests (+z)
            w.Yaw = Mathf.LerpAngle(w.Yaw, yaw, Mathf.Clamp01(dt * 10f));
            w.Rig.transform.rotation = Quaternion.Euler(0f, w.Yaw, 0f);
            if (dt <= 0f && w.Rig.Current != "") return;   // paused: the pose and what is in the hand stay
            w.Rig.Tool(tool);
            if (clip == null) w.Rig.Walk(speed * 0.5f, "Walk_Narrow");   // 1 tile is 0.5 m
            else w.Rig.Play(clip, clip != "Till_Hand", 0.2f, CharacterRig.Rate(_runner.SpeedMultiplier));
        }

        /// <summary>Step 9.1: the move and the tool for work at a machine.</summary>
        private static string WorkAt(string role, out string tool)
        {
            tool = null;
            switch (role)
            {
                case FurnitureDef.MachineGrill:
                case FurnitureDef.MachinePlancha: tool = "Spatula"; return "Cook_Flip";
                case FurnitureDef.MachineFryer: tool = "Basket"; return "Cook_Fry";
                case FurnitureDef.MachineWok:
                case FurnitureDef.MachinePasta:
                case FurnitureDef.MachineNoodle:
                case FurnitureDef.MachineStockPot:
                case FurnitureDef.MachineRange: tool = "Ladle"; return "Cook_Stir";
                case FurnitureDef.MachineDrinks:
                case FurnitureDef.MachineTaps:
                case FurnitureDef.MachineBar: tool = "Jug"; return "Cook_Pour";
                default: tool = "Knife"; return "Cook_Prep";
            }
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
            else
            {
                Vec2 pass = w.Lane == 2 ? KitchenMap.Middle(KitchenMap.Pass2X, KitchenMap.Pass2Z) : KitchenMap.Middle(KitchenMap.PassX, KitchenMap.PassZ);
                p = new Vector3((float)pass.X, FloorY, (float)pass.Z);
            }
            float fade = Mathf.Clamp01(1f - w.S);   // the pass offset fades over the first tile
            return p + w.Offset * fade;
        }

        /// <summary>The way to face while working a machine: towards it (opposite to its front).</summary>
        private static float FacingMachine(Simulation sim, string role, float fallback, int lane)
        {
            PlacedItem m = sim.KitchenMachineAt(role, lane);
            if (m == null) return fallback;
            int fx, fz;
            KitchenMap.Front(m.Rot, out fx, out fz);
            return Mathf.Atan2(-fx, -fz) * Mathf.Rad2Deg;
        }
    }
}
