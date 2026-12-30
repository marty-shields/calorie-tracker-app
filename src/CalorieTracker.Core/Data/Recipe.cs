using SQLite;

namespace CalorieTracker.Core.Data;

/// <summary>
/// A recipe's own data, beside its <see cref="Food"/> row (source <see cref="FoodSource.CustomCreated"/>), following the Favourite precedent of keeping person-data off the seed-rewritten food row.
/// One row per recipe food; the recipe's per-100 values live on the Food row and are recomputed from <see cref="RecipeIngredient"/> on every save and on app start.
/// </summary>
public class Recipe
{
    /// <summary>The id of the recipe's <see cref="Food"/> row.</summary>
    [PrimaryKey]
    public int RecipeFoodId { get; set; }

    /// <summary>The weighed cooked result in grams, or null when the person has not weighed it; when set it replaces the computed total for the per-100 values and slice weights.</summary>
    public double? FinalWeightGrams { get; set; }
}
