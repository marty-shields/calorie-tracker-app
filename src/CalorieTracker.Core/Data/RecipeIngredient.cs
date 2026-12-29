using SQLite;

namespace CalorieTracker.Core.Data;

/// <summary>One ingredient of a recipe: an existing food and the amount the person used, in that food's own unit (g or ml), exactly as Serving enters amounts.</summary>
public class RecipeIngredient
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    /// <summary>The id of the recipe's <see cref="Food"/> row.</summary>
    [NotNull, Indexed]
    public int RecipeFoodId { get; set; }

    /// <summary>The id of the ingredient's <see cref="Food"/> row; an ingredient is always an existing food, never a typed one.</summary>
    [NotNull]
    public int IngredientFoodId { get; set; }

    /// <summary>The amount in the ingredient food's unit; above or equal to zero.</summary>
    [NotNull]
    public double Amount { get; set; }
}
