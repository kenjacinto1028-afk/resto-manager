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

        private static string DeliveryKind(DeliveryStatus s)
        {
            return s == DeliveryStatus.Cooking ? "warm" : s == DeliveryStatus.Packed ? "cool" : s == DeliveryStatus.PickedUp ? "good" : "bad";
        }

        private static void BuildDelivery(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            if (!sim.DeliveryUnlocked) { root.Add(LockedCard(Balance.Delivery.AppName, Simulation.DeliveryLockedText)); return; }
            VisualElement card = Ui.Card();
            VisualElement sw = Ui.Switch(c, "Take orders", () => sim.DeliveryOn, () => sim.SetDeliveryOn(!sim.DeliveryOn));
            Tooltip.Add(sw, "Costs nothing to switch on. Off stops new orders; open ones are still finished.");
            card.Add(CardHead(Balance.Delivery.AppName, sw));
            card.Add(Ui.Text(Balance.Delivery.AppName + " keeps " + Ui.Pct(sim.AppFeeShare) + " of each order. Everything costs " + Ui.Pct(Balance.Delivery.AppPrice - 1.0) + " more on the app. Pack within " + Balance.Delivery.LateMinutes + " minutes to keep your rating.", "t-wrap"));
            Label thai = Ui.Text("Thai food on the menu: " + Ui.Pct(Balance.Cuisine.ThaiDeliveryRate - 1.0) + " more orders.", "t-wrap", "t-good");   // menu pack 6
            c.Visible(thai, () => sim.ThaiOnTheApp);
            card.Add(thai);
            card.Add(FoodStats(Ui.Big3(c,
                ("App rating", () => sim.AppRatingText),
                ("Delivered today", () => sim.Stats.DeliveryOrders.ToString()),
                ("Sales today", () => Ui.Money(sim.Stats.DeliverySales)))));
            card.Add(FoodStats(Ui.Big3(c,
                ("Fees today", () => Ui.Money(sim.Stats.DeliveryFees)),
                ("Late today", () => sim.Stats.DeliveryLate.ToString()),
                ("Open now", () => sim.OpenDeliveries.ToString()))));
            VisualElement warn = Ui.Tip("Under " + Balance.Delivery.LowRating.ToString("0.0") + " stars: the app shows you to fewer people.");
            c.Visible(warn, () => sim.AppRating < Balance.Delivery.LowRating - 1e-9);
            card.Add(warn);
            root.Add(card);

            root.Add(Ui.SectionTitle("Today's orders"));
            DataTable<DeliveryOrder> t = new DataTable<DeliveryOrder>("menu.delivery") { Empty = "No orders yet today. They come in while you are open and the switch is on." };
            t.Col(new Column<DeliveryOrder>("Time in", 76) { SortKey = o => o.InMinute, Text = o => GameClock.Format((int)o.InMinute) });
            t.Col(new Column<DeliveryOrder>("Order") { BoldText = true, SortKey = o => o.Text, Text = o => o.Text });
            t.Col(new Column<DeliveryOrder>("Packed in", 100) { Right = true, DescFirst = true, SortKey = o => o.PackedIn, Text = o => o.PackedIn < 0 ? "-" : o.PackedIn.ToString("0") + " min", Tip = "Game minutes from the order coming in to the bag being packed." });
            t.Col(new Column<DeliveryOrder>("Stars", 66) { Right = true, DescFirst = true, SortKey = o => o.Stars, Text = o => o.Stars <= 0 ? "-" : o.Stars.ToString("0.0"), Tip = "The review on the app." });
            t.Col(new Column<DeliveryOrder>("Status", 210) { SortKey = o => (int)o.Status, Cell = (cx, o) => LivePill(cx, () => DeliveryStatusText(o.Status), () => DeliveryKind(o.Status)) });
            root.Add(t.Build(c, () => sim.DeliveryOrdersToday));
        }
    }
}
