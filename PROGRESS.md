# Progress

Plain-language log. Newest at the top. Model rule: Opus plans, Sonnet builds, Haiku reviews.

## Next up
- **0.1 check in Unity (Kenneth):** follow docs/UNITY-SETUP.md, press Play, send any red Console errors.
- **0.2b Warmer + specials** (Sonnet): prep-ahead warmer (RULES §8) and leftover specials, plus the Tidy quirk effect. Left out of 0.2 on purpose: it changes how the grill works, so it is easier to check on its own.
- **0.3 Cozy + story** (Sonnet): regulars, rain, moments, rival, critic, goals, achievements, tutorial.
- **0.4 Look + sound** (Opus style guide → Sonnet): bring in the KayKit models (Unity "fbx (unity)" versions), premium window UI, sound.

## 2026-12-07 · Step 0.2 Staff (branch `claude/project-thread-u4mrdo`, on top of 0.1)
- **Built (Sonnet):** job ads (free note 1-2 applicants, $20 newspaper 3-5, one at a time, they arrive next morning and leave after 3 days); random applicants (skills from reputation, wage from skills, role, personality, quirk); hire and let go (never the relative); team limit = 1 person per equipment per 8h shift (decided; shortening hours never fires anyone); hour-grid schedule per station (grill / counter / fryer) with max 8h each, one station at a time, relative only 09-17; Auto-fill (grill first, then counter, then fryer); wages per hour on duty (night x1.5, none during fast-forward); tired after 6h (15% slower); night slowdown (10%) and Night owl / Early bird speed; opening time setting (applies next morning; opens late if nobody is scheduled); closing is cut to staffed hours. Chatterbox, No small talk and Multitasker already worked from 0.1.
- **Screens (temporary panels):** Staff (Team / Available to hire, sortable), Hours (click-to-paint grid, Auto-fill, open/close time). Both also inside the end-of-day window so you can plan tomorrow at midnight.
- **Tested:** `dotnet run --project tools/CoreCheck` → 213 checks pass (up from 126), incl. team limits 2/4/6 and 3/6/9, applicant ranges, ads, hiring, schedule rules, tired/night/quirk speeds, wages, opening late, saves, and a 4-seed 20-day bot that hires up to 5 people.
- **Bot numbers (rough):** with staff the bot serves about 2x the guests (47-57/day vs 26 alone). Cash on day 14 is $260-1,150 and day 20 is $395-1,800; the demo target was $700-1,300 on day 14, so the first look is a bit low. This bot hires greedily, so don't tune on it: re-check with real play first.
- **Not done / next:** warmer and specials (0.2b); "staff running late" and "happy day" moments belong to 0.3; real staff 3D characters and the premium window UI belong to 0.4 (placeholders only). Unity scripts still not compiled in real Unity: first Play of 0.1 plus this is the real test.

## 2026-12-07 · Step 0.1 Core loop (branch `phase0-foundation`)
- **Art style chosen: A, KayKit** (Restaurant Bits + Furniture Bits + City Builder Bits + Character Animations). All CC0. Samples: project files `unity-foundation/look-samples/`. Rule: big things stay KayKit; other artists only for small props after a side-by-side check.
- **Plan (Opus):** docs/ARCHITECTURE.md. Game "brain" (Cafe.Core) is plain C#, testable without Unity; "looks" (Cafe.Unity) only draw it. Save = JSON at the start of each day, autosave + 3 slots, versioned.
- **Built (Sonnet):** clock and day loop, stock + suppliers + rush delivery, prices + price label, demand (place × known × cravings), guests (queue of 4, patience, orders, seats), service with your relative, ratings + reputation, newspaper events, upgrades/recipes, bank loans + game over, saves. Unity side: builds the scene from boxes/capsules on Play, iso camera, temporary on-screen panels.
- **Tested:** `dotnet run --project tools/CoreCheck` → 126 checks pass, incl. loan payments, grill times, save → load → save identical, and a 20-day bot (≈26 guests/day with only the relative; cash ≈ $1,450 on day 20). Pacing is below RULES §5 on purpose until staff arrive in 0.2.
- **Not yet verified:** the Unity scripts haven't been opened in real Unity yet (no Unity in the build machine). First Play is the real test.
