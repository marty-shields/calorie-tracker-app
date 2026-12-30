---
$attribute: CustomPage(StoryTitles.Prefix + "Screens/RecipeEditor/Overview")
---

# Recipe editor

Opened by the **+** in the top bar of Today or Trends, by the `Edit` icon on Serving for a food the person made, or by a recipe in the **Your recipes** group. It builds a recipe from foods the person already has: each ingredient is a picked food with an amount in its own unit (g or ml). Save goes straight to Serving for the new recipe, the meal guessed from the time of day. Back with unsaved changes asks first (kit `ConfirmDialog`); deleting asks too. View: `RecipeEditorView`; page: `RecipeEditorPage`.

`AppScreen`, `TextField`, `NumberField`, `ListRow`, `IconButton`, `AppButton`, `InlineAlert` and `ConfirmDialog` here are components of the `Shields.UI` kit, not this app's; their stories are under Components on the [combined stories site](https://marty-shields.github.io/app-ui-kit/).

| Part | Content |
|---|---|
| Top bar | Back arrow (and Android back); title "New recipe", or "Edit recipe" when editing a stored one. Back with unsaved changes opens the discard dialog ("Discard changes?" / "Your recipe isn't saved.", **Discard** or **Keep editing**); with none it leaves at once. |
| Recipe name | A **Recipe name** `TextField`, bounded at `FoodService.MaxNameLength` (80 characters). |
| Ingredients | One `ListRow` per ingredient: the food's title, a `NumberField` for the amount in the food's own unit (g or ml, decimals allowed, 0 or more) and a delete `IconButton`. "No ingredients yet — add one below." shows while there are none. **+ Add ingredient** opens the Foods search in pick mode (`/foods?pick=1`), which leaves the person's recipes out of every group — a recipe is never an ingredient; a tapped result comes back as an ingredient with an amount of 1. **Delete recipe** shows only while editing. |
| Final weight (optional) | A **Final weight in grams** `NumberField` (unit "g"). It is the weighed cooked result: when set it drives the per-100 g line, when empty the computed total is used. |
| Whole recipe | **Total size** (the weight in use: the final weight when set, else the sum of the amounts with ml counted as 1 g), **Per 100 g** (kcal) and the macros `P · C · F`, each rounded half away from zero. Totals recompute as the name, amounts and final weight change. |
| Save | A primary **Save** `AppButton`, enabled with a non-empty name and at least one ingredient whose amount is above 0; busy while saving. A failed save shows "Couldn't save the recipe. Check the name and amounts." (`InlineAlert`). |

Deleting opens "Delete recipe?" (`ConfirmDialog`, danger): the recipe is removed from Your recipes, and entries already logged stay.

Route `/recipes` builds a new recipe; `/recipes?food=<id>` edits the recipe stored under that food id.

States: [New recipe](./?path=/story/calorie-tracker-screens-recipeeditor--new-recipe) · [With ingredients](./?path=/story/calorie-tracker-screens-recipeeditor--with-ingredients) · [Final weight](./?path=/story/calorie-tracker-screens-recipeeditor--final-weight) · [Editing](./?path=/story/calorie-tracker-screens-recipeeditor--editing) · [Save failed](./?path=/story/calorie-tracker-screens-recipeeditor--save-failed)

`data-testid`: `recipe-editor`, `recipe-name-label`, `recipe-name`, `recipe-ingredients-label`, `recipe-no-ingredients`, `recipe-ingredient-<lineId>`, `recipe-ingredient-amount-<lineId>`, `recipe-ingredient-remove-<lineId>`, `recipe-add-ingredient`, `recipe-delete`, `recipe-final-weight-label`, `recipe-final-weight`, `recipe-totals-label`, `recipe-totals`, `recipe-total-weight`, `recipe-total-kcal`, `recipe-total-macros`, `recipe-save`, `recipe-save-error`, `recipe-delete-dialog`, `recipe-discard-dialog`.