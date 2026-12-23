# Window UI style guide (step 0.4b)

Written by Opus, 2026-12-07. Builders (Sonnet) follow it; reviewers (Haiku) check screens against it.

> **The look is replaced by UI 2.0 "Toy Box"** (`docs/specs/6.8-ui-toy-box.md`, build notes `docs/specs/6.8b-toy-box-build.md`). Where they differ, those win.

## 1. The feel

Cozy "toy box", to sit next to the KayKit art: warm cream cards with soft rounded corners, pastel accents,
chunky buttons with a darker bottom edge that presses down when clicked, the rounded **Nunito** font.
Calm and readable first: numbers right-aligned, one main action per row, grey help text under sections.

## 2. Screen layout (reference size 1600 x 900, scales with the screen)

```
┌ clock + day ┐┌ cash ┐┌ rating ┐┌ prices ┐                    ┌ II 1x 2x 4x 8x 16x ┐   top bar
 (today's event) (rain) (window: cooking 2.1s) (line 2/4) (seats 1/4) (served 12)          status chips
┌───────────────┐                                                   ┌ guest card ┐
│ window        │                (the street stays visible)         └────────────┘
│ ‹ › ▣ Title   │                         toasts
│ [tab][tab]    │                                                   ┌ tutorial  ┐
│ body (scroll) │                                                   └───────────┘
└───────────────┘
            ┌ Menu Kitchen Stock Staff Upgrades Bank Regulars Goals Game | Roof ┐       dock
```

- **One window at a time**, docked on the left (600 px, or 960 px "wide" for Staff, Stock, Menu and other big tables), so the
  stand stays visible on the right. The end-of-day window is centred (960 px) and can't be closed (it ends with
  "Open tomorrow").
- **Back / forward** arrows in every window header step through the windows and tabs you visited, like a
  web browser. Keys: Backspace = back, Shift+Backspace = forward, Esc = close (or close the guest card first).
- **Tabs** are a segmented pill under the title; a tab title may carry a live count ("Hire (3)").
- **Dock** buttons light up (teal) for the open window and can carry a red badge (applicants waiting).
- Pop-ups that need an answer (manager moments, game over) sit on a dimmed backdrop in the middle.

## 3. Colours (USS variables in `Resources/UI/Cafe.uss`)

| Name | Hex | Use |
|---|---|---|
| cream | #FFF8EC | cards, windows |
| cream-2 / cream-3 | #F7EBD8 / #EFDDC2 | inset boxes, table header, tracks |
| line | #E5D1B4 | card borders and their thick bottom edge |
| ink / ink-soft / ink-faint | #3B2E27 / #7C6A5D / #A8978A | text, secondary text, hints |
| teal (+dark, soft) | #3FA796 | main action, selected tab/dock, sorted column |
| mustard | #F4C152 | money, warm highlights, tutorial |
| peach | #F29E7C | news sections, accents |
| berry | #E0675F | danger, red numbers, hearts |
| leaf | #69BA78 | good things, done goals |
| night | #2F2622 | tooltips and toasts |

Red is only for money below zero, warnings and destructive buttons. Never colour alone: add a word or icon.

## 4. Building blocks (C#: `Scripts/Unity/UI/Kit/Ui.cs`)

| Need | Use |
|---|---|
| Section heading | `Ui.SectionTitle("Opening hours")` |
| Grey explanation | `Ui.Note("...")` (one or two sentences, plain words) |
| Button | `Ui.Btn(text, onClick, kind, icon)`; kind `primary` (one per area), `warm`, `danger`, `ghost`, "" |
| Icon-only button | `Ui.IconBtn("plus", onClick, "tooltip")` (always with a tooltip) |
| Stepper | `Ui.Stepper(c, valueText, down, up, canDown, canUp)` for any - value + |
| Choice of 2-4 | `Ui.Segmented(c, labels, isOn, onPick)` (modes, filters) |
| Label: value | `Ui.KeyValue(parent, "Loan still owed", "$120", "tooltip")` |
| Bars | `Ui.Bar(0..1, "good" / "warm" / "bad" / "peach")`, live with `c.BarValue(bar, () => ...)` |
| Hearts / stars | `Ui.Hearts(n, 5)`, `Ui.Stars(rating)` |
| Inset / warning / tip box | `Ui.Card("card-sunken")`, `"card-warn"`, `"card-tip"` |
| Pills | `Ui.Chip(text, icon, "good" / "bad" / "warm" / "cool")` |
| List of things | `DataTable<T>`: sortable columns, filter chips with counts, optional search |
| Tooltip | `Tooltip.Add(element, "text")` or `Tooltip.Add(element, () => liveText)` |

**Every number gets a tooltip** that says what it means and what changes it (UNITY-PLAN C10).

## 5. How a tab is built (code rules)

- A tab is `Build(UiCtx c, VisualElement root)`: build once, then **bind** anything that changes:
  `c.Text(label, () => ...)`, `c.Enabled(button, () => reason == null)`, `c.Class(el, "on", () => ...)`,
  `c.Visible(el, () => ...)`, `c.BarValue(bar, () => ...)`. Bindings refresh 5 times a second and right
  after every click. Never rebuild for a number.
- If the **shape** changes (rows added or removed), give the tab a `Signature` string (for example the ids
  of the team); the window rebuilds the tab when it changes and keeps the scroll position.
- Clicks call the game (`c.Sim.Something()`); never change game state anywhere else.
- Greyed-out buttons explain why in their tooltip (use the game's `...BlockReason` text).
- Two-step confirm for anything destructive (Let go, Delete save, New game): first click turns the button
  into "Sure?" (danger) for 3 seconds.
- Text in plain words, no jargon, sentence case. Money with `Ui.Money`. Times with `GameClock.Format`.

## 6. Tables

- One `DataTable<T>` per list, with a stable Id (`"staff.team"`): its sort, filter and search are remembered.
- Sortable columns for anything a player compares (names, skills, wage, hearts, price, day earned).
  Money and skills sort high-to-low on the first click (`DescFirst = true`).
- Filter chips show counts ("Earned 7"). Add a search box when a list can pass ~15 rows.
- Fixed widths for numbers and buttons, flexible width for names. Row actions sit in the last column.
- An empty table says what to do ("No applicants right now. Run a job ad above.").

## 7. Safety net

The old IMGUI panel (`DebugHud`) stays in the project, switched off. If the new UI fails to start, it comes
back by itself; **F12** swaps between the two at any time. Remove it once the new UI is confirmed in Unity.
