# Architecture (Phase 0 plan)

Written by Opus, 2026-12-07. This is the "hard to change later" part: how the code is split and how saves are stored. Builders (Sonnet) follow it; reviewers (Haiku) check against it.

Sources of truth for game rules: `RULES.md` (settled numbers), `UNITY-PLAN.md`, and the browser demo `cafe-demo/src/index.html`. When this repo and RULES.md disagree, RULES.md wins until Kenneth changes it.

---

## 1. The big idea in plain words

The game is split into two layers:

1. **The brain (`Cafe.Core`)**: plain C# with no Unity code at all. It knows the clock, cash, stock, guests, staff, ratings, loans and saves. It runs the whole day as numbers. Because it doesn't need Unity, we can test it on any computer and run "bot" simulations of 20+ days in a second to check balance (the same trick the browser demo used).
2. **The looks (`Cafe.Unity`)**: Unity scripts that *read* the brain each frame and draw it: placeholder boxes and capsules now, real art later. Clicks and buttons call the brain. Swapping art never touches the rules.

```
Player clicks ──► Cafe.Unity (views, UI, camera) ──calls──► Cafe.Core (Simulation)
                         ▲                                        │
                         └──────────── reads state ───────────────┘
```

## 2. Folder layout

```
resto-manager/                     ← the Unity project folder (open this in Unity Hub)
  Assets/_Game/
    Scripts/Core/                  ← Cafe.Core.asmdef (noEngineReferences = true)
      Rules/Balance.cs             ← EVERY number from RULES.md, grouped by section, with a comment "RULES §n"
      Rules/Catalog.cs             ← menu items, products/suppliers, upgrades, loans, events (data tables, string ids)
      Sim/GameState.cs             ← the one root object that holds everything a save needs
      Sim/Simulation.cs            ← Tick(simSeconds), the day loop, midnight, StartNextDay
      Sim/Simulation.Clean.cs      ← cleanliness score, spills and messes, idle cleaning, closing clean-up (step 1.3)
      Sim/Simulation.Scrapbook.cs  ← story unlocks, clippings from the night's paper, photo records (step 1.4)
      Sim/Simulation.Seated.cs     ← what seated guests do for show: chat, photo, pigeon, cards, fries, umbrella (step 1.5, looks only, own dice `_seatFx`)
      Scrapbook/Scrapbook.cs       ← the five stories + keepsakes (StoryCatalog), Clipping, PhotoRecord, ScrapbookState (step 1.4)
      Sim/Rng.cs                   ← seeded random (state saved, so loads replay the same)
      Sim/GameEvents.cs            ← simple C# events the view listens to (GuestSpawned, Served, DayEnded…)
      Time/GameClock.cs            ← game minutes, speed, open/close, fast-forward
      Economy/Wallet.cs, Ledger.cs, Bank.cs, RescueState.cs   (RescueState: family loan, offered flag, total earned: step 1.6)
      Sim/Simulation.Rescue.cs     ← Money trouble after the first red night: sell back, emergency / family loan, game-over stats (step 1.6)
      Stock/Inventory.cs           ← running average quality + cost per portion
      Menu/Pricing.cs              ← prices, fair price, price label, price factors
      Guests/Demand.cs             ← place curve × known bands × cravings × stop chance
      Guests/Guest.cs, GuestAI.cs  ← state machine: Walk → Queue → Order → Wait → Eat (seat/stand/to-go) → Leave
      Guests/Rating.cs             ← RULES §9
      Service/ServiceLine.cs       ← order / cook / drink / hand-off timers (RULES §7)
      Staff/Employee.cs            ← Employee, Crew, station ids
      Staff/Roster.cs              ← team, applicants, hiring, team limit, auto-fill, tired/night speeds (Phase 0.2)
      Staff/Schedule.cs            ← the 24-hour grid per station
      Staff/StaffCatalog.cs        ← quirks, personalities, names, job ads
      Kitchen/Warmer.cs            ← warmer trays + settings per item, the day-old specials board (Phase 0.2b)
      World/Layout.cs              ← logical positions: sidewalk, queue spots, seats, stand (metres)
      Save/SaveFile.cs, SaveService.cs, ISaveStore.cs, Migrations.cs
    Scripts/Unity/                 ← Cafe.Unity.asmdef (references Cafe.Core)
      Bootstrap.cs                 ← builds the whole scene in code if it's empty (so Play works from a blank scene)
      GameRunner.cs                ← owns Simulation, real time → sim time, speed keys
      Views/PlaceholderFactory.cs  ← boxes/capsules/colours; one place to swap in real models later
      Views/StandView.cs, GuestView.cs, StreetView.cs
      Views/ViewToggles.cs         ← the roof (X) and wall (V) switches, kept in PlayerPrefs; the views poll it (step 4.7c)
      Camera/IsoCameraRig.cs       ← fixed isometric angle, zoom, pan, rotate 90°; free camera in photo mode (step 1.4)
      Photo/PhotoMode.cs           ← photo mode: pause, free camera, filters, screen capture, PNG files (step 1.4)
      Photo/PhotoFilters.cs        ← filter pixel code, PhotoStore (Photos folder, thumbnails, delete)
      Views/KeepsakeView.cs        ← the five keepsake props at the stand (step 1.4)
      UI/UiRoot.cs                 ← the window UI (UI Toolkit, built in code; step 0.4b), see §8
      UI/Kit/                      ← UI building blocks: Ui, UiCtx (live bindings), DataTable, Tooltip, Windows
      UI/Views/                    ← one file per window subject (GameWindows lists every window and tab)
      UI/InputFeeder.cs            ← keys, wheel and world clicks (IMGUI events, any input backend)
      UI/DebugHud.cs               ← the OLD IMGUI panel, kept off as a safety net (F12 / auto if the new UI fails)
      Save/FileSaveStore.cs        ← writes JSON to Application.persistentDataPath/saves
    Scenes/                        ← Main.unity is created later in the Editor; not required for Phase 0.1
  Packages/manifest.json
  tools/CoreCheck/                 ← a small .NET console app that compiles Cafe.Core outside Unity and runs checks + a bot sim
  tools/UnityTypeCheck/            ← type-checks Core + Unity scripts against Unity's real reference libraries (NuGet UnityEngine.Modules 2021.3; dotnet build)
  docs/
  PROGRESS.md
```

Why a separate `tools/CoreCheck`: Unity ignores anything outside `Assets/` and `Packages/`, so this lets us test the brain without opening Unity.

## 3. Rules for the code (builders follow these)

1. **Core never says `using UnityEngine`.** Math uses `System.Math` (double). Positions use a small `Vec2` struct (x, z on the ground).
2. **All tunable numbers live in `Balance.cs`** (constants or static readonly), each with a `// RULES §n` comment. No magic numbers elsewhere. Haiku checks this file against RULES.md line by line.
3. **Ids are strings, never enum positions**, for anything that is saved: `"hotdog"`, `"soda"`, `"bulk_hotdog"`, `"street_sign"`, `"loan_small"`. Adding a new item later never breaks old saves.
4. **Time unit:** the sim runs in *sim-seconds* (= real seconds at 1x). `1 sim-second = 1.6 game minutes` (RULES §1). Durations written in RULES as "seconds" (patience, cook time, eat time) are sim-seconds. Ticks are capped at 0.1 sim-seconds; fast speeds run several ticks per frame.
5. **Money is `double` dollars**, rounded to cents only when shown.
6. **One seeded `Rng` owned by `GameState`.** No `System.Random` or `UnityEngine.Random` anywhere else. This makes bot sims and bug reports repeatable.
7. **Core talks to Unity only through `GameEvents`** (plain C# events) and by Unity reading public state. Core never holds references to Unity objects.
8. **Each system has a `Save(SaveState)` / `Load(SaveState)` pair**, mirroring the demo's `saveHooks`, so a new system adds itself without editing the save code.
9. **Second restaurant (step 5.1):** `GameState` is always the place you are in. Every other restaurant is a `Site` in `GameState.Sites` that holds saved data only (never live objects) and is estimated once at midnight with its own dice (seed + day + place), never the main `Rng`. People there carry `siteId`. The optional `sites` save block is left out while there is none.
10. **Temps (step 5.2):** a one-day temp is an `Employee` with `IsTemp` in `Roster.People`, from `TempMorning` until `TempMidnight` (paid and removed before the staff growth). Any new loop over the team must decide whether it wants temps; bookings for tomorrow are two counts in the optional `agency` save block.
11. **Chef's kitchen (step 5.3):** Chef food is `TableOnly`: a guest may order it only with a `Group` (a waiter's table). `FoodLeft()` still means counter food; for a table also ask `ChefMainLeft()`. The weekly special is five catalog items of which `OwnsItem` allows the picked one. The special and the 7-day history for Bistro and Fine dining are `MenuMix.Chef`, saved inside the optional `menuMix` block, so they belong to one restaurant. Where guests judge a price, use `GuestPrice` / `FeltRatio` (Fine dining guests accept more), never for the bill.
12. **Own building (step 5.4a):** a lot is a site like a rented restaurant, with the same area id. What makes it owned is `LotPaid > 0` and `FurnitureState.Plan` (a `FloorPlan`; null = rented shell), saved in the optional `lot` block. Both walk grids always have the size of the largest lot and cells without floor are blocked, so never assume a cell index: go through `KitchenMap` / `DiningMap`, and pass the plan. Use `BuildArea.For(furniture)`, not `ById`, for the place you are in. A plan is never changed in place, always replaced by a copy. Money for land and floors goes to `Ledger.Property`, which `ProfitToday` leaves out. **Inside walls (5.4b)** are edges between dining cells on the plan (`FloorPlan.Walls.cs`: `Down`, `Across`), not blocked cells. For any path in the dining room use `DiningLayout.Search`, not `GridSearch.Bfs` on the blocked cells alone. Rooms are worked out from the walls (`FloorPlan.Rooms`), only their names and styles are saved.
13. **Franchises (step 5.5):** a franchise is numbers only, in `GameState.Franchise` (optional `franchise` save block), and never a `Site`: it has no staff, stock or place id. `FranchiseMidnight` runs right after `CityMidnight` with its own dice (seed + day + spot). A bad patch is not written into any rating history: `GameState.Reputation` and `SiteRow.Rating` add `Franchise.DeltaOn(day)`. The $5,000 a new owner pays is `Ledger.Property` (not profit), the nightly 6% is `Ledger.FranchiseFees` (profit). Code that works out one place's own profit must take the fees off.

## 4. Save format (decided once)

- **When:** like the demo (RULES §20): a save is the state at the *start of the current day*. Autosave each morning + 3 manual slots. Loading restarts that morning. This keeps the save small and avoids saving half-walked guests.
- **Where:** `Application.persistentDataPath/saves/` → `autosave.json`, `slot1.json`, `slot2.json`, `slot3.json`.
- **How it's written:** to `name.json.tmp` first, then the old file is kept as `name.json.bak` and the tmp is renamed. A crash mid-save never destroys a save.
- **Continue later (mid-day):** `ResumeCodec` copies every field of the running `Simulation` into `resume.json` (one per mode); static rule data is stored by name and delegates are skipped. It loads only into the same field layout, else that day's morning is used. New state is included by itself; a new delegate field must be rebuilt lazily.
- **Library:** Newtonsoft JSON (`com.unity.nuget.newtonsoft-json`), because Unity's built-in JsonUtility can't do dictionaries.
- **Shape:**

```json
{
  "format": "isocafe-save",
  "version": 1,
  "gameVersion": "0.1.0",
  "savedAtUtc": "2026-12-07T10:00:00Z",
  "summary": { "day": 4, "cash": 312.5, "chapter": 1, "label": "Day 4 · $312" },
  "state": {
    "day": 4, "openMin": 540, "closeWantMin": 1020,
    "cash": 312.5, "rngState": 123456789,
    "prices": { "hotdog": 4.0, "soda": 2.0 },
    "stock":  { "hotdog": { "qty": 22, "avgQuality": 3.4, "avgCost": 1.41 } },
    "owned":  [ "street_sign", "lemonade" ],
    "known":  { "late": 0.2, "night": 0.2, "morn": 0.2 },
    "repHistory": [ 3.8, 4.1, 4.0 ],
    "todayEvent": "street_fair", "nextEvent": "quiet",
    "pendingOrder": { "bulk_hotdog": 1 },
    "bank": { "loanId": null, "principalLeft": 0, "nightsLeft": 0, "redNights": 0 },
    "lifetime": { "served": 120, "bestDay": 41 }
  }
}
```

- `summary` lets the Load screen list slots without reading the whole state.
- **Versioning:** every change that renames or removes a field bumps `version` and adds one migration step `vN → vN+1` (works on the raw JSON object). New *optional* fields don't need a bump: missing fields get their new-game default when loading. Old saves always load.
- Staff (0.2) adds optional blocks `staff`, `applicants`, `pendingAd`, `nextStaffNumber`, `schedule` (station id → 24 person ids). No version bump: a save without `schedule` gets the relative on the grill 09-17. `openMin` is the *planned* opening time.
- Warmer + specials (0.2b) add optional blocks `prep` (item id → prepAhead, target, refill) and `specials` (on, dog, fries, costs, prices). No version bump. The food in the warmer is never saved: it is emptied at closing (hot dogs/fries become tomorrow's specials), so a morning save does not need it.
- Regulars (0.3) add the optional block `regulars` (greetings, usualReady, people: id, hearts, met, visits, what they last saw). No version bump; old saves load with nobody met. Who comes today is not saved: it is rolled each morning from the seed and the day number, so a loaded morning plays the same.
- The rival (0.3) adds the optional block `rival` (announced, open, price, rating, signature dish, mood, record, last day for the paper). No version bump. Today's dice (signature-dish day, "stops by") are rolled each morning from the seed and day, like the regulars. Manager moments (`Simulation.PendingMoment` / `ChooseMoment`) are not saved: a save is always a morning.
- Goals and achievements (0.3) add the optional block `progress` (ticked goal ids, achievements with the day earned, best profit, midnight streak, best crew hours, 4.5-star day). Finished chapters stay in the top-level `chaptersCompleted` (the bank and the venue read it). Old saves load with nothing ticked.
- Cleanliness (1.3) adds the optional block `clean` (score 0-100, messes 0-4 as a count, spotlessStreak). No version bump; it is left out while everything is at the defaults (90, none, 0). Which seat a mess is on is not saved: loaded messes go on the first seats. The rules live in `Sim/Simulation.Clean.cs`; `CleanView` draws puddles, scraps and the litter bin.
- Scrapbook (1.4) adds the optional block `scrapbook` (`stories`: regular id to highest hearts ever 0-5, `clips`: day/section/headline/text, latest 200, `photos`: file/day/minute/filter/pinnedTo, up to 500). No version bump; it is left out while empty. A save without it gives each met regular storyLevel = hearts. The pictures are PNG files in `<persistentDataPath>/Photos`; the save only holds the records. Rules in `Sim/Simulation.Scrapbook.cs`; `PhotoMode` and the Scrapbook window (`UI/Views/ScrapbookViews.cs`) are Unity-only.
- Later systems (tutorial, weather…) each add their own block under `state`.

## 5. Phase 0 split (each ends with something Kenneth can press Play on)

| Step | What | Model |
|---|---|---|
| **0.1 Core loop** (this PR) | Project skeleton; Balance + Catalog; clock with open/close/fast-forward/midnight; stock, suppliers, overnight restock, rush delivery; prices + price label; demand (place, known bands, cravings, stop chance); guests (walk, queue of 4, patience, order, eat at seat/stand/to-go, leave); service with your relative alone; ratings + reputation; newspaper events; upgrades/recipes (sign, table, lemonade, burger, fryer); bank loans + bankruptcy/game over; saves (autosave + 3 slots); placeholder scene, iso camera, debug panel; CoreCheck tests + 20-day bot | Opus plan → Sonnet build → Haiku review |
| 0.2 Staff (done) | Hiring, applicants, quirks, schedule grid, auto-fill, wages, tired/night rules. Warmer + specials moved to 0.2b | Sonnet |
| 0.2b Warmer + specials (done) | Prep ahead, refill modes, freshness, Tidy, day-old chili dog / loaded fries, chalkboard | Sonnet |
| 0.3a-d Story (done) | Regulars + hearts, rival Marco + first manager moment, day 1 critic, goals/chapters, achievements, full newspaper | Sonnet |
| 0.3e Rest of cozy | Rain showers + lingering, the other manager moments, sing-along, tutorial | Sonnet (Opus for any rule gaps) |
| 0.4 Look and sound | Premium window UI (UI Toolkit: top bar, bottom toolbar, tabbed windows, back/forward, sortable tables, tooltips), basic sound + music, swap placeholders for the chosen art pack | Opus style guide → Sonnet |

## 6. Testing

- `tools/CoreCheck`: `dotnet run` compiles every file in `Assets/_Game/Scripts/Core` and runs: (a) spot checks of numbers (loan nightly payments $34.50 / $68.57 / $130, grill times, price label bands); (b) save → load → save gives identical JSON; (c) a 20-day bot ("normal player": restocks, buys upgrades when it has $60 spare) printing cash and guests per day, compared with RULES §5 pacing (pacing will be off until staff arrive in 0.2; that's expected).
- In Unity: press Play in an empty scene; the bootstrap builds the street, stand and HUD.

## 7. Art and sound (0.4a)

- **Where the files live:** everything the game loads by name is under `Assets/_Game/Resources`. Models and their atlas pictures: `Art/KayKit/{Restaurant,Furniture,City}`; people and their animation files: `Art/KayKit/Characters`; sounds: `Audio/{Music,Ambience,Sfx,Jingles,Calls,Spots}`. `Resources.Load` uses the path without the file ending.
- **Street looks (12.1, 12.2, 12.6):** `StreetLife` (data: houses, lamps and things per city), `SceneDressing.SetCity` puts them there, `LightPool` draws light on the ground after dark.
- **The town around (12.7):** `TownAround` (data: rows of houses, parks, water and boats per city, and around the food truck). `SceneDressing.BuildTown` puts them there; `LayerShown` and `Rise` make rows sink and rise when the camera goes round.
- **The static scene is data:** `Art/scene_dressing.json` lists every model or box (position, turn, scale, colour, and an optional `when` flag such as `roof`, `fryer`, `rival`; an optional `layer`, `roof`, `wall` or `city`, lets the view switches of step 4.7c hide it further). `SceneDressing` builds it; the views only switch the flags from the game state (`SceneDressing.SetFlag`). `Art/model_sizes.json` holds the real size of each model. To move something, edit `tools/ScenePreview/make_layout.py`, regenerate the JSON and check it with `tools/ScenePreview` (see its README). If the JSON or most models are missing, Bootstrap falls back to the old placeholder boxes (`StreetView`/`StandView`).
- **ArtLibrary** (`Views/ArtLibrary.cs`) is the only code that loads models: `Spawn(model, parent, pos, yaw, scale, tint)`. It scales by the pack (`packScale` in the JSON), gives all models of a pack ONE shared material (atlas picture), turns shadows on, removes colliders, and rescales a model that came in the wrong size (FBX unit setting). A missing model returns null with one warning.
- **People:** `CharacterRig` wraps the mannequin in a single pastel colour and plays animations from the four `Rig_Medium_*` files by short name (`Play("Walking_A")`). It uses a PlayableGraph with a two-input mixer for 0.2 s blends and loops the clips itself. `GuestView` (pooled guests, umbrellas, musician) and `StandView` (cook, Marco) choose the animation from the game state.
- Rescue (1.6) adds the optional block `rescue` (familyLoanLeft, familyLoanStartsDay, familyLoanTaken, rescueOffered, belt, totalEarned). No version bump; left out while default. Besides `autosave` and `slot1-3`, `SaveService` keeps a rolling ring of 7 daily autosaves `day-1`...`day-7` (day d goes to slot ((d-1) mod 7)+1, so the oldest is replaced); `GameRunner` writes it every morning. "Restart from last week" loads the oldest readable one and drops newer ones. The "Money trouble" card lives at the top of the end-of-day Report tab (`UI/Views/RescueViews.cs`); Open tomorrow waits until it is closed.
- **Seated moments (1.5):** `Guest.Activity` (enum `SeatActivity`, not saved) is picked in `Simulation.Seated.cs` with its own dice, never `State.Rng`. `GuestView` plays `Sit_Chair_Idle` and adds a small procedural motion plus props (phone and flash, pigeon, cards, fries, umbrella). The guest card's "Doing" line shows the activity.
- **Atmosphere:** `TrafficView` (4 cars), `DayNightLight` (sun, moon, ambient, camera colour, lamp lights, rain dimming), `RainView` (falling streaks while it rains), `SeasonView` (petals, leaves, snow), `CleanView` (puddles on messy seats, paper scraps, the litter bin).
- **Sound:** `AudioDirector` (on GameRoot, `AudioDirector.Instance.Play("name")`). Music changes by time of day with a 3 s crossfade, ambience (street, rain, grill) fades in and out, effects come from `GameEvents` plus a once-a-second check for things without an event (achievement, moment, sing-along, unhappy guest). Volumes are in PlayerPrefs (`vol_master`, `vol_music`, `vol_ambience`, `vol_effects`) and set with the sliders in the Game panel; M mutes.
- **City sounds (12.8):** `Core/City/CitySounds.cs` (data and mix rules: bed, traffic, water, passing calls per city, no Unity) played by `AudioDirector` from `Audio/{Ambience,Calls,Spots}`. Street people: call `AudioDirector.Instance.Spot("busker_guitar", strength)` every frame while they are there (0..1; fades out by itself; a missing `busker_*` plays the guitar), and `Play("bike_bell")` / `Play("dog_bark")` for one-shots. The files are made by `tools/SoundMaker/make_sounds.py` (`--preview <folder>` to listen without Unity).
- **How to swap a sound:** replace the file in `Resources/Audio/...` and keep the same name (any format Unity reads). Nothing in the code changes. A missing sound only logs one warning.

### 7b. Our own models (steps 6.2 to 6.4)
- Made in Blender by `tools/PropMaker` (one Python function per model), exported to `Resources/Art/Own/<folder>/<name>.fbx`, named `Own/<folder>/<name>` in code. Change the function, then run `make.py <file> <name> --export` and `check_fbx.py`; never edit an FBX by hand.
- All use one picture, `palette.png`, and up to three material slots: `Own` (plain), `Tint` (the player's colour), `Glow` (shines at night). `ArtLibrary.Spawn` puts the right shared material on each.
- `DishArt` is the only place that knows dish models and pictures; an unknown id shows `any_food` or `any_drink`. `PlateSet` draws the plates of a guest or a waiter.
- `PlaceholderFactory.TexBox` is a box with a repeating picture (planks, brick, paving, grass) laid out in world metres.
- `RestaurantView` builds each outside wall twice, tall and low, and shows the tall one only while it stands behind the room.
- `DayNightLight` owns the light. Sun plus shade stay below full white so pale ground keeps its colour.
- `tools/SceneShot` draws the world without Unity, from the real view scripts.

## 8. Window UI (0.4b)

- **UI Toolkit, all in code.** `UiRoot` creates a `PanelSettings` (1600x900 reference, scales with the screen) and a `UIDocument` at runtime, loads `Resources/UI/CafeTheme.tss` (Unity's default runtime theme), `Resources/UI/Cafe.uss` (our look), the Nunito font and the white PNG icons in `Resources/UI/Icons` (tinted by the stylesheet). No scene setup, no UXML.
- **Style guide:** `docs/UI-STYLE.md` (colours, building blocks, table rules, code rules).
- **Windows:** `GameWindows.Register` lists every window and tab. A tab is a `Build(UiCtx, root)` function plus an optional `Signature` (rebuild when the shape changes). Live numbers are *bindings* (`c.Text`, `c.Enabled`, `c.Class`...) refreshed 5x a second and after every click. `WindowManager` keeps one window open and a browser-style history (back/forward buttons, Backspace / Shift+Backspace).
- **Tables:** `DataTable<T>`: sortable headers, filter chips with counts, optional search; sort/filter/search remembered per table id.
- **Input:** `InputFeeder` (IMGUI events) feeds the camera and shortcuts, and ignores wheel/drag/clicks over the UI (`UiRoot.IsPointerOverUi` via `panel.Pick`) and keys while typing in a search box.
- **Safety net:** if `UiRoot` throws while starting, it logs the error and switches the old `DebugHud` back on. F12 swaps between them.
