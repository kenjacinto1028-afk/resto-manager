# Progress

Plain-language log. Newest at the top. Model rule: Opus plans, Sonnet builds, Haiku reviews.

## Next up
- **0.1 check in Unity (Kenneth):** follow docs/UNITY-SETUP.md, press Play, send any red Console errors.
- **0.2 Staff** (Sonnet): hiring, applicants, quirks, schedule grid, wages, tired/night rules, prep-ahead warmer, specials.
- **0.3 Cozy + story** (Sonnet): regulars, rain, moments, rival, critic, goals, achievements, tutorial.
- **0.4 Look + sound** (Opus style guide → Sonnet): bring in the KayKit models (Unity "fbx (unity)" versions), premium window UI, sound.

## 2026-12-07 · Step 0.1 Core loop (branch `phase0-foundation`)
- **Art style chosen: A, KayKit** (Restaurant Bits + Furniture Bits + City Builder Bits + Character Animations). All CC0. Samples: project files `unity-foundation/look-samples/`. Rule: big things stay KayKit; other artists only for small props after a side-by-side check.
- **Plan (Opus):** docs/ARCHITECTURE.md. Game "brain" (Cafe.Core) is plain C#, testable without Unity; "looks" (Cafe.Unity) only draw it. Save = JSON at the start of each day, autosave + 3 slots, versioned.
- **Built (Sonnet):** clock and day loop, stock + suppliers + rush delivery, prices + price label, demand (place × known × cravings), guests (queue of 4, patience, orders, seats), service with your relative, ratings + reputation, newspaper events, upgrades/recipes, bank loans + game over, saves. Unity side: builds the scene from boxes/capsules on Play, iso camera, temporary on-screen panels.
- **Tested:** `dotnet run --project tools/CoreCheck` → 126 checks pass, incl. loan payments, grill times, save → load → save identical, and a 20-day bot (≈26 guests/day with only the relative; cash ≈ $1,450 on day 20). Pacing is below RULES §5 on purpose until staff arrive in 0.2.
- **Not yet verified:** the Unity scripts haven't been opened in real Unity yet (no Unity in the build machine). First Play is the real test.
