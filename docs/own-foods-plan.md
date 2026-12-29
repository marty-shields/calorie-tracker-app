# Own foods — recipes built from ingredients (plan, rev 3)

Status: **rev 3**. All decisions are folded in (§9), including the final-weight hybrid you approved
(§5). The companion wireframes `docs/own-foods-wireframes.html` (rev 4) are the visual source of
truth and each screen below references its frame: frame 1 = entry (§3), frame 2 = search group
(§4.2), frame 3 = editor (§4.1), frame 4 = Serving (§4.3), frame 5 = delete confirm (§7). Nothing
is built yet; on your go after this read, this is the build.

## 1. What you asked for

You bake a cake from eggs, flour and milk. Create that food in the app from the ingredients and
amounts you used; the app works out the overall size and calories (and protein, carbs, fat) per
100 g. The cake is then cut into, say, eight slices — using the app's existing custom servings —
and logging "1 slice" gives back the calories, protein, carbs and fat for that slice.

## 2. How the app works today (recap)

- **Today** — day diary; top bar: title left, settings gear right (`NavScreen`'s `Actions`).
  **Trends** — same top bar with the gear.
- **Bottom bar** — Today, raised **+** (Add sheet), Trends.
- **Add sheet** — meal chips, **Search foods**, **Scan barcode**, **Usual for <meal>**.
- **Foods (search)** — groups (Favourites / Usual / Recent idle; Favourites / From your diary /
  Common / Branded while typing). Tap a row → Serving.
- **Serving** — grams or servings; **your own servings** (label + grams, "Add your own serving");
  meal chips; favourite star; **Add to <meal>**.
- Data: `Food` row (CoFID or Open Food Facts, values per 100 g/ml), user `Serving` rows,
  `DiaryEntry` → food id. Favourites, Usual, Recent, diary rows, Serving and Trends all key off the
  food id, so **anything that is a `Food` row just works** there.

## 3. Entry point — decided

**Top-bar icon button, always shown like the settings gear, on both Today and Trends** (the gear is
on both, "always show like settings"). Icon: **`Plus`**. It opens the recipe editor for a new
recipe. One tap from home, no new sheet or screen in the daily flow.

**"Your recipes" group in Foods search** stays (your "yea" to the name): saved recipes appear there
so adding one is a tap away; empty search shows no group until a recipe exists. Position (your
follow-up): **below Favourites and below the common/usual items for the current meal** — when idle
that is the **Usual for <meal>** group, so the order is Favourites → Usual for <meal> → Your recipes
→ Recent. While typing there is no meal-specific group, so it sits after Favourites and From your
diary, above Common/Branded.

Rejected, for the record: Add-sheet third tile (grows the sheet you found tight), search-screen
action (vanishes while typing), Settings section (buried), meal-row control (crowds the most-tapped
rows), a separate "Your foods" manage screen (not needed: edit lives on the Serving screen, delete
inside the editor).

## 4. The flow, end to end

1. **Create**: top-bar **+** → recipe editor (4.2).
2. **Editor**: name it; add ingredients — each picked from the existing foods (bundled CoFID data
   and stored scans), never typed as a custom ingredient — with the amount in the food's own unit
   (g or ml), exactly like Serving does today; live totals; **Save**.
3. **Save** goes **straight to Serving** for that food, meal guessed from the time of day (the top
   bar has no meal context, so Serving's meal chips start at the `MealWindows` guess).
4. **Final weight (baked goods)**: bake, weigh the result and type it into the editor's optional
   **Final weight (g)** field (wireframe frame 3, §5). While set, the per-100 g line and slice
   maths use it; while empty they use the computed total.
5. **Slice**: in Serving, **Add your own serving** — label "slice", grams = weight ÷ 8 (e.g. 106 g
   computed, or 90 g with a 720 g final weight) — the existing custom-serving feature, unchanged.
   Pick Servings, "1 slice (106 g)", **Add to Lunch** → Today, snackbar "Simple cake added to
   Lunch".
6. **Edit**: Serving for an own food shows an `Edit` icon beside the star → editor. **Delete
   recipe**: button inside the editor (kit `ConfirmDialog`, wireframe frame 5, §7).

### 4.1 Recipe editor (new screen)

```
┌──────────────────────────────────────┐
│ ←  New recipe                        │
│  Recipe name                         │
│  ┌──────────────────────────────┐    │
│  │ Simple cake                  │    │
│  └──────────────────────────────┘    │
│  INGREDIENTS                         │
│  Eggs, hen, fresh        100 g  [✕] │
│  Flour, plain (wheat)    250 g  [✕] │
│  Milk, semi-skimmed      500 ml [✕] │
│  ┌──────────────────────────────┐    │
│  │      +  Add ingredient       │    │
│  └──────────────────────────────┘    │
│  (opens Foods search in pick mode:   │
│   same search, tap returns the food) │
│  FINAL WEIGHT (OPTIONAL, g)          │
│  ┌──────────────────────────────┐    │
│  │ Weigh after baking, e.g. 720 │    │
│  └──────────────────────────────┘    │
│  WHOLE RECIPE                        │
│  Total size        850 g             │
│  Per 100 g     152 kcal              │
│                P 6.4 · C 25.3 · F 2.4│
│  ┌──────────────────────────────┐    │
│  │            Save              │    │
│  └──────────────────────────────┘    │
│  (editing: + Delete recipe, muted)   │
└──────────────────────────────────────┘
```

Behaviour:

- Name: kit `TextField` (it has `Label`, `MaxLength`, `InvalidMessage`), bounded at
  `FoodService.MaxNameLength`.
- Ingredients: `ListRow`s with a `NumberField` for the amount (unit from the food) and a delete
  `IconButton`. **Add ingredient** reuses the existing Foods search screen (`/foods`,
  `FoodSearchPage`/`FoodSearchView`) in *pick mode* — an optional parameter on the existing route,
  **not a new screen** — so the same search, groups, online search and scan are there; a tapped
  result returns the food to the editor instead of opening Serving.
- Totals recompute live: nutrient total = Σ(per-100 value × amount ÷ 100), per ingredient in its own
  unit (exact, §5); weight in use = the final weight when set, else Σ amounts with ml counted as
  1 g; per-100 value = nutrient total ÷ weight in use × 100. Rounding as the app already does
  (half away from zero).
- **Final weight** (optional, kit `NumberField`, `inputmode="numeric"`): the weighed cooked result,
  editable any time in the editor. When set it drives the per-100 g line and suggested slice
  weights; when empty the computed total is used (§5).
- **Save** enabled with a non-empty name and ≥ 1 ingredient; then straight to Serving. Back with
  unsaved changes asks first (kit `ConfirmDialog`).
- No cut section: the food gives its total size; slices are your own servings in Serving, as decided.

### 4.2 Foods search with the recipes group

```
┌──────────────────────────────────────┐
│ ←  Add to Lunch · Today, 19 Jul      │
│  [ 🔍 Search foods          ▥ ]      │
│  FAVOURITES                          │
│  Oats, rolled                 [>]    │
│  ────────────────────────────────    │
│  USUAL FOR LUNCH                     │
│  Quaker Porridge oats         [>]    │
│  ────────────────────────────────    │
│  YOUR RECIPES   (new, here by design)│
│  Simple cake                  [>]    │
│  152 kcal / 100 g                    │
│  ────────────────────────────────    │
│  RECENT …                            │
└──────────────────────────────────────┘
```

Group order when idle: Favourites → Usual for <meal> → Your recipes → Recent. While typing:
Favourites → From your diary → Your recipes → Common → Branded (no meal-specific group exists then).
Rows show name + "N kcal / 100 g", or the last amount like diary rows once logged. `data-testid`
follows the existing `food-group-<name>` pattern.

### 4.3 Serving screen for a recipe

Identical to any food: per-100 g line, grams/servings control, meal chips, **Add your own serving**
for the slice, **Add to <meal>** (wireframe frame 4). The per-100 g line — and therefore every
logged slice — uses the recipe's final weight when it is set (§5). For own foods the top bar gains
an `Edit` `IconButton` beside the favourite star.

```
┌──────────────────────────────────────┐
│ ←  Simple cake        [✎] [☆]        │
│  Per 100 g · 152 kcal                │
│  ENTER AS   (Grams)(Servings)        │
│  1 slice (106 g)                     │
│  YOUR SERVINGS                       │
│  slice (106 g)                       │
│  ┌──────────────────────────────┐    │
│  │      + Add your own serving  │    │
│  └──────────────────────────────┘    │
│  MEAL  (Breakfast)(Lunch)(Dinner)    │
│  This adds  106 g · 161 kcal         │
│  ┌──────────────────────────────┐    │
│  │         Add to Lunch         │    │
│  └──────────────────────────────┘    │
└──────────────────────────────────────┘
```

## 5. Unit research (your question 4)

Your instinct is right: **the nutrient maths does not need densities at all.** Each ingredient is
an existing food whose nutrients are stored per 100 g or 100 ml; its contribution scales linearly
with the amount you enter (500 ml of milk = 5 × the per-100-ml values). No custom ingredient rows,
no nutrient typing — exactly as you said.

Density only matters for the one summary line, "per 100 g", and for slice weights, because the
recipe mixes g and ml into a single total. Standard densities:

| Liquid | g per ml | Note |
|---|---|---|
| Water | 1.00 | the reference case you asked about |
| Milk (whole/semi) | ~1.03 | 500 ml ≈ 515 g |
| Cream | ~0.99–1.00 | |
| Oat/almond drinks | ~1.0 | |
| Vinegar, lemon juice | ~1.01–1.05 | |
| Cooking oil | ~0.92 | lighter than water |
| Honey, syrup | ~1.42 | the big outlier |

Read: water is 1:1; baking liquids (milk, water, cream, plant drinks) are within ~3%; the real
outliers (honey, oil) are weighed in grams in recipes anyway, so they enter as g, not ml. Counting
1 ml as 1 g therefore errs by at most a few percent on a mixed recipe, and never on the nutrients.

**Decided rule (hybrid, your call)**: amounts in the food's own unit (as Serving does today); the
*default* total size sums amounts with ml counted as 1 g; and the editor carries an optional
**final weight (g)** — the weighed cooked result. When it is set, the per-100 g line and slice
weights use it; when empty they fall back to the computed total.

Why the override: baking steams off ~10–20% of the weight while keeping all the
kcal/protein/carbs/fat, so a computed raw total undercounts baked goods by that much (cake example:
raw 850 g → 152 kcal/100 g; baked 720 g → ~179 kcal/100 g; a 90 g slice would log 137 kcal instead
of ~161). The override fixes that exactly where it matters; no-bake recipes just leave it empty,
and the ml≈1 g rule then only ever affects a default estimate for liquids within ~3%. (A density
column per food remains a possible follow-up; not now.)

## 6. Data model (sketch)

- `FoodSource` gains `Own` (appended; stored as its number).
- A recipe **is a `Food` row** (source Own, unit Gram, type Food, `SearchText` set, per-100 values
  computed) — diary, favourites, Usual, Recent, Serving and Trends keep working untouched.
- Two new tables, one schema upgrade step: `RecipeIngredient(RecipeFoodId, IngredientFoodId,
  Amount)` with the amount in the ingredient food's unit, and `Recipe(RecipeFoodId, FinalWeightGrams
  NULL)` for the optional weighed final weight (a side table, following the Favourite precedent of
  keeping person-data off the seed-rewritten `Food` row).
- The recompute uses `Recipe.FinalWeightGrams` when set, else the computed total (§5).
- Per-100 values recomputed from the ingredients on every save and on app start (ingredient foods
  can be refreshed by a scan update or seed refresh; the recipe must follow).
- **No automatic serving rows.** Slices are ordinary user `Serving` rows the person adds in
  Serving, as decided.

## 7. Shared UI (app-ui-kit / Shields.UI) — verified against the installed kit

Checked the installed kit (Shields.UI 2.1.0 from NuGet) rather than assuming gaps:

- `TextField` exists with `Label`, `MaxLength`, `InvalidMessage` — used for the recipe name.
- `ConfirmDialog` exists (`Title`, `Message`, `ConfirmText`, `CancelText`, `Danger`,
  OnConfirm/OnCancel) — used for "Delete recipe?" and discarding unsaved changes; **no kit request
  needed**.
- Everything else maps to existing kit parts: `AppScreen`, `Typography`, `ListRow`, `Card`,
  `SectionHeader`, `FilterChips`, `SegmentedControl`, `NumberField`, `SearchField`, `IconButton`
  (`Plus`, `Edit`, `Star`), `AppButton`, `Snackbar`, `EmptyState`, `BottomNav`.
- Any part still missing is requested in app-ui-kit and tried via `publish-beta`; never built in
  this repo (AGENTS.md rules, guarded by `NoLocalKitCopiesTests`, `NoAppTokensTests`,
  `AppComponentsAllowListTests`, `LayoutOnlyCssTests`, `NoRawControlsTests`).
- App CSS stays layout-only; every interactive element gets a `data-testid`; number fields set
  `inputmode`.

## 8. Where the code goes

- **Core**: `FoodSource.Own`, `RecipeStore` (+ schema upgrade for both new tables), the recompute
  (final-weight aware); unit tests for the maths, rounding, recompute and the final-weight override.
- **UI**: `RecipeEditorView/Page` (new, with the optional final-weight field), `FoodSearchView` pick
  mode (a parameter on the existing `/foods` route, not a new screen) + Your recipes group,
  `ServingView` edit icon for own foods, `DashboardView`/`TrendsView` actions (plus button).
- **Stories**: stories + screen doc for the editor and the new group; `ScreenStates` entry for the
  search group; `StoryCoverageTests` requires a story per `*View`.
- **Tests**: bUnit for editor validation and the group; E2E feature for create → add a slice; a
  log-line test proving the feature's logs carry no PII (food ids only).
- README screenshots: the search screen story changes, so retake `food-search-*.png` with
  `readme-screenshots.mjs` in the same PR.
- PR rules as usual: Conventional Commit title with one `semver:` label, UI screenshots in the PR.

## 9. Decisions (from your answers) and what remains

| # | Question | Decision |
|---|---|---|
| 1 | Entry point | Top-bar button only, always shown like the settings gear (Today + Trends); opens the editor for a new recipe. |
| 2 | Scope | Both top-level screens, like the gear. |
| 3 | Icon | `Plus`. |
| 4 | Ingredient units | Existing foods only, amounts in the food's own unit; nutrients scale per ingredient exactly (no densities needed). The computed default total counts ml as 1 g (§5). |
| 5 | Search group name | "Your recipes". |
| 6 | After Save | Straight to Serving (meal guessed from the time). |
| 7 | Cutting | No cut section; the food gives its total size; slices via the existing Add-your-own-serving. |
| 8 | Final weight | Optional weighed cooked weight in the editor; when set it drives the per-100 g line and slice maths, else the computed total (§5). Your hybrid decision. |

Remaining before build: your read of this rev 3 and wireframe rev 4; the ml≈1 g question is
resolved as the default-estimate rule of §5. Then branch, build, and open the PR.