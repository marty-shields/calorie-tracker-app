using CalorieTracker.Core.Foods;
using SQLite;

namespace CalorieTracker.Core.Data;

/// <summary>The result of saving a recipe: saved with the food row it ended on, the food to edit does not exist, or one of the ingredients has no food.</summary>
internal enum SaveRecipeOutcome
{
    Saved,
    FoodNotFound,
    IngredientNotFound,
}

/// <summary>A recipe as stored: its food row, its final weight and each ingredient row with its food.</summary>
internal sealed record StoredRecipe(Food Food, double? FinalWeightGrams, IReadOnlyList<StoredIngredient> Ingredients);

/// <summary>One ingredient row with the food it points at.</summary>
internal sealed record StoredIngredient(Food Food, double Amount);

/// <summary>Reads and writes recipes: the food row of source <see cref="FoodSource.CustomCreated"/>, its ingredient rows and its optional final weight. Every call runs through the <see cref="DatabaseGate"/>; the per-100 values are recomputed from the ingredient rows on every save and by <see cref="RecomputeAllAsync"/>.</summary>
internal sealed class RecipeStore(SQLiteAsyncConnection connection, DatabaseGate gate)
{
    /// <summary>The recipe with this food id, or null when no recipe has it.</summary>
    public Task<StoredRecipe?> LoadAsync(int foodId) =>
        gate.RunAsync(async () =>
        {
            var recipe = await connection.Table<Recipe>().Where(r => r.RecipeFoodId == foodId).FirstOrDefaultAsync();
            if (recipe is null)
            {
                return null;
            }

            var food = await connection.Table<Food>().Where(f => f.Id == foodId).FirstOrDefaultAsync();
            if (food is null)
            {
                return null;
            }

            var rows = await connection.Table<RecipeIngredient>().Where(ri => ri.RecipeFoodId == foodId).OrderBy(ri => ri.Id).ToListAsync();
            var foods = await IngredientFoodsAsync(rows.Select(r => r.IngredientFoodId).ToList());
            var ingredients = rows
                .Where(r => foods.ContainsKey(r.IngredientFoodId))
                .Select(r => new StoredIngredient(foods[r.IngredientFoodId], r.Amount))
                .ToList();
            return new StoredRecipe(food, recipe.FinalWeightGrams, ingredients);
        });

    /// <summary>
    /// Saves a recipe. With <paramref name="foodId"/> null it inserts the food row (source CustomCreated, unit grams, type food, search text folded from the name) and the recipe beside it;
    /// with an id the food must already be a recipe (source CustomCreated or a Recipe row), or nothing is written and the outcome is <see cref="SaveRecipeOutcome.FoodNotFound"/>; otherwise it updates that food's name, per-100 values and the recipe's final weight.
    /// Either way the ingredient rows are replaced and the per-100 values are recomputed from them with <see cref="RecipeMath"/>.
    /// The name is used as passed (trimmed by the caller). Ingredient foods are read and checked before anything is written, so a missing one leaves the database untouched.
    /// Returns the outcome with the saved food's id, or zero when nothing was saved.
    /// </summary>
    public Task<(SaveRecipeOutcome Outcome, int FoodId)> SaveAsync(int? foodId, string name, IReadOnlyList<RecipeIngredientInput> ingredients, double? finalWeightGrams) =>
        gate.RunAsync(async () =>
        {
            var outcome = SaveRecipeOutcome.FoodNotFound;
            var savedId = 0;
            await connection.RunInTransactionAsync(db =>
            {
                Food? food;
                if (foodId is { } id)
                {
                    // The edit path only rewrites a food that is a recipe; a hand-built /recipes?food=<id> link on any other food leaves it alone.
                    food = db.Table<Food>().Where(f => f.Id == id).FirstOrDefault();
                    if (food is null || (food.Source != FoodSource.CustomCreated && !db.Table<Recipe>().Any(r => r.RecipeFoodId == id)))
                    {
                        return;
                    }
                }
                else
                {
                    food = null;
                }

                // Every ingredient is read and checked before anything is written, so a missing one leaves the database untouched.
                var ids = ingredients.Select(i => i.FoodId).Distinct().ToList();
                var foods = ids.Count == 0 ? new Dictionary<int, Food>() : IngredientFoods(db, ids);
                if (ids.Any(ingredientId => !foods.ContainsKey(ingredientId)))
                {
                    outcome = SaveRecipeOutcome.IngredientNotFound;
                    return;
                }

                var lines = ingredients.Select(i => new RecipeIngredientLine(foods[i.FoodId], i.Amount)).ToList();
                var totals = RecipeMath.Totals(lines, finalWeightGrams);
                if (food is null)
                {
                    food = new Food
                    {
                        Source = FoodSource.CustomCreated,
                        SourceId = $"pending-{Guid.NewGuid():N}",
                        Unit = FoodUnit.Gram,
                        Type = FoodType.Food,
                    };
                    db.Insert(food);
                    db.Execute("UPDATE Food SET SourceId = ? WHERE Id = ?", $"recipe-{food.Id}", food.Id);
                    food.SourceId = $"recipe-{food.Id}";
                }

                food.Name = name;
                food.SearchText = SearchFolding.Fold(name);
                food.Kcal = totals.Kcal;
                food.ProteinG = totals.ProteinG;
                food.CarbsG = totals.CarbsG;
                food.FatG = totals.FatG;
                food.FibreG = totals.FibreG;
                food.SugarsG = totals.SugarsG;
                food.SaturatesG = totals.SaturatesG;
                food.SaltG = totals.SaltG;

                if (foodId is { } existingId)
                {
                    db.Update(food);
                    db.InsertOrReplace(new Recipe { RecipeFoodId = existingId, FinalWeightGrams = finalWeightGrams });
                }
                else
                {
                    db.Update(food);
                    db.Insert(new Recipe { RecipeFoodId = food.Id, FinalWeightGrams = finalWeightGrams });
                }

                db.Execute("DELETE FROM RecipeIngredient WHERE RecipeFoodId = ?", food.Id);
                foreach (var ingredient in ingredients)
                {
                    db.Insert(new RecipeIngredient { RecipeFoodId = food.Id, IngredientFoodId = ingredient.FoodId, Amount = ingredient.Amount });
                }

                outcome = SaveRecipeOutcome.Saved;
                savedId = food.Id;
            });

            return (outcome, savedId);
        });

    /// <summary>Deletes the recipe with this food id: its food row with its ingredient, serving and favourite rows, and the ingredient rows of other recipes that pointed at it, but never its diary entries, which keep what they logged. True when a food with that id existed.</summary>
    public Task<bool> DeleteAsync(int foodId) =>
        gate.RunAsync(async () =>
        {
            var deleted = false;
            await connection.RunInTransactionAsync(db =>
            {
                var food = db.Table<Food>().Where(f => f.Id == foodId).FirstOrDefault();
                if (food is null)
                {
                    return;
                }

                db.Execute("DELETE FROM RecipeIngredient WHERE RecipeFoodId = ?", foodId);
                db.Execute("DELETE FROM RecipeIngredient WHERE IngredientFoodId = ?", foodId);
                db.Execute("DELETE FROM Recipe WHERE RecipeFoodId = ?", foodId);
                db.Execute("DELETE FROM Serving WHERE FoodId = ?", foodId);
                db.Execute("DELETE FROM Favourite WHERE FoodId = ?", foodId);
                db.Execute("DELETE FROM Food WHERE Id = ?", foodId);
                deleted = true;
            });

            return deleted;
        });

    /// <summary>Recomputes every recipe's per-100 values from its ingredient rows and final weight, so a recipe follows a changed or refreshed ingredient. Returns how many recipes were recomputed; a recipe row whose food is gone is removed.</summary>
    public Task<int> RecomputeAllAsync() =>
        gate.RunAsync(async () =>
        {
            var recomputed = 0;
            await connection.RunInTransactionAsync(db =>
            {
                foreach (var recipe in db.Table<Recipe>().ToList())
                {
                    var food = db.Table<Food>().Where(f => f.Id == recipe.RecipeFoodId).FirstOrDefault();
                    if (food is null)
                    {
                        db.Delete(recipe);
                        continue;
                    }

                    var rows = db.Table<RecipeIngredient>().Where(ri => ri.RecipeFoodId == recipe.RecipeFoodId).ToList();
                    var ids = rows.Select(r => r.IngredientFoodId).Distinct().ToList();
                    var foods = ids.Count == 0 ? new Dictionary<int, Food>() : IngredientFoods(db, ids);
                    var lines = rows
                        .Where(r => foods.ContainsKey(r.IngredientFoodId))
                        .Select(r => new RecipeIngredientLine(foods[r.IngredientFoodId], r.Amount))
                        .ToList();
                    var totals = RecipeMath.Totals(lines, recipe.FinalWeightGrams);
                    food.Kcal = totals.Kcal;
                    food.ProteinG = totals.ProteinG;
                    food.CarbsG = totals.CarbsG;
                    food.FatG = totals.FatG;
                    food.FibreG = totals.FibreG;
                    food.SugarsG = totals.SugarsG;
                    food.SaturatesG = totals.SaturatesG;
                    food.SaltG = totals.SaltG;
                    db.Update(food);
                    recomputed++;
                }
            });

            return recomputed;
        });

    private async Task<Dictionary<int, Food>> IngredientFoodsAsync(IReadOnlyCollection<int> ids)
    {
        var foods = new Dictionary<int, Food>();
        foreach (var chunk in ids.Distinct().Chunk(500))
        {
            var marks = string.Join(",", chunk.Select(_ => "?"));
            var found = await connection.QueryAsync<Food>($"SELECT * FROM Food WHERE Id IN ({marks})", chunk.Cast<object>().ToArray());
            foreach (var food in found)
            {
                foods[food.Id] = food;
            }
        }

        return foods;
    }

    private static Dictionary<int, Food> IngredientFoods(SQLiteConnection db, IReadOnlyCollection<int> ids)
    {
        var foods = new Dictionary<int, Food>();
        foreach (var food in FoodStore.FindIn(db, ids))
        {
            foods[food.Id] = food;
        }

        return foods;
    }
}
