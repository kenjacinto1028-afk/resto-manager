# Menu pack 6: Thai food

Spec by Opus, 2026-12-22. The sixth pack of the "more food" track (plan `docs/specs/6.0-beyond-phase5-plan.md`, PR 28: "...Korean, Indian, **Thai**, Vietnamese, Middle Eastern"). Built the same way as `pack-5-indian.md`. All prices and weights are starting guesses for playtesting; the wider money balance is step 4.9.

## 0. Decisions (Opus readings of the plan)
- **A whole new cuisine:** `thai` "Thai", restaurant only. **No new machine and no new supplier:** the plan shares the **wok burner** (packs 2 and 3) and the **Asian grocer** (pack 3).
- **Every item is a recipe**, as with the Chinese wok dishes, so buying a wok burner still puts exactly the same things on the menu as before.
- **Size:** 8 items, exactly the plan's list.
- **Spice levels (the twist):** each spicy dish is set to **Mild, Medium or Hot**. See §4.
- **Great for delivery (the other twist):** see §5.
- **Summer:** Thai is wanted x1.15 in summer (cold tea weather).
- **Known as:** Chinese + Thai is a new good pair, **"Wok House"** (same burner, same grocer). Thai with any other cuisine is "ok", no clash.
- **Fans:** Station square (people taking food home). A guess.
- **None is vegetarian:** Thai dishes usually have fish sauce or shrimp paste.
- **Food models:** Phase 6.

## 1. Dishes

| Id | Name | Kind | Price (Min-Max) | Machine | Uses | Spicy | How you get it |
|---|---|---|---|---|---|---|---|
| `pad_thai` | Pad thai | main | $9 (3-22) | wok | rice noodles, shrimp | yes | $80 |
| `green_curry` | Green curry | main | $10 (3-26) | wok | Thai curry paste, coconut milk, chicken, jasmine rice | yes | $120 |
| `tom_yum` | Tom yum | main | $9 (3-22) | wok | shrimp, Thai herbs | yes | $120 |
| `massaman` | Massaman curry | main | $12 (3-28) | wok | Thai curry paste, coconut milk, stewing beef, jasmine rice | yes | $200, Asian grocer at **Regular** (family recipe) |
| `satay` | Satay | side | $5 (1.5-12) | wok | chicken, peanut sauce | | $60 |
| `som_tam` | Som tam | side | $5 (1.5-12) | none | green papaya, Thai herbs | yes | $60 |
| `mango_sticky_rice` | Mango sticky rice | dessert | $5 (1.5-12) | none | mango, coconut milk | | $80 |
| `thai_iced_tea` | Thai iced tea | drink | $4 (1-10) | none | own stock (group H) | | $50 |

All are `RestaurantOnly`, can be switched off, and count towards the 16 slots. Every recipe has `NeedsSupplier` Asian grocer. New `MenuItemDef.Spicy` flag.
Cook factors (x the lead's grill time, + the walk): pad thai 1.2, green curry 1.4, tom yum 1.2, massaman 1.7, satay 0.8. Som tam and mango sticky rice are 0.35 s of plating.

## 2. Ingredients and products (Asian grocer, all quality 4)

| Ingredient | Group | Product | Portions | Price |
|---|---|---|---|---|
| `rice_noodles` Rice noodles | H | `asian_rice_noodles` | 30 | $10 |
| `shrimp` Shrimp | G | `asian_shrimp` Frozen shrimp | 20 | $24 |
| `thai_curry_paste` Thai curry paste | H | `asian_curry_paste` | 40 | $12 |
| `coconut_milk` Coconut milk | H | `asian_coconut_milk` | 24 | $14 |
| `stewing_beef` Stewing beef | D | `asian_beef` | 20 | $34 |
| `peanut_sauce` Peanut sauce | H | `asian_peanut_sauce` | 30 | $10 |
| `thai_herbs` Thai herbs | F | `asian_thai_herbs` Lemongrass, lime and chili | 20 | $10 |
| `green_papaya` Green papaya | F | `asian_papaya` | 20 | $12 |
| `mango` Mango | F | `asian_mango` | 20 | $16 |
| (Thai iced tea's own stock) | H | `asian_thai_tea` Thai tea mix | 20 | $12 |

Chicken and jasmine rice already come from the Asian grocer. Every item's food cost is inside the 10-40% band. The grocer's "delivers" and blurb texts mention Thai too.

## 3. Ordering
- Thai joins the cuisine die **last** (after Pub). With no Thai main to sell its weight is 0, so older games roll the same dice.
- Weight = Appeal 0.9 x Crave x fans 1.3 x price factor, x1.15 in summer, x1.1 with a spice range (§4), x1.5 for a delivery order (§5). Crave (Breakfast, Lunch, Afternoon, Dinner, Late): 0.2, 1.2, 0.7, 1.3, 1.1.
- **Drink:** a Thai order's drink is Thai iced tea 45% of the time. After a miss, and for any other order, it joins the drink pick at 5%, after iced green tea and before alcohol. Dice only when it is on sale (and in stock for the 45%).

## 4. Spice levels
- `Simulation.SpiceOf(itemId)` = `SpiceLevel` Mild / Medium / Hot; `SetSpice(itemId, level)` is free, any time, only for `Spicy` items you own. Medium is the default.

| Level | What it does |
|---|---|
| Mild | Nobody finds it too hot, but it is picked a little less: its weight among the mains (or sides) x0.9 |
| Medium | Nothing special |
| Hot | The guest wants a drink more often (+0.15, still under `DrinkCap`). 1 in 5 guests find it **too hot**: rating -0.5. The others love it: rating +0.1 |

- One die per order that holds at least one Hot dish (after the drink is known), none otherwise. **Thai iced tea saves them:** with that drink in the order nobody finds it too hot (the die is still rolled, so the sequence does not depend on the drink).
- An app order that is too hot loses 0.5 star in its review; there is no bonus for loving it.
- A guest who finds it too hot says "Whew, too hot!" when they get their food.
- **Spice range:** with at least one Mild and one Hot Thai **main** on the menu and in stock, Thai is wanted x1.1 ("something for everyone").
- `Balance.Spice` holds these numbers. Day report line, only when Hot food was sold: "Hot dishes: 24 guests, 4 found it too hot."

## 5. Delivery
- While at least one Thai main is on the menu and in stock, the app rate is x**1.15** (part of `DeliveryRate()`).
- A delivery order weighs Thai x1.5 in the cuisine pick.

## 6. Screens
- **Menu > Prices:** a **"Spice levels"** card right under the price table, shown only when you own a spicy dish: one row per owned spicy dish with its name and three buttons (Mild, Medium, Hot), the chosen one highlighted, each with a tooltip in plain words. Under them one line: "One mild and one hot main: Thai is wanted 10% more" when the range is on, else "Tip: offer one mild and one hot main, so there is something for everyone." The Item column's small line adds "mild" or "hot".
- **Menu > Delivery:** the line or tooltip that explains the order rate mentions "Thai food on the menu: 15% more orders" while it applies.
- The rest (Recipes, Stock, Restock, Standing orders, City card, report, Known as) reads the tables. Check that nothing overflows with eleven cuisines (the filter chips must wrap).

## 7. Save
Optional `spice` block: item id to level, only for levels that are not Medium; left out when empty. Unknown items, non-spicy items and unknown levels are dropped on load.

## 8. Left for later
Songkran (Thai New Year) as a holiday, spice levels for the other cuisines, food models (Phase 6).

## 9. Checks (CoreCheck `Pack6Checks.cs`)
Catalogue, stand refusal, wok alone puts no Thai on the menu, recipe gates (supplier level), everything on sale, orders take every ingredient and bill correctly, drink and fallback, cook times, spice default / set / refused / weights / drink bonus / too-hot share / iced tea saves / rating / app star / range bonus on and off, no extra dice without Hot, delivery rate and weight, summer, labels, save and load with bad values.
