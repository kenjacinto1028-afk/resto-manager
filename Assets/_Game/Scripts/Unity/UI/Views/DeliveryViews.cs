using System.Collections.Generic;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Menu window, Delivery tab (step 4.3): the app switch, its rating, today's counts and today's orders.
    public static partial class GameWindows
    {
        private static string SigDelivery() { return (Sim.DeliveryUnlocked ? "u" : "l") + "," + Sim.Phase + Sim.AppFeeShare; }   // step 5B.1: the app's cut

        private static string DeliveryStatusText(DeliveryStatus s)
        {
            switch (s)
            {
                case DeliveryStatus.Cooking: return "Cooking";
                case DeliveryStatus.Packed: return "Packed, waiting for courier";
                case DeliveryStatus.PickedUp: return "Picked up";
                default: return "Cancelled";
            }
        }

        private static void BuildDelivery(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            root.Add(Ui.SectionTitle(Balance.Delivery.AppName));
            VisualElement card = Ui.Card();
            if (!sim.DeliveryUnlocked)
            {
                card.SetEnabled(false);
                card.Add(Ui.BoldText("Delivery app", "t-big"));
                card.Add(Ui.Text(Simulation.DeliveryLockedText, "t-soft"));
                root.Add(card);
                return;
            }
            VisualElement sw = Ui.Segmented(c, new[] { "Off", "On" }, k => (k == 1) == sim.DeliveryOn, k => sim.SetDeliveryOn(k == 1));
            Tooltip.Add(sw, "Costs nothing to switch on. Off stops new orders; open ones are still finished.");
            card.Add(sw);
            Label rules = Ui.Text(Balance.Delivery.AppName + " keeps " + Ui.Pct(sim.AppFeeShare) + " of each order. Everything costs " + Ui.Pct(Balance.Delivery.AppPrice - 1.0) + " more on the app. Pack within " + Balance.Delivery.LateMinutes + " minutes to keep your rating.", "t-wrap");
            rules.style.marginTop = 6;
            card.Add(rules);
            Label thai = Ui.Text("Thai food on the menu: " + Ui.Pct(Balance.Cuisine.ThaiDeliveryRate - 1.0) + " more orders.", "t-wrap");   // menu pack 6
            c.Visible(thai, () => sim.ThaiOnTheApp);
            card.Add(thai);
            Label rating = Ui.BoldText("", "t-big");
            c.Text(rating, () => "App rating: " + sim.AppRatingText);
            card.Add(rating);
            Label warn = Ui.Text("Under " + Balance.Delivery.LowRating.ToString("0.0") + "\u2605: the app shows you to fewer people.", "t-wrap", "t-bad");
            c.Visible(warn, () => sim.AppRating < Balance.Delivery.LowRating - 1e-9);
            card.Add(warn);
            Label today = Ui.Text("", "t-wrap", "t-soft");
            c.Text(today, () => "Today: " + sim.Stats.DeliveryOrders + " delivered, " + Ui.Money(sim.Stats.DeliverySales) + " sales, " + Ui.Money(sim.Stats.DeliveryFees) + " fees, "
                + sim.Stats.DeliveryLate + " late, " + sim.OpenDeliveries + " open now.");
            card.Add(today);
            root.Add(card);

            root.Add(Ui.SectionTitle("Today's orders"));
            DataTable<DeliveryOrder> t = new DataTable<DeliveryOrder>("menu.delivery") { Empty = "No orders yet today." };
            t.Col(new Column<DeliveryOrder>("Time in", 70) { SortKey = o => o.InMinute, Text = o => GameClock.Format((int)o.InMinute) });
            t.Col(new Column<DeliveryOrder>("Order") { BoldText = true, SortKey = o => o.Text, Text = o => o.Text });
            t.Col(new Column<DeliveryOrder>("Packed in (min)", 120) { Right = true, DescFirst = true, SortKey = o => o.PackedIn, Text = o => o.PackedIn < 0 ? "-" : o.PackedIn.ToString("0"), Tip = "Game minutes from the order coming in to the bag being packed." });
            t.Col(new Column<DeliveryOrder>("Stars", 60) { Right = true, DescFirst = true, SortKey = o => o.Stars, Text = o => o.Stars <= 0 ? "-" : o.Stars.ToString("0.0"), Tip = "The review on the app." });
            t.Col(new Column<DeliveryOrder>("Status", 190) { SortKey = o => (int)o.Status, Text = o => DeliveryStatusText(o.Status) });
            root.Add(t.Build(c, () => sim.DeliveryOrdersToday));
        }
    }
}
