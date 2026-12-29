using CalorieTracker.Core.Data;
using CalorieTracker.Core.Logging;
using Microsoft.Extensions.Logging;

namespace CalorieTracker.Core.Foods;

/// <summary>One ingredient of a recipe being saved: the food's id and the amount in that food's unit (g or ml).</summary>
public sealed record RecipeIngredientInput(int FoodId, double Amount);

/// <summary>What a recipe read ended on: the recipe, no recipe with that food id, or the database failed.</summary>
public enum RecipeReadStatus
{
    Found,
    FoodNotFound,
    Failed,
}

/// <summary>A recipe as read: its food row, its final weight and its ingredient rows with their foods, or the status it ended on.</summary>
public sealed record RecipeResult
{
    private RecipeResult(RecipeReadStatus status, Food? food, double? finalWeightGrams, IReadOnlyList<RecipeIngredientLine> ingredients)
    {
        Status = status;
        Food = food;
        FinalWeightGrams = finalWeightGrams;
        Ingredients = ingredients;
    }

    public RecipeReadStatus Status { get; }

    /// <summary>The recipe's food row, set when found.</summary>
    public Food? Food { get; }

    /// <summary>The weighed final weight in grams, or null when the person has not weighed it.</summary>
    public double? FinalWeightGrams { get; }

    public IReadOnlyList<RecipeIngredientLine> Ingredients { get; } = [];

    public static RecipeResult Found(Food food, double? finalWeightGrams, IReadOnlyList<RecipeIngredientLine> ingredients) =>
        new(RecipeReadStatus.Found, food, finalWeightGrams, ingredients);

    public static RecipeResult FoodNotFound() =>
        new(RecipeReadStatus.FoodNotFound, null, null, []);

    public static RecipeResult Failed() =>
        new(RecipeReadStatus.Failed, null, null, []);
}

/// <summary>What a recipe save ended on: saved with the food id, rejected because a name or amount is missing or out of bounds, the food to edit does not exist, or the database failed.</summary>
public enum RecipeSaveStatus
{
    Saved,
    Rejected,
    FoodNotFound,
    Failed,
}

/// <summary>The result of saving a recipe: the status and, when saved, the food id it ended on.</summary>
public sealed record RecipeSaveResult(RecipeSaveStatus Status, int FoodId)
{
    public static RecipeSaveResult Saved(int foodId) =>
        new(RecipeSaveStatus.Saved, foodId);

    public static RecipeSaveResult Rejected() =>
        new(RecipeSaveStatus.Rejected, 0);

    public static RecipeSaveResult FoodNotFound() =>
        new(RecipeSaveStatus.FoodNotFound, 0);

    public static RecipeSaveResult Failed() =>
        new(RecipeSaveStatus.Failed, 0);
}

/// <summary>What a recipe delete ended on: deleted, no recipe with that food id, or the database failed.</summary>
public enum RecipeDeleteStatus
{
    Deleted,
    FoodNotFound,
    Failed,
}

/// <summary>The result of deleting a recipe.</summary>
public sealed record RecipeDeleteResult(RecipeDeleteStatus Status)
{
    public static RecipeDeleteResult Deleted() =>
        new(RecipeDeleteStatus.Deleted);

    public static RecipeDeleteResult FoodNotFound() =>
        new(RecipeDeleteStatus.FoodNotFound);

    public static RecipeDeleteResult Failed() =>
        new(RecipeDeleteStatus.Failed);
}

/// <summary>
/// The person's recipes: a recipe is a food row of source <see cref="FoodSource.Own"/> whose per-100 values are computed from its ingredient rows, so search, serving, diary, summary and trends all read it like any other food (plan §2).
/// Statuses, never exceptions. Logs carry recipe and ingredient ids and counts only, never names or amounts.
/// </summary>
public sealed partial class RecipeService
{
    private readonly RecipeStore store;
    private readonly ILogger<RecipeService> logger;

    internal RecipeService(RecipeStore store, ILogger<RecipeService> logger)
    {
        this.store = store;
        this.logger = logger;
    }

    /// <summary>The recipe with this food id, with its ingredients and final weight.</summary>
    public async Task<RecipeResult> GetAsync(int foodId)
    {
        try
        {
            var recipe = await store.LoadAsync(foodId);
            if (recipe is null)
            {
                Log.RecipeFoodNotFound(logger, foodId);
                return RecipeResult.FoodNotFound();
            }

            var lines = recipe.Ingredients.Select(i => new RecipeIngredientLine(i.Food, i.Amount)).ToList();
            return RecipeResult.Found(recipe.Food, recipe.FinalWeightGrams, lines);
        }
        catch (Exception ex)
        {
            Log.Failed(logger, ex);
            return RecipeResult.Failed();
        }
    }

    /// <summary>
    /// Saves a recipe, creating it when <paramref name="foodId"/> is null and editing it otherwise. The name must be between 1 and <see cref="FoodService.MaxNameLength"/> characters after trimming,
    /// there must be at least one ingredient, every amount must be a finite number at or above zero and the final weight, when set, must be a finite number above zero; anything else is rejected and nothing is written.
    /// </summary>
    public async Task<RecipeSaveResult> SaveAsync(string? name, IReadOnlyList<RecipeIngredientInput> ingredients, double? finalWeightGrams, int? foodId = null)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > FoodService.MaxNameLength
            || ingredients.Count == 0
            || ingredients.Any(i => double.IsNaN(i.Amount) || double.IsInfinity(i.Amount) || i.Amount < 0))
        {
            Log.Rejected(logger, ingredients.Count);
            return RecipeSaveResult.Rejected();
        }

        if (finalWeightGrams is { } weight && (double.IsNaN(weight) || double.IsInfinity(weight) || weight <= 0))
        {
            Log.Rejected(logger, ingredients.Count);
            return RecipeSaveResult.Rejected();
        }

        try
        {
            var (outcome, foodIdSaved) = await store.SaveAsync(foodId, trimmed, ingredients, finalWeightGrams);
            return outcome switch
            {
                SaveRecipeOutcome.Saved => RecipeSaveResult.Saved(foodIdSaved),
                SaveRecipeOutcome.FoodNotFound => RecipeSaveResult.FoodNotFound(),
                _ => RecipeSaveResult.Rejected(),
            };
        }
        catch (Exception ex)
        {
            Log.Failed(logger, ex);
            return RecipeSaveResult.Failed();
        }
    }

    /// <summary>Deletes a recipe with this food id: its food row with its ingredient, serving and favourite rows; its diary entries keep what they logged.</summary>
    public async Task<RecipeDeleteResult> DeleteAsync(int foodId)
    {
        try
        {
            var deleted = await store.DeleteAsync(foodId);
            if (!deleted)
            {
                Log.RecipeFoodNotFound(logger, foodId);
                return RecipeDeleteResult.FoodNotFound();
            }

            Log.RecipeDeleted(logger, foodId);
            return RecipeDeleteResult.Deleted();
        }
        catch (Exception ex)
        {
            Log.Failed(logger, ex);
            return RecipeDeleteResult.Failed();
        }
    }

    /// <summary>Recomputes every recipe's per-100 values from its ingredient rows and final weight, called on app start so a recipe follows a changed or refreshed ingredient. Returns how many were recomputed, 0 on failure.</summary>
    public async Task<int> RecomputeAllAsync()
    {
        try
        {
            var count = await store.RecomputeAllAsync();
            Log.Recomputed(logger, count);
            return count;
        }
        catch (Exception ex)
        {
            Log.Failed(logger, ex);
            return 0;
        }
    }

    private static partial class Log
    {
        [LoggerMessage((int)CoreEvent.RecipeSaved, LogLevel.Debug, "Recipe {FoodId} saved")]
        public static partial void RecipeSaved(ILogger logger, int foodId);

        [LoggerMessage((int)CoreEvent.RecipeDeleted, LogLevel.Debug, "Recipe {FoodId} deleted")]
        public static partial void RecipeDeleted(ILogger logger, int foodId);

        [LoggerMessage((int)CoreEvent.RecipeRejected, LogLevel.Debug, "Recipe save rejected with {IngredientCount} ingredients; no name or amount is logged")]
        public static partial void Rejected(ILogger logger, int ingredientCount);

        [LoggerMessage((int)CoreEvent.RecipeFoodNotFound, LogLevel.Debug, "Recipe {FoodId} not found")]
        public static partial void RecipeFoodNotFound(ILogger logger, int foodId);

        [LoggerMessage((int)CoreEvent.RecipeFailed, LogLevel.Error, "Recipe call failed")]
        public static partial void Failed(ILogger logger, Exception ex);

        [LoggerMessage((int)CoreEvent.RecipeRecomputed, LogLevel.Debug, "Recipe recompute finished; {Count} recipes recomputed")]
        public static partial void Recomputed(ILogger logger, int count);
    }
}
