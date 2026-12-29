# Menu pack 2: Filipino food

Spec by Opus, 2026-12-22. The second pack of the "more food" track (plan `docs/specs/6.0-beyond-phase5-plan.md`, PR 28: "Italian+Mexican extras, then **Filipino**, then Chinese..."). The first new cuisine since step 3.7, built the same way (`3.7-italian-mexican.md`, `pack-1-italian-mexican-extras.md`). All prices and weights are starting guesses for playtesting.

## 0. Decisions (Opus readings of the plan)
- **A whole new cuisine:** `filipino` "Filipino", restaurant only, with one new machine (the **wok burner**, the plan's "deep wok burner") and one new supplier (the **Sari-sari grocer**). Plan limit: at most 1 machine and 1 supplier per pack.
- **Size:** 10 items (plan: 6-10): 9 dishes and 1 drink. Starter dishes come with the machine (like the pizza oven); signatures are recipes.
- **Silog and the early-morning crowd (decided by Kenneth, 2026-12-23):** "more early-morning guest, after that less guest look for it". Tapsilog brings extra guests from 06:00 to 10:00 and is wanted less the rest of the day (section 4).
- **Shared plates for groups:** a guest who comes with company (a table group of 2+) weighs Filipino x1.25 when picking a cuisine.
- **Christmas season:** in winter Filipino weighs x1.15. Bibingka and puto bumbong (the holiday desserts) are left for a later pack, as is ube cake (two desserts would be the 11th and 12th item).
- **Known as:** American + Filipino is a new good pair, **"Pinoy Diner"**. Filipino with Café, Italian or Mexican is "ok" (counts as Mixed, no clash). A Filipino Specialist works like any other specialist.
- **Fans:** the Lower-rent block now lists Filipino too (American, Mexican, Filipino). A guess: a price-sensitive, family neighbourhood.
- **Wok burner for Chinese later:** the Chinese pack's "wok station" can reuse this machine (decide then).
- **Food models:** placeholder boxes now; free models in Phase 6 (free-only art).

## 1. Dishes

| Id | Name | Kind | Price (Min-Max) | Machine | Uses | How you get it |
|---|---|---|---|---|---|---|
| `adobo` | Chicken adobo | main | $9 (3-22) | wok | chicken, jasmine rice | Wok burner |
| `pancit` | Pancit | main | $8 (2-20) | wok | pancit noodles, chicken | Wok burner |
| `lumpia` | Lumpia | side | $5 (1.5-12) | wok | lumpia wrappers, pork belly | Wok burner |
| `garlic_rice` | Garlic rice | side | $3 (1-8) | wok | jasmine rice | Wok burner |
| `lechon_kawali` | Lechon kawali | main | $12 (3-28) | wok | pork belly, jasmine rice | $200, grocer at **Regular** (family recipe) |
| `sisig` | Sisig | main | $10 (3-24) | wok | pork belly | $150 |
| `sinigang` | Sinigang | main | $9 (3-22) | wok | pork belly, tamarind soup base | $150 |
| `tapsilog` | Tapsilog | main | $8 (2-20) | wok | beef tapa, jasmine rice | $120 |
| `halo_halo` | Halo-halo | dessert | $5 (1.5-12) | none | halo-halo mix | $150 |
| `calamansi` | Calamansi juice | drink | $3 (0.5-8) | none | own stock (group F) | $40 |

All are `RestaurantOnly`, can be switched off, and count towards the 16-slot menu (the 3.7 "menu is full" rule applies: buying the wok burner with a full menu starts the extra dishes off).

## 2. Ingredients and products (Sari-sari grocer, Chapter 3, restaurant only)

| Ingredient | Group | Product | Portions | Price | Stars |
|---|---|---|---|---|---|
| `chicken` Chicken thighs | D | `sarisari_chicken` | 20 | $16 | 4 |
| | | `butcher_chicken` (Local butcher, restaurant only) | 15 | $18 | 5 |
| `pork_belly` Pork belly | D | `sarisari_pork_belly` | 20 | $22 | 4 |
| `jasmine_rice` Jasmine rice | H | `sarisari_rice` | 30 | $10 | 4 |
| `pancit_noodles` Pancit noodles | H | `sarisari_noodles` | 30 | $12 | 4 |
| `lumpia_wrappers` Lumpia wrappers | G | `sarisari_wrappers` | 30 | $12 | 4 |
| `tapa` Beef tapa | D | `sarisari_tapa` | 20 | $20 | 4 |
| `sinigang_base` Tamarind soup base | G | `sarisari_sinigang` | 30 | $9 | 4 |
| `halo_halo_mix` Halo-halo mix | E | `sarisari_halo_halo` | 12 | $14 | 4 |
| (calamansi juice's own stock) | F | `sarisari_calamansi` | 24 | $9 | 4 |

Food cost at the usual price (cheapest pack): adobo 13%, pancit 15%, lumpia 30%, garlic rice 11%, lechon kawali 12%, sisig 11%, sinigang 16%, tapsilog 17%, halo-halo 23%, calamansi 13% (inside the 10-40% band CoreCheck guards). Pork belly is the shared ingredient (4 dishes), rice the other (4).

## 3. The wok burner
Role `wok`, item `m_wok`, $700, 2 x 2 cells, big machine (one, restaurant only, sold back at 50%), needs the Sari-sari grocer open. Shop card: "Chicken adobo, Pancit, Lumpia and Garlic rice. Lechon kawali, Sisig, Sinigang and Tapsilog with their recipes." Placeholder: dark steel body, one big wok and a rice cooker.

## 4. Ordering
- Filipino joins the cuisine die **last** (American, Italian, Mexican, Filipino). With no Filipino main to sell its weight is 0 and no die changes, so old games play the same.
- Weight = Appeal 0.85 x Crave[band] x fans 1.3 x price factor, then x1.25 for a guest with company, x1.15 in winter.
- Crave (Breakfast, Lunch, Afternoon, Dinner, Late): 0.5, 1.1, 0.8, 1.2, 0.9.
- **Silog:** from 06 to 10, with tapsilog on the menu and in stock, passersby x1.25. Tapsilog's weight among the Filipino mains is x4 from 06 to 10 and x0.4 after. The Filipino weight is multiplied by the average of its available mains' silog weights, so Filipino is picked more in the early morning and a little less later.
- Sides (lumpia, garlic rice) and dessert (halo-halo) use the pack-1 rule (one "wants it" die, a second die to pick when there are two).
- **Drink:** a Filipino order first rolls 35% for calamansi juice (when on sale and in stock), like horchata for a Mexican order; calamansi also joins any order's drink pick at 8%, after horchata. The horchata code now takes the order's cuisine instead of a yes/no "Mexican" flag.

## 5. Cooking
Cook factors (x the lead's grill time, + the walk to the wok burner): adobo 1.4, pancit 1.2, lumpia 0.8, garlic rice 0.5, lechon kawali 1.8, sisig 1.1, sinigang 1.5, tapsilog 1.0. Halo-halo is 0.35 s of plating.

## 6. Screens
Nothing new to build: the Menu window's cuisine chips, shares bars and Known-as card, the Recipes window, the Shop Kitchen tab, Stock, Restock, Standing orders, City card and the report all read the tables, so Filipino appears in each. The end-of-day line adds "Filipino: 12 sold."

## 7. Save
Nothing new: the machine is furniture, recipes are upgrades, ingredients are stock, labels are saved by id. Old saves load unchanged.

## 8. Left for later
Ube cake, bibingka and puto bumbong (Christmas desserts), family-party bookings for big groups (needs events), food models (Phase 6).

## 9. Checks (CoreCheck `Pack2Checks.cs`)
Catalogue (10 items, starters vs recipes, supplier, wok, prices, cook factors, fans); stand refusal; nothing on sale before the wok burner; the burner puts the 4 starters on; family recipe gate text; all recipes; no-machine items; switch off; Filipino-only orders reach every main, side and dessert, take every ingredient and bill correctly; calamansi share; out of pork belly; group and winter weights; cook times; Pinoy Diner, Filipino Specialist, Food Court with five cuisines, Italian + Filipino is not a clash. The 3.7 catalogue check now counts 31 dishes and 24 ingredients; the supplier check counts 12 suppliers.
