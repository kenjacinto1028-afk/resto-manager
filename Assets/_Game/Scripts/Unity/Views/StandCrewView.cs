using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// The hired people at the stand (step 6.18): the counter helper at the window and the fryer person at the fryer, while they are on shift.
    /// <see cref="StandView"/> draws the lead (who waits by the grill when there is a helper); at a restaurant <see cref="KitchenStaffView"/>
    /// draws everybody. Only made when the real scene is loaded. It only reads the game.
    /// </summary>
    public sealed class StandCrewView : MonoBehaviour
    {
        // the helper stands at the window, facing the street; the fryer person just in front of the fryer (which is at 1.6, 0.35)
        private static readonly Vector3 FrySpot = new Vector3(1.6f, 0f, 1.15f);

        private sealed class Person
        {
            public CharacterRig Rig;
            public string Id = "";
            public int Style = -1;
        }

        private GameRunner _runner;
        private readonly Person _helper = new Person(), _fry = new Person();

        public void Bind(GameRunner runner) { _runner = runner; }

        private void Update()
        {
            if (_runner == null || _runner.Sim == null) return;
            Simulation sim = _runner.Sim;
            Employee helper = null, fry = null;
            if (!sim.AtRestaurant && sim.Phase == DayPhase.Open && !sim.Clock.FastForward)
            {
                Crew crew = sim.CurrentCrew();
                helper = crew.Helper;
                fry = crew.Fry;
            }
            Vector3 window = new Vector3((float)Layout.StandWindow.X, 0f, (float)Layout.StandWindow.Z);
            ServiceLine line = sim.ServiceLine;
            Show(_helper, helper, "Stand helper", StyleCrews.Counter, window, 0f, line.Phase == ServicePhase.Drink ? "Cook_Pour" : line.Phase == ServicePhase.Order ? "Till_Take" : line.Phase == ServicePhase.HandOff ? "Till_Hand" : "Cook_Rest", line.Phase == ServicePhase.Drink ? "Jug" : null);
            Show(_fry, fry, "Stand fryer", StyleCrews.Cook, FrySpot, 180f, line.Phase == ServicePhase.Cook && line.CurrentNeedsFryer ? "Cook_Fry" : "Cook_Rest", line.Phase == ServicePhase.Cook && line.CurrentNeedsFryer ? "Basket" : null);
        }

        private void Show(Person p, Employee e, string name, string crew, Vector3 spot, float yaw, string move, string tool)
        {
            if (e == null)
            {
                if (p.Rig != null && p.Rig.gameObject.activeSelf) p.Rig.gameObject.SetActive(false);
                return;
            }
            if (p.Rig == null) p.Rig = CharacterRig.Create(name, transform, StyleLooks.Dress(CharacterLook.ForStaff(e), crew));
            else if (p.Id != e.Id || p.Style != StyleView.Version) p.Rig = StyleLooks.Redress(p.Rig, StyleLooks.Dress(CharacterLook.ForStaff(e), crew));
            p.Id = e.Id;
            p.Style = StyleView.Version;
            if (!p.Rig.gameObject.activeSelf) p.Rig.gameObject.SetActive(true);
            p.Rig.transform.position = spot;
            p.Rig.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            p.Rig.Freeze(_runner.Paused);
            if (_runner.Paused && p.Rig.Current != "") return;   // step 9.1: the pose and what is in the hand stay
            p.Rig.Tool(tool);
            p.Rig.Play(move, move != "Till_Hand", 0.2f, CharacterRig.Rate(_runner.SpeedMultiplier));
        }
    }
}
