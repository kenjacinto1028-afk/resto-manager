using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    /// <summary>
    /// The small legend that goes with the kitchen heat map (step 3.3): "Fewer steps" -> a strip of colours -> "More steps". Shown only while the heat map
    /// is on at a restaurant, in the Shop and while playing.
    /// </summary>
    public sealed class HeatLegend
    {
        private readonly UiRoot _ui;
        private readonly VisualElement _box;

        public HeatLegend(UiRoot ui, VisualElement layer)
        {
            _ui = ui;
            _box = Ui.Col("heat-legend");
            Label title = Ui.BoldText("Where staff walked today", "t-small");
            _box.Add(title);
            VisualElement row = Ui.Row("heat-legend-row");
            Label few = Ui.Text("Fewer steps", "t-small", "t-soft");
            few.style.marginRight = 6;
            row.Add(few);
            for (int i = 0; i < 7; i++)
            {
                VisualElement sw = Ui.El("heat-swatch");
                sw.style.backgroundColor = HeatMapView.Ramp((i + 0.5f) / 7f);
                row.Add(sw);
            }
            Label many = Ui.Text("More steps", "t-small", "t-soft");
            many.style.marginLeft = 6;
            row.Add(many);
            _box.Add(row);
            Tooltip.Add(_box, "The colours show how often staff stepped on each square of the kitchen floor today. Blue is a little, yellow more, red the busiest. Press H to hide it.");
            layer.Add(_box);
            _box.style.display = DisplayStyle.None;
        }

        public void Tick()
        {
            Simulation sim = _ui.Sim;
            Ui.Show(_box, sim != null && sim.AtRestaurant && HeatMapView.On);
        }
    }
}
